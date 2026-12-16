using System;
using System.Collections.Generic;
using System.Linq;

namespace MindArena.Core.Gradation
{
    public enum CupShade
    {
        Black = 0,     // Cup 1 (idx 0) & Cup 7 (idx 6)
        DarkGray = 1,  // Cup 2 (idx 1) & Cup 6 (idx 5)
        LightGray = 2, // Cup 3 (idx 2) & Cup 5 (idx 4)
        White = 3      // Cup 4 (idx 3) — unique center cup!
    }

    public enum GradationPhase
    {
        SetupCups,
        LeaderPick,
        DefenderPick,
        Finished
    }

    [Serializable]
    public sealed class GradationRoundResult
    {
        public int RoundNumber;
        public int LeaderId;
        public int LeaderCupIndex;
        public CupShade LeaderShade;
        public int LeaderValue;
        public int DefenderCupIndex;
        public CupShade DefenderShade;
        public int DefenderValue;
        public int RoundWinnerId; // 0, 1, or -1 (draw)
    }

    /// <summary>
    /// Season 3 Semi-Final Prison Match: Gradation (그라데이션) pure-C# engine.
    /// - 7 symmetrically shaded cups: 1=7(Black), 2=6(DarkGray), 3=5(LightGray), 4(White)
    /// - Cube pool: digits 0..9 x 2 each (20 cubes)
    /// - Setup constraints: non-decreasing (c[0] <= c[1] <= ... <= c[6]) AND total sum <= 30
    /// - 7 rounds: Leader submits 1 unused cup -> Defender sees ONLY CupShade -> Defender submits 1 cup -> Reveal!
    /// - Higher value wins +1pt (tie = 0pt); winner leads next round (tie keeps leader).
    /// </summary>
    public sealed class GradationEngine
    {
        public const int CupCount = 7;
        public const int MaxSum = 30;

        public GradationPhase Phase { get; private set; } = GradationPhase.SetupCups;
        public int RoundNumber { get; private set; } = 1;
        public int LeaderId { get; private set; }
        public int[] Scores { get; } = new int[2];
        public int WinnerId { get; private set; } = -1; // -1 none, 0/1 winner, -2 draw/rematch

        private readonly int[][] _cups = new int[2][];
        private readonly bool[][] _used = { new bool[CupCount], new bool[CupCount] };
        public int PendingLeaderCupIndex { get; private set; } = -1;

        public List<GradationRoundResult> History { get; } = new List<GradationRoundResult>();

        public GradationEngine(int firstLeader = 0)
        {
            LeaderId = firstLeader & 1;
        }

        public static CupShade GetShade(int cupIndex)
        {
            switch (cupIndex)
            {
                case 0:
                case 6: return CupShade.Black;
                case 1:
                case 5: return CupShade.DarkGray;
                case 2:
                case 4: return CupShade.LightGray;
                case 3: return CupShade.White;
                default: throw new ArgumentOutOfRangeException(nameof(cupIndex));
            }
        }

        public static string GetShadeLabel(CupShade shade)
        {
            switch (shade)
            {
                case CupShade.Black: return "검정 (1번/7번)";
                case CupShade.DarkGray: return "진회색 (2번/6번)";
                case CupShade.LightGray: return "연회색 (3번/5번)";
                case CupShade.White: return "흰색 (4번 단독)";
                default: return "";
            }
        }

        public static ActionResult ValidateSetup(int[] values)
        {
            if (values == null || values.Length != CupCount)
                return ActionResult.Fail("정확히 7개의 통에 숫자를 배치해야 합니다.");

            var counts = new int[10];
            int sum = 0;
            for (int i = 0; i < CupCount; i++)
            {
                int v = values[i];
                if (v < 0 || v > 9)
                    return ActionResult.Fail("숫자 큐브는 0~9 사이여야 합니다.");
                counts[v]++;
                if (counts[v] > 2)
                    return ActionResult.Fail($"숫자 {v} 큐브는 최대 2개까지만 사용할 수 있습니다.");
                if (i > 0 && values[i] < values[i - 1])
                    return ActionResult.Fail("1번 통부터 7번 통까지 오름차순(비감소)으로 배치해야 합니다.");
                sum += v;
            }

            if (sum > MaxSum)
                return ActionResult.Fail($"7개 통 숫자 총합({sum})은 {MaxSum}을 초과할 수 없습니다.");

            return ActionResult.Success();
        }

        public ActionResult SubmitSetup(int playerId, int[] values)
        {
            if (Phase != GradationPhase.SetupCups)
                return ActionResult.Fail("이미 배치가 완료되었습니다.");
            if (playerId != 0 && playerId != 1)
                return ActionResult.Fail("유효하지 않은 플레이어입니다.");

            var check = ValidateSetup(values);
            if (!check.Ok) return check;

            _cups[playerId] = (int[])values.Clone();
            if (_cups[0] != null && _cups[1] != null)
                Phase = GradationPhase.LeaderPick;

            return ActionResult.Success("7개 통 비밀 배치 완료!");
        }

        public int[] GetOwnCups(int playerId) => _cups[playerId] == null ? null : (int[])_cups[playerId].Clone();
        public bool IsCupUsed(int playerId, int cupIndex) => _used[playerId][cupIndex];
        public CupShade? GetPendingLeaderShade() => PendingLeaderCupIndex >= 0 ? GetShade(PendingLeaderCupIndex) : (CupShade?)null;

        public ActionResult LeaderSelectCup(int playerId, int cupIndex)
        {
            if (Phase != GradationPhase.LeaderPick)
                return ActionResult.Fail("현재는 선공 통 제출 단계가 아닙니다.");
            if (playerId != LeaderId)
                return ActionResult.Fail("선공 플레이어만 먼저 제출할 수 있습니다.");
            if (cupIndex < 0 || cupIndex >= CupCount || _used[playerId][cupIndex])
                return ActionResult.Fail("사용할 수 없는 통입니다.");

            PendingLeaderCupIndex = cupIndex;
            Phase = GradationPhase.DefenderPick;
            return ActionResult.Success($"선공이 {GetShadeLabel(GetShade(cupIndex))} 통을 제출했습니다.");
        }

        public ActionResult DefenderSelectCup(int playerId, int cupIndex, out GradationRoundResult result)
        {
            result = null;
            int defenderId = 1 - LeaderId;
            if (Phase != GradationPhase.DefenderPick)
                return ActionResult.Fail("현재는 후공 대응 단계가 아닙니다.");
            if (playerId != defenderId)
                return ActionResult.Fail("후공 플레이어의 차례입니다.");
            if (cupIndex < 0 || cupIndex >= CupCount || _used[playerId][cupIndex])
                return ActionResult.Fail("사용할 수 없는 통입니다.");

            int lIdx = PendingLeaderCupIndex;
            int lVal = _cups[LeaderId][lIdx];
            int dVal = _cups[defenderId][cupIndex];

            _used[LeaderId][lIdx] = true;
            _used[defenderId][cupIndex] = true;

            int roundWinner = -1;
            if (lVal > dVal)
            {
                roundWinner = LeaderId;
                Scores[LeaderId]++;
            }
            else if (dVal > lVal)
            {
                roundWinner = defenderId;
                Scores[defenderId]++;
            }

            result = new GradationRoundResult
            {
                RoundNumber = RoundNumber,
                LeaderId = LeaderId,
                LeaderCupIndex = lIdx,
                LeaderShade = GetShade(lIdx),
                LeaderValue = lVal,
                DefenderCupIndex = cupIndex,
                DefenderShade = GetShade(cupIndex),
                DefenderValue = dVal,
                RoundWinnerId = roundWinner
            };
            History.Add(result);

            PendingLeaderCupIndex = -1;
            if (RoundNumber >= CupCount)
            {
                Phase = GradationPhase.Finished;
                if (Scores[0] > Scores[1]) WinnerId = 0;
                else if (Scores[1] > Scores[0]) WinnerId = 1;
                else WinnerId = -2; // Draw -> rematch
            }
            else
            {
                RoundNumber++;
                if (roundWinner != -1) LeaderId = roundWinner;
                Phase = GradationPhase.LeaderPick;
            }

            return ActionResult.Success();
        }

        public int[] GenerateAISetup(IRng rng)
        {
            int[][] templates =
            {
                new[] { 0, 1, 5, 5, 6, 6, 7 }, // sum 30: strong black bluff (0 vs 7)
                new[] { 0, 0, 4, 5, 6, 7, 8 }, // sum 30: extreme top heavy
                new[] { 0, 2, 4, 4, 5, 7, 8 }, // sum 30: balanced
                new[] { 1, 2, 3, 5, 5, 6, 8 }, // sum 30: smooth ramp
                new[] { 0, 1, 2, 6, 6, 7, 8 }, // sum 30: lethal mid-high trap
            };
            return (int[])templates[rng.Next(0, templates.Length)].Clone();
        }

        public int ChooseAILeaderCup(int aiId, IRng rng)
        {
            var avail = Enumerable.Range(0, CupCount).Where(i => !_used[aiId][i]).ToList();
            // Mix black bluff (cup 0) early to bait opponent's high cup
            if (RoundNumber <= 2 && avail.Contains(0) && rng.Next(0, 100) < 60)
                return 0;
            return avail[rng.Next(0, avail.Count)];
        }

        public int ChooseAIDefenderCup(int aiId, IRng rng)
        {
            var avail = Enumerable.Range(0, CupCount).Where(i => !_used[aiId][i]).ToList();
            var shade = GetShade(PendingLeaderCupIndex);
            var myCups = _cups[aiId];

            // Estimate opponent's expected value for this shade based on revealed history
            int estVal;
            switch (shade)
            {
                case CupShade.White: estVal = 5; break;
                case CupShade.LightGray: estVal = 5; break;
                case CupShade.DarkGray: estVal = 4; break;
                default: estVal = (rng.Next(0, 100) < 55) ? 7 : 1; break; // Black could be 0 or 8!
            }

            // Pick smallest unused cup that beats estVal, else sacrifice lowest unused cup
            var beating = avail.Where(i => myCups[i] > estVal).OrderBy(i => myCups[i]).ToList();
            if (beating.Count > 0) return beating[0];
            return avail.OrderBy(i => myCups[i]).First();
        }
    }
}
