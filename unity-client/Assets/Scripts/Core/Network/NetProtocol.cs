using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace MindArena.Core.Protocol
{
    public interface IOnlineGameView
    {
        void OnOnlineStateUpdate(string fullEnvelopeJson, int mySeat, string roomCode);
        void OnOnlineError(string errorMessage);
    }

    /// <summary>
    /// Pure-C# zero-dependency JSON builder & lightweight parser for MindArena WebSocket protocol.
    /// Matches server/src/index.js & server/src/rooms.js 1:1 and is unit-tested in .NET 6.
    /// </summary>
    public static class NetProtocol
    {
        private static string Esc(string s) =>
            (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");

        // Room commands
        public static string CreateRoom(GameId gameId, string playerName) =>
            $"{{\"type\":\"create_room\",\"gameId\":\"{gameId}\",\"playerName\":\"{Esc(playerName)}\"}}";

        public static string JoinRoom(string roomCode, string playerName) =>
            $"{{\"type\":\"join_room\",\"roomCode\":\"{Esc((roomCode ?? "").Trim().ToUpperInvariant())}\",\"playerName\":\"{Esc(playerName)}\"}}";

        // 1. WallGo2 actions
        public static string WallGo2Move(int pieceId, int r, int c, bool useWallBreak) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"move\",\"pieceId\":{pieceId},\"r\":{r},\"c\":{c},\"useWallBreak\":{(useWallBreak ? "true" : "false")}}}}}";

        public static string WallGo2PlaceWall(int side) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"place_wall\",\"side\":{side}}}}}";

        // 2. EquationTrafficLight actions
        public static string EquationSetSecret(string eq) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"set_secret\",\"equation\":\"{Esc(eq)}\"}}}}";

        public static string EquationGuess(string guess) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"guess\",\"guess\":\"{Esc(guess)}\"}}}}";

        // 3. PointGomoku actions
        public static string PointGomokuSelectThree(GridPos a, GridPos b, GridPos c) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"select_three\",\"points\":[{{\"r\":{a.Row},\"c\":{a.Col}}},{{\"r\":{b.Row},\"c\":{b.Col}}},{{\"r\":{c.Row},\"c\":{c.Col}}}]}}}}";

        public static string PointGomokuBid(int b0, int b1, int b2) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"bid\",\"bids\":[{b0},{b1},{b2}]}}}}";

        // 4. Gradation actions
        public static string GradationSetup(int[] values) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"setup\",\"values\":[{string.Join(",", values)}]}}}}";

        public static string GradationPickCup(int cupIndex) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"pick_cup\",\"cupIndex\":{cupIndex}}}}}";

        // 5. SniperHoldem actions
        public static string SniperHoldemBet(string betAction, int raiseTo = 0) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"bet\",\"betAction\":\"{Esc(betAction)}\",\"raiseTo\":{raiseTo}}}}}";

        public static string SniperHoldemSnipe(int category, int primaryRank) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"snipe\",\"category\":{category},\"primaryRank\":{primaryRank}}}}}";

        public static string SniperHoldemNextHand() =>
            "{\"type\":\"game_action\",\"action\":{\"kind\":\"next_hand\"}}";

        // 6. BigOrSmall actions
        public static string BigOrSmallPickCard(int cardValue) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"pick_card\",\"card\":{cardValue}}}}}";

        public static string BigOrSmallBet(bool predictBig, int betAmount) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"bet\",\"predictBig\":{(predictBig ? "true" : "false")},\"betAmount\":{betAmount}}}}}";

        // 7. RemoveOne actions
        public static string RemoveOneSubmitPair(int cardA, int cardB) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"submit_pair\",\"cardA\":{cardA},\"cardB\":{cardB}}}}}";

        public static string RemoveOneChooseFinal(int chosenCard) =>
            $"{{\"type\":\"game_action\",\"action\":{{\"kind\":\"choose_final\",\"card\":{chosenCard}}}}}";

        // Lightweight JSON field extractors (works cleanly in Unity without Newtonsoft)
        public static string ReadString(string json, string key, string fallback = "")
        {
            if (string.IsNullOrEmpty(json)) return fallback;
            var m = Regex.Match(json, $"\"{Regex.Escape(key)}\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : fallback;
        }

        public static int ReadInt(string json, string key, int fallback = -1)
        {
            if (string.IsNullOrEmpty(json)) return fallback;
            var m = Regex.Match(json, $"\"{Regex.Escape(key)}\"\\s*:\\s*(-?\\d+)");
            return m.Success && int.TryParse(m.Groups[1].Value, out int v) ? v : fallback;
        }

        public static bool ReadBool(string json, string key, bool fallback = false)
        {
            if (string.IsNullOrEmpty(json)) return fallback;
            var m = Regex.Match(json, $"\"{Regex.Escape(key)}\"\\s*:\\s*(true|false)");
            return m.Success ? m.Groups[1].Value == "true" : fallback;
        }

        public static int[] ReadIntArray(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return Array.Empty<int>();
            var m = Regex.Match(json, $"\"{Regex.Escape(key)}\"\\s*:\\s*\\[([^\\]]*)\\]");
            if (!m.Success) return Array.Empty<int>();
            var raw = m.Groups[1].Value.Trim();
            if (string.IsNullOrEmpty(raw)) return Array.Empty<int>();
            var parts = raw.Split(',');
            var list = new List<int>(parts.Length);
            foreach (var p in parts)
                if (int.TryParse(p.Trim(), out int v)) list.Add(v);
            return list.ToArray();
        }
    }
}
