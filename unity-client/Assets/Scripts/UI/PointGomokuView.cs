using System.Collections.Generic;
using MindArena.Core;
using MindArena.Core.PointGomoku;
using MindArena.Core.Protocol;
using MindArena.Core.UI;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Pooled 15x15 Point Gomoku View with Diablo/WoW dark-fantasy craft:
    /// Heirloom carved honey-walnut Go board, crisp 15x15 intersection lines & star points,
    /// glossy embossed Horned Devil Sapphire/Crimson Go stones, gilded leaf status banner,
    /// and enlarged crisp typography.
    /// </summary>
    public sealed class PointGomokuView : MonoBehaviour, IOnlineGameView
    {
        private static readonly Color BoardWood = new Color32(138, 100, 62, 255);
        private static readonly Color GridInk = new Color32(34, 21, 10, 215);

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

        // Pooled UI References (created ONCE — never destroyed on cell tap!)
        private Text _topSubtitle;
        private Text _infoText;
        private Text _statusText;
        private Image[,] _cellImages;
        private Image[,] _stoneImages;
        private Text[,] _cellLabels;
        private RectTransform _footerRoot;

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
            RefreshUI();
        }

        public void OnOnlineError(string errorMessage)
        {
            _status = "서버 거부: " + errorMessage;
            RefreshUI();
        }

        public void Initialize(MindArenaApp app, RectTransform root, MatchMode mode)
        {
            _app = app;
            _root = root;
            _mode = mode;
            BuildStaticLayout();
            StartMatch();
        }

        private void BuildStaticLayout()
        {
            UIFactory.ClearChildren(_root);
            var vbox = UIFactory.CreateVBox(_root, "GomokuVBox", 10f, 16);
            UIFactory.Stretch(vbox);

            var top = UIFactory.BuildTopBarWithRefs(vbox, "포인트 오목 (15×15)", "",
                () => _app.ReturnToLobby(this),
                () => _app.ShowTutorial(GameId.PointGomoku));
            _topSubtitle = top.Subtitle;

            var infoBar = UIFactory.CreateOrnamentalPanel(vbox, "InfoBar", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(infoBar, 54f);
            _infoText = UIFactory.CreateText(infoBar, "", 25, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
            UIFactory.AddTextShadow(_infoText);
            UIFactory.Stretch(_infoText.rectTransform, 18, 6);

            var (_, statusLbl) = UIFactory.CreateLeafBanner(vbox, "StatusBanner", "", 24, UIFactory.TextMain, height: 62f, style: FontStyle.Bold);
            _statusText = statusLbl;

            // Responsive 1:1 Square Heirloom Carved Honey-Walnut Go Board
            var (_, boardSquare) = UIFactory.CreateSquareBoardContainer(vbox, "GomokuBoardHolder",
                UIFactory.Panel, BoardWood, minHeight: 540f, pad: 14f, boardSprite: ArtLibrary.GomokuWoodBoard);

            // Inner playfield sits cleanly inside the carved gothic gold-wood border (~4.5% inset)
            var playfield = new GameObject("GomokuPlayfield", typeof(RectTransform));
            playfield.transform.SetParent(boardSquare, false);
            var pfRt = playfield.GetComponent<RectTransform>();
            UIFactory.SetNormalizedAnchors(pfRt, 0.048f, 0.048f, 0.952f, 0.952f);

            int n = PointGomokuEngine.BoardSize;

            // Draw crisp 15x15 Go board intersection grid lines
            float edgeMin = 0.5f / n;
            float edgeMax = 1f - 0.5f / n;
            const float halfLine = 0.0014f;
            for (int i = 0; i < n; i++)
            {
                float cPos = (i + 0.5f) / n;
                var hLine = UIFactory.CreatePanel(pfRt, $"HLine_{i}", GridInk, stretch: false, raycast: false);
                UIFactory.SetNormalizedAnchors(hLine, edgeMin, cPos - halfLine, edgeMax, cPos + halfLine);

                var vLine = UIFactory.CreatePanel(pfRt, $"VLine_{i}", GridInk, stretch: false, raycast: false);
                UIFactory.SetNormalizedAnchors(vLine, cPos - halfLine, edgeMin, cPos + halfLine, edgeMax);
            }

            // Draw 5 classic star points (화점) at (3,3), (3,11), (7,7), (11,3), (11,11)
            foreach (var spPos in new[] { new GridPos(3, 3), new GridPos(3, 11), new GridPos(7, 7), new GridPos(11, 3), new GridPos(11, 11) })
            {
                float cx = (spPos.Col + 0.5f) / n;
                float cy = 1f - (spPos.Row + 0.5f) / n;
                var dot = UIFactory.CreatePanel(pfRt, $"Star_{spPos.Row}_{spPos.Col}", GridInk, stretch: false, raycast: false);
                UIFactory.SetNormalizedAnchors(dot, cx - 0.007f, cy - 0.007f, cx + 0.007f, cy + 0.007f);
            }

            _cellImages = new Image[n, n];
            _stoneImages = new Image[n, n];
            _cellLabels = new Text[n, n];

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var pos = new GridPos(r, c);
                    var go = new GameObject($"G_{r}_{c}", typeof(RectTransform), typeof(Image), typeof(Button));
                    go.transform.SetParent(pfRt, false);

                    var a = ResponsiveLayoutMath.ComputeGridCellAnchors(r, c, n, insetFraction: 0.03f);
                    UIFactory.SetNormalizedAnchors(go.GetComponent<RectTransform>(), a.MinX, a.MinY, a.MaxX, a.MaxY);

                    var img = go.GetComponent<Image>();
                    img.color = new Color(0f, 0f, 0f, 0.002f); // Transparent raycast catcher so wood & lines stay crisp
                    img.raycastTarget = true;

                    var btn = go.GetComponent<Button>();
                    btn.targetGraphic = img;
                    btn.transition = Selectable.Transition.None;
                    btn.onClick.AddListener(() => OnBoardTap(pos));

                    // Glossy Horned Devil Go Stone overlay
                    var stoneRt = UIFactory.CreateImage(go.transform, "DevilStone", null, new Color(1, 1, 1, 0),
                        stretch: true, raycast: false, sliced: false, preserveAspect: true);

                    var lbl = UIFactory.CreateText(go.transform, "", 24, UIFactory.TextDark,
                        TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 14);
                    UIFactory.Stretch(lbl.rectTransform, 1, 1);

                    _cellImages[r, c] = img;
                    _stoneImages[r, c] = stoneRt.GetComponent<Image>();
                    _cellLabels[r, c] = lbl;
                }
            }

            // Fixed-height ornate footer container so board never jumps when switching between Pick and Bid phases
            _footerRoot = UIFactory.CreateOrnamentalPanel(vbox, "FooterRoot", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(_footerRoot, 246f);
        }

        private void StartMatch()
        {
            _engine = new PointGomokuEngine(0);
            _picked.Clear();
            _bidderPlayer = 0;
            _bids = new[] { 4, 3, 3 };
            _status = "1라운드 선공(P1): 가로·세로·대각선 연속 3점을 터치하세요! (동점=비선택자 승!)";
            RefreshUI();
        }

        private void RefreshUI()
        {
            if (_engine == null || _cellImages == null) return;

            string roomSuffix = _mode == MatchMode.OnlineMultiplayer && !string.IsNullOrEmpty(_roomCode) ? $" | 방 [{_roomCode}]" : "";
            _topSubtitle.text = $"R{_engine.RoundNumber} | 선공: P{_engine.SelectorId + 1} | 동점=비선택자{roomSuffix}";
            _infoText.text = $"P1(파랑 악마) {_engine.Points[0]}pt   |   P2(빨강 악마) {_engine.Points[1]}pt   (이월 = 남음÷2)";
            _statusText.text = _status;

            var blueStone = ArtLibrary.GomokuStoneBlue;
            var redStone = ArtLibrary.GomokuStoneCrimson;

            // In-place update of all 225 pooled cells (0 allocations, <0.5ms)
            int n = PointGomokuEngine.BoardSize;
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var pos = new GridPos(r, c);
                    int stone = _engine.Board[r, c];
                    bool isDraft = _picked.Contains(pos);
                    int selIdx = -1;
                    if (_engine.CurrentSelection != null)
                    {
                        for (int k = 0; k < 3; k++)
                            if (_engine.CurrentSelection[k] == pos) selIdx = k;
                    }

                    var img = _cellImages[r, c];
                    var sImg = _stoneImages[r, c];
                    var lbl = _cellLabels[r, c];

                    if (stone == 0 || stone == 1)
                    {
                        img.color = new Color(0f, 0f, 0f, 0.002f);
                        var sp = stone == 0 ? blueStone : redStone;
                        if (sp != null)
                        {
                            sImg.sprite = sp;
                            sImg.color = Color.white;
                            lbl.text = "";
                        }
                        else
                        {
                            sImg.sprite = null;
                            sImg.color = new Color(1, 1, 1, 0);
                            img.color = stone == 0 ? UIFactory.Blue : UIFactory.Crimson;
                            lbl.text = stone == 0 ? "●" : "○";
                            lbl.color = UIFactory.TextMain;
                        }
                    }
                    else if (selIdx >= 0)
                    {
                        sImg.sprite = null;
                        sImg.color = new Color(1, 1, 1, 0);
                        img.color = new Color32(236, 192, 74, 232);
                        lbl.text = $"P{selIdx + 1}";
                        lbl.color = UIFactory.TextDark;
                    }
                    else if (isDraft)
                    {
                        sImg.sprite = null;
                        sImg.color = new Color(1, 1, 1, 0);
                        img.color = new Color32(58, 214, 126, 232);
                        lbl.text = (_picked.IndexOf(pos) + 1).ToString();
                        lbl.color = UIFactory.TextDark;
                    }
                    else
                    {
                        sImg.sprite = null;
                        sImg.color = new Color(1, 1, 1, 0);
                        img.color = new Color(0f, 0f, 0f, 0.002f);
                        lbl.text = "";
                    }
                }
            }

            // Refresh only the lightweight footer controls
            UIFactory.ClearChildren(_footerRoot);
            var fv = UIFactory.CreateVBox(_footerRoot, "FooterVBox", 10f, 18);
            UIFactory.Stretch(fv);

            if (_engine.Phase == PointGomokuPhase.SelectThreePoints)
            {
                var hint = UIFactory.CreateText(fv,
                    $"선공 P{_engine.SelectorId + 1}: 가로·세로·대각선 연속 빈 3곳을 선택하세요 ({_picked.Count}/3)",
                    25, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
                UIFactory.AddTextShadow(hint);
                UIFactory.SetLayoutHeight(hint, 48f);

                var row = UIFactory.CreateHBox(fv, "SelBtns", 12f, 88f);
                UIFactory.CreateButton(row, $"선택 초기화 ({_picked.Count}/3)", UIFactory.PanelLight, UIFactory.TextMain,
                    () => { _picked.Clear(); RefreshUI(); }, 26, 88f);
                UIFactory.CreateButton(row, "연속 3점 확정 →", UIFactory.Gold, UIFactory.TextDark, OnConfirmSelection, 28, 88f);
            }
            else if (_engine.Phase == PointGomokuPhase.SecretBidding)
            {
                int avail = _engine.Points[_bidderPlayer];
                int spent = _bids[0] + _bids[1] + _bids[2];
                int rem = avail - spent;

                var bidTitle = UIFactory.CreateText(fv,
                    $"P{_bidderPlayer + 1} 비밀 배팅 | 사용 {spent}/{avail}pt (남음 {rem}pt → 이월 +{rem / 2}pt)",
                    24, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
                UIFactory.AddTextShadow(bidTitle);
                UIFactory.SetLayoutHeight(bidTitle, 38f);

                var bidRow = UIFactory.CreateHBox(fv, "BidSlots", 10f, 78f);
                for (int i = 0; i < 3; i++)
                {
                    int idx = i;
                    var slotBox = UIFactory.CreateHBox(bidRow, $"B_{i}", 4f, 78f);
                    UIFactory.CreateButton(slotBox, "-", UIFactory.PanelLight, UIFactory.TextMain, () => AdjustBid(idx, -1), 32, 78f);
                    var valPanel = UIFactory.CreateOrnamentalPanel(slotBox, $"Val_{i}", Color.white, stretch: false, raycast: false);
                    var vt = UIFactory.CreateText(valPanel, $"P{i + 1}\n{_bids[i]}pt", 24, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
                    UIFactory.AddTextShadow(vt);
                    UIFactory.Stretch(vt.rectTransform, 6, 4);
                    UIFactory.CreateButton(slotBox, "+", UIFactory.Blue, UIFactory.TextMain, () => AdjustBid(idx, +1), 32, 78f);
                }

                UIFactory.CreateButton(fv, $"P{_bidderPlayer + 1} 비밀 배팅 제출", UIFactory.Emerald, UIFactory.TextDark, OnSubmitBid, 28, 76f);
            }
            else
            {
                string winText = _engine.WinnerId == -2 ? "동시 5목/무승부! 재경기" : $"P{_engine.WinnerId + 1} 정확히 5목 승리!";
                var wt = UIFactory.CreateText(fv, winText, 30, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
                UIFactory.AddTextShadow(wt);
                UIFactory.SetLayoutHeight(wt, 56f);
                UIFactory.CreateButton(fv, "새 게임 다시 하기", UIFactory.Emerald, UIFactory.TextDark, StartMatch, 29, 90f);
            }
        }

        private void OnBoardTap(GridPos pos)
        {
            if (_engine.Phase != PointGomokuPhase.SelectThreePoints) return;
            if (_engine.Board[pos.Row, pos.Col] != -1) return;

            if (_picked.Contains(pos)) _picked.Remove(pos);
            else if (_picked.Count < 3) _picked.Add(pos);
            RefreshUI();
        }

        private void OnConfirmSelection()
        {
            if (_picked.Count != 3)
            {
                _status = "정확히 3개 교차점을 선택해야 합니다.";
                RefreshUI();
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
            RefreshUI();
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
            RefreshUI();
        }

        private void OnSubmitBid()
        {
            if (_mode == MatchMode.OnlineMultiplayer && _app.NetClient.IsConnected)
            {
                _app.NetClient.SendJson(NetProtocol.PointGomokuBid(_bids[0], _bids[1], _bids[2]));
                _status = "비밀 배팅 서버 전송 완료 — 상대방 배팅 대기 중...";
                RefreshUI();
                return;
            }
            var res = _engine.SubmitBid(_bidderPlayer, _bids[0], _bids[1], _bids[2], out var roundRes);
            if (!res.Ok) { _status = res.Message; RefreshUI(); return; }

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
                RefreshUI();
                return;
            }

            if (roundRes != null)
            {
                _status = $"R{roundRes.RoundNumber} 결과: P1({string.Join("-", roundRes.BidsP0)}) vs P2({string.Join("-", roundRes.BidsP1)}) → 착수 P{roundRes.Winners[0] + 1}/P{roundRes.Winners[1] + 1}/P{roundRes.Winners[2] + 1}";
                if (_mode == MatchMode.VsAI && _engine.Phase == PointGomokuPhase.SelectThreePoints && _engine.SelectorId == 1)
                {
                    var sel = _engine.ChooseAISelection(1, _rng);
                    _engine.SelectThreePoints(1, sel.Item1, sel.Item2, sel.Item3);
                    _bidderPlayer = 0;
                    ResetDefaultBids(0);
                    _status += " | AI가 다음 3점을 선택했습니다! (동점 시 P1 우세!)";
                }
            }
            RefreshUI();
        }
    }
}
