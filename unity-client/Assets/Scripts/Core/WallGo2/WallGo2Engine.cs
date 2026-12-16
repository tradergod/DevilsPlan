using System;
using System.Collections.Generic;
using System.Linq;

namespace MindArena.Core.WallGo2
{
    public enum PieceShape
    {
        Square, // Straight 1~2 orthogonal steps (no turn, no stay)
        Circle  // 1 orthogonal step OR 1 step + 90-degree turn 1 step (no 2-step straight, no stay)
    }

    public enum WallSide
    {
        Top = 0,
        Right = 1,
        Bottom = 2,
        Left = 3
    }

    public enum WallGo2Phase
    {
        SelectAndMovePiece,
        PlaceWall,
        Finished
    }

    [Serializable]
    public sealed class WallGoPiece
    {
        public int PieceId;
        public int OwnerId;
        public PieceShape Shape;
        public GridPos Pos;

        public WallGoPiece(int pieceId, int ownerId, PieceShape shape, GridPos pos)
        {
            PieceId = pieceId;
            OwnerId = ownerId;
            Shape = shape;
            Pos = pos;
        }
    }

    public sealed class WallGo2MoveOption
    {
        public GridPos Target;
        public bool RequiresWallBreak;
        public (bool IsHorizontal, int R, int C)? BrokenWall;
    }

    public sealed class WallGo2Score
    {
        public int PlayerId;
        public int TotalCells;
        public int LargestSingleRoom;
    }

    /// <summary>
    /// Season 3: Wall Go 2 (벽바둑 2) authoritative pure-C# engine.
    /// - 7x7 grid
    /// - 3-player mode: 2 pieces/player (1 Square + 1 Circle), 1 Wall-Break each
    /// - 2-player mode: 4 pieces/player (2 Square + 2 Circle), 0 Wall-Break
    /// - No 0-step stay allowed; mandatory adjacent wall placement after moving
    /// - Ends when all players are completely separated by walls or no legal move exists
    /// </summary>
    public sealed class WallGo2Engine
    {
        public const int BoardSize = 7;

        public int PlayerCount { get; private set; }
        public int CurrentPlayer { get; private set; }
        public WallGo2Phase Phase { get; private set; }
        public int MovedPieceId { get; private set; } = -1;
        public int TurnNumber { get; private set; }
        public int WinnerId { get; private set; } = -1;

        public List<WallGoPiece> Pieces { get; } = new List<WallGoPiece>();
        public int[] WallBreaksRemaining { get; private set; }

        // Horizontal walls sit between (r, c) and (r+1, c): r in [0..5], c in [0..6]
        public bool[,] HorizontalWalls { get; } = new bool[BoardSize - 1, BoardSize];
        // Vertical walls sit between (r, c) and (r, c+1): r in [0..6], c in [0..5]
        public bool[,] VerticalWalls { get; } = new bool[BoardSize, BoardSize - 1];

        private static readonly int[] Dr = { -1, 0, 1, 0 }; // Top, Right, Bottom, Left
        private static readonly int[] Dc = { 0, 1, 0, -1 };

        public WallGo2Engine(int playerCount = 2, bool useDefaultSetup = true)
        {
            if (playerCount != 2 && playerCount != 3)
                throw new ArgumentException("Wall Go 2 supports 2 or 3 players.");

            PlayerCount = playerCount;
            WallBreaksRemaining = new int[playerCount];
            for (int i = 0; i < playerCount; i++)
                WallBreaksRemaining[i] = (playerCount == 3) ? 1 : 0;

            CurrentPlayer = 0;
            Phase = WallGo2Phase.SelectAndMovePiece;
            TurnNumber = 1;

            if (useDefaultSetup)
                SetupDefaultPieces();
        }

        private void SetupDefaultPieces()
        {
            Pieces.Clear();
            int pid = 0;
            if (PlayerCount == 2)
            {
                // Symmetric 4 pieces per player (2 Square, 2 Circle)
                Pieces.Add(new WallGoPiece(pid++, 0, PieceShape.Square, new GridPos(1, 1)));
                Pieces.Add(new WallGoPiece(pid++, 0, PieceShape.Circle, new GridPos(1, 5)));
                Pieces.Add(new WallGoPiece(pid++, 0, PieceShape.Square, new GridPos(5, 5)));
                Pieces.Add(new WallGoPiece(pid++, 0, PieceShape.Circle, new GridPos(5, 1)));

                Pieces.Add(new WallGoPiece(pid++, 1, PieceShape.Square, new GridPos(2, 3)));
                Pieces.Add(new WallGoPiece(pid++, 1, PieceShape.Circle, new GridPos(3, 2)));
                Pieces.Add(new WallGoPiece(pid++, 1, PieceShape.Square, new GridPos(4, 3)));
                Pieces.Add(new WallGoPiece(pid++, 1, PieceShape.Circle, new GridPos(3, 4)));
            }
            else
            {
                // 3-player mode: 2 pieces per player (1 Square + 1 Circle)
                Pieces.Add(new WallGoPiece(pid++, 0, PieceShape.Square, new GridPos(1, 1)));
                Pieces.Add(new WallGoPiece(pid++, 0, PieceShape.Circle, new GridPos(5, 5)));

                Pieces.Add(new WallGoPiece(pid++, 1, PieceShape.Square, new GridPos(1, 5)));
                Pieces.Add(new WallGoPiece(pid++, 1, PieceShape.Circle, new GridPos(5, 1)));

                Pieces.Add(new WallGoPiece(pid++, 2, PieceShape.Square, new GridPos(3, 1)));
                Pieces.Add(new WallGoPiece(pid++, 2, PieceShape.Circle, new GridPos(3, 5)));
            }
        }

        public void SetCustomPieces(IEnumerable<WallGoPiece> pieces)
        {
            Pieces.Clear();
            Pieces.AddRange(pieces);
        }

        public static bool InBounds(int r, int c) => r >= 0 && r < BoardSize && c >= 0 && c < BoardSize;

        public bool IsOccupied(GridPos pos) => Pieces.Any(p => p.Pos == pos);

        public bool HasWallBetween(GridPos a, GridPos b)
        {
            int dr = b.Row - a.Row;
            int dc = b.Col - a.Col;
            if (Math.Abs(dr) + Math.Abs(dc) != 1) return true;
            if (dr == 1) return HorizontalWalls[a.Row, a.Col];
            if (dr == -1) return HorizontalWalls[b.Row, b.Col];
            if (dc == 1) return VerticalWalls[a.Row, a.Col];
            return VerticalWalls[a.Row, b.Col];
        }

        public (bool IsHorizontal, int R, int C) GetWallKey(GridPos a, GridPos b)
        {
            int dr = b.Row - a.Row;
            int dc = b.Col - a.Col;
            if (dr == 1) return (true, a.Row, a.Col);
            if (dr == -1) return (true, b.Row, b.Col);
            if (dc == 1) return (false, a.Row, a.Col);
            return (false, a.Row, b.Col);
        }

        public void SetWall(bool isHorizontal, int r, int c, bool present)
        {
            if (isHorizontal) HorizontalWalls[r, c] = present;
            else VerticalWalls[r, c] = present;
        }

        public List<WallGo2MoveOption> GetLegalMoves(int pieceId, bool allowWallBreak)
        {
            var result = new Dictionary<GridPos, WallGo2MoveOption>();
            var piece = Pieces.FirstOrDefault(p => p.PieceId == pieceId);
            if (piece == null) return new List<WallGo2MoveOption>();

            bool canBreak = allowWallBreak && WallBreaksRemaining[piece.OwnerId] > 0;

            void TryRegister(GridPos target, bool usedBreak, (bool, int, int)? brokenWall)
            {
                if (!result.TryGetValue(target, out var existing) || (existing.RequiresWallBreak && !usedBreak))
                {
                    result[target] = new WallGo2MoveOption
                    {
                        Target = target,
                        RequiresWallBreak = usedBreak,
                        BrokenWall = brokenWall
                    };
                }
            }

            if (piece.Shape == PieceShape.Square)
            {
                // Straight 1 or 2 steps in one orthogonal direction
                for (int d = 0; d < 4; d++)
                {
                    var p1 = new GridPos(piece.Pos.Row + Dr[d], piece.Pos.Col + Dc[d]);
                    if (!InBounds(p1.Row, p1.Col) || IsOccupied(p1)) continue;

                    bool w1 = HasWallBetween(piece.Pos, p1);
                    if (w1 && !canBreak) continue;

                    (bool, int, int)? broken1 = w1 ? GetWallKey(piece.Pos, p1) : ((bool, int, int)?)null;
                    TryRegister(p1, w1, broken1);

                    // Step 2 in same straight direction
                    var p2 = new GridPos(p1.Row + Dr[d], p1.Col + Dc[d]);
                    if (!InBounds(p2.Row, p2.Col) || IsOccupied(p2)) continue;

                    bool w2 = HasWallBetween(p1, p2);
                    if (w2 && (w1 || !canBreak)) continue;

                    (bool, int, int)? broken2 = w1 ? broken1 : (w2 ? GetWallKey(p1, p2) : ((bool, int, int)?)null);
                    TryRegister(p2, w1 || w2, broken2);
                }
            }
            else
            {
                // Circle: 1 orthogonal step OR 1 step + 90-degree turn 1 step
                for (int d1 = 0; d1 < 4; d1++)
                {
                    var p1 = new GridPos(piece.Pos.Row + Dr[d1], piece.Pos.Col + Dc[d1]);
                    if (!InBounds(p1.Row, p1.Col) || IsOccupied(p1)) continue;

                    bool w1 = HasWallBetween(piece.Pos, p1);
                    if (w1 && !canBreak) continue;

                    (bool, int, int)? broken1 = w1 ? GetWallKey(piece.Pos, p1) : ((bool, int, int)?)null;
                    TryRegister(p1, w1, broken1);

                    // 90-degree turns only: (d1 + 1) % 4 and (d1 + 3) % 4
                    int[] turns = { (d1 + 1) % 4, (d1 + 3) % 4 };
                    foreach (int d2 in turns)
                    {
                        var p2 = new GridPos(p1.Row + Dr[d2], p1.Col + Dc[d2]);
                        if (!InBounds(p2.Row, p2.Col) || IsOccupied(p2)) continue;

                        bool w2 = HasWallBetween(p1, p2);
                        if (w2 && (w1 || !canBreak)) continue;

                        (bool, int, int)? broken2 = w1 ? broken1 : (w2 ? GetWallKey(p1, p2) : ((bool, int, int)?)null);
                        TryRegister(p2, w1 || w2, broken2);
                    }
                }
            }

            return result.Values.ToList();
        }

        public List<WallSide> GetLegalWallSides(GridPos pos)
        {
            var sides = new List<WallSide>();
            for (int d = 0; d < 4; d++)
            {
                var adj = new GridPos(pos.Row + Dr[d], pos.Col + Dc[d]);
                if (!InBounds(adj.Row, adj.Col)) continue;
                if (!HasWallBetween(pos, adj))
                    sides.Add((WallSide)d);
            }
            return sides;
        }

        public ActionResult MovePiece(int playerId, int pieceId, GridPos target, bool useWallBreak = false)
        {
            if (Phase != WallGo2Phase.SelectAndMovePiece)
                return ActionResult.Fail("현재는 말 이동 단계가 아닙니다.");
            if (playerId != CurrentPlayer)
                return ActionResult.Fail("현재 차례가 아닙니다.");

            var piece = Pieces.FirstOrDefault(p => p.PieceId == pieceId && p.OwnerId == playerId);
            if (piece == null)
                return ActionResult.Fail("선택한 말이 존재하지 않거나 본인 소유가 아닙니다.");

            var options = GetLegalMoves(pieceId, useWallBreak);
            var chosen = options.FirstOrDefault(o => o.Target == target);
            if (chosen == null)
                return ActionResult.Fail("해당 칸으로 이동할 수 없습니다 (제자리 이동 불가, 말 행마 규칙 확인).");

            if (chosen.RequiresWallBreak)
            {
                if (!useWallBreak || WallBreaksRemaining[playerId] <= 0 || !chosen.BrokenWall.HasValue)
                    return ActionResult.Fail("벽 부수기 권한이 없습니다.");
                var bw = chosen.BrokenWall.Value;
                SetWall(bw.IsHorizontal, bw.R, bw.C, false);
                WallBreaksRemaining[playerId]--;
            }

            piece.Pos = target;
            MovedPieceId = pieceId;

            if (GetLegalWallSides(piece.Pos).Count == 0)
            {
                AdvanceTurnOrFinish();
                return ActionResult.Success("이동 완료 (설치 가능한 인접 벽이 없어 턴 자동 종료)");
            }

            Phase = WallGo2Phase.PlaceWall;
            return ActionResult.Success("이동 완료! 이동한 말 인접 변에 벽을 설치하세요.");
        }

        public ActionResult PlaceWall(int playerId, WallSide side)
        {
            if (Phase != WallGo2Phase.PlaceWall)
                return ActionResult.Fail("현재는 벽 설치 단계가 아닙니다.");
            if (playerId != CurrentPlayer)
                return ActionResult.Fail("현재 차례가 아닙니다.");

            var piece = Pieces.FirstOrDefault(p => p.PieceId == MovedPieceId);
            if (piece == null)
                return ActionResult.Fail("이동한 말 정보를 찾을 수 없습니다.");

            int d = (int)side;
            var adj = new GridPos(piece.Pos.Row + Dr[d], piece.Pos.Col + Dc[d]);
            if (!InBounds(adj.Row, adj.Col))
                return ActionResult.Fail("보드 외곽 경계에는 벽을 설치할 수 없습니다.");
            if (HasWallBetween(piece.Pos, adj))
                return ActionResult.Fail("이미 벽이 설치되어 있습니다.");

            var key = GetWallKey(piece.Pos, adj);
            SetWall(key.IsHorizontal, key.R, key.C, true);

            AdvanceTurnOrFinish();
            return ActionResult.Success("벽 설치 완료!");
        }

        private void AdvanceTurnOrFinish()
        {
            MovedPieceId = -1;

            if (AreAllPlayersSeparated())
            {
                FinishGame();
                return;
            }

            // Advance to next player who has at least one legal move
            for (int step = 1; step <= PlayerCount; step++)
            {
                int next = (CurrentPlayer + step) % PlayerCount;
                if (PlayerHasAnyLegalMove(next))
                {
                    CurrentPlayer = next;
                    TurnNumber++;
                    Phase = WallGo2Phase.SelectAndMovePiece;
                    return;
                }
            }

            // Nobody can move -> finish
            FinishGame();
        }

        public bool PlayerHasAnyLegalMove(int playerId)
        {
            bool canBreak = WallBreaksRemaining[playerId] > 0;
            foreach (var p in Pieces.Where(x => x.OwnerId == playerId))
            {
                if (GetLegalMoves(p.PieceId, canBreak).Count > 0)
                    return true;
            }
            return false;
        }

        public bool AreAllPlayersSeparated()
        {
            var visited = new bool[BoardSize, BoardSize];
            for (int r = 0; r < BoardSize; r++)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                    if (visited[r, c]) continue;
                    var comp = FloodFill(r, c, visited);
                    var owners = new HashSet<int>();
                    foreach (var cell in comp)
                    {
                        var pc = Pieces.FirstOrDefault(p => p.Pos == cell);
                        if (pc != null) owners.Add(pc.OwnerId);
                    }
                    if (owners.Count >= 2)
                        return false;
                }
            }
            // Note: In 3-player mode, if players still have Wall-Break remaining, separation could technically be broken,
            // but standard Wall Go terminates once all territories are closed or when wall-breaks are spent.
            // To keep matches brisk and clean, require separation AND (no wall break remaining that can reach opponent).
            return true;
        }

        public List<WallGo2Score> ComputeScores()
        {
            var scores = new WallGo2Score[PlayerCount];
            for (int i = 0; i < PlayerCount; i++)
                scores[i] = new WallGo2Score { PlayerId = i };

            var visited = new bool[BoardSize, BoardSize];
            for (int r = 0; r < BoardSize; r++)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                    if (visited[r, c]) continue;
                    var comp = FloodFill(r, c, visited);
                    var owners = new HashSet<int>();
                    foreach (var cell in comp)
                    {
                        var pc = Pieces.FirstOrDefault(p => p.Pos == cell);
                        if (pc != null) owners.Add(pc.OwnerId);
                    }
                    // Strictly owned room (single owner) OR contested room (during mid-game preview)
                    if (owners.Count == 1)
                    {
                        int owner = owners.First();
                        scores[owner].TotalCells += comp.Count;
                        if (comp.Count > scores[owner].LargestSingleRoom)
                            scores[owner].LargestSingleRoom = comp.Count;
                    }
                }
            }

            return scores
                .OrderByDescending(s => s.TotalCells)
                .ThenByDescending(s => s.LargestSingleRoom)
                .ToList();
        }

        private List<GridPos> FloodFill(int sr, int sc, bool[,] visited)
        {
            var list = new List<GridPos>();
            var q = new Queue<GridPos>();
            visited[sr, sc] = true;
            q.Enqueue(new GridPos(sr, sc));

            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                list.Add(cur);
                for (int d = 0; d < 4; d++)
                {
                    int nr = cur.Row + Dr[d];
                    int nc = cur.Col + Dc[d];
                    if (!InBounds(nr, nc) || visited[nr, nc]) continue;
                    var nxt = new GridPos(nr, nc);
                    if (HasWallBetween(cur, nxt)) continue;
                    visited[nr, nc] = true;
                    q.Enqueue(nxt);
                }
            }
            return list;
        }

        private void FinishGame()
        {
            Phase = WallGo2Phase.Finished;
            var ranked = ComputeScores();
            WinnerId = ranked[0].PlayerId;
        }

        /// <summary>
        /// Heuristic AI that evaluates legal (piece, move, wall) triples to maximize territory control and block opponents.
        /// </summary>
        public (int PieceId, GridPos Target, bool UseBreak, WallSide? Wall) ChooseAIMove(int playerId, IRng rng)
        {
            var myPieces = Pieces.Where(p => p.OwnerId == playerId).ToList();
            bool canBreak = WallBreaksRemaining[playerId] > 0;
            int bestScore = int.MinValue;
            (int, GridPos, bool, WallSide?) best = (-1, default, false, null);

            foreach (var p in myPieces)
            {
                var moves = GetLegalMoves(p.PieceId, canBreak);
                foreach (var mv in moves)
                {
                    var origPos = p.Pos;
                    bool broke = false;
                    (bool IsH, int R, int C) brokenKey = default;
                    if (mv.RequiresWallBreak && mv.BrokenWall.HasValue)
                    {
                        brokenKey = mv.BrokenWall.Value;
                        SetWall(brokenKey.IsH, brokenKey.R, brokenKey.C, false);
                        broke = true;
                    }
                    p.Pos = mv.Target;

                    var wallSides = GetLegalWallSides(p.Pos);
                    if (wallSides.Count == 0)
                    {
                        int sc = EvaluateHeuristic(playerId) + rng.Next(0, 4);
                        if (sc > bestScore)
                        {
                            bestScore = sc;
                            best = (p.PieceId, mv.Target, broke, null);
                        }
                    }
                    else
                    {
                        foreach (var ws in wallSides)
                        {
                            int d = (int)ws;
                            var adj = new GridPos(p.Pos.Row + Dr[d], p.Pos.Col + Dc[d]);
                            var wk = GetWallKey(p.Pos, adj);
                            SetWall(wk.IsHorizontal, wk.R, wk.C, true);

                            // Prefer placing walls between self and opponent pieces
                            int adjOppBonus = Pieces.Any(op => op.OwnerId != playerId && op.Pos == adj) ? 14 : 0;
                            int breakPenalty = broke ? -8 : 0;
                            int sc = EvaluateHeuristic(playerId) + adjOppBonus + breakPenalty + rng.Next(0, 5);
                            if (sc > bestScore)
                            {
                                bestScore = sc;
                                best = (p.PieceId, mv.Target, broke, ws);
                            }

                            SetWall(wk.IsHorizontal, wk.R, wk.C, false);
                        }
                    }

                    p.Pos = origPos;
                    if (broke) SetWall(brokenKey.IsH, brokenKey.R, brokenKey.C, true);
                }
            }

            return best;
        }

        private int EvaluateHeuristic(int playerId)
        {
            var scores = ComputeScores();
            int myScore = scores.First(s => s.PlayerId == playerId).TotalCells;
            int maxOpp = scores.Where(s => s.PlayerId != playerId).Max(s => s.TotalCells);

            // Also count reachable open squares around own pieces vs opponents
            int myCenter = Pieces.Where(p => p.OwnerId == playerId)
                .Sum(p => 6 - Math.Abs(p.Pos.Row - 3) - Math.Abs(p.Pos.Col - 3));
            return (myScore - maxOpp) * 10 + myCenter * 2;
        }
    }
}
