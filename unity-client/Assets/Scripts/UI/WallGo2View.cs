using System.Collections.Generic;
using System.Linq;
using MindArena.Core;
using MindArena.Core.Protocol;
using MindArena.Core.UI;
using MindArena.Core.WallGo2;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Pooled 7x7 Wall Go 2 View with Diablo/WoW 2.5D dark-fantasy art:
    /// carved obsidian floor tiles, horned Devil Square/Circle character tokens,
    /// real 2.5D physical stone-and-gold battlement walls (horizontal & vertical),
    /// gilded leaf status banner, and enlarged high-legibility typography.
    /// </summary>
    public sealed class WallGo2View : MonoBehaviour, IOnlineGameView
    {
        private static readonly Color[] PlayerCols = { UIFactory.Blue, UIFactory.Crimson, UIFactory.Emerald };

        private MindArenaApp _app;
        private RectTransform _root;
        private MatchMode _mode;
        private WallGo2Engine _engine;
        private readonly SystemRng _rng = new SystemRng();

        private int _playerCount = 2;
        private int _selectedPieceId = -1;
        private bool _useWallBreak;
        private int _onlineSeat = 0;
        private string _roomCode = "";
        private string _statusMessage = "내 악마 말을 터치해 이동할 칸을 선택하세요 (제자리 이동 불가!)";

        // Pooled UI refs
        private Text _topSubtitle;
        private Button _btn2P;
        private Button _btn3P;
        private Text _scoreText;
        private Text _statusText;
        private Image[,] _cellImages;
        private Image[,] _pieceImages;
        private Text[,] _cellLabels;
        private GameObject[,] _hWallObjs;
        private GameObject[,] _vWallObjs;
        private RectTransform _footerRoot;

        public void OnOnlineStateUpdate(string fullEnvelopeJson, int mySeat, string roomCode)
        {
            _onlineSeat = mySeat;
            _roomCode = roomCode;
            int turn = NetProtocol.ReadInt(fullEnvelopeJson, "turnNumber", _engine.TurnNumber);
            int curP = NetProtocol.ReadInt(fullEnvelopeJson, "currentPlayer", _engine.CurrentPlayer);
            string phase = NetProtocol.ReadString(fullEnvelopeJson, "phase", "SelectAndMovePiece");
            _statusMessage = $"[방 {roomCode} · 내 좌석 P{mySeat + 1}] 턴 {turn} · 현재 차례: P{curP + 1} ({phase})";
            RefreshUI();
        }

        public void OnOnlineError(string errorMessage)
        {
            _statusMessage = "서버 거부: " + errorMessage;
            RefreshUI();
        }

        public void Initialize(MindArenaApp app, RectTransform root, MatchMode mode)
        {
            _app = app;
            _root = root;
            _mode = mode;
            BuildStaticLayout();
            StartMatch(2);
        }

        private void BuildStaticLayout()
        {
            UIFactory.ClearChildren(_root);
            var vbox = UIFactory.CreateVBox(_root, "WallGo2VBox", 10f, 16);
            UIFactory.Stretch(vbox);

            var top = UIFactory.BuildTopBarWithRefs(vbox, "벽바둑 2 (Wall Go 2)", "",
                () => _app.ReturnToLobby(this),
                () => _app.ShowTutorial(GameId.WallGo2));
            _topSubtitle = top.Subtitle;

            var ctrlRow = UIFactory.CreateHBox(vbox, "CtrlRow", 10f, 64f);
            _btn2P = UIFactory.CreateButton(ctrlRow, "2인전 새게임", UIFactory.Gold, UIFactory.TextDark, () => StartMatch(2), 25, 64f);
            _btn3P = UIFactory.CreateButton(ctrlRow, "3인전 (벽부수기 1회)", UIFactory.PanelLight, UIFactory.TextMain, () => StartMatch(3), 25, 64f);

            var scoreBar = UIFactory.CreateOrnamentalPanel(vbox, "ScoreBar", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(scoreBar, 54f);
            _scoreText = UIFactory.CreateText(scoreBar, "", 26, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 19);
            UIFactory.AddTextShadow(_scoreText);
            UIFactory.Stretch(_scoreText.rectTransform, 18, 6);

            // Gilded Autumn Leaf Banner for crisp status readout
            var (_, statusLbl) = UIFactory.CreateLeafBanner(vbox, "StatusBanner", "", 25, UIFactory.TextMain, height: 62f, style: FontStyle.Bold);
            _statusText = statusLbl;

            // Responsive 1:1 Square Board Container
            var (_, boardSquare) = UIFactory.CreateSquareBoardContainer(vbox, "WallBoardHolder", UIFactory.Panel, UIFactory.BgDark, minHeight: 540f, pad: 16f);

            int n = WallGo2Engine.BoardSize;
            _cellImages = new Image[n, n];
            _pieceImages = new Image[n, n];
            _cellLabels = new Text[n, n];

            var tileSprite = ArtLibrary.WallGoTileObsidian;

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var pos = new GridPos(r, c);
                    var cellGo = new GameObject($"Cell_{r}_{c}", typeof(RectTransform), typeof(Image), typeof(Button));
                    cellGo.transform.SetParent(boardSquare, false);

                    var a = ResponsiveLayoutMath.ComputeGridCellAnchors(r, c, n, insetFraction: 0.032f);
                    UIFactory.SetNormalizedAnchors(cellGo.GetComponent<RectTransform>(), a.MinX, a.MinY, a.MaxX, a.MaxY);

                    var img = cellGo.GetComponent<Image>();
                    if (tileSprite != null)
                    {
                        img.sprite = tileSprite;
                        img.color = Color.white;
                    }
                    else
                    {
                        img.color = UIFactory.PanelLight;
                    }
                    img.raycastTarget = true;

                    var btn = cellGo.GetComponent<Button>();
                    btn.targetGraphic = img;
                    btn.onClick.AddListener(() => OnCellClicked(pos));

                    // Non-raycast sculpted Devil piece image overlay
                    var pieceRt = UIFactory.CreateImage(cellGo.transform, "DevilPiece", null, new Color(1, 1, 1, 0),
                        stretch: true, raycast: false, sliced: false, preserveAspect: true);
                    UIFactory.Stretch(pieceRt, 4, 4);

                    var lbl = UIFactory.CreateText(cellGo.transform, "", 24, UIFactory.TextMain,
                        TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 15);
                    UIFactory.AddTextOutline(lbl);
                    UIFactory.Stretch(lbl.rectTransform, 4, 4);

                    _cellImages[r, c] = img;
                    _pieceImages[r, c] = pieceRt.GetComponent<Image>();
                    _cellLabels[r, c] = lbl;
                }
            }

            // Pooled Real 2.5D Physical Horizontal Fortress Walls
            var hWallSprite = ArtLibrary.WallHorizontal;
            _hWallObjs = new GameObject[n - 1, n];
            for (int r = 0; r < n - 1; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var w = hWallSprite != null
                        ? UIFactory.CreateImage(boardSquare, $"HW_{r}_{c}", hWallSprite, Color.white, stretch: false, raycast: false)
                        : UIFactory.CreatePanel(boardSquare, $"HW_{r}_{c}", UIFactory.Gold, stretch: false, raycast: false);
                    var a = ResponsiveLayoutMath.ComputeHorizontalWallAnchors(r, c, n, thicknessFrac: 0.044f);
                    UIFactory.SetNormalizedAnchors(w, a.MinX, a.MinY, a.MaxX, a.MaxY);
                    w.gameObject.SetActive(false);
                    _hWallObjs[r, c] = w.gameObject;
                }
            }

            // Pooled Real 2.5D Physical Vertical Fortress Walls
            var vWallSprite = ArtLibrary.WallVertical;
            _vWallObjs = new GameObject[n, n - 1];
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n - 1; c++)
                {
                    var w = vWallSprite != null
                        ? UIFactory.CreateImage(boardSquare, $"VW_{r}_{c}", vWallSprite, Color.white, stretch: false, raycast: false)
                        : UIFactory.CreatePanel(boardSquare, $"VW_{r}_{c}", UIFactory.Gold, stretch: false, raycast: false);
                    var a = ResponsiveLayoutMath.ComputeVerticalWallAnchors(r, c, n, thicknessFrac: 0.044f);
                    UIFactory.SetNormalizedAnchors(w, a.MinX, a.MinY, a.MaxX, a.MaxY);
                    w.gameObject.SetActive(false);
                    _vWallObjs[r, c] = w.gameObject;
                }
            }

            // Fixed-height ornate action footer so board stays rock-steady
            _footerRoot = UIFactory.CreateOrnamentalPanel(vbox, "FooterRoot", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(_footerRoot, 122f);
        }

        private void StartMatch(int playerCount)
        {
            _playerCount = playerCount;
            _engine = new WallGo2Engine(playerCount, true);
            _selectedPieceId = -1;
            _useWallBreak = false;
            _statusMessage = playerCount == 3
                ? "3인전 시작! (각 악마 말 2개 · 벽 부수기 1회) P1 차례"
                : "2인전 시작! (각 악마 말 4개 · 벽 부수기 없음) P1 차례";
            RefreshUI();
        }

        private void RefreshUI()
        {
            if (_engine == null || _cellImages == null) return;

            string roomSuffix = _mode == MatchMode.OnlineMultiplayer && !string.IsNullOrEmpty(_roomCode) ? $" | 방 [{_roomCode}] P{_onlineSeat + 1}" : "";
            _topSubtitle.text = $"턴 {_engine.TurnNumber} | {_playerCount}인전 | 사각(직진)·원형(꺾기){roomSuffix}";

            // Highlight active mode button with Diablo/WoW gold vs dark theme
            UIFactory.ApplyButtonTheme(_btn2P.GetComponent<Image>(), _btn2P.GetComponentInChildren<Text>(),
                _playerCount == 2 ? UIFactory.Gold : UIFactory.PanelLight,
                _playerCount == 2 ? UIFactory.TextDark : UIFactory.TextMain);
            UIFactory.ApplyButtonTheme(_btn3P.GetComponent<Image>(), _btn3P.GetComponentInChildren<Text>(),
                _playerCount == 3 ? UIFactory.Gold : UIFactory.PanelLight,
                _playerCount == 3 ? UIFactory.TextDark : UIFactory.TextMain);

            var scores = _engine.ComputeScores();
            _scoreText.text = string.Join("   |   ", scores.Select(s => $"P{s.PlayerId + 1}: {s.TotalCells}칸 (최대방 {s.LargestSingleRoom})"));
            _statusText.text = _statusMessage;

            var legalTargets = new HashSet<GridPos>();
            if (_engine.Phase == WallGo2Phase.SelectAndMovePiece && _selectedPieceId >= 0)
            {
                foreach (var mv in _engine.GetLegalMoves(_selectedPieceId, _useWallBreak))
                    legalTargets.Add(mv.Target);
            }

            int n = WallGo2Engine.BoardSize;
            bool hasTileArt = ArtLibrary.WallGoTileObsidian != null;

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var pos = new GridPos(r, c);
                    var piece = _engine.Pieces.FirstOrDefault(p => p.Pos == pos);
                    bool isLegal = legalTargets.Contains(pos);
                    bool isSel = piece != null && piece.PieceId == _selectedPieceId;

                    var img = _cellImages[r, c];
                    var pImg = _pieceImages[r, c];
                    var lbl = _cellLabels[r, c];

                    if (hasTileArt)
                    {
                        img.color = isLegal
                            ? new Color32(126, 255, 174, 255)
                            : (isSel ? new Color32(255, 224, 128, 255) : Color.white);
                    }
                    else
                    {
                        img.color = isLegal
                            ? new Color32(42, 108, 72, 255)
                            : (isSel ? new Color32(82, 68, 28, 255) : UIFactory.PanelLight);
                    }

                    if (piece != null)
                    {
                        var sp = ArtLibrary.GetWallGoPiece(piece.Shape, piece.OwnerId);
                        if (sp != null)
                        {
                            pImg.sprite = sp;
                            pImg.color = Color.white;
                            lbl.alignment = TextAnchor.LowerRight;
                            lbl.fontSize = 20;
                            lbl.text = $"P{piece.OwnerId + 1}";
                            lbl.color = UIFactory.Gold;
                        }
                        else
                        {
                            pImg.sprite = null;
                            pImg.color = new Color(1, 1, 1, 0);
                            lbl.alignment = TextAnchor.MiddleCenter;
                            lbl.fontSize = 26;
                            string sym = piece.Shape == PieceShape.Square ? "■" : "●";
                            lbl.text = $"{sym}\nP{piece.OwnerId + 1}";
                            lbl.color = PlayerCols[piece.OwnerId % PlayerCols.Length];
                        }
                    }
                    else if (isLegal)
                    {
                        pImg.sprite = null;
                        pImg.color = new Color(1, 1, 1, 0);
                        lbl.alignment = TextAnchor.MiddleCenter;
                        lbl.fontSize = 26;
                        lbl.text = "이동";
                        lbl.color = UIFactory.Gold;
                    }
                    else
                    {
                        pImg.sprite = null;
                        pImg.color = new Color(1, 1, 1, 0);
                        lbl.text = "";
                    }
                }
            }

            for (int r = 0; r < n - 1; r++)
                for (int c = 0; c < n; c++)
                    _hWallObjs[r, c].SetActive(_engine.HorizontalWalls[r, c]);

            for (int r = 0; r < n; r++)
                for (int c = 0; c < n - 1; c++)
                    _vWallObjs[r, c].SetActive(_engine.VerticalWalls[r, c]);

            // Lightweight footer update
            UIFactory.ClearChildren(_footerRoot);
            var fv = UIFactory.CreateVBox(_footerRoot, "FooterVBox", 8f, 18);
            UIFactory.Stretch(fv);

            if (_engine.Phase == WallGo2Phase.SelectAndMovePiece && _engine.WallBreaksRemaining[_engine.CurrentPlayer] > 0)
            {
                UIFactory.CreateButton(fv,
                    _useWallBreak ? "벽 부수기 활성화됨 (터치하여 해제)" : $"벽 부수기 스킬 사용 (남음: {_engine.WallBreaksRemaining[_engine.CurrentPlayer]}회)",
                    _useWallBreak ? UIFactory.Crimson : UIFactory.PanelLight, UIFactory.TextMain,
                    () => { _useWallBreak = !_useWallBreak; RefreshUI(); }, 27, 84f);
            }
            else if (_engine.Phase == WallGo2Phase.PlaceWall)
            {
                var movedPiece = _engine.Pieces.First(p => p.PieceId == _engine.MovedPieceId);
                var legalWalls = _engine.GetLegalWallSides(movedPiece.Pos);
                var wallRow = UIFactory.CreateHBox(fv, "WallDirRow", 10f, 84f);
                foreach (WallSide side in new[] { WallSide.Top, WallSide.Right, WallSide.Bottom, WallSide.Left })
                {
                    bool ok = legalWalls.Contains(side);
                    string lbl = side == WallSide.Top ? "▲ 위쪽 성벽" : (side == WallSide.Right ? "▶ 오른쪽 성벽" : (side == WallSide.Bottom ? "▼ 아래 성벽" : "◀ 왼쪽 성벽"));
                    WallSide captured = side;
                    var b = UIFactory.CreateButton(wallRow, lbl, ok ? UIFactory.Gold : UIFactory.BgDark,
                        ok ? UIFactory.TextDark : UIFactory.TextMuted, ok ? () => OnPlaceWall(captured) : null, 24, 84f);
                    b.interactable = ok;
                }
            }
            else if (_engine.Phase == WallGo2Phase.Finished)
            {
                UIFactory.CreateButton(fv, $"게임 종료! P{_engine.WinnerId + 1} 승리 — 다시 하기",
                    UIFactory.Emerald, UIFactory.TextDark, () => StartMatch(_playerCount), 29, 84f);
            }
            else
            {
                var hint = UIFactory.CreateText(fv,
                    $"P{_engine.CurrentPlayer + 1} 차례 — 내 악마 말(사각=직진 / 원형=90° 꺾기)을 터치해 이동하세요.",
                    25, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
                UIFactory.AddTextShadow(hint);
                UIFactory.SetLayoutHeight(hint, 82f);
            }
        }

        private void OnCellClicked(GridPos pos)
        {
            if (_engine.Phase != WallGo2Phase.SelectAndMovePiece) return;

            var ownPiece = _engine.Pieces.FirstOrDefault(p => p.Pos == pos && p.OwnerId == _engine.CurrentPlayer);
            if (ownPiece != null)
            {
                _selectedPieceId = ownPiece.PieceId;
                _statusMessage = $"P{_engine.CurrentPlayer + 1} {(ownPiece.Shape == PieceShape.Square ? "사각 악마(직진)" : "원형 악마(꺾기)")} 선택됨 — 초록 칸으로 이동하세요.";
                RefreshUI();
                return;
            }

            if (_selectedPieceId >= 0)
            {
                if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
                {
                    _app.NetClient.SendJson(NetProtocol.WallGo2Move(_selectedPieceId, pos.Row, pos.Col, _useWallBreak));
                }
                var res = _engine.MovePiece(_engine.CurrentPlayer, _selectedPieceId, pos, _useWallBreak);
                _statusMessage = res.Message;
                if (res.Ok)
                {
                    _useWallBreak = false;
                    _selectedPieceId = -1;
                    MaybeRunAITurns();
                }
                RefreshUI();
            }
        }

        private void OnPlaceWall(WallSide side)
        {
            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                _app.NetClient.SendJson(NetProtocol.WallGo2PlaceWall((int)side));
            }
            var res = _engine.PlaceWall(_engine.CurrentPlayer, side);
            _statusMessage = res.Message;
            if (res.Ok) MaybeRunAITurns();
            RefreshUI();
        }

        private void MaybeRunAITurns()
        {
            if (_mode != MatchMode.VsAI) return;
            int safety = 0;
            while (_engine.Phase != WallGo2Phase.Finished && _engine.CurrentPlayer != 0 && safety++ < 10)
            {
                int ai = _engine.CurrentPlayer;
                var mv = _engine.ChooseAIMove(ai, _rng);
                _engine.MovePiece(ai, mv.PieceId, mv.Target, mv.UseBreak);
                if (_engine.Phase == WallGo2Phase.PlaceWall && mv.Wall.HasValue)
                    _engine.PlaceWall(ai, mv.Wall.Value);
                _statusMessage = $"AI(P{ai + 1})가 이동 후 성벽을 설치했습니다. P1 차례!";
            }
        }
    }
}
