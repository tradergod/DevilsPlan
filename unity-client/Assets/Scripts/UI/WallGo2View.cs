using System.Collections.Generic;
using System.Linq;
using MindArena.Core;
using MindArena.Core.Protocol;
using MindArena.Core.WallGo2;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    public sealed class WallGo2View : MonoBehaviour, IOnlineGameView
    {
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

        public void OnOnlineStateUpdate(string fullEnvelopeJson, int mySeat, string roomCode)
        {
            _onlineSeat = mySeat;
            _roomCode = roomCode;
            int turn = NetProtocol.ReadInt(fullEnvelopeJson, "turnNumber", _engine.TurnNumber);
            int curP = NetProtocol.ReadInt(fullEnvelopeJson, "currentPlayer", _engine.CurrentPlayer);
            string phase = NetProtocol.ReadString(fullEnvelopeJson, "phase", "SelectAndMovePiece");
            _statusMessage = $"[방 {roomCode} · 내 좌석 P{mySeat + 1}] 턴 {turn} · 현재 차례: P{curP + 1} ({phase})";
            RebuildUI();
        }

        public void OnOnlineError(string errorMessage)
        {
            _statusMessage = "⚠ 서버 거부: " + errorMessage;
            RebuildUI();
        }

        public void Initialize(MindArenaApp app, RectTransform root, MatchMode mode)
        {
            _app = app;
            _root = root;
            _mode = mode;
            StartMatch(2);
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
            RebuildUI();
        }

        private void RebuildUI()
        {
            UIFactory.ClearChildren(_root);
            var vbox = UIFactory.CreateVBox(_root, "WallGo2VBox", 12f, 20);
            UIFactory.Stretch(vbox);

            string roomSuffix = _mode == MatchMode.OnlineMultiplayer && !string.IsNullOrEmpty(_roomCode) ? $" | 방 [{_roomCode}] P{_onlineSeat + 1}" : "";
            UIFactory.BuildTopBar(vbox, "벽바둑 2 (Wall Go 2)",
                $"턴 {_engine.TurnNumber} | {_playerCount}인전 | 사각(직진)·원형(꺾기){roomSuffix}",
                () => _app.ReturnToLobby(this),
                () => _app.ShowTutorial(GameId.WallGo2));

            // Mode switch & score bar
            var ctrlRow = UIFactory.CreateHBox(vbox, "CtrlRow", 10f, 58f);
            UIFactory.CreateButton(ctrlRow, "2인전 새게임", _playerCount == 2 ? UIFactory.Gold : UIFactory.PanelLight,
                _playerCount == 2 ? UIFactory.TextDark : UIFactory.TextMain, () => StartMatch(2), 22, 58f);
            UIFactory.CreateButton(ctrlRow, "3인전 (벽부수기)", _playerCount == 3 ? UIFactory.Gold : UIFactory.PanelLight,
                _playerCount == 3 ? UIFactory.TextDark : UIFactory.TextMain, () => StartMatch(3), 22, 58f);

            var scores = _engine.ComputeScores();
            string scoreStr = string.Join("   |   ", scores.Select(s => $"P{s.PlayerId + 1}: {s.TotalCells}칸 (최대방 {s.LargestSingleRoom})"));
            var scoreTxt = UIFactory.CreateText(vbox, scoreStr, 24, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            scoreTxt.gameObject.AddComponent<LayoutElement>().minHeight = 40f;

            var statusTxt = UIFactory.CreateText(vbox, _statusMessage, 22, UIFactory.TextMain, TextAnchor.MiddleCenter);
            statusTxt.gameObject.AddComponent<LayoutElement>().minHeight = 44f;

            // 7x7 Board Container
            var boardHolder = UIFactory.CreatePanel(vbox, "BoardHolder", UIFactory.Panel, false);
            var ble = boardHolder.gameObject.AddComponent<LayoutElement>();
            ble.minHeight = 960f;
            ble.preferredHeight = 960f;

            var legalTargets = new HashSet<GridPos>();
            if (_engine.Phase == WallGo2Phase.SelectAndMovePiece && _selectedPieceId >= 0)
            {
                foreach (var mv in _engine.GetLegalMoves(_selectedPieceId, _useWallBreak))
                    legalTargets.Add(mv.Target);
            }

            float boardPx = 882f; // 7 * 126
            float cellPx = boardPx / WallGo2Engine.BoardSize;
            float startX = -boardPx / 2f + cellPx / 2f;
            float startY = boardPx / 2f - cellPx / 2f;

            Color[] pCols = { UIFactory.Blue, UIFactory.Crimson, UIFactory.Emerald };

            for (int r = 0; r < WallGo2Engine.BoardSize; r++)
            {
                for (int c = 0; c < WallGo2Engine.BoardSize; c++)
                {
                    int rr = r, cc = c;
                    var pos = new GridPos(rr, cc);
                    var piece = _engine.Pieces.FirstOrDefault(p => p.Pos == pos);
                    bool isLegal = legalTargets.Contains(pos);
                    bool isSel = piece != null && piece.PieceId == _selectedPieceId;

                    Color cellBg = isLegal
                        ? new Color32(42, 108, 72, 255)
                        : (isSel ? new Color32(82, 68, 28, 255) : UIFactory.PanelLight);

                    var cellGo = new GameObject($"Cell_{r}_{c}", typeof(RectTransform), typeof(Image), typeof(Button));
                    cellGo.transform.SetParent(boardHolder, false);
                    var crt = cellGo.GetComponent<RectTransform>();
                    crt.sizeDelta = new Vector2(cellPx - 8f, cellPx - 8f);
                    crt.anchoredPosition = new Vector2(startX + c * cellPx, startY - r * cellPx);
                    cellGo.GetComponent<Image>().color = cellBg;
                    cellGo.GetComponent<Button>().onClick.AddListener(() => OnCellClicked(pos));

                    if (piece != null)
                    {
                        string sym = piece.Shape == PieceShape.Square ? "■" : "●";
                        var pt = UIFactory.CreateText(cellGo.transform, $"{sym}\nP{piece.OwnerId + 1}", 26,
                            pCols[piece.OwnerId % pCols.Length], TextAnchor.MiddleCenter, FontStyle.Bold);
                        UIFactory.Stretch(pt.rectTransform);
                    }
                    else if (isLegal)
                    {
                        var ht = UIFactory.CreateText(cellGo.transform, "이동", 22, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                        UIFactory.Stretch(ht.rectTransform);
                    }
                }
            }

            // Render Horizontal Walls
            for (int r = 0; r < WallGo2Engine.BoardSize - 1; r++)
            {
                for (int c = 0; c < WallGo2Engine.BoardSize; c++)
                {
                    if (!_engine.HorizontalWalls[r, c]) continue;
                    var w = UIFactory.CreatePanel(boardHolder, $"HW_{r}_{c}", UIFactory.Gold, false);
                    w.sizeDelta = new Vector2(cellPx, 10f);
                    w.anchoredPosition = new Vector2(startX + c * cellPx, startY - (r + 0.5f) * cellPx);
                }
            }

            // Render Vertical Walls
            for (int r = 0; r < WallGo2Engine.BoardSize; r++)
            {
                for (int c = 0; c < WallGo2Engine.BoardSize - 1; c++)
                {
                    if (!_engine.VerticalWalls[r, c]) continue;
                    var w = UIFactory.CreatePanel(boardHolder, $"VW_{r}_{c}", UIFactory.Gold, false);
                    w.sizeDelta = new Vector2(10f, cellPx);
                    w.anchoredPosition = new Vector2(startX + (c + 0.5f) * cellPx, startY - r * cellPx);
                }
            }

            // Action Footer
            if (_engine.Phase == WallGo2Phase.SelectAndMovePiece && _engine.WallBreaksRemaining[_engine.CurrentPlayer] > 0)
            {
                UIFactory.CreateButton(vbox,
                    _useWallBreak ? "★ 벽 부수기 활성화됨 (터치하여 해제)" : $"벽 부수기 스킬 사용 (남음: {_engine.WallBreaksRemaining[_engine.CurrentPlayer]}회)",
                    _useWallBreak ? UIFactory.Crimson : UIFactory.PanelLight, UIFactory.TextMain,
                    () => { _useWallBreak = !_useWallBreak; RebuildUI(); }, 24, 68f);
            }
            else if (_engine.Phase == WallGo2Phase.PlaceWall)
            {
                var movedPiece = _engine.Pieces.First(p => p.PieceId == _engine.MovedPieceId);
                var legalWalls = _engine.GetLegalWallSides(movedPiece.Pos);
                var wallRow = UIFactory.CreateHBox(vbox, "WallDirRow", 10f, 76f);
                foreach (WallSide side in new[] { WallSide.Top, WallSide.Right, WallSide.Bottom, WallSide.Left })
                {
                    bool ok = legalWalls.Contains(side);
                    string lbl = side == WallSide.Top ? "▲ 위쪽 벽" : (side == WallSide.Right ? "▶ 오른쪽 벽" : (side == WallSide.Bottom ? "▼ 아래쪽 벽" : "◀ 왼쪽 벽"));
                    WallSide captured = side;
                    var b = UIFactory.CreateButton(wallRow, lbl, ok ? UIFactory.Gold : UIFactory.Panel,
                        ok ? UIFactory.TextDark : UIFactory.TextMuted, ok ? () => OnPlaceWall(captured) : null, 22, 76f);
                    b.interactable = ok;
                }
            }
            else if (_engine.Phase == WallGo2Phase.Finished)
            {
                UIFactory.CreateButton(vbox, $"🏆 게임 종료! P{_engine.WinnerId + 1} 승리 — 다시 하기",
                    UIFactory.Emerald, UIFactory.TextDark, () => StartMatch(_playerCount), 28, 84f);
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
                RebuildUI();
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
                RebuildUI();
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
            RebuildUI();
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
