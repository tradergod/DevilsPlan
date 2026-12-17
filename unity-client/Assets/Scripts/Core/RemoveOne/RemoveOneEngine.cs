using System;
using System.Collections.Generic;
using System.Linq;

namespace MindArena.Core.RemoveOne
{
    public enum RemoveOnePhase
    {
        SubmitTwoCards,
        ChooseFinalOne,
        Finished
    }

    public sealed class RemoveOnePlayer
    {
        public int PlayerId { get; }
        public string Name { get; }
        public int Points { get; set; }
        public bool Survived { get; set; }
        public HashSet<int> Hand { get; } = new HashSet<int>();
        public int CooldownCard { get; set; } = -1; // Unchosen card from previous round (blocked for 1 turn)
        public int[] PendingPair { get; set; }      // 2 cards submitted & revealed this round
        public int PendingFinal { get; set; } = -1; // Final 1 card chosen ("하나 빼기")

        public RemoveOnePlayer(int id, string name)
        {
            PlayerId = id;
            Name = name;
            RefillHand();
        }

        public void RefillHand()
        {
            Hand.Clear();
            for (int v = 1; v <= 8; v++) Hand.Add(v);
            CooldownCard = -1;
        }

        public List<int> GetPlayableCards()
        {
            return Hand.Where(c => c != CooldownCard).OrderBy(c => c).ToList();
        }
    }

    public sealed class RemoveOneRoundResult
    {
        public int RoundNumber { get; set; }
        public Dictionary<int, int[]> RevealedPairs { get; } = new Dictionary<int, int[]>();
        public Dictionary<int, int> FinalChoices { get; } = new Dictionary<int, int>();
        public int WinnerId { get; set; } = -1; // -1 if all void/duplicate
        public int WinningCard { get; set; } = -1;
        public int PointsAwarded { get; set; }
        public bool CardsResetAfterRound { get; set; }
        public int NewlySurvivedPlayerId { get; set; } = -1;
    }

    /// <summary>
    /// Authoritative Pure-C# engine for Devil's Plan S2 Day 1 Prison Match: Remove One (하나 빼기).
    /// - 4..7 players (default 4P for clean mobile readability), 18 rounds, cards 1..8.
    /// - Step 1: Secretly submit 2 cards -> all pairs revealed simultaneously.
    /// - Step 2: Secretly pick 1 final card ("하나 빼기") -> duplicates cancel out; smallest unique number wins +cardValue points!
    /// - Chosen card is consumed; unchosen card goes to 1-round Cooldown; all hands reset after Round 6 and Round 12.
    /// - Survival checkpoints reward #1 leader cleanly!
    /// </summary>
    public sealed class RemoveOneEngine
    {
        public const int MaxRounds = 18;
        public List<RemoveOnePlayer> Players { get; } = new List<RemoveOnePlayer>();
        public int RoundNumber { get; private set; } = 1;
        public RemoveOnePhase Phase { get; private set; } = RemoveOnePhase.SubmitTwoCards;
        public int WinnerId { get; private set; } = -1;
        public int EliminatedLoserId { get; private set; } = -1;
        public List<RemoveOneRoundResult> History { get; } = new List<RemoveOneRoundResult>();

        public RemoveOneEngine(int playerCount = 4)
        {
            int count = Math.Max(3, Math.Min(7, playerCount));
            for (int i = 0; i < count; i++)
                Players.Add(new RemoveOnePlayer(i, i == 0 ? "나 (P1)" : $"AI-{i + 1}"));
        }

        public List<RemoveOnePlayer> ActivePlayers => Players.Where(p => !p.Survived).ToList();

        public ActionResult SubmitPair(int playerId, int cardA, int cardB)
        {
            if (Phase != RemoveOnePhase.SubmitTwoCards)
                return ActionResult.Fail("현재는 2장 제출 단계가 아닙니다.");
            if (playerId < 0 || playerId >= Players.Count)
                return ActionResult.Fail("유효하지 않은 플레이어입니다.");
            var p = Players[playerId];
            if (p.Survived)
                return ActionResult.Fail("이미 생존 확정한 플레이어입니다.");
            if (cardA == cardB)
                return ActionResult.Fail("서로 다른 2장의 카드를 선택해야 합니다.");

            var playable = p.GetPlayableCards();
            if (!playable.Contains(cardA) || !playable.Contains(cardB))
                return ActionResult.Fail("사용할 수 없는 카드(이미 소모됨 또는 1턴 쿨타임 중)가 포함되어 있습니다.");

            p.PendingPair = new[] { Math.Min(cardA, cardB), Math.Max(cardA, cardB) };
            p.PendingFinal = -1;

            if (ActivePlayers.All(ap => ap.PendingPair != null))
                Phase = RemoveOnePhase.ChooseFinalOne;

            return ActionResult.Success($"P{playerId + 1} 2장 제출 완료!");
        }

        public ActionResult ChooseFinalCard(int playerId, int chosenCard, out RemoveOneRoundResult resolved)
        {
            resolved = null;
            if (Phase != RemoveOnePhase.ChooseFinalOne)
                return ActionResult.Fail("현재는 하나 빼기(최종 1장 선택) 단계가 아닙니다.");
            if (playerId < 0 || playerId >= Players.Count)
                return ActionResult.Fail("유효하지 않은 플레이어입니다.");
            var p = Players[playerId];
            if (p.Survived)
                return ActionResult.Fail("이미 생존 확정한 플레이어입니다.");
            if (p.PendingPair == null || (p.PendingPair[0] != chosenCard && p.PendingPair[1] != chosenCard))
                return ActionResult.Fail("공개한 2장의 카드 중에서만 최종 1장을 선택할 수 있습니다.");

            p.PendingFinal = chosenCard;

            if (ActivePlayers.All(ap => ap.PendingFinal >= 1))
            {
                resolved = ResolveRound();
            }
            return ActionResult.Success($"P{playerId + 1} 최종 카드 선택 완료!");
        }

        private RemoveOneRoundResult ResolveRound()
        {
            var active = ActivePlayers;
            var res = new RemoveOneRoundResult { RoundNumber = RoundNumber };

            var freq = new Dictionary<int, int>();
            foreach (var p in active)
            {
                res.RevealedPairs[p.PlayerId] = new[] { p.PendingPair[0], p.PendingPair[1] };
                res.FinalChoices[p.PlayerId] = p.PendingFinal;
                freq[p.PendingFinal] = freq.TryGetValue(p.PendingFinal, out int c) ? c + 1 : 1;
            }

            // Smallest UNIQUE number wins +cardValue points
            int bestCard = int.MaxValue;
            RemoveOnePlayer winner = null;
            foreach (var p in active)
            {
                int val = p.PendingFinal;
                if (freq[val] == 1 && val < bestCard)
                {
                    bestCard = val;
                    winner = p;
                }
            }

            if (winner != null)
            {
                winner.Points += bestCard;
                res.WinnerId = winner.PlayerId;
                res.WinningCard = bestCard;
                res.PointsAwarded = bestCard;
            }

            // Consume chosen card; unchosen card enters 1-round Cooldown (previous cooldown card returns!)
            foreach (var p in active)
            {
                int chosen = p.PendingFinal;
                int unchosen = p.PendingPair[0] == chosen ? p.PendingPair[1] : p.PendingPair[0];
                p.Hand.Remove(chosen);
                p.CooldownCard = unchosen;
                p.PendingPair = null;
                p.PendingFinal = -1;
            }

            // Card reset after Round 6 and Round 12
            if (RoundNumber == 6 || RoundNumber == 12)
            {
                foreach (var p in active) p.RefillHand();
                res.CardsResetAfterRound = true;
            }

            // Survival checkpoint (keeps at least 2 players competing until R18)
            bool isCheckpoint = (Players.Count >= 5 && (RoundNumber == 3 || RoundNumber == 6 || RoundNumber == 9 || RoundNumber == 12))
                             || (Players.Count == 4 && (RoundNumber == 6 || RoundNumber == 12));
            if (isCheckpoint && ActivePlayers.Count > 2)
            {
                var leader = ActivePlayers.OrderByDescending(p => p.Points).ThenBy(p => p.PlayerId).First();
                leader.Survived = true;
                res.NewlySurvivedPlayerId = leader.PlayerId;
            }

            History.Add(res);

            // Check end condition (R18 or anyone left with <2 playable cards unexpectedly)
            if (RoundNumber >= MaxRounds || ActivePlayers.Count <= 1)
            {
                Phase = RemoveOnePhase.Finished;
                var ranked = Players.OrderByDescending(p => p.Survived ? 1 : 0)
                                    .ThenByDescending(p => p.Points)
                                    .ThenBy(p => p.PlayerId).ToList();
                WinnerId = ranked.First().PlayerId;
                EliminatedLoserId = ranked.Last().PlayerId;
            }
            else
            {
                RoundNumber++;
                Phase = RemoveOnePhase.SubmitTwoCards;
                // Safety: if any active player somehow has <2 playable cards, clear their cooldown
                foreach (var p in ActivePlayers)
                    if (p.GetPlayableCards().Count < 2) p.CooldownCard = -1;
            }

            return res;
        }

        // ==================== SMART PSYCHOLOGICAL AI ====================

        public (int CardA, int CardB) ChooseAIPair(int aiId, IRng rng)
        {
            var playable = Players[aiId].GetPlayableCards();
            if (playable.Count <= 2) return (playable[0], playable[playable.Count - 1]);

            // Mix 1 low/mid threat card + 1 high/gap card for flexible one-removal bluffs
            int mid = playable.Count / 2;
            int idxA = rng.Next(0, Math.Max(1, mid));
            int idxB = rng.Next(mid, playable.Count);
            if (idxA == idxB) idxB = (idxA + 1) % playable.Count;
            return (playable[idxA], playable[idxB]);
        }

        public int ChooseAIFinal(int aiId, IRng rng)
        {
            var me = Players[aiId];
            int c0 = me.PendingPair[0];
            int c1 = me.PendingPair[1];

            // Count how many opponents revealed each of my two candidate numbers
            int oppHits0 = 0, oppHits1 = 0;
            int oppMin = 9;
            foreach (var other in ActivePlayers)
            {
                if (other.PlayerId == aiId || other.PendingPair == null) continue;
                if (other.PendingPair[0] == c0 || other.PendingPair[1] == c0) oppHits0++;
                if (other.PendingPair[0] == c1 || other.PendingPair[1] == c1) oppHits1++;
                oppMin = Math.Min(oppMin, other.PendingPair[0]);
            }

            // Expected value heuristic: unique low card or sneaky higher card when low cards collide heavily
            double ev0 = c0 * Math.Pow(0.42, oppHits0) * (c0 <= oppMin + 1 ? 1.35 : 0.9);
            double ev1 = c1 * Math.Pow(0.42, oppHits1) * (c1 <= oppMin + 1 ? 1.25 : 0.85);

            // Small bluff randomness so AI isn't 100% deterministic
            ev0 += rng.Next(0, 100) * 0.008;
            ev1 += rng.Next(0, 100) * 0.008;

            return ev0 >= ev1 ? c0 : c1;
        }
    }
}
