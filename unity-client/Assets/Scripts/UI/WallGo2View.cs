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
    /// Pooled 7x7 Wall Go 2 View.
    /// Builds 49 cells + 42 horizontal walls + 42 vertical walls ONCE with normalized anchors
    /// inside an AspectRatioFitter(FitInParent) square board for 0 overlap and exact tablet hitboxes.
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
        private string _statusMessage = "내 말을 터치해 이동할 칸을 선택하세요 (제자리 이동 불가!)";

        // Pooled UI refs
        private Text _topSubtitle;
        private Button _btn2P;
        private Button _btn3P;
        private Text _scoreText;
        private Text _statusText;
        private Image[,] _cellImages;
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

            var ctrlRow = UIFactory.CreateHBox(vbox, "CtrlRow", 10f, 56f);
            _btn2P = UIFactory.CreateButton(ctrlRow, "2인전 새게임", UIFactory.Gold, UIFactory.TextDark, () => StartMatch(2), 21, 56f);
            _btn3P = UIFactory.CreateButton(ctrlRow, "3인전 (벽부수기 1회)", UIFactory.PanelLight, UIFactory.TextMain, () => StartMatch(3), 21, 56f);

            var scoreBar = UIFactory.CreatePanel(vbox, "ScoreBar", UIFactory.Panel, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(scoreBar, 44f);
            _scoreText = UIFactory.CreateText(scoreBar, "", 22, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(_scoreText.rectTransform, 12, 4);

            var statusBar = UIFactory.CreatePanel(vbox, "StatusBar", UIFactory.PanelLight, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(statusBar, 48f);
            _statusText = UIFactory.CreateText(statusBar, "", 20, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Normal, bestFit: true);
            UIFactory.Stretch(_statusText.rectTransform, 12, 4);

            // Responsive 1:1 Square Board Container
            var (_, boardSquare) = UIFactory.CreateSquareBoardContainer(vbox, "WallBoardHolder", UIFactory.Panel, UIFactory.BgDark, minHeight: 540f, pad: 14f);

            int n = WallGo2Engine.BoardSize;
            _cellImages = new Image[n, n];
            _cellLabels = new Text[n, n];

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var pos = new GridPos(r, c);
                    var cellGo = new GameObject($"Cell_{r}_{c}", typeof(RectTransform), typeof(Image), typeof(Button));
                    cellGo.transform.SetParent(boardSquare, false);

                    var a = ResponsiveLayoutMath.ComputeGridCellAnchors(r, c, n, insetFraction: 0.045f);
                    UIFactory.SetNormalizedAnchors(cellGo.GetComponent<RectTransform>(), a.MinX, a.MinY, a.MaxX, a.MaxY);

                    var img = cellGo.GetComponent<Image>();
                    img.color = UIFactory.PanelLight;
                    img.raycastTarget = true;

                    var btn = cellGo.GetComponent<Button>();
                    btn.targetGraphic = img;
                    btn.onClick.AddListener(() => OnCellClicked(pos));

                    var lbl = UIFactory.CreateText(cellGo.transform, "", 24, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
                    UIFactory.Stretch(lbl.rectTransform, 4, 4);

                    _cellImages[r, c] = img;
                    _cellLabels[r, c] = lbl;
                }
            }

            // Pooled Horizontal Walls (non-raycast, toggled via SetActive)
            _hWallObjs = new GameObject[n - 1, n];
            for (int r = 0; r < n - 1; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var w = UIFactory.CreatePanel(boardSquare, $"HW_{r}_{c}", UIFactory.Gold, stretch: false, raycast: false);
                    var a = ResponsiveLayoutMath.ComputeHorizontalWallAnchors(r, c, n, thicknessFrac: 0.014f);
                    UIFactory.SetNormalizedAnchors(w, a.MinX, a.MinY, a.MaxX, a.MaxY);
                    w.gameObject.SetActive(false);
                    _hWallObjs[r, c] = w.gameObject;
                }
            }

            // Pooled Vertical Walls (non-raycast, toggled via SetActive)
            _vWallObjs = new GameObject[n, n - 1];
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n - 1; c++)
                {
                    var w = UIFactory.CreatePanel(boardSquare, $"VW_{r}_{c}", UIFactory.Gold, stretch: false, raycast: false);
                    var a = ResponsiveLayoutMath.ComputeVerticalWallAnchors(r, c, n, thicknessFrac: 0.014f);
                    UIFactory.SetNormalizedAnchors(w, a.MinX, a.MinY, a.MaxX, a.MaxY);
                    w.gameObject.SetActive(false);
                    _vWallObjs[r, c] = w.gameObject;
                }
            }

            // Fixed-height action footer so board stays stable
            _footerRoot = UIFactory.CreatePanel(vbox, "FooterRoot", UIFactory.Panel, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(_footerRoot, 114f);
        }

        private void StartMatch(int playerCount)
        {
            _playerCount = playerCount;
            _engine = new WallGo2Engine(playerCount, true);
            _selectedPieceId = -1;
            _useWallBreak = false;
            _statusMessage = playerCount == 3
                ? "3인전 시작! (각 말 2개 · 벽 부수기 1회) P1 차례"
                : "2인전 시작! (각 말 4개 · 벽 부수기 없음) P1 차례";
            RefreshUI();
        }

        private void RefreshUI()
        {
            if (_engine == null || _cellImages == null) return;

            string roomSuffix = _mode == MatchMode.OnlineMultiplayer && !string.IsNullOrEmpty(_roomCode) ? $" | 방 [{_roomCode}] P{_onlineSeat + 1}" : "";
            _topSubtitle.text = $"턴 {_engine.TurnNumber} | {_playerCount}인전 | 사각(직진)·원형(꺾기){roomSuffix}";

            // Highlight active mode button
            _btn2P.GetComponent<Image>().color = _playerCount == 2 ? UIFactory.Gold : UIFactory.PanelLight;
            _btn2P.GetComponentInChildren<Text>().color = _playerCount == 2 ? UIFactory.TextDark : UIFactory.TextMain;
            _btn3P.GetComponent<Image>().color = _playerCount == 3 ? UIFactory.Gold : UIFactory.PanelLight;
            _btn3P.GetComponentInChildren<Text>().color = _playerCount == 3 ? UIFactory.TextDark : UIFactory.TextMain;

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
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var pos = new GridPos(r, c);
                    var piece = _engine.Pieces.FirstOrDefault(p => p.Pos == pos);
                    bool isLegal = legalTargets.Contains(pos);
                    bool isSel = piece != null && piece.PieceId == _selectedPieceId;

                    var img = _cellImages[r, c];
                    var lbl = _cellLabels[r, c];

                    img.color = isLegal
                        ? new Color32(42, 108, 72, 255)
                        : (isSel ? new Color32(82, 68, 28, 255) : UIFactory.PanelLight);

                    if (piece != null)
                    {
                        string sym = piece.Shape == PieceShape.Square ? "■" : "●";
                        lbl.text = $"{sym}\nP{piece.OwnerId + 1}";
                        lbl.color = PlayerCols[piece.OwnerId % PlayerCols.Length];
                    }
                    else if (isLegal)
                    {
                        lbl.text = "이동";
                        lbl.color = UIFactory.Gold;
                    }
                    else
                    {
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
            var fv = UIFactory.CreateVBox(_footerRoot, "FooterVBox", 8f, 16);
            UIFactory.Stretch(fv);

            if (_engine.Phase == WallGo2Phase.SelectAndMovePiece && _engine.WallBreaksRemaining[_engine.CurrentPlayer] > 0)
            {
                UIFactory.CreateButton(fv,
                    _useWallBreak ? "벽 부수기 활성화됨 (터치하여 해제)" : $"벽 부수기 스킬 사용 (남음: {_engine.WallBreaksRemaining[_engine.CurrentPlayer]}회)",
                    _useWallBreak ? UIFactory.Crimson : UIFactory.PanelLight, UIFactory.TextMain,
                    () => { _useWallBreak = !_useWallBreak; RefreshUI(); }, 23, 80f);
            }
            else if (_engine.Phase == WallGo2Phase.PlaceWall)
            {
                var movedPiece = _engine.Pieces.First(p => p.PieceId == _engine.MovedPieceId);
                var legalWalls = _engine.GetLegalWallSides(movedPiece.Pos);
                var wallRow = UIFactory.CreateHBox(fv, "WallDirRow", 10f, 80f);
                foreach (WallSide side in new[] { WallSide.Top, WallSide.Right, WallSide.Bottom, WallSide.Left })
                {
                    bool ok = legalWalls.Contains(side);
                    string lbl = side == WallSide.Top ? "▲ 위쪽 벽" : (side == WallSide.Right ? "▶ 오른쪽 벽" : (side == WallSide.Bottom ? "▼ 아래쪽 벽" : "◀ 왼쪽 벽"));
                    WallSide captured = side;
                    var b = UIFactory.CreateButton(wallRow, lbl, ok ? UIFactory.Gold : UIFactory.BgDark,
                        ok ? UIFactory.TextDark : UIFactory.TextMuted, ok ? () => OnPlaceWall(captured) : null, 21, 80f);
                    b.interactable = ok;
                }
            }
            else if (_engine.Phase == WallGo2Phase.Finished)
            {
                UIFactory.CreateButton(fv, $"게임 종료! P{_engine.WinnerId + 1} 승리 — 다시 하기",
                    UIFactory.Emerald, UIFactory.TextDark, () => StartMatch(_playerCount), 26, 80f);
            }
            else
            {
                var hint = UIFactory.CreateText(fv,
                    $"P{_engine.CurrentPlayer + 1} 차례 — 내 말(■ 직진 1~2칸 / ● 1칸·90° 꺾기)을 터치한 뒤 초록 칸으로 이동하세요.",
                    20, UIFactory.TextMuted, TextAnchor.MiddleCenter, FontStyle.Normal, bestFit: true);
                UIFactory.SetLayoutHeight(hint, 78f);
            }
        }

        private void OnCellClicked(GridPos pos)
        {
            if (_engine.Phase != WallGo2Phase.SelectAndMovePiece) return;

            var ownPiece = _engine.Pieces.FirstOrDefault(p => p.Pos == pos && p.OwnerId == _engine.CurrentPlayer);
            if (ownPiece != null)
            {
                _selectedPieceId = ownPiece.PieceId;
                _statusMessage = $"P{_engine.CurrentPlayer + 1} {(ownPiece.Shape == PieceShape.Square ? "사각(직진)" : "원형(꺾기)")} 말 선택됨 — 초록 칸으로 이동하세요.";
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
                _statusMessage = $"AI(P{ai + 1})가 이동 후 벽을 설치했습니다. P1 차례!";
            }
        }
    }
}
