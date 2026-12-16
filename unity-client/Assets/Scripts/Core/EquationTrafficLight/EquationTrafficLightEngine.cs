using System;
using System.Collections.Generic;
using System.Linq;

namespace MindArena.Core.EquationTrafficLight
{
    public enum TrafficLightColor
    {
        Red,    // Not present or exceeds count in secret
        Yellow, // Present in secret, wrong slot
        Green   // Exact symbol & slot match
    }

    public enum EquationPhase
    {
        SetupSecrets,
        Guessing,
        Finished
    }

    [Serializable]
    public sealed class EquationGuessRecord
    {
        public int GuesserId;
        public int TurnNumber;
        public string Guess;
        public TrafficLightColor[] Feedback;
        public bool IsSolved => Feedback != null && Feedback.All(c => c == TrafficLightColor.Green);
    }

    /// <summary>
    /// Season 3 Final Game 3: Equation Traffic Light (수식 신호등) pure-C# engine.
    /// - 9-character equations using 16 allowed symbols: 0-9, +, -, *, /, =, ^
    /// - Secret equations MUST be mathematically valid equalities obeying ^ -> (*,/) -> (+,-),
    ///   with >=1 '=', no consecutive operators, no leading-zero multi-digit numbers.
    /// - Guesses allow FREE GRAMMAR (any 9 allowed symbols) for high-entropy scanning!
    /// - Exact Wordle duplicate-aware Green/Yellow/Red feedback.
    /// </summary>
    public sealed class EquationTrafficLightEngine
    {
        public const int EquationLength = 9;
        public static readonly char[] AllowedChars =
            { '0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '+', '-', '*', '/', '=', '^' };

        public EquationPhase Phase { get; private set; } = EquationPhase.SetupSecrets;
        public int CurrentTurn { get; private set; } = 1;
        public int WinnerId { get; private set; } = -1; // -1 none, 0 or 1 winner, -2 draw/rematch

        private readonly string[] _secrets = new string[2];
        private readonly string[] _pendingTurnGuess = new string[2];
        public List<EquationGuessRecord>[] History { get; } =
        {
            new List<EquationGuessRecord>(),
            new List<EquationGuessRecord>()
        };

        public static string Normalize(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return input.Trim()
                .Replace(" ", "")
                .Replace("＋", "+")
                .Replace("－", "-")
                .Replace("×", "*")
                .Replace("÷", "/")
                .Replace("＝", "=");
        }

        public static bool IsAllowedChar(char ch) => Array.IndexOf(AllowedChars, ch) >= 0;
        public static bool IsOperator(char ch) => ch == '+' || ch == '-' || ch == '*' || ch == '/' || ch == '=' || ch == '^';

        /// <summary>
        /// Validates a secret 9-character equation strictly.
        /// </summary>
        public static ActionResult ValidateSecretEquation(string raw)
        {
            string eq = Normalize(raw);
            if (eq.Length != EquationLength)
                return ActionResult.Fail($"정답 수식은 정확히 {EquationLength}칸이어야 합니다 (현재 {eq.Length}칸).");

            foreach (char c in eq)
            {
                if (!IsAllowedChar(c))
                    return ActionResult.Fail($"허용되지 않은 문자가 포함되어 있습니다: '{c}'");
            }

            if (!eq.Contains('='))
                return ActionResult.Fail("정답 수식에는 반드시 '='가 1개 이상 포함되어야 합니다.");

            if (IsOperator(eq[0]) || IsOperator(eq[eq.Length - 1]))
                return ActionResult.Fail("수식의 시작과 끝에는 연산 기호가 올 수 없습니다.");

            for (int i = 0; i < eq.Length - 1; i++)
            {
                if (IsOperator(eq[i]) && IsOperator(eq[i + 1]))
                    return ActionResult.Fail("연산 기호를 연속으로 배치할 수 없습니다.");
            }

            // Check no leading-zero multi-digit numbers (e.g., "05" invalid, "0" valid)
            int idx = 0;
            while (idx < eq.Length)
            {
                if (char.IsDigit(eq[idx]))
                {
                    int start = idx;
                    while (idx < eq.Length && char.IsDigit(eq[idx])) idx++;
                    int len = idx - start;
                    if (len > 1 && eq[start] == '0')
                        return ActionResult.Fail("0으로 시작하는 두 자리 이상 숫자는 사용할 수 없습니다.");
                }
                else idx++;
            }

            string[] sides = eq.Split('=');
            if (sides.Any(string.IsNullOrEmpty))
                return ActionResult.Fail("등호('=' ) 양쪽 수식이 비어 있을 수 없습니다.");

            if (!TryEvaluateExpression(sides[0], out var firstVal, out string err0))
                return ActionResult.Fail($"수식 계산 오류: {err0}");

            for (int i = 1; i < sides.Length; i++)
            {
                if (!TryEvaluateExpression(sides[i], out var val, out string erri))
                    return ActionResult.Fail($"수식 계산 오류: {erri}");
                if (!val.Equals(firstVal))
                    return ActionResult.Fail($"등식이 성립하지 않습니다 ({sides[0]} ≠ {sides[i]}).");
            }

            return ActionResult.Success();
        }

        /// <summary>
        /// Validates a guess string: FREE GRAMMAR (any 9 allowed characters).
        /// </summary>
        public static ActionResult ValidateGuess(string raw)
        {
            string g = Normalize(raw);
            if (g.Length != EquationLength)
                return ActionResult.Fail($"추측 입력은 정확히 {EquationLength}칸이어야 합니다.");
            foreach (char c in g)
            {
                if (!IsAllowedChar(c))
                    return ActionResult.Fail($"허용되지 않은 문자입니다: '{c}'");
            }
            return ActionResult.Success();
        }

        public static TrafficLightColor[] EvaluateFeedback(string secretRaw, string guessRaw)
        {
            string secret = Normalize(secretRaw);
            string guess = Normalize(guessRaw);
            var fb = new TrafficLightColor[EquationLength];
            var remaining = new Dictionary<char, int>();

            // Pass 1: exact Green matches
            for (int i = 0; i < EquationLength; i++)
            {
                if (guess[i] == secret[i])
                {
                    fb[i] = TrafficLightColor.Green;
                }
                else
                {
                    remaining[secret[i]] = remaining.TryGetValue(secret[i], out int cnt) ? cnt + 1 : 1;
                }
            }

            // Pass 2: Yellow / Red
            for (int i = 0; i < EquationLength; i++)
            {
                if (fb[i] == TrafficLightColor.Green) continue;
                char g = guess[i];
                if (remaining.TryGetValue(g, out int cnt) && cnt > 0)
                {
                    fb[i] = TrafficLightColor.Yellow;
                    remaining[g] = cnt - 1;
                }
                else
                {
                    fb[i] = TrafficLightColor.Red;
                }
            }
            return fb;
        }

        public ActionResult SetSecret(int playerId, string equation)
        {
            if (Phase != EquationPhase.SetupSecrets)
                return ActionResult.Fail("이미 게임이 시작되었습니다.");
            if (playerId != 0 && playerId != 1)
                return ActionResult.Fail("유효하지 않은 플레이어입니다.");

            var check = ValidateSecretEquation(equation);
            if (!check.Ok) return check;

            _secrets[playerId] = Normalize(equation);
            if (!string.IsNullOrEmpty(_secrets[0]) && !string.IsNullOrEmpty(_secrets[1]))
                Phase = EquationPhase.Guessing;

            return ActionResult.Success("정답 수식 등록 완료!");
        }

        public string GetSecretForOwner(int playerId) => _secrets[playerId];
        public string RevealSecret(int playerId) => Phase == EquationPhase.Finished ? _secrets[playerId] : "?????????";

        /// <summary>
        /// Simultaneous-turn submission: both players submit their guess for the current turn, then both resolve.
        /// If one player solves first on this turn -> wins; if both solve on the same turn -> Draw/Rematch (-2).
        /// </summary>
        public ActionResult SubmitGuess(int playerId, string rawGuess, out EquationGuessRecord immediateRecord)
        {
            immediateRecord = null;
            if (Phase != EquationPhase.Guessing)
                return ActionResult.Fail("현재는 추측 단계가 아닙니다.");
            if (playerId != 0 && playerId != 1)
                return ActionResult.Fail("유효하지 않은 플레이어입니다.");
            if (!string.IsNullOrEmpty(_pendingTurnGuess[playerId]))
                return ActionResult.Fail("이번 턴 추측을 이미 제출했습니다.");

            var check = ValidateGuess(rawGuess);
            if (!check.Ok) return check;

            string g = Normalize(rawGuess);
            _pendingTurnGuess[playerId] = g;
            int opponent = 1 - playerId;
            var fb = EvaluateFeedback(_secrets[opponent], g);
            immediateRecord = new EquationGuessRecord
            {
                GuesserId = playerId,
                TurnNumber = CurrentTurn,
                Guess = g,
                Feedback = fb
            };
            History[playerId].Add(immediateRecord);

            // Resolve turn once both players have guessed
            if (!string.IsNullOrEmpty(_pendingTurnGuess[0]) && !string.IsNullOrEmpty(_pendingTurnGuess[1]))
            {
                bool p0Solved = History[0].Last().IsSolved;
                bool p1Solved = History[1].Last().IsSolved;
                _pendingTurnGuess[0] = null;
                _pendingTurnGuess[1] = null;

                if (p0Solved && p1Solved)
                {
                    Phase = EquationPhase.Finished;
                    WinnerId = -2; // Same-turn draw -> rematch!
                }
                else if (p0Solved)
                {
                    Phase = EquationPhase.Finished;
                    WinnerId = 0;
                }
                else if (p1Solved)
                {
                    Phase = EquationPhase.Finished;
                    WinnerId = 1;
                }
                else
                {
                    CurrentTurn++;
                }
            }

            return ActionResult.Success();
        }

        // Exact rational arithmetic for ^ -> (*,/) -> (+,-)
        private readonly struct Rational : IEquatable<Rational>
        {
            public readonly long Num;
            public readonly long Den;

            public Rational(long num, long den = 1)
            {
                if (den == 0) throw new DivideByZeroException();
                if (den < 0) { num = -num; den = -den; }
                long g = Gcd(Math.Abs(num), den);
                Num = num / g;
                Den = den / g;
            }

            private static long Gcd(long a, long b)
            {
                while (b != 0) { long t = a % b; a = b; b = t; }
                return a == 0 ? 1 : a;
            }

            public static Rational operator +(Rational a, Rational b) => new Rational(checked(a.Num * b.Den + b.Num * a.Den), checked(a.Den * b.Den));
            public static Rational operator -(Rational a, Rational b) => new Rational(checked(a.Num * b.Den - b.Num * a.Den), checked(a.Den * b.Den));
            public static Rational operator *(Rational a, Rational b) => new Rational(checked(a.Num * b.Num), checked(a.Den * b.Den));
            public static Rational operator /(Rational a, Rational b)
            {
                if (b.Num == 0) throw new DivideByZeroException();
                return new Rational(checked(a.Num * b.Den), checked(a.Den * b.Num));
            }

            public bool Equals(Rational other) => Num == other.Num && Den == other.Den;
            public override bool Equals(object obj) => obj is Rational r && Equals(r);
            public override int GetHashCode() => (Num.GetHashCode() * 397) ^ Den.GetHashCode();
        }

        private static bool TryEvaluateExpression(string expr, out Rational result, out string error)
        {
            result = default;
            error = null;
            try
            {
                int pos = 0;
                result = ParseAddSub(expr, ref pos);
                if (pos != expr.Length)
                {
                    error = "구문 해석 불가";
                    return false;
                }
                return true;
            }
            catch (DivideByZeroException)
            {
                error = "0으로 나눌 수 없습니다.";
                return false;
            }
            catch (OverflowException)
            {
                error = "수식 값이 허용 범위를 초과했습니다.";
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static Rational ParseAddSub(string s, ref int pos)
        {
            var left = ParseMulDiv(s, ref pos);
            while (pos < s.Length && (s[pos] == '+' || s[pos] == '-'))
            {
                char op = s[pos++];
                var right = ParseMulDiv(s, ref pos);
                left = (op == '+') ? left + right : left - right;
            }
            return left;
        }

        private static Rational ParseMulDiv(string s, ref int pos)
        {
            var left = ParsePower(s, ref pos);
            while (pos < s.Length && (s[pos] == '*' || s[pos] == '/'))
            {
                char op = s[pos++];
                var right = ParsePower(s, ref pos);
                left = (op == '*') ? left * right : left / right;
            }
            return left;
        }

        private static Rational ParsePower(string s, ref int pos)
        {
            var baseVal = ParseNumber(s, ref pos);
            if (pos < s.Length && s[pos] == '^')
            {
                pos++;
                var expVal = ParsePower(s, ref pos); // right-associative
                if (expVal.Den != 1 || expVal.Num < 0 || expVal.Num > 15)
                    throw new InvalidOperationException("거듭제곱 지수는 0~15 사이의 정수여야 합니다.");
                long e = expVal.Num;
                if (baseVal.Num == 0 && e == 0)
                    return new Rational(1);
                long num = 1, den = 1;
                for (long i = 0; i < e; i++)
                {
                    num = checked(num * baseVal.Num);
                    den = checked(den * baseVal.Den);
                }
                return new Rational(num, den);
            }
            return baseVal;
        }

        private static Rational ParseNumber(string s, ref int pos)
        {
            int start = pos;
            while (pos < s.Length && char.IsDigit(s[pos])) pos++;
            if (pos == start) throw new InvalidOperationException("숫자가 필요합니다.");
            long val = long.Parse(s.Substring(start, pos - start));
            return new Rational(val);
        }

        // Built-in rich pool of valid tricky 9-char equations for AI secret & candidate filtering
        public static readonly string[] BuiltInEquationPool =
        {
            "2^5-16=16", "3^3-12=15", "4^2+18=34", "2^6-25=39", "5^2-13=12",
            "12*4-8=40", "15*3+7=52", "18/3+9=15", "24/4+6=12", "36/6+8=14",
            "7*8-19=37", "9*6-27=27", "8*7-14=42", "6*9-18=36", "48/8+7=13",
            "2^4+15=31", "3^4-29=52", "6^2-17=19", "7^2-23=26", "8^2-37=27",
            "14+28=42",  // filtered out automatically (8 chars)
            "14+28-5=37", // filtered out (10 chars)
            "13+29=6*7", "15+27=6*7", "18+24=6*7", "21+14=5*7", "16+32=6*8",
            "2^3+2^3=16", // 10 chars
            "2^3+7=3*5", "3^2+9=2*9", "4^2-7=3^2", "5^2-9=4^2", "2^5-7=5^2",
            "9+8+7=3*8", "8+7+6=3*7", "7+6+5=2*9", "9*4-12=24", "8*5-16=24"
        };

        public static List<string> GetValidPool() =>
            BuiltInEquationPool.Where(e => ValidateSecretEquation(e).Ok).Distinct().ToList();

        public string GenerateAISecret(IRng rng)
        {
            var pool = GetValidPool();
            return pool[rng.Next(0, pool.Count)];
        }

        /// <summary>
        /// Pro-level AI guesser: uses free-grammar scan on turns 1 & 2, then narrows consistent equations!
        /// </summary>
        public string ChooseAIGuess(int aiPlayerId, IRng rng)
        {
            var hist = History[aiPlayerId];
            if (hist.Count == 0) return "123456789";
            if (hist.Count == 1) return "0+-*/=^12";

            // Filter valid pool equations consistent with all past feedback
            var candidates = GetValidPool().Where(cand =>
                hist.All(h =>
                {
                    var sim = EvaluateFeedback(cand, h.Guess);
                    for (int i = 0; i < EquationLength; i++)
                        if (sim[i] != h.Feedback[i]) return false;
                    return true;
                })).ToList();

            if (candidates.Count > 0)
                return candidates[rng.Next(0, candidates.Count)];

            // Synthesize best-effort guess from known greens and yellows
            var chars = new char[EquationLength];
            var yellows = new List<char>();
            var greens = new Dictionary<int, char>();
            var banned = new HashSet<char>();

            foreach (var h in hist)
            {
                for (int i = 0; i < EquationLength; i++)
                {
                    if (h.Feedback[i] == TrafficLightColor.Green) greens[i] = h.Guess[i];
                    else if (h.Feedback[i] == TrafficLightColor.Yellow && !yellows.Contains(h.Guess[i])) yellows.Add(h.Guess[i]);
                    else if (h.Feedback[i] == TrafficLightColor.Red && !greens.ContainsValue(h.Guess[i]) && !yellows.Contains(h.Guess[i]))
                        banned.Add(h.Guess[i]);
                }
            }

            var usable = AllowedChars.Where(c => !banned.Contains(c)).ToList();
            if (usable.Count == 0) usable = AllowedChars.ToList();
            int yIdx = 0;
            for (int i = 0; i < EquationLength; i++)
            {
                if (greens.TryGetValue(i, out char gc)) chars[i] = gc;
                else if (yIdx < yellows.Count) chars[i] = yellows[yIdx++];
                else chars[i] = usable[rng.Next(0, usable.Count)];
            }
            return new string(chars);
        }
    }
}
