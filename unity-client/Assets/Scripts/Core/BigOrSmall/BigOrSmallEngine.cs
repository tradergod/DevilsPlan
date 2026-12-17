using System;
using System.Collections.Generic;
using System.Linq;

namespace MindArena.Core.BigOrSmall
{
    public enum BigOrSmallPhase
    {
        ContesterPickCard,
        BettorPredictAndBet,
        Finished
    }

    public enum BigSmallChoice
    {
        Small = 0,
        Big = 1
    }

    public sealed class BigOrSmallRoundResult
    {
        public int RoundNumber { get; set; }
        public int ContesterId { get; set; }
        public int BettorId { get; set; }
        public int DealerCard { get; set; }
        public int ContesterCard { get; set; }
        public BigSmallChoice Prediction { get; set; }
        public int BetAmount { get; set; }
        public int ContesterChipDelta { get; set; }
        public int BettorChipDelta { get; set; }
        public bool WasTie { get; set; }
        public bool BettorCorrect { get; set; }
    }

    /// <summary>
    /// Authoritative Pure-C# engine for Devil's Plan S2 Finals Match 1: Big or Small (빅 스몰).
    /// - 18 rounds alternating Contester vs Bettor (9 rounds each).
    /// - Personal cards 0..10 (consumed on play, 2 left unused after 9 contester rounds).
    /// - Dealer cards 1..9 shuffled separately per player.
    /// - Starting chips: 10 each. Reducing opponent to 0 chips wins immediately!
    /// </summary>
    public sealed class BigOrSmallEngine
    {
        public const int MaxRounds = 18;
        public const int InitialChips = 10;

        public int[] Chips { get; } = { InitialChips, InitialChips };
        public int RoundNumber { get; private set; } = 1;
        public int ContesterId { get; private set; } = 0;
        public int BettorId => 1 - ContesterId;
        public BigOrSmallPhase Phase { get; private set; } = BigOrSmallPhase.ContesterPickCard;
        public int WinnerId { get; private set; } = -1; // 0, 1, or -2 (draw)
        public int CurrentDealerCard { get; private set; }

        private readonly HashSet<int>[] _remainingCards = new HashSet<int>[2];
        private readonly List<int>[] _dealerDecks = new List<int>[2];
        private readonly int[] _dealerDeckIdx = { 0, 0 };
        private int _hiddenContesterCard = -1;

        public List<BigOrSmallRoundResult> History { get; } = new List<BigOrSmallRoundResult>();

        public BigOrSmallEngine(IRng rng = null, int firstContester = 0)
        {
            rng = rng ?? new SystemRng();
            ContesterId = firstContester % 2;

            for (int p = 0; p < 2; p++)
            {
                _remainingCards[p] = new HashSet<int>(Enumerable.Range(0, 11));
                _dealerDecks[p] = Enumerable.Range(1, 9).ToList();
                rng.Shuffle(_dealerDecks[p]);
            }
            DrawDealerCard();
        }

        public IReadOnlyCollection<int> GetRemainingCards(int playerId) =>
            _remainingCards[playerId].OrderBy(x => x).ToList();

        public bool HasCard(int playerId, int card) => _remainingCards[playerId].Contains(card);

        private void DrawDealerCard()
        {
            int idx = _dealerDeckIdx[ContesterId];
            if (idx < _dealerDecks[ContesterId].Count)
            {
                CurrentDealerCard = _dealerDecks[ContesterId][idx];
                _dealerDeckIdx[ContesterId]++;
            }
            else
            {
                CurrentDealerCard = 5;
            }
        }

        public ActionResult SubmitContesterCard(int playerId, int cardValue)
        {
            if (Phase != BigOrSmallPhase.ContesterPickCard)
                return ActionResult.Fail("현재는 대결 카드 제출 단계가 아닙니다.");
            if (playerId != ContesterId)
                return ActionResult.Fail("현재 대결 플레이어 차례가 아닙니다.");
            if (!_remainingCards[playerId].Contains(cardValue))
                return ActionResult.Fail($"카드 [{cardValue}]는 이미 사용했거나 보유하지 않았습니다.");

            _hiddenContesterCard = cardValue;
            _remainingCards[playerId].Remove(cardValue);
            Phase = BigOrSmallPhase.BettorPredictAndBet;
            return ActionResult.Success($"대결 플레이어 P{playerId + 1}가 카드를 비공개로 제출했습니다. 베팅자 P{BettorId + 1}가 BIG/SMALL을 예측하세요!");
        }

        public ActionResult SubmitBet(int playerId, BigSmallChoice choice, int betAmount, out BigOrSmallRoundResult roundResult)
        {
            roundResult = null;
            if (Phase != BigOrSmallPhase.BettorPredictAndBet)
                return ActionResult.Fail("현재는 베팅 예측 단계가 아닙니다.");
            if (playerId != BettorId)
                return ActionResult.Fail("현재 베팅 플레이어 차례가 아닙니다.");
            if (betAmount < 0 || betAmount > Chips[playerId])
                return ActionResult.Fail($"베팅 칩은 0 ~ {Chips[playerId]} 사이여야 합니다.");

            int dealer = CurrentDealerCard;
            int contCard = _hiddenContesterCard;
            int contId = ContesterId;
            int betId = BettorId;

            bool isTie = contCard == dealer;
            bool isBig = contCard > dealer;
            bool correct = !isTie && ((choice == BigSmallChoice.Big && isBig) || (choice == BigSmallChoice.Small && !isBig));

            // Contester chip delta: win => +(contCard - dealer), lose => -(dealer - contCard) clamped at 0
            int rawContDelta = contCard - dealer;
            int prevContChips = Chips[contId];
            Chips[contId] = Math.Max(0, Chips[contId] + rawContDelta);
            int actualContDelta = Chips[contId] - prevContChips;

            // Bettor chip delta: tie => 0 (refund), correct => +betAmount, wrong => -betAmount
            int actualBetDelta = 0;
            if (!isTie)
            {
                actualBetDelta = correct ? betAmount : -betAmount;
                Chips[betId] = Math.Max(0, Chips[betId] + actualBetDelta);
            }

            roundResult = new BigOrSmallRoundResult
            {
                RoundNumber = RoundNumber,
                ContesterId = contId,
                BettorId = betId,
                DealerCard = dealer,
                ContesterCard = contCard,
                Prediction = choice,
                BetAmount = betAmount,
                ContesterChipDelta = actualContDelta,
                BettorChipDelta = actualBetDelta,
                WasTie = isTie,
                BettorCorrect = correct
            };
            History.Add(roundResult);
            _hiddenContesterCard = -1;

            // Immediate KO check or final round completion
            if (Chips[0] <= 0 || Chips[1] <= 0 || RoundNumber >= MaxRounds)
            {
                Phase = BigOrSmallPhase.Finished;
                if (Chips[0] > Chips[1]) WinnerId = 0;
                else if (Chips[1] > Chips[0]) WinnerId = 1;
                else WinnerId = -2;
                return ActionResult.Success("경기 종료!");
            }

            RoundNumber++;
            ContesterId = 1 - ContesterId;
            Phase = BigOrSmallPhase.ContesterPickCard;
            DrawDealerCard();
            return ActionResult.Success($"R{roundResult.RoundNumber} 공개: 딜러 [{dealer}] vs 카드 [{contCard}]");
        }

        // ==================== SMART CARD-COUNTING AI ====================

        public int ChooseAIContesterCard(int aiId, IRng rng)
        {
            var avail = _remainingCards[aiId].OrderBy(x => x).ToList();
            if (avail.Count == 1) return avail[0];

            int d = CurrentDealerCard;
            int oppChips = Chips[1 - aiId];

            // Spicy Devil's Plan Trap: when dealer card is extreme (<=3 or >=7) and opponent has chips to burn,
            // 32% chance to spring a reverse trap (play lowest vs low dealer, or highest vs high dealer)
            if (oppChips >= 5 && rng.Next(0, 100) < 32)
            {
                if (d <= 3 && avail[0] < d) return avail[0];
                if (d >= 7 && avail[avail.Count - 1] > d) return avail[avail.Count - 1];
            }

            // Standard value strategy: beat low dealer cards with a strong card; dump low card vs high dealer card
            if (d <= 4)
            {
                var high = avail.Where(c => c > d).ToList();
                if (high.Count > 0) return high[rng.Next(high.Count / 2, high.Count)];
            }
            else if (d >= 6)
            {
                var low = avail.Where(c => c < d).ToList();
                if (low.Count > 0) return low[rng.Next(0, Math.Max(1, low.Count / 2))];
            }

            return avail[rng.Next(0, avail.Count)];
        }

        public (BigSmallChoice Choice, int BetAmount) ChooseAIBet(int aiId, IRng rng)
        {
            int contId = 1 - aiId;
            var contCards = _remainingCards[contId].ToList();
            // Note: Contester already removed their hidden card from _remainingCards, so include a slight prior
            // based on dealer card relative to remaining unseen pool (plus 1 hidden card)
            int d = CurrentDealerCard;
            int bigCount = contCards.Count(c => c > d) + (d <= 4 ? 1 : 0);
            int smallCount = contCards.Count(c => c < d) + (d >= 6 ? 1 : 0);
            int total = Math.Max(1, bigCount + smallCount);

            double pBig = (double)bigCount / total;
            BigSmallChoice choice = pBig >= 0.5 ? BigSmallChoice.Big : BigSmallChoice.Small;
            double conf = Math.Max(pBig, 1.0 - pBig); // 0.5 .. 1.0

            int myChips = Chips[aiId];
            if (myChips <= 0) return (choice, 0);

            // Conservative-to-bold bet sizing based on edge & round progression
            double edge = Math.Max(0.0, (conf - 0.5) * 2.0); // 0..1
            int bet = (int)Math.Round(myChips * (0.15 + edge * 0.45));
            if (RoundNumber >= 15 && Chips[aiId] < Chips[contId])
                bet = Math.Min(myChips, Math.Max(bet, (Chips[contId] - Chips[aiId]) / 2 + 1));

            bet = Math.Max(1, Math.Min(myChips, bet));
            if (conf < 0.56 && rng.Next(0, 100) < 35) bet = Math.Min(myChips, 1);
            return (choice, bet);
        }
    }
}
