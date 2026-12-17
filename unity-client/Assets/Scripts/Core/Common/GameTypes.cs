using System;
using System.Collections.Generic;

namespace MindArena.Core
{
    public enum GameId
    {
        WallGo2,
        EquationTrafficLight,
        PointGomoku,
        Gradation,
        SniperHoldem,
        BigOrSmall,
        RemoveOne,
        KnightsTour
    }

    public enum MatchMode
    {
        VsAI,
        LocalPassAndPlay,
        OnlineMultiplayer
    }

    [Serializable]
    public sealed class ActionResult
    {
        public bool Ok { get; }
        public string Message { get; }

        private ActionResult(bool ok, string message)
        {
            Ok = ok;
            Message = message;
        }

        public static ActionResult Success(string message = "") => new ActionResult(true, message);
        public static ActionResult Fail(string message) => new ActionResult(false, message);
    }

    public interface IRng
    {
        int Next(int minInclusive, int maxExclusive);
        void Shuffle<T>(IList<T> list);
    }

    public sealed class SystemRng : IRng
    {
        private readonly Random _random;

        public SystemRng(int? seed = null)
        {
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public int Next(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _random.Next(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }

    [Serializable]
    public struct GridPos : IEquatable<GridPos>
    {
        public int Row;
        public int Col;

        public GridPos(int row, int col)
        {
            Row = row;
            Col = col;
        }

        public bool Equals(GridPos other) => Row == other.Row && Col == other.Col;
        public override bool Equals(object obj) => obj is GridPos other && Equals(other);
        public override int GetHashCode() => (Row * 397) ^ Col;
        public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);
        public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);
        public override string ToString() => $"({Row},{Col})";
    }
}
