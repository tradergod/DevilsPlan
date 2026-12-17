using System.Collections.Generic;
using MindArena.Core;
using MindArena.Core.EquationTrafficLight;
using MindArena.Core.Gradation;
using MindArena.Core.WallGo2;
using UnityEngine;

namespace MindArena.UI
{
    /// <summary>
    /// Cached runtime loader for all 37 QA-approved Diablo/WoW dark-fantasy 2.5D sprites
    /// under Resources/Art/. Loads via Texture2D -> Sprite.Create with explicit 9-slice borders
    /// so sprites always work identically even in fresh Unity imports without pre-baked .meta files.
    /// </summary>
    public static class ArtLibrary
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite LoadSprite(string resourcePath, Vector4 border = default)
        {
            string key = border == Vector4.zero
                ? resourcePath
                : $"{resourcePath}|{border.x:F0},{border.y:F0},{border.z:F0},{border.w:F0}";

            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            // Always try Texture2D first when explicit 9-slice border is requested so borders are guaranteed
            if (border == Vector4.zero)
            {
                var preImported = Resources.Load<Sprite>(resourcePath);
                if (preImported != null)
                {
                    Cache[key] = preImported;
                    return preImported;
                }
            }

            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
            {
                var fallback = Resources.Load<Sprite>(resourcePath);
                if (fallback != null) Cache[key] = fallback;
                return fallback;
            }

            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var rect = new Rect(0f, 0f, tex.width, tex.height);
            var sp = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sp.name = tex.name + "_RuntimeSprite";
            Cache[key] = sp;
            return sp;
        }

        // ==================== CORE UI & DECORATIVE CARDS ====================
        public static Sprite DevilEmblem => LoadSprite("Art/UI/devil_emblem");
        public static Sprite LobbyBackdrop => LoadSprite("Art/UI/bg_lobby_arena");
        public static Sprite CardScrollParchment => LoadSprite("Art/UI/card_scroll_parchment");
        public static Sprite CardPostcardFrame => LoadSprite("Art/UI/card_postcard_frame");
        public static Sprite CardLeafBanner => LoadSprite("Art/UI/card_leaf_banner");
        public static Sprite PanelFrame9Slice => LoadSprite("Art/UI/ui_panel_frame", new Vector4(68f, 68f, 68f, 68f));
        public static Sprite ButtonFrame9Slice => LoadSprite("Art/UI/ui_button_frame", new Vector4(64f, 34f, 64f, 34f));
        public static Sprite ButtonGold9Slice => LoadSprite("Art/UI/ui_button_gold", new Vector4(64f, 34f, 64f, 34f));

        // ==================== LOBBY GAME ICONS ====================
        public static Sprite GetGameIcon(GameId gameId)
        {
            switch (gameId)
            {
                case GameId.WallGo2: return LoadSprite("Art/Icons/icon_wallgo2");
                case GameId.EquationTrafficLight: return LoadSprite("Art/Icons/icon_equation");
                case GameId.PointGomoku: return LoadSprite("Art/Icons/icon_gomoku");
                case GameId.Gradation: return LoadSprite("Art/Icons/icon_gradation");
                case GameId.SniperHoldem: return LoadSprite("Art/Icons/icon_sniper");
                case GameId.BigOrSmall: return LoadSprite("Art/Icons/icon_bigsmall");
                case GameId.RemoveOne: return LoadSprite("Art/Icons/icon_removeone");
                case GameId.KnightsTour: return LoadSprite("Art/Icons/icon_knightstour");
                default: return DevilEmblem;
            }
        }

        // ==================== KNIGHT'S TOUR ====================
        public static Sprite DevilKnightPiece => LoadSprite("Art/KnightsTour/piece_devil_knight");

        // ==================== WALL GO 2 ====================
        public static Sprite WallGoTileObsidian => LoadSprite("Art/WallGo2/tile_obsidian");
        public static Sprite WallHorizontal => LoadSprite("Art/WallGo2/wall_horizontal");
        public static Sprite WallVertical => LoadSprite("Art/WallGo2/wall_vertical");

        public static Sprite GetWallGoPiece(PieceShape shape, int ownerId)
        {
            string shapeKey = shape == PieceShape.Square ? "square" : "circle";
            string colorKey = (ownerId % 3) == 0 ? "blue" : ((ownerId % 3) == 1 ? "crimson" : "emerald");
            return LoadSprite($"Art/WallGo2/piece_devil_{shapeKey}_{colorKey}");
        }

        // ==================== POINT GOMOKU ====================
        public static Sprite GomokuWoodBoard => LoadSprite("Art/Gomoku/board_gomoku_wood");
        public static Sprite GomokuStoneBlue => LoadSprite("Art/Gomoku/stone_devil_blue");
        public static Sprite GomokuStoneCrimson => LoadSprite("Art/Gomoku/stone_devil_crimson");

        public static Sprite GetGomokuStone(int playerId) => playerId == 0 ? GomokuStoneBlue : GomokuStoneCrimson;

        // ==================== GRADATION ====================
        public static Sprite GetGradationCup(CupShade shade)
        {
            switch (shade)
            {
                case CupShade.Black: return LoadSprite("Art/Gradation/cup_black");
                case CupShade.DarkGray: return LoadSprite("Art/Gradation/cup_darkgray");
                case CupShade.LightGray: return LoadSprite("Art/Gradation/cup_lightgray");
                default: return LoadSprite("Art/Gradation/cup_white");
            }
        }

        // ==================== SNIPER HOLD'EM ====================
        public static Sprite SniperCardFront => LoadSprite("Art/SniperHoldem/card_front");
        public static Sprite SniperCardHole => LoadSprite("Art/SniperHoldem/card_hole");
        public static Sprite SniperCardBack => LoadSprite("Art/SniperHoldem/card_back");
        public static Sprite SniperReticle => LoadSprite("Art/SniperHoldem/icon_sniper_reticle");

        // ==================== EQUATION TRAFFIC LIGHT ====================
        public static Sprite EquationRuneNeutral => LoadSprite("Art/Equation/rune_neutral");

        public static Sprite GetEquationRune(TrafficLightColor color)
        {
            switch (color)
            {
                case TrafficLightColor.Green: return LoadSprite("Art/Equation/rune_green");
                case TrafficLightColor.Yellow: return LoadSprite("Art/Equation/rune_yellow");
                case TrafficLightColor.Red: return LoadSprite("Art/Equation/rune_red");
                default: return EquationRuneNeutral;
            }
        }
    }
}
