using System;
using System.Collections.Generic;
using System.Linq;

namespace MindArena.Core.SniperHoldem
{
    public enum PokerHandCategory
    {
        HighCard = 0,
        OnePair = 1,
        TwoPair = 2,
        ThreeOfAKind = 3,
        Straight = 4,
        FullHouse = 5,
        FourOfAKind = 6
    }

    [Serializable]
    public struct SniperDeclaration : IEquatable<SniperDeclaration>
    {
        public PokerHandCategory Category;
        public int PrimaryRank; // 1..10 (For FullHouse: TRIPLE rank!)

        public SniperDeclaration(PokerHandCategory category, int primaryRank)
        {
            Category = category;
            PrimaryRank = primaryRank;
        }

        public bool Equals(SniperDeclaration other) => Category == other.Category && PrimaryRank == other.PrimaryRank;
        public override bool Equals(object obj) => obj is SniperDeclaration o && Equals(o);
        public override int GetHashCode() => ((int)Category * 31) ^ PrimaryRank;
        public override string ToString() => $"{PrimaryRank} {CategoryToKr(Category)}";

        public static string CategoryToKr(PokerHandCategory cat)
        {
            switch (cat)
            {
                case PokerHandCategory.FourOfAKind: return "포카드";
                case PokerHandCategory.FullHouse: return "풀하우스";
                case PokerHandCategory.Straight: return "스트레이트";
                case PokerHandCategory.ThreeOfAKind: return "트리플";
                case PokerHandCategory.TwoPair: return "투페어";
                case PokerHandCategory.OnePair: return "원페어";
                default: return "하이카드";
            }
        }
    }

    public sealed class EvaluatedHand : IComparable<EvaluatedHand>
    {
        public PokerHandCategory Category;
        public int PrimaryRank; // Used for Sniper matching (FullHouse -> triple rank!)
        public int[] TieBreakers; // Descending ranks for exact showdown comparison
        public int[] BestFive;

        public bool MatchesSniper(SniperDeclaration decl) =>
            Category == decl.Category && PrimaryRank == decl.PrimaryRank;

        public int CompareTo(EvaluatedHand other)
        {
            if (other == null) return 1;
            int cmp = Category.CompareTo(other.Category);
            if (cmp != 0) return cmp;
            int len = Math.Min(TieBreakers.Length, other.TieBreakers.Length);
            for (int i = 0; i < len; i++)
            {
                cmp = TieBreakers[i].CompareTo(other.TieBreakers[i]);
                if (cmp != 0) return cmp;
            }
            return 0;
        }

        public override string ToString() => $"{PrimaryRank} {SniperDeclaration.CategoryToKr(Category)}";
    }

    public enum SniperHoldemPhase
    {
        BettingRound1, // 2 community cards visible
        BettingRound2, // 4 community cards visible
        SniperDeclare, // Sequential sniper declarations before showdown
        ShowdownSummary,
        GameFinished
    }

    public enum PlayerStatus
    {
        Active,
        Survived,   // Reached >= 75 chips, paid 75 and exited safely!
        Eliminated  // 0 chips or last remaining loser
    }

    [Serializable]
    public sealed class SniperHoldemPlayer
    {
        public int PlayerId;
        public string Name;
        public int Chips;
        public PlayerStatus Status = PlayerStatus.Active;
        public int[] HoleCards = new int[2];
        public bool Folded;
        public int RoundBet;
        public bool HasActedThisBetting;
        public SniperDeclaration? DeclaredSniper;
    }

    public sealed class ShowdownEntry
    {
        public int PlayerId;
        public EvaluatedHand Hand;
        public bool WasSniped;
        public int ChipsWon;
    }

    /// <summary>
    /// Season 2 Day 3 Prison Match: Sniper Hold'em (저격 홀덤) pure-C# engine.
    /// - 40-card deck: 1..10 x 4 (NO suits, NO flush!)
    /// - 2..5 players (default 5 players, 60 chips each, 75-chip immediate survival exit!)
    /// - 2 hole + 2 comm -> Bet 1 -> +2 comm (total 4) -> Bet 2 -> Sequential Sniper Declare -> Showdown
    /// - Sniped hand (matching Category + PrimaryRank; FullHouse uses TRIPLE rank) becomes Dead Hand (lowest)!
    /// </summary>
    public sealed class SniperHoldemEngine
    {
        public const int InitialChips = 60;
        public const int SurvivalChipThreshold = 75;
        public const int AnteAmount = 1;

        public List<SniperHoldemPlayer> Players { get; } = new List<SniperHoldemPlayer>();
        public List<int> CommunityCards { get; } = new List<int>(); // 2 in Bet1, 4 in Bet2+
        public List<SniperDeclaration> DeclaredSnipers { get; } = new List<SniperDeclaration>();
        public List<ShowdownEntry> LastShowdown { get; } = new List<ShowdownEntry>();

        public SniperHoldemPhase Phase { get; private set; }
        public int HandNumber { get; private set; }
        public int DealerIndex { get; private set; }
        public int CurrentActorId { get; private set; }
        public int Pot { get; private set; }
        public int CurrentRoundHighBet { get; private set; }
        public int EliminatedLoserId { get; private set; } = -1;

        private readonly IRng _rng;
        private List<int> _deck = new List<int>();
        private List<int> _sniperOrder = new List<int>();
        private int _sniperCursor;

        public SniperHoldemEngine(int playerCount = 5, IRng rng = null)
        {
            if (playerCount < 2 || playerCount > 5)
                throw new ArgumentException("Sniper Hold'em supports 2 to 5 players.");
            _rng = rng ?? new SystemRng();

            for (int i = 0; i < playerCount; i++)
            {
                Players.Add(new SniperHoldemPlayer
                {
                    PlayerId = i,
                    Name = i == 0 ? "나 (Player)" : $"플레이어 {i + 1}",
                    Chips = InitialChips
                });
            }

            DealerIndex = 0;
            StartNewHand();
        }

        public void StartNewHand()
        {
            CheckSurvivalAndEliminations();
            if (Phase == SniperHoldemPhase.GameFinished) return;

            HandNumber++;
            CommunityCards.Clear();
            DeclaredSnipers.Clear();
            LastShowdown.Clear();
            Pot = 0;
            CurrentRoundHighBet = 0;

            // Build 40-card deck (1..10 x 4)
            _deck = new List<int>(40);
            for (int r = 1; r <= 10; r++)
                for (int k = 0; k < 4; k++)
                    _deck.Add(r);
            _rng.Shuffle(_deck);
            int cursor = 0;

            var active = GetActivePlayers();
            foreach (var p in Players)
            {
                p.Folded = (p.Status != PlayerStatus.Active);
                p.RoundBet = 0;
                p.HasActedThisBetting = false;
                p.DeclaredSniper = null;
            }

            // Ante 1 chip
            foreach (var p in active)
            {
                int ante = Math.Min(AnteAmount, p.Chips);
                p.Chips -= ante;
                Pot += ante;
                p.HoleCards[0] = _deck[cursor++];
                p.HoleCards[1] = _deck[cursor++];
            }

            // Deal 2 community cards for Betting Round 1
            CommunityCards.Add(_deck[cursor++]);
            CommunityCards.Add(_deck[cursor++]);
            // Keep remaining cards in _deck starting at cursor
            _deck = _deck.Skip(cursor).ToList();

            Phase = SniperHoldemPhase.BettingRound1;
            CurrentActorId = FindNextActiveNonFolded(DealerIndex);
        }

        public List<SniperHoldemPlayer> GetActivePlayers() =>
            Players.Where(p => p.Status == PlayerStatus.Active).ToList();

        public List<SniperHoldemPlayer> GetInHandPlayers() =>
            Players.Where(p => p.Status == PlayerStatus.Active && !p.Folded).ToList();

        /// <summary>
        /// Max total round bet is capped by the smallest remaining effective stack among in-hand players.
        /// </summary>
        public int GetMaxRoundBetCap()
        {
            var inHand = GetInHandPlayers();
            if (inHand.Count == 0) return 0;
            return inHand.Min(p => p.RoundBet + p.Chips);
        }

        public ActionResult BettingAction(int playerId, string action, int raiseToTotal = 0)
        {
            if (Phase != SniperHoldemPhase.BettingRound1 && Phase != SniperHoldemPhase.BettingRound2)
                return ActionResult.Fail("현재는 베팅 단계가 아닙니다.");
            if (playerId != CurrentActorId)
                return ActionResult.Fail("현재 베팅 차례가 아닙니다.");

            var p = Players[playerId];
            string act = (action ?? "").Trim().ToLowerInvariant();

            if (act == "fold")
            {
                p.Folded = true;
                p.HasActedThisBetting = true;
            }
            else if (act == "check")
            {
                if (p.RoundBet < CurrentRoundHighBet)
                    return ActionResult.Fail($"콜 금액({CurrentRoundHighBet - p.RoundBet}칩)이 있어 체크할 수 없습니다.");
                p.HasActedThisBetting = true;
            }
            else if (act == "call")
            {
                int needed = Math.Min(CurrentRoundHighBet - p.RoundBet, p.Chips);
                if (needed < 0) needed = 0;
                p.Chips -= needed;
                p.RoundBet += needed;
                Pot += needed;
                p.HasActedThisBetting = true;
            }
            else if (act == "raise")
            {
                int cap = GetMaxRoundBetCap();
                if (raiseToTotal <= CurrentRoundHighBet)
                    return ActionResult.Fail("레이즈 금액은 현재 최고 베팅보다 커야 합니다.");
                if (raiseToTotal > cap)
                    return ActionResult.Fail($"최소 보유 칩 상한({cap}칩)을 초과하여 레이즈할 수 없습니다.");

                int add = raiseToTotal - p.RoundBet;
                if (add > p.Chips)
                    return ActionResult.Fail("보유 칩이 부족합니다.");

                p.Chips -= add;
                p.RoundBet += add;
                Pot += add;
                CurrentRoundHighBet = p.RoundBet;
                foreach (var other in GetInHandPlayers())
                    other.HasActedThisBetting = false;
                p.HasActedThisBetting = true;
            }
            else
            {
                return ActionResult.Fail("알 수 없는 베팅 액션입니다 (check/call/raise/fold).");
            }

            AdvanceAfterBettingAction();
            return ActionResult.Success();
        }

        private void AdvanceAfterBettingAction()
        {
            var inHand = GetInHandPlayers();
            if (inHand.Count == 1)
            {
                // Everyone else folded -> sole survivor takes pot without showdown
                var winner = inHand[0];
                winner.Chips += Pot;
                LastShowdown.Clear();
                LastShowdown.Add(new ShowdownEntry
                {
                    PlayerId = winner.PlayerId,
                    Hand = null,
                    WasSniped = false,
                    ChipsWon = Pot
                });
                Pot = 0;
                DealerIndex = (DealerIndex + 1) % Players.Count;
                Phase = SniperHoldemPhase.ShowdownSummary;
                CheckSurvivalAndEliminations();
                return;
            }

            bool allDone = inHand.All(x => x.HasActedThisBetting && (x.RoundBet == CurrentRoundHighBet || x.Chips == 0));
            if (!allDone)
            {
                CurrentActorId = FindNextActiveNonFolded(CurrentActorId);
                return;
            }

            // Transition to next phase
            foreach (var x in inHand)
            {
                x.RoundBet = 0;
                x.HasActedThisBetting = false;
            }
            CurrentRoundHighBet = 0;

            if (Phase == SniperHoldemPhase.BettingRound1)
            {
                // Deal 2 more community cards (total 4)
                CommunityCards.Add(_deck[0]);
                CommunityCards.Add(_deck[1]);
                _deck.RemoveRange(0, 2);
                Phase = SniperHoldemPhase.BettingRound2;
                CurrentActorId = FindNextActiveNonFolded(DealerIndex);
            }
            else
            {
                // Enter Sniper Declaration phase sequentially from Dealer-left
                Phase = SniperHoldemPhase.SniperDeclare;
                _sniperOrder = BuildClockwiseInHandOrder(DealerIndex);
                _sniperCursor = 0;
                CurrentActorId = _sniperOrder[0];
            }
        }

        public ActionResult DeclareSniper(int playerId, SniperDeclaration declaration)
        {
            if (Phase != SniperHoldemPhase.SniperDeclare)
                return ActionResult.Fail("현재는 저격 선언 단계가 아닙니다.");
            if (playerId != CurrentActorId)
                return ActionResult.Fail("현재 저격 선언 차례가 아닙니다.");
            if (declaration.PrimaryRank < 1 || declaration.PrimaryRank > 10)
                return ActionResult.Fail("저격 숫자는 1~10 사이여야 합니다.");

            Players[playerId].DeclaredSniper = declaration;
            DeclaredSnipers.Add(declaration);
            _sniperCursor++;

            if (_sniperCursor >= _sniperOrder.Count)
            {
                ResolveShowdown();
            }
            else
            {
                CurrentActorId = _sniperOrder[_sniperCursor];
            }
            return ActionResult.Success($"{Players[playerId].Name}: '{declaration}' 저격 선언!");
        }

        private void ResolveShowdown()
        {
            LastShowdown.Clear();
            var inHand = GetInHandPlayers();

            foreach (var p in inHand)
            {
                var six = new[] { p.HoleCards[0], p.HoleCards[1], CommunityCards[0], CommunityCards[1], CommunityCards[2], CommunityCards[3] };
                var eval = EvaluateBestFiveOfSix(six);
                bool sniped = DeclaredSnipers.Any(s => eval.MatchesSniper(s));
                LastShowdown.Add(new ShowdownEntry
                {
                    PlayerId = p.PlayerId,
                    Hand = eval,
                    WasSniped = sniped,
                    ChipsWon = 0
                });
            }

            var alive = LastShowdown.Where(e => !e.WasSniped).ToList();
            var pool = alive.Count > 0 ? alive : LastShowdown; // If everyone got sniped, compare all dead hands normally or split

            EvaluatedHand bestHand = null;
            foreach (var e in pool)
            {
                if (bestHand == null || e.Hand.CompareTo(bestHand) > 0)
                    bestHand = e.Hand;
            }
            var winners = pool.Where(e => e.Hand.CompareTo(bestHand) == 0).ToList();
            int share = Pot / winners.Count;
            int rem = Pot % winners.Count;

            for (int i = 0; i < winners.Count; i++)
            {
                int gain = share + (i < rem ? 1 : 0);
                winners[i].ChipsWon = gain;
                Players[winners[i].PlayerId].Chips += gain;
            }

            Pot = 0;
            DealerIndex = (DealerIndex + 1) % Players.Count;
            Phase = SniperHoldemPhase.ShowdownSummary;
            CheckSurvivalAndEliminations();
        }

        private void CheckSurvivalAndEliminations()
        {
            foreach (var p in Players.Where(x => x.Status == PlayerStatus.Active))
            {
                if (p.Chips >= SurvivalChipThreshold)
                {
                    p.Chips -= SurvivalChipThreshold;
                    p.Status = PlayerStatus.Survived;
                }
                else if (p.Chips <= 0)
                {
                    p.Status = PlayerStatus.Eliminated;
                    EliminatedLoserId = p.PlayerId;
                }
            }

            var remainingActive = GetActivePlayers();
            if (EliminatedLoserId != -1 || remainingActive.Count <= 1)
            {
                if (EliminatedLoserId == -1 && remainingActive.Count == 1)
                {
                    remainingActive[0].Status = PlayerStatus.Eliminated;
                    EliminatedLoserId = remainingActive[0].PlayerId;
                }
                Phase = SniperHoldemPhase.GameFinished;
            }
        }

        private int FindNextActiveNonFolded(int fromIdx)
        {
            for (int step = 1; step <= Players.Count; step++)
            {
                int idx = (fromIdx + step) % Players.Count;
                if (Players[idx].Status == PlayerStatus.Active && !Players[idx].Folded)
                    return idx;
            }
            return fromIdx;
        }

        private List<int> BuildClockwiseInHandOrder(int dealerIdx)
        {
            var list = new List<int>();
            for (int step = 1; step <= Players.Count; step++)
            {
                int idx = (dealerIdx + step) % Players.Count;
                if (Players[idx].Status == PlayerStatus.Active && !Players[idx].Folded)
                    list.Add(idx);
            }
            return list;
        }

        /// <summary>
        /// Evaluates best 5-card hand from 6 suitless cards (ranks 1..10).
        /// 7 hand categories (no Flush). Full House PrimaryRank = TRIPLE rank!
        /// </summary>
        public static EvaluatedHand EvaluateBestFiveOfSix(int[] sixCards)
        {
            EvaluatedHand best = null;
            for (int skip = 0; skip < sixCards.Length; skip++)
            {
                var five = new int[5];
                int k = 0;
                for (int i = 0; i < sixCards.Length; i++)
                    if (i != skip) five[k++] = sixCards[i];
                var eval = EvaluateFive(five);
                if (best == null || eval.CompareTo(best) > 0)
                    best = eval;
            }
            return best;
        }

        public static EvaluatedHand EvaluateFive(int[] fiveCards)
        {
            var sorted = fiveCards.OrderByDescending(x => x).ToArray();
            var groups = sorted.GroupBy(x => x)
                .OrderByDescending(g => g.Count())
                .ThenByDescending(g => g.Key)
                .ToList();

            // 1. Four of a Kind
            if (groups[0].Count() == 4)
            {
                int quad = groups[0].Key;
                int kicker = groups[1].Key;
                return new EvaluatedHand
                {
                    Category = PokerHandCategory.FourOfAKind,
                    PrimaryRank = quad,
                    TieBreakers = new[] { quad, kicker },
                    BestFive = sorted
                };
            }

            // 2. Full House (★ PrimaryRank = TRIPLE rank per Devil's Plan rules!)
            if (groups[0].Count() == 3 && groups[1].Count() == 2)
            {
                int triple = groups[0].Key;
                int pair = groups[1].Key;
                return new EvaluatedHand
                {
                    Category = PokerHandCategory.FullHouse,
                    PrimaryRank = triple,
                    TieBreakers = new[] { triple, pair },
                    BestFive = sorted
                };
            }

            // 3. Straight (5 distinct consecutive numbers in 1..10)
            if (groups.Count == 5 && sorted[0] - sorted[4] == 4)
            {
                return new EvaluatedHand
                {
                    Category = PokerHandCategory.Straight,
                    PrimaryRank = sorted[0],
                    TieBreakers = new[] { sorted[0] },
                    BestFive = sorted
                };
            }

            // 4. Three of a Kind
            if (groups[0].Count() == 3)
            {
                int triple = groups[0].Key;
                return new EvaluatedHand
                {
                    Category = PokerHandCategory.ThreeOfAKind,
                    PrimaryRank = triple,
                    TieBreakers = new[] { triple, groups[1].Key, groups[2].Key },
                    BestFive = sorted
                };
            }

            // 5. Two Pair
            if (groups[0].Count() == 2 && groups[1].Count() == 2)
            {
                int highP = groups[0].Key;
                int lowP = groups[1].Key;
                return new EvaluatedHand
                {
                    Category = PokerHandCategory.TwoPair,
                    PrimaryRank = highP,
                    TieBreakers = new[] { highP, lowP, groups[2].Key },
                    BestFive = sorted
                };
            }

            // 6. One Pair
            if (groups[0].Count() == 2)
            {
                int pair = groups[0].Key;
                return new EvaluatedHand
                {
                    Category = PokerHandCategory.OnePair,
                    PrimaryRank = pair,
                    TieBreakers = new[] { pair, groups[1].Key, groups[2].Key, groups[3].Key },
                    BestFive = sorted
                };
            }

            // 7. High Card
            return new EvaluatedHand
            {
                Category = PokerHandCategory.HighCard,
                PrimaryRank = sorted[0],
                TieBreakers = sorted,
                BestFive = sorted
            };
        }

        public void ExecuteAITurn()
        {
            int id = CurrentActorId;
            var p = Players[id];
            if (Phase == SniperHoldemPhase.BettingRound1 || Phase == SniperHoldemPhase.BettingRound2)
            {
                int toCall = CurrentRoundHighBet - p.RoundBet;
                int cap = GetMaxRoundBetCap();
                if (toCall == 0)
                {
                    if (cap > CurrentRoundHighBet && _rng.Next(0, 100) < 35)
                    {
                        int raiseAmt = Math.Min(cap, CurrentRoundHighBet + _rng.Next(2, 6));
                        BettingAction(id, "raise", raiseAmt);
                    }
                    else BettingAction(id, "check");
                }
                else
                {
                    if (toCall > 10 && _rng.Next(0, 100) < 30)
                        BettingAction(id, "fold");
                    else
                        BettingAction(id, "call");
                }
            }
            else if (Phase == SniperHoldemPhase.SniperDeclare)
            {
                // Smart sniper: analyze community board for most likely opponent hand (avoiding own exact hand!)
                var six = new[] { p.HoleCards[0], p.HoleCards[1], CommunityCards[0], CommunityCards[1], CommunityCards[2], CommunityCards[3] };
                var myHand = EvaluateBestFiveOfSix(six);
                var commGroups = CommunityCards.GroupBy(x => x).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).ToList();

                SniperDeclaration pick;
                if (commGroups[0].Count() >= 2)
                    pick = new SniperDeclaration(PokerHandCategory.ThreeOfAKind, commGroups[0].Key);
                else
                {
                    int maxC = CommunityCards.Max();
                    pick = new SniperDeclaration(PokerHandCategory.OnePair, maxC);
                }

                // Never snipe own exact hand!
                if (myHand.MatchesSniper(pick))
                {
                    int altRank = Math.Min(10, Math.Max(1, CommunityCards.Max()));
                    pick = new SniperDeclaration(
                        myHand.Category == PokerHandCategory.TwoPair ? PokerHandCategory.Straight : PokerHandCategory.TwoPair,
                        altRank);
                }
                DeclareSniper(id, pick);
            }
        }
    }
}
