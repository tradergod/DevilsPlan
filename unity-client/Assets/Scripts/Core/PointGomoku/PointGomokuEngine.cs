using System;
using System.Collections.Generic;
using System.Linq;

namespace MindArena.Core.PointGomoku
{
    public enum PointGomokuPhase
    {
        SelectThreePoints,
        SecretBidding,
        Finished
    }

    [Serializable]
    public sealed class PointGomokuRoundResult
    {
        public int RoundNumber;
        public int SelectorId;
        public GridPos[] SelectedPoints;
        public int[] BidsP0;
        public int[] BidsP1;
        public int[] Winners; // 0 or 1 per point
    }

    /// <summary>
    /// Season 3 Exile Final: Point Gomoku (포인트 오목) pure-C# engine.
    /// - 15x15 Gomoku board
    /// - Selector picks 3 consecutive empty points along a straight line (H, V, or Diag)
    /// - Each round: base 10pt + floor(remaining / 2) carryover
    /// - Secret bids on all 3 points, each >= 1pt
    /// - Higher bid places stone; ON A TIE, THE NON-SELECTOR PLACES THEIR STONE!
    /// - Victory: EXACTLY 5 in a row (6+ overline does NOT win!)
    /// </summary>
    public sealed class PointGomokuEngine
    {
        public const int BoardSize = 15;
        public const int BasePointsPerRound = 10;

        public int[,] Board { get; } = new int[BoardSize, BoardSize]; // -1 empty, 0 P0, 1 P1
        public int[] Points { get; } = { BasePointsPerRound, BasePointsPerRound };
        public int RoundNumber { get; private set; } = 1;
        public int SelectorId { get; private set; }
        public PointGomokuPhase Phase { get; private set; } = PointGomokuPhase.SelectThreePoints;
        public int WinnerId { get; private set; } = -1; // -1 none, 0/1 winner, -2 simultaneous draw

        public GridPos[] CurrentSelection { get; private set; }
        private readonly int[][] _pendingBids = new int[2][];
        public List<PointGomokuRoundResult> History { get; } = new List<PointGomokuRoundResult>();

        public PointGomokuEngine(int firstSelector = 0)
        {
            SelectorId = firstSelector & 1;
            for (int r = 0; r < BoardSize; r++)
                for (int c = 0; c < BoardSize; c++)
                    Board[r, c] = -1;
        }

        public static bool InBounds(int r, int c) => r >= 0 && r < BoardSize && c >= 0 && c < BoardSize;

        public static bool AreConsecutiveThree(GridPos a, GridPos b, GridPos c)
        {
            var pts = new[] { a, b, c };
            // Sort by row then col to verify collinear consecutive steps
            Array.Sort(pts, (x, y) => x.Row != y.Row ? x.Row.CompareTo(y.Row) : x.Col.CompareTo(y.Col));

            int dr1 = pts[1].Row - pts[0].Row;
            int dc1 = pts[1].Col - pts[0].Col;
            int dr2 = pts[2].Row - pts[1].Row;
            int dc2 = pts[2].Col - pts[1].Col;

            if (dr1 == 0 && dc1 == 0) return false;
            if (Math.Abs(dr1) > 1 || Math.Abs(dc1) > 1) return false;
            return dr1 == dr2 && dc1 == dc2;
        }

        public ActionResult SelectThreePoints(int playerId, GridPos a, GridPos b, GridPos c)
        {
            if (Phase != PointGomokuPhase.SelectThreePoints)
                return ActionResult.Fail("현재는 연속 3점 선택 단계가 아닙니다.");
            if (playerId != SelectorId)
                return ActionResult.Fail("이번 라운드 3점 선택 권한이 없습니다.");

            var pts = new[] { a, b, c };
            foreach (var p in pts)
            {
                if (!InBounds(p.Row, p.Col))
                    return ActionResult.Fail("보드 범위를 벗어난 좌표입니다.");
                if (Board[p.Row, p.Col] != -1)
                    return ActionResult.Fail("이미 돌이 놓인 칸은 선택할 수 없습니다.");
            }
            if (!AreConsecutiveThree(a, b, c))
                return ActionResult.Fail("가로·세로·대각선 한 방향으로 바로 이어진 연속 3점만 선택할 수 있습니다.");

            // Keep canonical sorted order so UI slot 0,1,2 matches cleanly
            Array.Sort(pts, (x, y) => x.Row != y.Row ? x.Row.CompareTo(y.Row) : x.Col.CompareTo(y.Col));
            CurrentSelection = pts;
            _pendingBids[0] = null;
            _pendingBids[1] = null;
            Phase = PointGomokuPhase.SecretBidding;
            return ActionResult.Success("연속 3점 선택 완료! 각 점에 최소 1pt 이상 비밀 배팅하세요.");
        }

        public ActionResult SubmitBid(int playerId, int bid0, int bid1, int bid2, out PointGomokuRoundResult resolved)
        {
            resolved = null;
            if (Phase != PointGomokuPhase.SecretBidding)
                return ActionResult.Fail("현재는 비밀 배팅 단계가 아닙니다.");
            if (playerId != 0 && playerId != 1)
                return ActionResult.Fail("유효하지 않은 플레이어입니다.");
            if (_pendingBids[playerId] != null)
                return ActionResult.Fail("이미 이번 라운드 배팅을 제출했습니다.");

            if (bid0 < 1 || bid1 < 1 || bid2 < 1)
                return ActionResult.Fail("세 점 모두 최소 1포인트 이상 배팅해야 합니다.");

            int total = bid0 + bid1 + bid2;
            if (total > Points[playerId])
                return ActionResult.Fail($"보유 포인트({Points[playerId]}pt)를 초과했습니다.");

            _pendingBids[playerId] = new[] { bid0, bid1, bid2 };

            if (_pendingBids[0] != null && _pendingBids[1] != null)
            {
                resolved = ResolveBidding();
            }

            return ActionResult.Success();
        }

        private PointGomokuRoundResult ResolveBidding()
        {
            int nonSelector = 1 - SelectorId;
            var winners = new int[3];

            for (int i = 0; i < 3; i++)
            {
                int b0 = _pendingBids[0][i];
                int b1 = _pendingBids[1][i];
                int w;
                if (b0 > b1) w = 0;
                else if (b1 > b0) w = 1;
                else w = nonSelector; // ★ Crucial rule: Tie goes to NON-selector!

                winners[i] = w;
                var pos = CurrentSelection[i];
                Board[pos.Row, pos.Col] = w;
            }

            // Deduct spent points and compute carryover floor(remaining / 2) + 10
            for (int p = 0; p < 2; p++)
            {
                int spent = _pendingBids[p][0] + _pendingBids[p][1] + _pendingBids[p][2];
                int remaining = Points[p] - spent;
                Points[p] = BasePointsPerRound + (remaining / 2);
            }

            var rec = new PointGomokuRoundResult
            {
                RoundNumber = RoundNumber,
                SelectorId = SelectorId,
                SelectedPoints = (GridPos[])CurrentSelection.Clone(),
                BidsP0 = (int[])_pendingBids[0].Clone(),
                BidsP1 = (int[])_pendingBids[1].Clone(),
                Winners = winners
            };
            History.Add(rec);

            bool p0Win = HasExactFiveInARow(0);
            bool p1Win = HasExactFiveInARow(1);

            if (p0Win && p1Win)
            {
                Phase = PointGomokuPhase.Finished;
                WinnerId = -2;
            }
            else if (p0Win)
            {
                Phase = PointGomokuPhase.Finished;
                WinnerId = 0;
            }
            else if (p1Win)
            {
                Phase = PointGomokuPhase.Finished;
                WinnerId = 1;
            }
            else if (!HasAnyValidThreeLine())
            {
                Phase = PointGomokuPhase.Finished;
                WinnerId = -2;
            }
            else
            {
                RoundNumber++;
                SelectorId = 1 - SelectorId;
                CurrentSelection = null;
                _pendingBids[0] = null;
                _pendingBids[1] = null;
                Phase = PointGomokuPhase.SelectThreePoints;
            }

            return rec;
        }

        /// <summary>
        /// Checks EXACTLY 5 consecutive stones (6+ overline is NOT a win).
        /// </summary>
        public bool HasExactFiveInARow(int playerId)
        {
            int[] dr = { 0, 1, 1, 1 };
            int[] dc = { 1, 0, 1, -1 };

            for (int r = 0; r < BoardSize; r++)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                    if (Board[r, c] != playerId) continue;
                    for (int d = 0; d < 4; d++)
                    {
                        // Only start counting at the beginning of a run
                        int pr = r - dr[d];
                        int pc = c - dc[d];
                        if (InBounds(pr, pc) && Board[pr, pc] == playerId) continue;

                        int len = 0;
                        int nr = r, nc = c;
                        while (InBounds(nr, nc) && Board[nr, nc] == playerId)
                        {
                            len++;
                            nr += dr[d];
                            nc += dc[d];
                        }
                        if (len == 5) return true;
                    }
                }
            }
            return false;
        }

        public bool HasAnyValidThreeLine()
        {
            int[] dr = { 0, 1, 1, 1 };
            int[] dc = { 1, 0, 1, -1 };
            for (int r = 0; r < BoardSize; r++)
                for (int c = 0; c < BoardSize; c++)
                    if (Board[r, c] == -1)
                        for (int d = 0; d < 4; d++)
                        {
                            int r1 = r + dr[d], c1 = c + dc[d];
                            int r2 = r + 2 * dr[d], c2 = c + 2 * dc[d];
                            if (InBounds(r2, c2) && Board[r1, c1] == -1 && Board[r2, c2] == -1)
                                return true;
                        }
            return false;
        }

        public (GridPos, GridPos, GridPos) ChooseAISelection(int aiId, IRng rng)
        {
            int[] dr = { 0, 1, 1, 1 };
            int[] dc = { 1, 0, 1, -1 };
            int bestVal = int.MinValue;
            (GridPos, GridPos, GridPos) best = (new GridPos(7, 6), new GridPos(7, 7), new GridPos(7, 8));

            for (int r = 0; r < BoardSize; r++)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                    if (Board[r, c] != -1) continue;
                    for (int d = 0; d < 4; d++)
                    {
                        int r1 = r + dr[d], c1 = c + dc[d];
                        int r2 = r + 2 * dr[d], c2 = c + 2 * dc[d];
                        if (!InBounds(r2, c2) || Board[r1, c1] != -1 || Board[r2, c2] != -1) continue;

                        int v = ScorePoint(r, c, aiId) + ScorePoint(r1, c1, aiId) + ScorePoint(r2, c2, aiId) + rng.Next(0, 6);
                        if (v > bestVal)
                        {
                            bestVal = v;
                            best = (new GridPos(r, c), new GridPos(r1, c1), new GridPos(r2, c2));
                        }
                    }
                }
            }
            return best;
        }

        public (int b0, int b1, int b2) ChooseAIBid(int aiId, IRng rng)
        {
            int avail = Points[aiId];
            int[] weights = new int[3];
            for (int i = 0; i < 3; i++)
                weights[i] = Math.Max(1, ScorePoint(CurrentSelection[i].Row, CurrentSelection[i].Col, aiId) + rng.Next(1, 12));

            // Save 2pt for carryover occasionally if not urgent
            int budget = (weights.Max() < 60 && avail >= 10) ? avail - rng.Next(0, 3) : avail;
            if (budget < 3) budget = 3;

            int[] bids = { 1, 1, 1 };
            int rem = budget - 3;
            int sumW = weights.Sum();
            for (int i = 0; i < 3; i++)
            {
                int add = (int)Math.Floor((double)rem * weights[i] / sumW);
                bids[i] += add;
            }
            int leftover = budget - (bids[0] + bids[1] + bids[2]);
            int bestIdx = Array.IndexOf(weights, weights.Max());
            bids[bestIdx] += leftover;
            return (bids[0], bids[1], bids[2]);
        }

        private int ScorePoint(int r, int c, int playerId)
        {
            int centerBonus = 14 - (Math.Abs(r - 7) + Math.Abs(c - 7));
            int myThreat = EvaluatePotential(r, c, playerId);
            int oppThreat = EvaluatePotential(r, c, 1 - playerId);
            return centerBonus + myThreat * 3 + oppThreat * 3;
        }

        private int EvaluatePotential(int r, int c, int pid)
        {
            int[] dr = { 0, 1, 1, 1 };
            int[] dc = { 1, 0, 1, -1 };
            int best = 0;
            for (int d = 0; d < 4; d++)
            {
                int cnt = 1;
                for (int s = 1; s <= 4; s++)
                {
                    int nr = r + dr[d] * s, nc = c + dc[d] * s;
                    if (InBounds(nr, nc) && Board[nr, nc] == pid) cnt++;
                    else break;
                }
                for (int s = 1; s <= 4; s++)
                {
                    int nr = r - dr[d] * s, nc = c - dc[d] * s;
                    if (InBounds(nr, nc) && Board[nr, nc] == pid) cnt++;
                    else break;
                }
                if (cnt == 5) best += 100;
                else if (cnt == 4) best += 40;
                else if (cnt == 3) best += 15;
                else if (cnt == 2) best += 5;
            }
            return best;
        }
    }
}
