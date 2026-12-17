using System;
using MindArena.Core;
using MindArena.Core.UI;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Visual Diagram + 60fps Animated Interactive 3-Step Tutorial Modal.
    /// Runs on its own dedicated nested Canvas (sortingOrder 500) and switches steps IN-PLACE (0ms, zero rebuild lag),
    /// eliminating the PointGomoku 225-cell Canvas rebuild freeze completely.
    /// </summary>
    public sealed class TutorialOverlay : MonoBehaviour
    {
        private sealed class TutContent
        {
            public string GameName;
            public string DiagramSubtitle;
            public string DiagramBullets;
            public string AnimTitle;
            public string[] ControlSteps;
            public string ProTip;
        }

        private GameId _gameId;
        private TutContent _content;
        private int _stepIndex;
        private Action _onClose;

        // Static skeleton refs (built ONCE, toggled in-place)
        private RectTransform _modalCard;
        private Image[] _pillImgs;
        private Text[] _pillTexts;
        private Text _badgeText;
        private Text _titleText;
        private GameObject _diagramPage;
        private GameObject _animPage;
        private GameObject _controlPage;
        private Text _prevBtnText;
        private Image _nextBtnImg;
        private Text _nextBtnText;

        // Responsive screen tracking
        private int _lastW;
        private int _lastH;

        // 60fps Animation state
        private float _animTime;
        private Text _animCaption;
        private Image _animProgressFill;

        // Per-game animated widget refs
        private RectTransform _wgBluePiece;
        private RectTransform _wgGreenPiece;
        private Image _wgWallImg;
        private Image[,] _wgGridImgs;

        private Image[] _eqTiles;
        private Text[] _eqTileTexts;

        private Image[,] _gmGridImgs;
        private Text[,] _gmGridTexts;
        private Text _gmBanner;
        private RectTransform _gmBidP1;
        private RectTransform _gmBidP2;

        private RectTransform _grBlackCup;
        private Text _grBlackText;
        private RectTransform _grOppCup;
        private Text _grOppText;
        private Text _grResultBanner;

        private Image _shCardA;
        private Text _shTextA;
        private Image _shCardB;
        private Text _shTextB;
        private RectTransform _shCrosshair;
        private Text _shResultBanner;

        public static void ShowIfFirstTime(Transform canvasRoot, GameId gameId)
        {
            string prefKey = "mindarena_tut_v3_seen_" + gameId;
            if (PlayerPrefs.GetInt(prefKey, 0) == 1) return;
            Show(canvasRoot, gameId, () => PlayerPrefs.SetInt(prefKey, 1));
        }

        public static void Show(Transform canvasRoot, GameId gameId, Action onClose = null)
        {
            var overlayRt = UIFactory.CreateSubCanvasOverlay(canvasRoot, "TutorialOverlay", 500);
            var tut = overlayRt.gameObject.AddComponent<TutorialOverlay>();
            tut.Init(gameId, onClose);
        }

        private void Init(GameId gameId, Action onClose)
        {
            _gameId = gameId;
            _onClose = onClose;
            _content = BuildContent(gameId);
            _stepIndex = 0;
            _animTime = 0f;

            // Modal backdrop absorbs clicks so underlying board cannot be tapped
            UIFactory.CreatePanel(transform, "Backdrop", new Color32(8, 10, 16, 226), stretch: true, raycast: true);

            _modalCard = UIFactory.CreatePanel(transform, "ModalCard", UIFactory.Panel, stretch: false, raycast: false);
            _modalCard.anchorMin = new Vector2(0.5f, 0.5f);
            _modalCard.anchorMax = new Vector2(0.5f, 0.5f);
            _modalCard.pivot = new Vector2(0.5f, 0.5f);
            ApplyResponsiveModalSize(force: true);

            var vbox = UIFactory.CreateVBox(_modalCard, "TutVBox", 12f, 24);
            UIFactory.Stretch(vbox);

            // Step Progress Pills (1. 도식 | 2. 애니메이션 | 3. 조작·전략)
            var pillRow = UIFactory.CreateHBox(vbox, "StepPills", 10f, 44f);
            string[] pillLabels = { "1. 구조 도식", "2. 움직이는 규칙", "3. 조작 · 필승 팁" };
            _pillImgs = new Image[3];
            _pillTexts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                int captured = i;
                var btn = UIFactory.CreateButton(pillRow, pillLabels[i], UIFactory.PanelLight, UIFactory.TextMuted, () =>
                {
                    _stepIndex = captured;
                    _animTime = 0f;
                    ApplyStepState();
                }, 19, 44f);
                _pillImgs[i] = btn.GetComponent<Image>();
                _pillTexts[i] = btn.GetComponentInChildren<Text>();
            }

            _badgeText = UIFactory.CreateText(vbox, "", 20, UIFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true);
            UIFactory.SetLayoutHeight(_badgeText, 30f);

            _titleText = UIFactory.CreateText(vbox, "", 30, UIFactory.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true);
            UIFactory.SetLayoutHeight(_titleText, 44f);

            // Shared Stage Host (fills remaining modal space cleanly)
            var stageHost = UIFactory.CreatePanel(vbox, "StageHost", UIFactory.BgDark, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(stageHost, preferred: 960f, min: 480f, flexible: 1f);

            BuildDiagramPage(stageHost);
            BuildAnimPage(stageHost);
            BuildControlPage(stageHost);

            // Footer Navigation Row (built ONCE, instant click response)
            var navRow = UIFactory.CreateHBox(vbox, "NavRow", 14f, 82f);
            var prevBtn = UIFactory.CreateButton(navRow, "건너뛰기", UIFactory.PanelLight, UIFactory.TextMuted, OnPrevClicked, 23, 82f);
            _prevBtnText = prevBtn.GetComponentInChildren<Text>();

            var nextBtn = UIFactory.CreateButton(navRow, "다음 단계 →", UIFactory.Gold, UIFactory.TextDark, OnNextClicked, 25, 82f);
            _nextBtnImg = nextBtn.GetComponent<Image>();
            _nextBtnText = nextBtn.GetComponentInChildren<Text>();

            ApplyStepState();
        }

        private void ApplyResponsiveModalSize(bool force)
        {
            if (_modalCard == null) return;
            if (!force && Screen.width == _lastW && Screen.height == _lastH) return;
            _lastW = Screen.width;
            _lastH = Screen.height;

            var safe = Screen.safeArea;
            var frame = ResponsiveLayoutMath.ComputeContentFrame(Screen.width, Screen.height, safe.x, safe.y, safe.width, safe.height);
            var m = ResponsiveLayoutMath.ComputeModalRect(frame, maxModalWidth: 960f, maxModalHeight: 1520f, widthRatio: 0.92f, heightRatio: 0.86f);
            _modalCard.sizeDelta = new Vector2(m.Width, m.Height);
            _modalCard.anchoredPosition = Vector2.zero;
        }

        private void BuildDiagramPage(Transform parent)
        {
            var page = UIFactory.CreateVBox(parent, "DiagramPage", 14f, 16);
            UIFactory.Stretch(page);
            _diagramPage = page.gameObject;

            // High-res Diagram PNG Container
            var imgBox = UIFactory.CreatePanel(page, "DiagramBox", UIFactory.Panel, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(imgBox, preferred: 520f, min: 300f, flexible: 1f);

            var inset = new GameObject("DiagramInset", typeof(RectTransform));
            inset.transform.SetParent(imgBox, false);
            UIFactory.Stretch(inset.GetComponent<RectTransform>(), 10, 10);

            var tex = Resources.Load<Texture2D>("Tutorials/" + _gameId);
            if (tex != null)
            {
                var rawGo = new GameObject("DiagramRawImage", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
                rawGo.transform.SetParent(inset.transform, false);
                UIFactory.Stretch(rawGo.GetComponent<RectTransform>());
                var raw = rawGo.GetComponent<RawImage>();
                raw.texture = tex;
                raw.raycastTarget = false;
                var arf = rawGo.GetComponent<AspectRatioFitter>();
                arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                arf.aspectRatio = tex.height > 0 ? (float)tex.width / tex.height : 1.68f;
            }
            else
            {
                var fallback = UIFactory.CreateText(inset.transform, _content.DiagramSubtitle, 24, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIFactory.Stretch(fallback.rectTransform, 16, 16);
            }

            var capBox = UIFactory.CreatePanel(page, "DiagramCaptionBox", UIFactory.PanelLight, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(capBox, 210f);
            var ct = UIFactory.CreateText(capBox, _content.DiagramBullets, 22, UIFactory.TextMain, TextAnchor.MiddleLeft, FontStyle.Normal, bestFit: true);
            UIFactory.Stretch(ct.rectTransform, 20, 14);
        }

        private void BuildAnimPage(Transform parent)
        {
            var page = UIFactory.CreateVBox(parent, "AnimPage", 12f, 16);
            UIFactory.Stretch(page);
            _animPage = page.gameObject;

            var capBar = UIFactory.CreatePanel(page, "AnimCaptionBar", UIFactory.PanelLight, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(capBar, 66f);
            _animCaption = UIFactory.CreateText(capBar, _content.AnimTitle, 22, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(_animCaption.rectTransform, 16, 6);

            var stage = UIFactory.CreatePanel(page, "AnimStage", UIFactory.Panel, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(stage, preferred: 580f, min: 360f, flexible: 1f);

            switch (_gameId)
            {
                case GameId.WallGo2: BuildWallGo2Anim(stage); break;
                case GameId.EquationTrafficLight: BuildEquationAnim(stage); break;
                case GameId.PointGomoku: BuildPointGomokuAnim(stage); break;
                case GameId.Gradation: BuildGradationAnim(stage); break;
                default: BuildSniperHoldemAnim(stage); break;
            }

            // Playback loop progress bar
            var barBg = UIFactory.CreatePanel(page, "AnimProgBg", UIFactory.PanelLight, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(barBg, 14f);
            var fill = UIFactory.CreatePanel(barBg, "AnimProgFill", UIFactory.Emerald, stretch: false, raycast: false);
            fill.anchorMin = new Vector2(0, 0);
            fill.anchorMax = new Vector2(0, 1);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            _animProgressFill = fill.GetComponent<Image>();
        }

        private void BuildControlPage(Transform parent)
        {
            var page = UIFactory.CreateVBox(parent, "ControlPage", 14f, 18);
            UIFactory.Stretch(page);
            _controlPage = page.gameObject;

            Color[] badgeCols = { UIFactory.Blue, UIFactory.Gold, UIFactory.Emerald };
            for (int i = 0; i < _content.ControlSteps.Length; i++)
            {
                var card = UIFactory.CreatePanel(page, $"StepCard_{i}", UIFactory.Panel, stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(card, preferred: 144f, min: 112f, flexible: 1f);

                var badge = UIFactory.CreatePanel(card, "Badge", badgeCols[i % badgeCols.Length], stretch: false, raycast: false);
                badge.anchorMin = new Vector2(0, 0);
                badge.anchorMax = new Vector2(0, 1);
                badge.pivot = new Vector2(0, 0.5f);
                badge.sizeDelta = new Vector2(88, 0);
                var numTxt = UIFactory.CreateText(badge, $"STEP\n{i + 1}", 22,
                    i == 0 ? UIFactory.TextMain : UIFactory.TextDark, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
                UIFactory.Stretch(numTxt.rectTransform, 4, 4);

                var desc = UIFactory.CreateText(card, _content.ControlSteps[i], 22, UIFactory.TextMain, TextAnchor.MiddleLeft, FontStyle.Normal, bestFit: true);
                desc.rectTransform.anchorMin = Vector2.zero;
                desc.rectTransform.anchorMax = Vector2.one;
                desc.rectTransform.offsetMin = new Vector2(106, 10);
                desc.rectTransform.offsetMax = new Vector2(-18, -10);
            }

            var tipBox = UIFactory.CreatePanel(page, "ProTipBox", new Color32(46, 36, 16, 255), stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(tipBox, 140f);
            var tipTxt = UIFactory.CreateText(tipBox, "★ 필승 전략: " + _content.ProTip, 22, UIFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(tipTxt.rectTransform, 22, 14);
        }

        // ==================== PER-GAME 60FPS ANIMATION BUILDERS ====================

        private void BuildWallGo2Anim(Transform stage)
        {
            var sq = CreateAnimSquare(stage, 0.86f);
            int n = 5;
            _wgGridImgs = new Image[n, n];
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var cell = UIFactory.CreatePanel(sq, $"WGC_{r}_{c}", UIFactory.PanelLight, stretch: false, raycast: false);
                    var a = ResponsiveLayoutMath.ComputeGridCellAnchors(r, c, n, 0.05f);
                    UIFactory.SetNormalizedAnchors(cell, a.MinX, a.MinY, a.MaxX, a.MaxY);
                    _wgGridImgs[r, c] = cell.GetComponent<Image>();
                }
            }

            // Animated Gold Wall between (1,3) and (1,4)
            var wallRt = UIFactory.CreatePanel(sq, "AnimWall", UIFactory.Gold, stretch: false, raycast: false);
            var wa = ResponsiveLayoutMath.ComputeVerticalWallAnchors(1, 3, n, 0.024f);
            UIFactory.SetNormalizedAnchors(wallRt, wa.MinX, wa.MinY, wa.MaxX, wa.MaxY);
            _wgWallImg = wallRt.GetComponent<Image>();

            // Animated Blue Square Piece
            _wgBluePiece = UIFactory.CreatePanel(sq, "BlueSquare", UIFactory.Blue, stretch: false, raycast: false);
            var bt = UIFactory.CreateText(_wgBluePiece, "■\n직진", 20, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(bt.rectTransform, 4, 4);

            // Animated Green Circle Piece
            _wgGreenPiece = UIFactory.CreatePanel(sq, "GreenCircle", UIFactory.Emerald, stretch: false, raycast: false);
            var gt = UIFactory.CreateText(_wgGreenPiece, "●\n꺾기", 20, UIFactory.TextDark, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(gt.rectTransform, 4, 4);
        }

        private void BuildEquationAnim(Transform stage)
        {
            var vbox = UIFactory.CreateVBox(stage, "EqAnimV", 22f, 24);
            UIFactory.Stretch(vbox);

            var legend = UIFactory.CreateHBox(vbox, "Legend", 12f, 54f);
            CreateLegendChip(legend, "초록 = 위치 일치", new Color32(28, 132, 74, 255));
            CreateLegendChip(legend, "노랑 = 위치 다름", new Color32(174, 126, 22, 255));
            CreateLegendChip(legend, "빨강 = 정답에 없음", new Color32(132, 36, 46, 255));

            var tileRow = UIFactory.CreateHBox(vbox, "AnimTiles", 8f, 124f);
            _eqTiles = new Image[9];
            _eqTileTexts = new Text[9];
            for (int i = 0; i < 9; i++)
            {
                var tile = UIFactory.CreatePanel(tileRow, $"AT_{i}", UIFactory.PanelLight, stretch: false, raycast: false);
                var txt = UIFactory.CreateText(tile, "", 40, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
                UIFactory.Stretch(txt.rectTransform, 2, 2);
                _eqTiles[i] = tile.GetComponent<Image>();
                _eqTileTexts[i] = txt;
            }

            var note = UIFactory.CreateText(vbox,
                "1턴: '12345+-*=' 처럼 문법이 틀려도 9칸만 채우면 제출 가능!\n2턴: 단서를 조합해 참인 9칸 등식 '2^5-16=16'을 완성하면 승리!",
                22, UIFactory.TextMuted, TextAnchor.MiddleCenter, FontStyle.Normal, bestFit: true);
            UIFactory.SetLayoutHeight(note, preferred: 140f, min: 90f, flexible: 1f);
        }

        private void BuildPointGomokuAnim(Transform stage)
        {
            var vbox = UIFactory.CreateVBox(stage, "GmAnimV", 12f, 16);
            UIFactory.Stretch(vbox);

            var boardHost = UIFactory.CreatePanel(vbox, "GmMiniHost", UIFactory.BgDark, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(boardHost, preferred: 340f, min: 220f, flexible: 1f);
            var sq = CreateAnimSquare(boardHost, 0.92f);

            int n = 5;
            _gmGridImgs = new Image[n, n];
            _gmGridTexts = new Text[n, n];
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var cell = UIFactory.CreatePanel(sq, $"GM_{r}_{c}", new Color32(76, 62, 44, 255), stretch: false, raycast: false);
                    var a = ResponsiveLayoutMath.ComputeGridCellAnchors(r, c, n, 0.05f);
                    UIFactory.SetNormalizedAnchors(cell, a.MinX, a.MinY, a.MaxX, a.MaxY);
                    var lbl = UIFactory.CreateText(cell, "", 22, UIFactory.TextDark, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
                    UIFactory.Stretch(lbl.rectTransform, 2, 2);
                    _gmGridImgs[r, c] = cell.GetComponent<Image>();
                    _gmGridTexts[r, c] = lbl;
                }
            }

            var bidRow = UIFactory.CreateHBox(vbox, "GmBidRow", 14f, 76f);
            _gmBidP1 = UIFactory.CreatePanel(bidRow, "BidP1", UIFactory.Blue, stretch: false, raycast: false);
            var b1t = UIFactory.CreateText(_gmBidP1, "선공 P1 배팅: 6pt", 22, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(b1t.rectTransform, 8, 4);

            _gmBidP2 = UIFactory.CreatePanel(bidRow, "BidP2", UIFactory.Crimson, stretch: false, raycast: false);
            var b2t = UIFactory.CreateText(_gmBidP2, "후공 P2 배팅: 6pt", 22, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(b2t.rectTransform, 8, 4);

            var banBox = UIFactory.CreatePanel(vbox, "GmBannerBox", UIFactory.PanelLight, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(banBox, 56f);
            _gmBanner = UIFactory.CreateText(banBox, "", 22, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(_gmBanner.rectTransform, 10, 4);
        }

        private void BuildGradationAnim(Transform stage)
        {
            var vbox = UIFactory.CreateVBox(stage, "GrAnimV", 14f, 18);
            UIFactory.Stretch(vbox);

            // Top 7-cup symmetric shade strip
            Color[] shades =
            {
                new Color32(24, 26, 36, 255), new Color32(72, 78, 94, 255), new Color32(138, 146, 164, 255),
                new Color32(236, 240, 248, 255),
                new Color32(138, 146, 164, 255), new Color32(72, 78, 94, 255), new Color32(24, 26, 36, 255)
            };
            var strip = UIFactory.CreateHBox(vbox, "ShadeStrip", 8f, 92f);
            for (int i = 0; i < 7; i++)
            {
                var cup = UIFactory.CreatePanel(strip, $"SC_{i}", shades[i], stretch: false, raycast: false);
                var ct = UIFactory.CreateText(cup, i == 3 ? "4번\n흰색" : $"{i + 1}번", 18,
                    i == 3 ? UIFactory.TextDark : UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
                UIFactory.Stretch(ct.rectTransform, 4, 4);
            }

            // Center Duel Arena
            var duelRow = UIFactory.CreateHBox(vbox, "DuelRow", 24f, 210f);
            _grBlackCup = UIFactory.CreatePanel(duelRow, "MyBlackCup", new Color32(24, 26, 36, 255), stretch: false, raycast: false);
            _grBlackText = UIFactory.CreateText(_grBlackCup, "선공: 검정 통\n(?)", 26, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(_grBlackText.rectTransform, 12, 12);

            _grOppCup = UIFactory.CreatePanel(duelRow, "OppCup", new Color32(72, 78, 94, 255), stretch: false, raycast: false);
            _grOppText = UIFactory.CreateText(_grOppCup, "후공 대응 대기...", 26, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(_grOppText.rectTransform, 12, 12);

            var resBox = UIFactory.CreatePanel(vbox, "GrResBox", UIFactory.PanelLight, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(resBox, preferred: 96f, min: 72f, flexible: 1f);
            _grResultBanner = UIFactory.CreateText(resBox, "", 22, UIFactory.Emerald, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(_grResultBanner.rectTransform, 14, 8);
        }

        private void BuildSniperHoldemAnim(Transform stage)
        {
            var vbox = UIFactory.CreateVBox(stage, "ShAnimV", 14f, 18);
            UIFactory.Stretch(vbox);

            // Community Cards
            var cRow = UIFactory.CreateHBox(vbox, "ShComm", 14f, 106f);
            foreach (string v in new[] { "7", "7", "8", "9" })
            {
                var c = UIFactory.CreatePanel(cRow, "C_" + v, new Color32(240, 244, 250, 255), stretch: false, raycast: false);
                var t = UIFactory.CreateText(c, v, 40, UIFactory.TextDark, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
                UIFactory.Stretch(t.rectTransform, 4, 4);
            }

            // Player A vs Player B Showdown Stage
            var duelHost = UIFactory.CreatePanel(vbox, "ShDuelHost", UIFactory.BgDark, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(duelHost, preferred: 220f, min: 170f, flexible: 1f);

            var aRt = UIFactory.CreatePanel(duelHost, "PlayerA", UIFactory.PanelLight, stretch: false, raycast: false);
            UIFactory.SetNormalizedAnchors(aRt, 0.03f, 0.12f, 0.47f, 0.88f);
            _shCardA = aRt.GetComponent<Image>();
            _shTextA = UIFactory.CreateText(aRt, "플레이어 A\n7 트리플 (1등 패)", 23, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(_shTextA.rectTransform, 10, 10);

            var bRt = UIFactory.CreatePanel(duelHost, "PlayerB", UIFactory.PanelLight, stretch: false, raycast: false);
            UIFactory.SetNormalizedAnchors(bRt, 0.53f, 0.12f, 0.97f, 0.88f);
            _shCardB = bRt.GetComponent<Image>();
            _shTextB = UIFactory.CreateText(bRt, "플레이어 B\n8 투페어 (2등 패)", 23, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(_shTextB.rectTransform, 10, 10);

            // Animated Crimson Crosshair Overlay
            _shCrosshair = UIFactory.CreatePanel(duelHost, "Crosshair", new Color32(224, 52, 72, 230), stretch: false, raycast: false);
            var cht = UIFactory.CreateText(_shCrosshair, "저격: 7 트리플!", 22, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(cht.rectTransform, 6, 4);

            var resBox = UIFactory.CreatePanel(vbox, "ShResBox", UIFactory.PanelLight, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(resBox, 76f);
            _shResultBanner = UIFactory.CreateText(resBox, "", 22, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(_shResultBanner.rectTransform, 12, 6);
        }

        private static RectTransform CreateAnimSquare(Transform parent, float fillRatio)
        {
            var holder = new GameObject("SquareHolder", typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            float pad = (1f - fillRatio) * 0.5f;
            UIFactory.SetNormalizedAnchors(holder.GetComponent<RectTransform>(), pad, pad, 1f - pad, 1f - pad);

            var sq = UIFactory.CreatePanel(holder.transform, "AnimSquare", UIFactory.BgDark, stretch: true, raycast: false);
            var arf = sq.gameObject.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 1f;
            return sq;
        }

        private static void CreateLegendChip(Transform parent, string label, Color bg)
        {
            var p = UIFactory.CreatePanel(parent, "Chip_" + label, bg, stretch: false, raycast: false);
            var t = UIFactory.CreateText(p, label, 18, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.Stretch(t.rectTransform, 6, 4);
        }

        // ==================== 60FPS ANIMATION LOOP ====================

        private void Update()
        {
            ApplyResponsiveModalSize(force: false);

            if (_stepIndex != 1) return;

            const float cycle = 6.0f;
            _animTime = (_animTime + Time.unscaledDeltaTime) % cycle;

            if (_animProgressFill != null)
                _animProgressFill.rectTransform.anchorMax = new Vector2(_animTime / cycle, 1f);

            switch (_gameId)
            {
                case GameId.WallGo2: AnimateWallGo2(_animTime); break;
                case GameId.EquationTrafficLight: AnimateEquation(_animTime); break;
                case GameId.PointGomoku: AnimatePointGomoku(_animTime); break;
                case GameId.Gradation: AnimateGradation(_animTime); break;
                default: AnimateSniperHoldem(_animTime); break;
            }
        }

        private static void SetPieceAtGridPos(RectTransform rt, float row, float col, int gridSize)
        {
            float step = 1f / gridSize;
            float inset = step * 0.08f;
            float minX = col * step + inset;
            float maxX = (col + 1f) * step - inset;
            float maxY = 1f - row * step - inset;
            float minY = 1f - (row + 1f) * step + inset;
            UIFactory.SetNormalizedAnchors(rt, minX, minY, maxX, maxY);
        }

        private void AnimateWallGo2(float t)
        {
            if (_wgBluePiece == null) return;
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 5; c++)
                    _wgGridImgs[r, c].color = UIFactory.PanelLight;

            if (t < 1.8f)
            {
                float p = Mathf.SmoothStep(0f, 1f, t / 1.5f);
                SetPieceAtGridPos(_wgBluePiece, 1f, Mathf.Lerp(1f, 3f, p), 5);
                SetPieceAtGridPos(_wgGreenPiece, 3f, 1f, 5);
                _wgWallImg.color = new Color(1, 1, 1, 0f);
                _animCaption.text = "① ■ 사각 말: 상하좌우 한 방향으로 1~2칸 직진 (꺾기 불가)";
            }
            else if (t < 3.1f)
            {
                SetPieceAtGridPos(_wgBluePiece, 1f, 3f, 5);
                SetPieceAtGridPos(_wgGreenPiece, 3f, 1f, 5);
                float alpha = Mathf.SmoothStep(0f, 1f, (t - 1.8f) / 0.5f);
                _wgWallImg.color = new Color(UIFactory.Gold.r, UIFactory.Gold.g, UIFactory.Gold.b, alpha);
                _animCaption.text = "② 이동 직후 내 말 주변 상하좌우 중 1곳에 황금 벽 설치!";
            }
            else if (t < 4.9f)
            {
                SetPieceAtGridPos(_wgBluePiece, 1f, 3f, 5);
                _wgWallImg.color = UIFactory.Gold;
                float u = Mathf.Clamp01((t - 3.1f) / 1.4f);
                if (u < 0.5f)
                    SetPieceAtGridPos(_wgGreenPiece, Mathf.Lerp(3f, 4f, u * 2f), 1f, 5);
                else
                    SetPieceAtGridPos(_wgGreenPiece, 4f, Mathf.Lerp(1f, 2f, (u - 0.5f) * 2f), 5);
                _animCaption.text = "③ ● 원형 말: 1칸 이동 후 90° 꺾어 1칸 이동! (직진 2칸 불가)";
            }
            else
            {
                SetPieceAtGridPos(_wgBluePiece, 1f, 3f, 5);
                SetPieceAtGridPos(_wgGreenPiece, 4f, 2f, 5);
                _wgWallImg.color = UIFactory.Gold;
                for (int r = 0; r <= 2; r++)
                    for (int c = 0; c <= 3; c++)
                        _wgGridImgs[r, c].color = new Color32(34, 62, 108, 255);
                _animCaption.text = "④ 말이 완전히 분리되면 내 말이 속한 독립 영토 칸 수로 승리!";
            }
        }

        private void AnimateEquation(float t)
        {
            if (_eqTiles == null) return;
            Color green = new Color32(28, 132, 74, 255);
            Color yellow = new Color32(174, 126, 22, 255);
            Color red = new Color32(132, 36, 46, 255);

            if (t < 3.0f)
            {
                string guess = "12345+-*=";
                Color[] cols = { yellow, yellow, red, red, yellow, red, yellow, red, yellow };
                float reveal = t / 0.22f;
                for (int i = 0; i < 9; i++)
                {
                    _eqTileTexts[i].text = guess[i].ToString();
                    _eqTiles[i].color = i < reveal ? cols[i] : UIFactory.PanelLight;
                }
                _animCaption.text = "① 추측은 문법 자유! '12345+-*=' 로 정답 문자 구성을 빠르게 스캔!";
            }
            else
            {
                string sol = "2^5-16=16";
                float reveal = (t - 3.0f) / 0.22f;
                for (int i = 0; i < 9; i++)
                {
                    _eqTileTexts[i].text = sol[i].ToString();
                    _eqTiles[i].color = i < reveal ? green : UIFactory.PanelLight;
                }
                _animCaption.text = "② 9칸 모두 초록색(2^5-16=16)을 먼저 맞히는 쪽이 즉시 승리!";
            }
        }

        private void AnimatePointGomoku(float t)
        {
            if (_gmGridImgs == null) return;
            Color empty = new Color32(76, 62, 44, 255);
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 5; c++)
                {
                    _gmGridImgs[r, c].color = empty;
                    _gmGridTexts[r, c].text = "";
                }

            // Pre-existing stones for context
            _gmGridImgs[1, 2].color = UIFactory.Blue; _gmGridTexts[1, 2].text = "●"; _gmGridTexts[1, 2].color = UIFactory.TextMain;
            _gmGridImgs[3, 2].color = UIFactory.Crimson; _gmGridTexts[3, 2].text = "○"; _gmGridTexts[3, 2].color = UIFactory.TextMain;

            if (t < 1.9f)
            {
                int lit = Mathf.Clamp(Mathf.FloorToInt(t / 0.55f) + 1, 1, 3);
                for (int i = 0; i < lit; i++)
                {
                    _gmGridImgs[2, 1 + i].color = UIFactory.Gold;
                    _gmGridTexts[2, 1 + i].text = $"P{i + 1}";
                    _gmGridTexts[2, 1 + i].color = UIFactory.TextDark;
                }
                _gmBanner.text = "선공(파랑)이 가로 연속 3개 교차점(P1·P2·P3)을 지정!";
                _animCaption.text = "① 선공이 가로·세로·대각선 연속 빈 3점을 지정합니다.";
            }
            else if (t < 3.7f)
            {
                for (int i = 0; i < 3; i++)
                {
                    _gmGridImgs[2, 1 + i].color = UIFactory.Gold;
                    _gmGridTexts[2, 1 + i].text = $"P{i + 1}";
                    _gmGridTexts[2, 1 + i].color = UIFactory.TextDark;
                }
                float pulse = 0.85f + 0.15f * Mathf.PingPong(t * 4f, 1f);
                _gmBidP1.localScale = Vector3.one * pulse;
                _gmBidP2.localScale = Vector3.one * pulse;
                _gmBanner.text = "P2 교차점 동시 개봉: 선공 6pt  VS  후공 6pt (동점!!)";
                _animCaption.text = "② 양측이 세 점에 포인트를 비밀 배팅 → P2에서 6pt 동점 발생!";
            }
            else
            {
                _gmBidP1.localScale = Vector3.one;
                _gmBidP2.localScale = Vector3.one;
                _gmGridImgs[2, 1].color = UIFactory.Blue; _gmGridTexts[2, 1].text = "●"; _gmGridTexts[2, 1].color = UIFactory.TextMain;
                _gmGridImgs[2, 2].color = UIFactory.Crimson; _gmGridTexts[2, 2].text = "○"; _gmGridTexts[2, 2].color = UIFactory.TextMain;
                _gmGridImgs[2, 3].color = UIFactory.Blue; _gmGridTexts[2, 3].text = "●"; _gmGridTexts[2, 3].color = UIFactory.TextMain;
                _gmBanner.text = "동점 = 3점을 고르지 않은 비선택자(후공 P2 빨강) 착수!";
                _animCaption.text = "③ 핵심 함정: 동점 시 비선택자가 돌을 차지합니다! (정확히 5목 승리)";
            }
        }

        private void AnimateGradation(float t)
        {
            if (_grBlackCup == null) return;
            if (t < 2.0f)
            {
                _grBlackText.text = "선공 제출:\n검정 통 [ ? ]\n(1번? 아니면 7번?)";
                _grOppText.text = "후공 고민 중...\n'7번 최강패인가?!'";
                _grResultBanner.text = "검정 통은 1번(최약)과 7번(최강)의 겉 색상이 완전히 같습니다!";
                _animCaption.text = "① 선공이 검정 통을 제출 (후공은 겉 색상만 확인 가능!)";
            }
            else if (t < 3.8f)
            {
                _grBlackText.text = "선공 제출:\n검정 통 [ ? ]";
                _grOppText.text = "후공 대응:\n6번 진회색 통\n(강한 패 [7] 소모!)";
                _grResultBanner.text = "후공이 검정 통을 7번으로 오해해 자신의 강패 6번을 투입!";
                _animCaption.text = "② 후공이 겉 색상만 보고 대응 통을 선택합니다.";
            }
            else
            {
                _grBlackText.text = "뚜껑 개봉!\n1번 검정 = [ 0 ]";
                _grOppText.text = "뚜껑 개봉!\n6번 진회 = [ 7 ]";
                _grResultBanner.text = "미끼 작전 대성공! [0]을 내주고 상대의 핵심 [7]을 소모시켰습니다!";
                _animCaption.text = "③ 양측 동시 개봉! 큰 숫자가 +1점, 합계 30 제한으로 남은 패 역산!";
            }
        }

        private void AnimateSniperHoldem(float t)
        {
            if (_shCrosshair == null) return;
            if (t < 2.0f)
            {
                _shCardA.color = new Color32(30, 96, 62, 255);
                _shTextA.text = "플레이어 A\n7 트리플\n(현재 최강 1등 패!)";
                _shCardB.color = UIFactory.PanelLight;
                _shTextB.text = "플레이어 B\n8 투페어\n(2등 패)";
                UIFactory.SetNormalizedAnchors(_shCrosshair, 0.34f, 0.80f, 0.66f, 0.98f);
                _shResultBanner.text = "공유 카드 4장 공개 완료 → 쇼다운 직전 '족보 저격' 시작!";
                _animCaption.text = "① 쇼다운 직전, 7 트리플(A)이 8 투페어(B)를 앞서는 상황!";
            }
            else if (t < 3.8f)
            {
                float p = Mathf.SmoothStep(0f, 1f, (t - 2.0f) / 1.0f);
                float minX = Mathf.Lerp(0.34f, 0.08f, p);
                float minY = Mathf.Lerp(0.80f, 0.36f, p);
                UIFactory.SetNormalizedAnchors(_shCrosshair, minX, minY, minX + 0.34f, minY + 0.24f);
                _shResultBanner.text = "플레이어 B 선언: '7 트리플' 저격!!";
                _animCaption.text = "② 2등 패를 든 B가 상대의 '7 트리플'을 정확히 저격 선언!";
            }
            else
            {
                UIFactory.SetNormalizedAnchors(_shCrosshair, 0.08f, 0.36f, 0.42f, 0.60f);
                _shCardA.color = new Color32(72, 24, 30, 255);
                _shTextA.text = "플레이어 A\n✕ 저격 피격!\n(죽은 패 — 최하위)";
                _shCardB.color = new Color32(138, 108, 32, 255);
                _shTextB.text = "플레이어 B\n★ 8 투페어 생존!\n팟 전체 획득!";
                _shResultBanner.text = "저격 성공! 1등 패가 무효화되어 2등 패 B가 역전 승리합니다!";
                _animCaption.text = "③ 저격 적중 시 포카드도 죽은 패! 75칩 달성 시 즉시 생존 이탈!";
            }
        }

        // ==================== STEP SWITCHING (0ms IN-PLACE) ====================

        private void ApplyStepState()
        {
            _diagramPage.SetActive(_stepIndex == 0);
            _animPage.SetActive(_stepIndex == 1);
            _controlPage.SetActive(_stepIndex == 2);

            for (int i = 0; i < 3; i++)
            {
                bool active = i == _stepIndex;
                _pillImgs[i].color = active ? UIFactory.Gold : UIFactory.PanelLight;
                _pillTexts[i].color = active ? UIFactory.TextDark : UIFactory.TextMuted;
            }

            if (_stepIndex == 0)
            {
                _badgeText.text = $"{_content.GameName}  ·  STEP 1 / 3  (시각 도식)";
                _titleText.text = _content.DiagramSubtitle;
            }
            else if (_stepIndex == 1)
            {
                _badgeText.text = $"{_content.GameName}  ·  STEP 2 / 3  (실시간 규칙 애니메이션)";
                _titleText.text = _content.AnimTitle;
            }
            else
            {
                _badgeText.text = $"{_content.GameName}  ·  STEP 3 / 3  (조작법 & 필승 전략)";
                _titleText.text = "터치 조작법과 핵심 승리 포인트";
            }

            _prevBtnText.text = _stepIndex == 0 ? "건너뛰기" : "← 이전 단계";
            bool isLast = _stepIndex == 2;
            _nextBtnImg.color = isLast ? UIFactory.Emerald : UIFactory.Gold;
            _nextBtnText.text = isLast ? "규칙 이해 완료 · 바로 시작!" : "다음 단계 →";
        }

        private void OnPrevClicked()
        {
            if (_stepIndex == 0) CloseModal();
            else
            {
                _stepIndex--;
                _animTime = 0f;
                ApplyStepState();
            }
        }

        private void OnNextClicked()
        {
            if (_stepIndex >= 2) CloseModal();
            else
            {
                _stepIndex++;
                _animTime = 0f;
                ApplyStepState();
            }
        }

        private void CloseModal()
        {
            _onClose?.Invoke();
            Destroy(gameObject);
        }

        private static TutContent BuildContent(GameId gameId)
        {
            switch (gameId)
            {
                case GameId.WallGo2:
                    return new TutContent
                    {
                        GameName = "벽바둑 2 (Wall Go 2)",
                        DiagramSubtitle = "7×7 보드에서 벽을 세워 가장 넓은 독립 영토를 차지하라!",
                        DiagramBullets = "• 매 턴 [말 이동] → [인접 1칸 벽 설치]를 번갈아 진행합니다.\n• ■ 사각 말 = 상하좌우 1~2칸 직진  |  ● 원형 말 = 1칸 또는 1칸 후 90° 꺾기\n• 제자리(0칸) 이동은 금지되며, 모든 말이 분리되면 내 영토 총 칸 수로 승리!",
                        AnimTitle = "사각(직진) vs 원형(꺾기) 이동과 벽 설치 시연",
                        ControlSteps = new[]
                        {
                            "내 차례에 파란/빨간 내 말(■ 또는 ●)을 터치하면 초록색 이동 가능 칸이 표시됩니다.",
                            "초록색 칸 중 1곳을 터치해 이동을 완료하세요. (3인전은 벽 부수기 스킬 1회 사용 가능)",
                            "하단 [▲ 위 / ▶ 오른쪽 / ▼ 아래 / ◀ 왼쪽 벽] 버튼을 눌러 벽을 설치하면 턴이 종료됩니다!"
                        },
                        ProTip = "상대 사각 말(■) 앞에 ㄱ자 벽을 먼저 세우면 코너에 가둬 대영토를 선점할 수 있습니다."
                    };

                case GameId.EquationTrafficLight:
                    return new TutContent
                    {
                        GameName = "수식 신호등 (Equation Traffic Light)",
                        DiagramSubtitle = "상대의 9칸 비밀 등식을 초록·노랑·빨강 힌트로 먼저 해독하라!",
                        DiagramBullets = "• 양측이 9칸짜리 참인 등식(예: 2^5-16=16)을 비밀로 설정합니다.\n• 연산 우선순위: 거듭제곱(^) → 곱셈/나눗셈(* /) → 덧셈/뺄셈(+ -)\n• ★ 핵심: 정답은 참인 등식이어야 하지만, 추측은 문법이 틀려도 9칸만 채우면 제출 가능!",
                        AnimTitle = "자유 문법 스캔 → 9칸 올-그린(All Green) 해독 시연",
                        ControlSteps = new[]
                        {
                            "준비 단계: 하단 키패드로 9칸 참인 등식을 입력하거나 [랜덤 자동 입력] 버튼으로 시작하세요.",
                            "추측 단계: 1턴에 '123456789' 같은 탐색 문자열을 제출해 초록/노랑/빨강 피드백을 수집하세요.",
                            "단서를 조합해 9칸 모두 초록색이 되는 정확한 등식을 먼저 제출하면 즉시 승리합니다!"
                        },
                        ProTip = "1턴 '123456789', 2턴 '0+-*/=^12'로 스캔하면 단 2턴 만에 정답 문자 구성을 100% 파악합니다!"
                    };

                case GameId.PointGomoku:
                    return new TutContent
                    {
                        GameName = "포인트 오목 (Point Gomoku)",
                        DiagramSubtitle = "연속 3점에 10pt를 비밀 배팅해 정확히 5목을 완성하라!",
                        DiagramBullets = "• 매 라운드 선공이 가로·세로·대각선 연속 빈 3점(P1·P2·P3)을 지정합니다.\n• 양측이 각 점에 최소 1pt 이상 비밀 배팅 → 높은 쪽이 착수! (남은 포인트 절반 이월)\n• ★ 핵심: 동점이면 3점을 고르지 않은 '비선택자'가 착수하며, 정확히 5목만 승리(6목 불가)!",
                        AnimTitle = "연속 3점 지정 → 6pt 동점 → 비선택자 착수 시연",
                        ControlSteps = new[]
                        {
                            "선공 차례: 15×15 오목판에서 가로·세로·대각선으로 연속된 빈 칸 3곳을 터치 후 [확정]!",
                            "배팅 단계: 하단 P1/P2/P3 슬롯의 - / + 버튼으로 포인트를 분배하고 [비밀 배팅 제출]을 누르세요.",
                            "결과가 즉시 반영되며, 남은 포인트의 절반(버림)이 다음 라운드 기본 10pt에 이월됩니다!"
                        },
                        ProTip = "선공일 때는 급소 1곳보다 '2개 급소가 동시에 걸린 3점'을 지정해야 동점 패널티를 극복할 수 있습니다."
                    };

                case GameId.Gradation:
                    return new TutContent
                    {
                        GameName = "그라데이션 (Gradation)",
                        DiagramSubtitle = "대칭 명도 7통(검·진회·연회·흰)으로 펼치는 7라운드 심리전!",
                        DiagramBullets = "• 1~7번 통에 숫자(0~9, 각 최대 2개)를 오름차순(1≤2≤…≤7) · 총합 30 이하로 배치합니다.\n• 대칭 색상 함정: 1번=7번(검정) / 2번=6번(진회) / 3번=5번(연회) / 4번(유일한 흰색)\n• 후공은 선공 통의 '겉 색상'만 보고 대응 통을 고른 뒤 동시 개봉 → 큰 숫자가 +1점!",
                        AnimTitle = "검정 통(1번 vs 7번) 대칭 색상 미끼 심리전 시연",
                        ControlSteps = new[]
                        {
                            "준비 단계: 7개 통의 +/- 버튼으로 합계 30 이하 오름차순 배치를 맞추거나 [추천 배치]를 누르세요.",
                            "선공 차례: 상대에게 겉 색상만 공개되므로, 검정 통(1번·7번)으로 상대의 판단을 흔드세요.",
                            "후공 차례: 공개된 색상과 이전 개봉 숫자를 30에서 빼가며 역산해 최적의 대응 통을 터치하세요!"
                        },
                        ProTip = "4번 흰 통이 '5'로 공개되면 1~3번은 모두 5 이하, 5~7번은 모두 5 이상이므로 후반 패를 100% 역산할 수 있습니다."
                    };

                default:
                    return new TutContent
                    {
                        GameName = "저격 홀덤 (Sniper Hold'em)",
                        DiagramSubtitle = "쇼다운 직전 '족보 저격'으로 1등 패를 무효화하고 75칩을 달성하라!",
                        DiagramBullets = "• 1~10 숫자 각 4장(총 40장, 무늬/플러시 없음) 덱, 초기 60칩으로 시작합니다.\n• 75칩 이상 달성 즉시 75칩을 반납하고 안전하게 생존 이탈!\n• ★ 핵심: 2차 베팅 직후 각자 족보 1개를 '저격' → 적중당한 패는 포카드도 죽은 패(최하위)!",
                        AnimTitle = "7 트리플 저격 적중 → 2등 패(8 투페어) 역전 승리 시연",
                        ControlSteps = new[]
                        {
                            "베팅 단계: 공유 카드(2장→4장)와 내 개인 패 2장을 보고 [체크 / 콜 / 레이즈 / 폴드]를 선택하세요.",
                            "저격 단계: 상대가 강하게 베팅한 족보와 숫자를 고른 뒤 [저격 확정]을 누르세요. (풀하우스는 트리플 숫자 기준!)",
                            "쇼다운: 저격을 피한 최고 족보가 팟을 독식! 먼저 75칩을 모아 생존 이탈하세요."
                        },
                        ProTip = "최강 족보(넛츠)로 과하게 레이즈하면 100% 저격당합니다. 약하게 베팅해 숨기거나 2등 패로 1등을 저격하세요!"
                    };
            }
        }
    }
}
