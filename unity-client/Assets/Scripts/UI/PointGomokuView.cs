using System.Collections.Generic;
using MindArena.Core;
using MindArena.Core.PointGomoku;
using MindArena.Core.Protocol;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    public sealed class PointGomokuView : MonoBehaviour, IOnlineGameView
    {
        private MindArenaApp _app;
        private RectTransform _root;
        private MatchMode _mode;
        private PointGomokuEngine _engine;
        private readonly SystemRng _rng = new SystemRng();

        private readonly List<GridPos> _picked = new List<GridPos>();
        private int _bidderPlayer = 0;
        private string _roomCode = "";
        private int[] _bids = { 4, 3, 3 };
        private string _status = "선공(P1): 오목판에서 연속된 빈 교차점 3곳을 차례로 터치하세요!";

        public void OnOnlineStateUpdate(string fullEnvelopeJson, int mySeat, string roomCode)
        {
            _bidderPlayer = mySeat;
            _roomCode = roomCode;
            string phase = NetProtocol.ReadString(fullEnvelopeJson, "phase", "SelectThreePoints");
            int round = NetProtocol.ReadInt(fullEnvelopeJson, "round", 1);
            int sel = NetProtocol.ReadInt(fullEnvelopeJson, "selector", 0);
            int[] pts = NetProtocol.ReadIntArray(fullEnvelopeJson, "points");
            if (pts.Length == 2) { _engine.Points[0] = pts[0]; _engine.Points[1] = pts[1]; }
            _status = $"[방 {roomCode} · P{mySeat + 1}] R{round} · 선공 P{sel + 1} · 단계: {phase}";
            RebuildUI();
        }

        public void OnOnlineError(string errorMessage)
        {
            _status = "⚠ 서버 거부: " + errorMessage;
            RebuildUI();
        }

        public void Initialize(MindArenaApp app, RectTransform root, MatchMode mode)
        {
            _app = app;
            _root = root;
            _mode = mode;
            StartMatch();
        }

        private void StartMatch()
        {
            _engine = new PointGomokuEngine(0);
            _picked.Clear();
            _bidderPlayer = 0;
            _bids = new[] { 4, 3, 3 };
            _status = "1라운드 선공(P1): 가로·세로·대각선 연속 3점을 터치하세요! (동점=비선택자 승!)";
            RebuildUI();
        }

        private void RebuildUI()
        {
            UIFactory.ClearChildren(_root);
            var vbox = UIFactory.CreateVBox(_root, "GomokuVBox", 10f, 18);
            UIFactory.Stretch(vbox);

            string roomSuffix = _mode == MatchMode.OnlineMultiplayer && !string.IsNullOrEmpty(_roomCode) ? $" | 방 [{_roomCode}]" : "";
            UIFactory.BuildTopBar(vbox, "포인트 오목 (15×15)",
                $"R{_engine.RoundNumber} | 선공: P{_engine.SelectorId + 1} | 동점=비선택자{roomSuffix}",
                () => _app.ReturnToLobby(this),
                () => _app.ShowTutorial(GameId.PointGomoku));

            var info = UIFactory.CreateText(vbox,
                $"P1(파랑) 보유: {_engine.Points[0]}pt   |   P2(빨강) 보유: {_engine.Points[1]}pt   (이월 = 남은pt ÷ 2 버림)",
                22, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            info.gameObject.AddComponent<LayoutElement>().minHeight = 36f;

            var st = UIFactory.CreateText(vbox, _status, 21, UIFactory.TextMain, TextAnchor.MiddleCenter);
            st.gameObject.AddComponent<LayoutElement>().minHeight = 40f;

            // 15x15 Gomoku Board
            var boardPanel = UIFactory.CreatePanel(vbox, "GomokuBoard", new Color32(46, 38, 26, 255), false);
            var ble = boardPanel.gameObject.AddComponent<LayoutElement>();
            ble.minHeight = 960f;
            ble.preferredHeight = 960f;

            float boardPx = 930f; // 15 * 62
            float cell = boardPx / PointGomokuEngine.BoardSize;
            float sx = -boardPx / 2f + cell / 2f;
            float sy = boardPx / 2f - cell / 2f;

            for (int r = 0; r < PointGomokuEngine.BoardSize; r++)
            {
                for (int c = 0; c < PointGomokuEngine.BoardSize; c++)
                {
                    int rr = r, cc = c;
                    var pos = new GridPos(rr, cc);
                    int stone = _engine.Board[rr, cc];
                    bool isDraft = _picked.Contains(pos);
                    int selIdx = -1;
                    if (_engine.CurrentSelection != null)
                    {
                        for (int k = 0; k < 3; k++)
                            if (_engine.CurrentSelection[k] == pos) selIdx = k;
                    }

                    Color bg = stone == 0 ? UIFactory.Blue
                        : (stone == 1 ? UIFactory.Crimson
                        : (selIdx >= 0 ? UIFactory.Gold : (isDraft ? UIFactory.Emerald : new Color32(68, 56, 40, 255))));

                    var go = new GameObject($"G_{r}_{c}", typeof(RectTransform), typeof(Image), typeof(Button));
                    go.transform.SetParent(boardPanel, false);
                    var rt = go.GetComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(cell - 4f, cell - 4f);
                    rt.anchoredPosition = new Vector2(sx + c * cell, sy - r * cell);
                    go.GetComponent<Image>().color = bg;
                    go.GetComponent<Button>().onClick.AddListener(() => OnBoardTap(pos));

                    if (selIdx >= 0)
                    {
                        var lbl = UIFactory.CreateText(go.transform, $"P{selIdx + 1}", 19, UIFactory.TextDark, TextAnchor.MiddleCenter, FontStyle.Bold);
                        UIFactory.Stretch(lbl.rectTransform);
                    }
                    else if (stone >= 0)
                    {
                        var lbl = UIFactory.CreateText(go.transform, stone == 0 ? "●" : "○", 22, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
                        UIFactory.Stretch(lbl.rectTransform);
                    }
                }
            }

            // Bottom Control Panel
            if (_engine.Phase == PointGomokuPhase.SelectThreePoints)
            {
                var row = UIFactory.CreateHBox(vbox, "SelBtns", 12f, 76f);
                UIFactory.CreateButton(row, $"선택 초기화 ({_picked.Count}/3)", UIFactory.PanelLight, UIFactory.TextMain,
                    () => { _picked.Clear(); RebuildUI(); }, 24, 76f);
                UIFactory.CreateButton(row, "연속 3점 확정", UIFactory.Gold, UIFactory.TextDark, OnConfirmSelection, 26, 76f);
            }
            else if (_engine.Phase == PointGomokuPhase.SecretBidding)
            {
                int avail = _engine.Points[_bidderPlayer];
                int spent = _bids[0] + _bids[1] + _bids[2];
                int rem = avail - spent;

                var bidTitle = UIFactory.CreateText(vbox,
                    $"P{_bidderPlayer + 1} 비밀 배팅 | 사용: {spent}/{avail}pt (남음 {rem}pt → 다음R 이월 +{rem / 2}pt)",
                    22, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                bidTitle.gameObject.AddComponent<LayoutElement>().minHeight = 36f;

                var bidRow = UIFactory.CreateHBox(vbox, "BidSlots", 12f, 84f);
                for (int i = 0; i < 3; i++)
                {
                    int idx = i;
                    var slotBox = UIFactory.CreateHBox(bidRow, $"B_{i}", 4f, 84f);
                    UIFactory.CreateButton(slotBox, "-", UIFactory.PanelLight, UIFactory.TextMain, () => AdjustBid(idx, -1), 28, 84f);
                    UIFactory.CreateButton(slotBox, $"P{i + 1}\n{_bids[i]}pt", UIFactory.Panel, UIFactory.Gold, null, 22, 84f);
                    UIFactory.CreateButton(slotBox, "+", UIFactory.Blue, UIFactory.TextMain, () => AdjustBid(idx, +1), 28, 84f);
                }

                UIFactory.CreateButton(vbox, $"P{_bidderPlayer + 1} 비밀 배팅 제출", UIFactory.Emerald, UIFactory.TextDark, OnSubmitBid, 26, 80f);
            }
            else
            {
                string winText = _engine.WinnerId == -2 ? "동시 5목/무승부! 재경기" : $"🏆 P{_engine.WinnerId + 1} 정확히 5목 승리!";
                UIFactory.CreateButton(vbox, winText + " — 다시 하기", UIFactory.Emerald, UIFactory.TextDark, StartMatch, 28, 88f);
            }
        }

        private void OnBoardTap(GridPos pos)
        {
            if (_engine.Phase != PointGomokuPhase.SelectThreePoints) return;
            if (_engine.Board[pos.Row, pos.Col] != -1) return;

            if (_picked.Contains(pos)) _picked.Remove(pos);
            else if (_picked.Count < 3) _picked.Add(pos);
            RebuildUI();
        }

        private void OnConfirmSelection()
        {
            if (_picked.Count != 3)
            {
                _status = "정확히 3개 교차점을 선택해야 합니다.";
                RebuildUI();
                return;
            }
            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                _app.NetClient.SendJson(NetProtocol.PointGomokuSelectThree(_picked[0], _picked[1], _picked[2]));
            }
            var res = _engine.SelectThreePoints(_engine.SelectorId, _picked[0], _picked[1], _picked[2]);
            _status = res.Message;
            if (res.Ok)
            {
                _picked.Clear();
                _bidderPlayer = 0;
                ResetDefaultBids(0);
            }
            RebuildUI();
        }

        private void ResetDefaultBids(int pid)
        {
            int p = _engine.Points[pid];
            int a = Mathf.Max(1, p / 3);
            int b = Mathf.Max(1, p / 3);
            int c = Mathf.Max(1, p - a - b);
            _bids = new[] { a, b, c };
        }

        private void AdjustBid(int idx, int delta)
        {
            int avail = _engine.Points[_bidderPlayer];
            int nextVal = _bids[idx] + delta;
            if (nextVal < 1) return;
            int total = _bids[0] + _bids[1] + _bids[2] + delta;
            if (total > avail) return;
            _bids[idx] = nextVal;
            RebuildUI();
        }

        private void OnSubmitBid()
        {
            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                _app.NetClient.SendJson(NetProtocol.PointGomokuBid(_bids[0], _bids[1], _bids[2]));
                _status = "비밀 배팅 서버 전송 완료 — 상대방 배팅 대기 중...";
                RebuildUI();
                return;
            }
            var res = _engine.SubmitBid(_bidderPlayer, _bids[0], _bids[1], _bids[2], out var roundRes);
            if (!res.Ok) { _status = res.Message; RebuildUI(); return; }

            if (_mode == MatchMode.VsAI && _engine.Phase == PointGomokuPhase.SecretBidding)
            {
                var aiBid = _engine.ChooseAIBid(1, _rng);
                _engine.SubmitBid(1, aiBid.b0, aiBid.b1, aiBid.b2, out roundRes);
            }
            else if (_mode == MatchMode.LocalPassAndPlay && _engine.Phase == PointGomokuPhase.SecretBidding)
            {
                _bidderPlayer = 1;
                ResetDefaultBids(1);
                _status = "P1 배팅 완료! 이제 P2의 비밀 배팅을 입력하세요.";
                RebuildUI();
                return;
            }

            if (roundRes != null)
            {
                _status = $"R{roundRes.RoundNumber} 결과: P1({string.Join("-", roundRes.BidsP0)}) vs P2({string.Join("-", roundRes.BidsP1)}) → 착수 P{roundRes.Winners[0] + 1}/P{roundRes.Winners[1] + 1}/P{roundRes.Winners[2] + 1}";
                // If AI is next selector, let AI immediately choose next 3 consecutive points
                if (_mode == MatchMode.VsAI && _engine.Phase == PointGomokuPhase.SelectThreePoints && _engine.SelectorId == 1)
                {
                    var sel = _engine.ChooseAISelection(1, _rng);
                    _engine.SelectThreePoints(1, sel.Item1, sel.Item2, sel.Item3);
                    _bidderPlayer = 0;
                    ResetDefaultBids(0);
                    _status += " | AI가 다음 3점을 선택했습니다! (동점 시 P1 우세!)";
                }
            }
            RebuildUI();
        }
    }
}
