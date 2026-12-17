using System;
using System.Collections.Generic;
using System.Linq;

namespace MindArena.Core.KnightsTour
{
    public enum KnightsTourState
    {
        PickStart,
        Playing,
        Solved,
        Stuck
    }

    /// <summary>
    /// Authoritative Pure-C# engine for Devil's Plan S2 Living Quarters Hidden Stage: The Knight's Tour (기사의 여행).
    /// - Progressive 3 stages: 6x6 (36) -> 7x7 (49) -> 8x8 (64).
    /// - Enforces strict chess Knight L-moves and no-revisit rule.
    /// - Enforces/highlights mathematical odd-board parity on 7x7 (must start on corner-color square (r+c)%2==0).
    /// - Includes Undo, Reset, and Warnsdorff's Rule optimal strategy hint solver!
    /// </summary>
    public sealed class KnightsTourEngine
    {
        private static readonly int[] Dr = { -2, -2, -1, -1, 1, 1, 2, 2 };
        private static readonly int[] Dc = { -1, 1, -2, 2, -2, 2, -1, 1 };

        public int BoardSize { get; private set; }
        public int TotalCells => BoardSize * BoardSize;
        public int[,] VisitOrder { get; private set; } // 0 = unvisited, 1..N^2 = step index
        public List<GridPos> Path { get; } = new List<GridPos>();
        public KnightsTourState State { get; private set; } = KnightsTourState.PickStart;
        public int HintsUsed { get; private set; }

        public GridPos CurrentPos => Path.Count > 0 ? Path[Path.Count - 1] : new GridPos(-1, -1);
        public int VisitedCount => Path.Count;

        public KnightsTourEngine(int boardSize = 6)
        {
            Reset(boardSize);
        }

        public void Reset(int boardSize)
        {
            BoardSize = Math.Max(5, Math.Min(8, boardSize));
            VisitOrder = new int[BoardSize, BoardSize];
            Path.Clear();
            State = KnightsTourState.PickStart;
            HintsUsed = 0;
        }

        public bool InBounds(int r, int c) => r >= 0 && r < BoardSize && c >= 0 && c < BoardSize;

        /// <summary>
        /// On odd-sized boards (7x7), a Hamiltonian Knight's Tour can ONLY exist when starting on a square
        /// of the majority checkerboard color (same color as the 4 corners: (r + c) % 2 == 0).
        /// </summary>
        public bool IsValidStartSquare(GridPos pos)
        {
            if (!InBounds(pos.Row, pos.Col)) return false;
            if (BoardSize % 2 == 1 && ((pos.Row + pos.Col) % 2 != 0)) return false;
            return true;
        }

        public List<GridPos> GetLegalMoves()
        {
            var result = new List<GridPos>();
            if (State != KnightsTourState.Playing || Path.Count == 0) return result;

            var cur = CurrentPos;
            for (int i = 0; i < 8; i++)
            {
                int nr = cur.Row + Dr[i];
                int nc = cur.Col + Dc[i];
                if (InBounds(nr, nc) && VisitOrder[nr, nc] == 0)
                    result.Add(new GridPos(nr, nc));
            }
            return result;
        }

        public ActionResult TapSquare(GridPos pos)
        {
            if (!InBounds(pos.Row, pos.Col))
                return ActionResult.Fail("보드 범위를 벗어난 칸입니다.");

            if (State == KnightsTourState.Solved)
                return ActionResult.Fail("이미 완주한 스테이지입니다!");

            if (State == KnightsTourState.PickStart)
            {
                if (!IsValidStartSquare(pos))
                    return ActionResult.Fail("7×7 홀수 판은 수학적으로 모서리와 같은 색(황금 테두리 칸)에서만 완주할 수 있습니다!");

                VisitOrder[pos.Row, pos.Col] = 1;
                Path.Add(pos);
                State = KnightsTourState.Playing;
                return ActionResult.Success($"({pos.Row + 1},{pos.Col + 1})에서 기사의 여행 시작! ㄱ자(초록 칸)로 이동하세요.");
            }

            if (VisitOrder[pos.Row, pos.Col] != 0)
                return ActionResult.Fail("이미 방문한 칸은 다시 밟을 수 없습니다.");

            var cur = CurrentPos;
            int ar = Math.Abs(pos.Row - cur.Row);
            int ac = Math.Abs(pos.Col - cur.Col);
            if (!((ar == 2 && ac == 1) || (ar == 1 && ac == 2)))
                return ActionResult.Fail("나이트는 체스 규칙대로 'ㄱ'자(2칸+1칸)로만 이동할 수 있습니다!");

            VisitOrder[pos.Row, pos.Col] = Path.Count + 1;
            Path.Add(pos);

            if (Path.Count == TotalCells)
            {
                State = KnightsTourState.Solved;
                return ActionResult.Success($"축하합니다! {BoardSize}×{BoardSize} 기사의 여행({TotalCells}칸) 완전 정복!");
            }

            if (GetLegalMoves().Count == 0)
            {
                State = KnightsTourState.Stuck;
                return ActionResult.Fail($"막다른 길입니다! ({Path.Count}/{TotalCells}칸) [← 한 수 무르기] 또는 [다시 시작]을 누르세요.");
            }

            State = KnightsTourState.Playing;
            return ActionResult.Success($"이동 완료 ({Path.Count}/{TotalCells}칸)");
        }

        public ActionResult Undo()
        {
            if (Path.Count == 0)
                return ActionResult.Fail("무를 수 있는 이전 이동이 없습니다.");

            var last = Path[Path.Count - 1];
            VisitOrder[last.Row, last.Col] = 0;
            Path.RemoveAt(Path.Count - 1);

            State = Path.Count == 0 ? KnightsTourState.PickStart : KnightsTourState.Playing;
            return ActionResult.Success(Path.Count == 0
                ? "시작 칸을 새로 선택하세요."
                : $"한 수 무르기 완료 ({Path.Count}/{TotalCells}칸)");
        }

        /// <summary>
        /// Computes Warnsdorff's Rule recommended next move (fewest onward unvisited neighbors,
        /// tie-broken toward outer edges/corners). Returns null if no legal move exists.
        /// </summary>
        public GridPos? GetWarnsdorffHint(bool recordHint = true)
        {
            if (State == KnightsTourState.PickStart)
            {
                if (recordHint) HintsUsed++;
                return new GridPos(0, 0);
            }

            var moves = GetLegalMoves();
            if (moves.Count == 0) return null;

            if (recordHint) HintsUsed++;
            double center = (BoardSize - 1) * 0.5;
            GridPos best = moves[0];
            int bestDeg = int.MaxValue;
            double bestEdgeDist = -1.0;

            foreach (var m in moves)
            {
                int deg = CountOnwardMoves(m);
                double distFromCenter = Math.Abs(m.Row - center) + Math.Abs(m.Col - center);
                if (deg < bestDeg || (deg == bestDeg && distFromCenter > bestEdgeDist))
                {
                    bestDeg = deg;
                    bestEdgeDist = distFromCenter;
                    best = m;
                }
            }
            return best;
        }

        public int CountOnwardMoves(GridPos pos)
        {
            int count = 0;
            for (int i = 0; i < 8; i++)
            {
                int nr = pos.Row + Dr[i];
                int nc = pos.Col + Dc[i];
                if (InBounds(nr, nc) && VisitOrder[nr, nc] == 0) count++;
            }
            return count;
        }
    }
}
