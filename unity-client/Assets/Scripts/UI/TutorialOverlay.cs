using System;
using MindArena.Core;
using MindArena.Core.EquationTrafficLight;
using MindArena.Core.Gradation;
using MindArena.Core.UI;
using MindArena.Core.WallGo2;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Dark-Fantasy Visual Diagram + 60fps Animated Interactive 3-Step Tutorial Modal.
    /// Features Ancient Scroll (족자), Gilded Wax-Sealed Postcard (엽서), and Autumn Leaf Banner (나뭇잎) cards,
    /// Diablo/WoW 2.5D animated sprites (Devil pieces, real walls, Devil stones, gothic chalices, tarot cards & sniper reticle),
    /// and enlarged crisp Korean typography. Runs on its own dedicated nested Canvas (sortingOrder 500) with 0ms step switching.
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
        private Image[,] _gmStoneImgs;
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

        // New games (6..8) animated widget refs
        private Text _bsHiddenText;
        private Image _bsHiddenCard;
        private Text _bsBanner;

        private Text[] _roPlayerTexts;
        private Image[] _roPlayerBgs;
        private Text _roBanner;

        private Image[,] _ktGridImgs;
        private Text[,] _ktGridTexts;
        private RectTransform _ktKnightRt;

        public static void ShowIfFirstTime(Transform canvasRoot, GameId gameId)
        {
            string prefKey = "mindarena_tut_v4_seen_" + gameId;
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
            UIFactory.CreatePanel(transform, "Backdrop", new Color32(8, 10, 16, 232), stretch: true, raycast: true);

            _modalCard = UIFactory.CreateOrnamentalPanel(transform, "ModalCard", Color.white, stretch: false, raycast: false);
            _modalCard.anchorMin = new Vector2(0.5f, 0.5f);
            _modalCard.anchorMax = new Vector2(0.5f, 0.5f);
            _modalCard.pivot = new Vector2(0.5f, 0.5f);
            ApplyResponsiveModalSize(force: true);

            var vbox = UIFactory.CreateVBox(_modalCard, "TutVBox", 12f, 28);
            UIFactory.Stretch(vbox);

            // Step Progress Pills (1. 도식 | 2. 애니메이션 | 3. 조작·전략)
            var pillRow = UIFactory.CreateHBox(vbox, "StepPills", 10f, 52f);
            string[] pillLabels = { "1. 구조 도식", "2. 움직이는 규칙", "3. 조작 · 필승 팁" };
            _pillImgs = new Image[3];
            _pillTexts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                int captured = i;
                var btn = UIFactory.CreateButton(pillRow, pillLabels[i], UIFactory.PanelLight, UIFactory.TextMain, () =>
                {
                    _stepIndex = captured;
                    _animTime = 0f;
                    ApplyStepState();
                }, 24, 52f);
                _pillImgs[i] = btn.GetComponent<Image>();
                _pillTexts[i] = btn.GetComponentInChildren<Text>();
            }

            _badgeText = UIFactory.CreateText(vbox, "", 24, UIFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 18);
            UIFactory.AddTextShadow(_badgeText);
            UIFactory.SetLayoutHeight(_badgeText, 36f);

            _titleText = UIFactory.CreateText(vbox, "", 35, UIFactory.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 22);
            UIFactory.AddTextShadow(_titleText, 1.8f, -1.8f);
            UIFactory.SetLayoutHeight(_titleText, 50f);

            // Shared Stage Host (fills remaining modal space cleanly)
            var stageHost = UIFactory.CreatePanel(vbox, "StageHost", new Color32(12, 15, 24, 210), stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(stageHost, preferred: 880f, min: 460f, flexible: 1f);

            BuildDiagramPage(stageHost);
            BuildAnimPage(stageHost);
            BuildControlPage(stageHost);

            // Footer Navigation Row (built ONCE, instant click response)
            var navRow = UIFactory.CreateHBox(vbox, "NavRow", 14f, 88f);
            var prevBtn = UIFactory.CreateButton(navRow, "건너뛰기", UIFactory.PanelLight, UIFactory.TextMain, OnPrevClicked, 27, 88f);
            _prevBtnText = prevBtn.GetComponentInChildren<Text>();

            var nextBtn = UIFactory.CreateButton(navRow, "다음 단계 →", UIFactory.Gold, UIFactory.TextDark, OnNextClicked, 29, 88f);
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
            var page = UIFactory.CreateVBox(parent, "DiagramPage", 14f, 14);
            UIFactory.Stretch(page);
            _diagramPage = page.gameObject;

            // High-res Diagram PNG Container framed in Diablo/WoW 9-slice panel
            var imgBox = UIFactory.CreateOrnamentalPanel(page, "DiagramBox", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(imgBox, preferred: 480f, min: 280f, flexible: 1f);

            var inset = new GameObject("DiagramInset", typeof(RectTransform));
            inset.transform.SetParent(imgBox, false);
            UIFactory.Stretch(inset.GetComponent<RectTransform>(), 16, 16);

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
                var fallback = UIFactory.CreateText(inset.transform, _content.DiagramSubtitle, 28, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIFactory.Stretch(fallback.rectTransform, 16, 16);
            }

            // Ancient Scroll (족자/두루마리) description card with dark espresso ink!
            UIFactory.CreateScrollCard(page, "DiagramScrollCard", _content.DiagramBullets,
                fontSize: 26, preferredHeight: 268f, minHeight: 210f, flexible: 0f,
                align: TextAnchor.MiddleLeft, style: FontStyle.Bold);
        }

        private void BuildAnimPage(Transform parent)
        {
            var page = UIFactory.CreateVBox(parent, "AnimPage", 12f, 14);
            UIFactory.Stretch(page);
            _animPage = page.gameObject;

            // Sculpted Gilded Leaf & Vine Banner (나뭇잎 장식 배너) for animated rule caption
            var (_, capLbl) = UIFactory.CreateLeafBanner(page, "AnimCaptionBanner", _content.AnimTitle, 26, UIFactory.Gold, height: 82f);
            _animCaption = capLbl;

            var stage = UIFactory.CreateOrnamentalPanel(page, "AnimStage", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(stage, preferred: 560f, min: 340f, flexible: 1f);

            switch (_gameId)
            {
                case GameId.WallGo2: BuildWallGo2Anim(stage); break;
                case GameId.EquationTrafficLight: BuildEquationAnim(stage); break;
                case GameId.PointGomoku: BuildPointGomokuAnim(stage); break;
                case GameId.Gradation: BuildGradationAnim(stage); break;
                case GameId.SniperHoldem: BuildSniperHoldemAnim(stage); break;
                case GameId.BigOrSmall: BuildBigOrSmallAnim(stage); break;
                case GameId.RemoveOne: BuildRemoveOneAnim(stage); break;
                default: BuildKnightsTourAnim(stage); break;
            }

            // Playback loop progress bar
            var barBg = UIFactory.CreatePanel(page, "AnimProgBg", UIFactory.PanelLight, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(barBg, 16f);
            var fill = UIFactory.CreatePanel(barBg, "AnimProgFill", UIFactory.Gold, stretch: false, raycast: false);
            fill.anchorMin = new Vector2(0, 0);
            fill.anchorMax = new Vector2(0, 1);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            _animProgressFill = fill.GetComponent<Image>();
        }

        private void BuildControlPage(Transform parent)
        {
            var page = UIFactory.CreateVBox(parent, "ControlPage", 12f, 16);
            UIFactory.Stretch(page);
            _controlPage = page.gameObject;

            // Each control instruction rendered on a gilded Vintage Postcard (엽서/초대장 with Devil wax seal)
            Color[] badgeCols = { UIFactory.Blue, UIFactory.Gold, UIFactory.Emerald };
            for (int i = 0; i < _content.ControlSteps.Length; i++)
            {
                var card = UIFactory.CreatePostcardPanel(page, $"StepPostcard_{i}", stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(card, preferred: 158f, min: 118f, flexible: 1f);

                var badge = UIFactory.CreateImage(card, "Badge", ArtLibrary.ButtonGold9Slice,
                    i == 0 ? new Color32(150, 210, 255, 255) : (i == 1 ? Color.white : new Color32(142, 245, 178, 255)),
                    stretch: false, raycast: false, sliced: true);
                badge.anchorMin = new Vector2(0.045f, 0.16f);
                badge.anchorMax = new Vector2(0.185f, 0.84f);
                badge.offsetMin = Vector2.zero;
                badge.offsetMax = Vector2.zero;

                var numTxt = UIFactory.CreateText(badge, $"STEP\n{i + 1}", 25,
                    UIFactory.TextDark, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
                UIFactory.Stretch(numTxt.rectTransform, 6, 4);

                var desc = UIFactory.CreateText(card, _content.ControlSteps[i], 26, UIFactory.TextMain,
                    TextAnchor.MiddleLeft, FontStyle.Bold, bestFit: true, minBestFit: 19);
                UIFactory.AddTextShadow(desc, 1.3f, -1.3f);
                desc.rectTransform.anchorMin = new Vector2(0.205f, 0.12f);
                desc.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
                desc.rectTransform.offsetMin = Vector2.zero;
                desc.rectTransform.offsetMax = Vector2.zero;
            }

            // ProTip rendered as an Ancient Strategy Scroll (족자)
            UIFactory.CreateScrollCard(page, "ProTipScroll", "★ 필승 전략: " + _content.ProTip,
                fontSize: 26, preferredHeight: 174f, minHeight: 138f, flexible: 0f,
                align: TextAnchor.MiddleLeft, style: FontStyle.Bold);
        }

        // ==================== PER-GAME 60FPS ANIMATION BUILDERS ====================

        private void BuildWallGo2Anim(Transform stage)
        {
            var sq = CreateAnimSquare(stage, 0.86f);
            int n = 5;
            _wgGridImgs = new Image[n, n];
            var tileSprite = ArtLibrary.WallGoTileObsidian;
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var cell = tileSprite != null
                        ? UIFactory.CreateImage(sq, $"WGC_{r}_{c}", tileSprite, Color.white, stretch: false, raycast: false)
                        : UIFactory.CreatePanel(sq, $"WGC_{r}_{c}", UIFactory.PanelLight, stretch: false, raycast: false);
                    var a = ResponsiveLayoutMath.ComputeGridCellAnchors(r, c, n, 0.035f);
                    UIFactory.SetNormalizedAnchors(cell, a.MinX, a.MinY, a.MaxX, a.MaxY);
                    _wgGridImgs[r, c] = cell.GetComponent<Image>();
                }
            }

            // Real 2.5D Physical Fortress Wall between (1,3) and (1,4)
            var wallSprite = ArtLibrary.WallVertical;
            var wallRt = wallSprite != null
                ? UIFactory.CreateImage(sq, "AnimWall", wallSprite, Color.white, stretch: false, raycast: false)
                : UIFactory.CreatePanel(sq, "AnimWall", UIFactory.Gold, stretch: false, raycast: false);
            var wa = ResponsiveLayoutMath.ComputeVerticalWallAnchors(1, 3, n, 0.068f);
            UIFactory.SetNormalizedAnchors(wallRt, wa.MinX, wa.MinY, wa.MaxX, wa.MaxY);
            _wgWallImg = wallRt.GetComponent<Image>();

            // Animated Blue Devil Square Piece
            var blueSp = ArtLibrary.GetWallGoPiece(PieceShape.Square, 0);
            _wgBluePiece = blueSp != null
                ? UIFactory.CreateImage(sq, "BlueSquare", blueSp, Color.white, stretch: false, raycast: false, sliced: false, preserveAspect: true)
                : UIFactory.CreatePanel(sq, "BlueSquare", UIFactory.Blue, stretch: false, raycast: false);
            var bt = UIFactory.CreateText(_wgBluePiece, "직진", 22, UIFactory.Gold, TextAnchor.LowerCenter, FontStyle.Bold, bestFit: true, minBestFit: 16);
            UIFactory.AddTextOutline(bt);
            UIFactory.Stretch(bt.rectTransform, 2, 2);

            // Animated Emerald Devil Circle Piece
            var greenSp = ArtLibrary.GetWallGoPiece(PieceShape.Circle, 2);
            _wgGreenPiece = greenSp != null
                ? UIFactory.CreateImage(sq, "GreenCircle", greenSp, Color.white, stretch: false, raycast: false, sliced: false, preserveAspect: true)
                : UIFactory.CreatePanel(sq, "GreenCircle", UIFactory.Emerald, stretch: false, raycast: false);
            var gt = UIFactory.CreateText(_wgGreenPiece, "꺾기", 22, UIFactory.Gold, TextAnchor.LowerCenter, FontStyle.Bold, bestFit: true, minBestFit: 16);
            UIFactory.AddTextOutline(gt);
            UIFactory.Stretch(gt.rectTransform, 2, 2);
        }

        private void BuildEquationAnim(Transform stage)
        {
            var vbox = UIFactory.CreateVBox(stage, "EqAnimV", 20f, 26);
            UIFactory.Stretch(vbox);

            var legend = UIFactory.CreateHBox(vbox, "Legend", 12f, 62f);
            CreateLegendChip(legend, "초록 = 위치 일치", ArtLibrary.GetEquationRune(TrafficLightColor.Green), new Color32(28, 132, 74, 255));
            CreateLegendChip(legend, "노랑 = 위치 다름", ArtLibrary.GetEquationRune(TrafficLightColor.Yellow), new Color32(174, 126, 22, 255));
            CreateLegendChip(legend, "빨강 = 정답에 없음", ArtLibrary.GetEquationRune(TrafficLightColor.Red), new Color32(132, 36, 46, 255));

            var tileRow = UIFactory.CreateHBox(vbox, "AnimTiles", 8f, 126f);
            _eqTiles = new Image[9];
            _eqTileTexts = new Text[9];
            var neutralSp = ArtLibrary.EquationRuneNeutral;
            for (int i = 0; i < 9; i++)
            {
                var tile = neutralSp != null
                    ? UIFactory.CreateImage(tileRow, $"AT_{i}", neutralSp, Color.white, stretch: false, raycast: false)
                    : UIFactory.CreatePanel(tileRow, $"AT_{i}", UIFactory.PanelLight, stretch: false, raycast: false);
                var txt = UIFactory.CreateText(tile, "", 48, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 24);
                UIFactory.AddTextOutline(txt);
                UIFactory.Stretch(txt.rectTransform, 4, 4);
                _eqTiles[i] = tile.GetComponent<Image>();
                _eqTileTexts[i] = txt;
            }

            var note = UIFactory.CreateText(vbox,
                "1턴: '12345+-*=' 처럼 문법이 틀려도 9칸만 채우면 제출 가능!\n2턴: 단서를 조합해 참인 9칸 등식 '2^5-16=16'을 완성하면 승리!",
                26, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 20);
            UIFactory.AddTextShadow(note);
            UIFactory.SetLayoutHeight(note, preferred: 140f, min: 96f, flexible: 1f);
        }

        private void BuildPointGomokuAnim(Transform stage)
        {
            var vbox = UIFactory.CreateVBox(stage, "GmAnimV", 12f, 20);
            UIFactory.Stretch(vbox);

            var boardHost = UIFactory.CreatePanel(vbox, "GmMiniHost", new Color32(12, 14, 20, 140), stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(boardHost, preferred: 340f, min: 220f, flexible: 1f);
            var sq = CreateAnimSquare(boardHost, 0.94f, ArtLibrary.GomokuWoodBoard);

            int n = 5;
            // Draw crisp wooden Go grid lines on the mini-board
            for (int i = 0; i < n; i++)
            {
                float cPos = (i + 0.5f) / n;
                float edgeMin = 0.5f / n;
                float edgeMax = 1f - 0.5f / n;

                var hLine = UIFactory.CreatePanel(sq, $"HL_{i}", new Color32(38, 24, 12, 210), stretch: false, raycast: false);
                UIFactory.SetNormalizedAnchors(hLine, edgeMin, cPos - 0.004f, edgeMax, cPos + 0.004f);

                var vLine = UIFactory.CreatePanel(sq, $"VL_{i}", new Color32(38, 24, 12, 210), stretch: false, raycast: false);
                UIFactory.SetNormalizedAnchors(vLine, cPos - 0.004f, edgeMin, cPos + 0.004f, edgeMax);
            }

            _gmGridImgs = new Image[n, n];
            _gmStoneImgs = new Image[n, n];
            _gmGridTexts = new Text[n, n];
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var cell = UIFactory.CreatePanel(sq, $"GM_{r}_{c}", new Color(0, 0, 0, 0), stretch: false, raycast: false);
                    var a = ResponsiveLayoutMath.ComputeGridCellAnchors(r, c, n, 0.06f);
                    UIFactory.SetNormalizedAnchors(cell, a.MinX, a.MinY, a.MaxX, a.MaxY);

                    var stoneRt = UIFactory.CreateImage(cell, "Stone", null, new Color(1, 1, 1, 0), stretch: true, raycast: false, sliced: false, preserveAspect: true);
                    var lbl = UIFactory.CreateText(cell, "", 26, UIFactory.TextDark, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
                    UIFactory.Stretch(lbl.rectTransform, 2, 2);

                    _gmGridImgs[r, c] = cell.GetComponent<Image>();
                    _gmStoneImgs[r, c] = stoneRt.GetComponent<Image>();
                    _gmGridTexts[r, c] = lbl;
                }
            }

            var bidRow = UIFactory.CreateHBox(vbox, "GmBidRow", 14f, 78f);
            _gmBidP1 = UIFactory.CreateImage(bidRow, "BidP1", ArtLibrary.ButtonFrame9Slice, new Color32(150, 208, 255, 255), stretch: false, raycast: false, sliced: true);
            var b1t = UIFactory.CreateText(_gmBidP1, "선공 P1 배팅: 6pt", 26, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.AddTextShadow(b1t);
            UIFactory.Stretch(b1t.rectTransform, 12, 4);

            _gmBidP2 = UIFactory.CreateImage(bidRow, "BidP2", ArtLibrary.ButtonFrame9Slice, new Color32(255, 132, 146, 255), stretch: false, raycast: false, sliced: true);
            var b2t = UIFactory.CreateText(_gmBidP2, "후공 P2 배팅: 6pt", 26, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.AddTextShadow(b2t);
            UIFactory.Stretch(b2t.rectTransform, 12, 4);

            var banBox = UIFactory.CreateOrnamentalPanel(vbox, "GmBannerBox", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(banBox, 64f);
            _gmBanner = UIFactory.CreateText(banBox, "", 25, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
            UIFactory.AddTextShadow(_gmBanner);
            UIFactory.Stretch(_gmBanner.rectTransform, 14, 6);
        }

        private void BuildGradationAnim(Transform stage)
        {
            var vbox = UIFactory.CreateVBox(stage, "GrAnimV", 14f, 22);
            UIFactory.Stretch(vbox);

            // Top 7-cup symmetric gothic chalice strip
            var strip = UIFactory.CreateHBox(vbox, "ShadeStrip", 6f, 114f);
            for (int i = 0; i < 7; i++)
            {
                var shade = GradationEngine.GetShade(i);
                var cup = UIFactory.CreateImage(strip, $"SC_{i}", ArtLibrary.GetGradationCup(shade), Color.white,
                    stretch: false, raycast: false, sliced: false, preserveAspect: true);
                var ct = UIFactory.CreateText(cup, i == 3 ? "4번\n흰색" : $"{i + 1}번", 22,
                    shade == CupShade.White ? UIFactory.TextDark : UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 16);
                if (shade != CupShade.White) UIFactory.AddTextOutline(ct);
                UIFactory.Stretch(ct.rectTransform, 4, 4);
            }

            // Center Duel Arena with sculpted chalices
            var duelRow = UIFactory.CreateHBox(vbox, "DuelRow", 24f, 220f);
            _grBlackCup = UIFactory.CreateImage(duelRow, "MyBlackCup", ArtLibrary.GetGradationCup(CupShade.Black), Color.white,
                stretch: false, raycast: false, sliced: false, preserveAspect: true);
            _grBlackText = UIFactory.CreateText(_grBlackCup, "선공: 검정 성배\n(?)", 28, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.AddTextOutline(_grBlackText);
            UIFactory.Stretch(_grBlackText.rectTransform, 12, 12);

            _grOppCup = UIFactory.CreateImage(duelRow, "OppCup", ArtLibrary.GetGradationCup(CupShade.DarkGray), Color.white,
                stretch: false, raycast: false, sliced: false, preserveAspect: true);
            _grOppText = UIFactory.CreateText(_grOppCup, "후공 대응 대기...", 28, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.AddTextOutline(_grOppText);
            UIFactory.Stretch(_grOppText.rectTransform, 12, 12);

            var resBox = UIFactory.CreateOrnamentalPanel(vbox, "GrResBox", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(resBox, preferred: 96f, min: 76f, flexible: 1f);
            _grResultBanner = UIFactory.CreateText(resBox, "", 25, UIFactory.Emerald, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 19);
            UIFactory.AddTextShadow(_grResultBanner);
            UIFactory.Stretch(_grResultBanner.rectTransform, 18, 10);
        }

        private void BuildSniperHoldemAnim(Transform stage)
        {
            var vbox = UIFactory.CreateVBox(stage, "ShAnimV", 14f, 22);
            UIFactory.Stretch(vbox);

            // Community Cards with luxury tarot card fronts
            var cRow = UIFactory.CreateHBox(vbox, "ShComm", 14f, 124f);
            foreach (string v in new[] { "7", "7", "8", "9" })
            {
                var c = UIFactory.CreateImage(cRow, "C_" + v, ArtLibrary.SniperCardFront, Color.white,
                    stretch: false, raycast: false, sliced: false, preserveAspect: true);
                var t = UIFactory.CreateText(c, v, 50, UIFactory.TextScrollInk, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 26);
                UIFactory.Stretch(t.rectTransform, 6, 6);
            }

            // Player A vs Player B Showdown Stage
            var duelHost = UIFactory.CreatePanel(vbox, "ShDuelHost", new Color32(10, 12, 20, 160), stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(duelHost, preferred: 224f, min: 170f, flexible: 1f);

            var aRt = UIFactory.CreatePostcardPanel(duelHost, "PlayerA", stretch: false, raycast: false);
            UIFactory.SetNormalizedAnchors(aRt, 0.02f, 0.08f, 0.48f, 0.92f);
            _shCardA = aRt.GetComponent<Image>();
            _shTextA = UIFactory.CreateText(aRt, "플레이어 A\n7 트리플 (1등 패)", 26, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.AddTextShadow(_shTextA);
            UIFactory.Stretch(_shTextA.rectTransform, 18, 12);

            var bRt = UIFactory.CreatePostcardPanel(duelHost, "PlayerB", stretch: false, raycast: false);
            UIFactory.SetNormalizedAnchors(bRt, 0.52f, 0.08f, 0.98f, 0.92f);
            _shCardB = bRt.GetComponent<Image>();
            _shTextB = UIFactory.CreateText(bRt, "플레이어 B\n8 투페어 (2등 패)", 26, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true);
            UIFactory.AddTextShadow(_shTextB);
            UIFactory.Stretch(_shTextB.rectTransform, 18, 12);

            // Animated Sculpted Gold & Ruby Arcane Sniper Reticle Overlay
            var retSp = ArtLibrary.SniperReticle;
            _shCrosshair = retSp != null
                ? UIFactory.CreateImage(duelHost, "Crosshair", retSp, Color.white, stretch: false, raycast: false, sliced: false, preserveAspect: true)
                : UIFactory.CreatePanel(duelHost, "Crosshair", new Color32(224, 52, 72, 230), stretch: false, raycast: false);
            var cht = UIFactory.CreateText(_shCrosshair, "저격: 7 트리플!", 24, UIFactory.Gold, TextAnchor.LowerCenter, FontStyle.Bold, bestFit: true, minBestFit: 17);
            UIFactory.AddTextOutline(cht);
            UIFactory.Stretch(cht.rectTransform, 4, 4);

            var resBox = UIFactory.CreateOrnamentalPanel(vbox, "ShResBox", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(resBox, 82f);
            _shResultBanner = UIFactory.CreateText(resBox, "", 25, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
            UIFactory.AddTextShadow(_shResultBanner);
            UIFactory.Stretch(_shResultBanner.rectTransform, 16, 8);
        }

        private void BuildBigOrSmallAnim(Transform stage)
        {
            var vbox = UIFactory.CreateVBox(stage, "BsAnimV", 14f, 22);
            UIFactory.Stretch(vbox);

            var cardRow = UIFactory.CreateHBox(vbox, "BsCards", 28f, 220f);
            var dCard = UIFactory.CreateImage(cardRow, "BsDealer", ArtLibrary.SniperCardFront, Color.white,
                stretch: false, raycast: false, sliced: false, preserveAspect: true);
            var dt = UIFactory.CreateText(dCard, "딜러\n3", 52, UIFactory.TextScrollInk, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 26);
            UIFactory.Stretch(dt.rectTransform, 8, 8);

            var hCard = UIFactory.CreateImage(cardRow, "BsHidden", ArtLibrary.SniperCardBack, Color.white,
                stretch: false, raycast: false, sliced: false, preserveAspect: true);
            _bsHiddenCard = hCard.GetComponent<Image>();
            _bsHiddenText = UIFactory.CreateText(hCard, "?", 58, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 26);
            UIFactory.AddTextOutline(_bsHiddenText, null, 2.4f);
            UIFactory.Stretch(_bsHiddenText.rectTransform, 8, 8);

            var resBox = UIFactory.CreateOrnamentalPanel(vbox, "BsRes", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(resBox, preferred: 140f, min: 96f, flexible: 1f);
            _bsBanner = UIFactory.CreateText(resBox, "", 26, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 19);
            UIFactory.AddTextShadow(_bsBanner);
            UIFactory.Stretch(_bsBanner.rectTransform, 18, 12);
        }

        private void BuildRemoveOneAnim(Transform stage)
        {
            var vbox = UIFactory.CreateVBox(stage, "RoAnimV", 12f, 22);
            UIFactory.Stretch(vbox);

            _roPlayerBgs = new Image[3];
            _roPlayerTexts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                var p = UIFactory.CreatePostcardPanel(vbox, $"RoP_{i}", stretch: false, raycast: false);
                UIFactory.SetLayoutHeight(p, 92f);
                _roPlayerBgs[i] = p.GetComponent<Image>();
                _roPlayerTexts[i] = UIFactory.CreateText(p, "", 26, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 19);
                UIFactory.AddTextShadow(_roPlayerTexts[i]);
                UIFactory.Stretch(_roPlayerTexts[i].rectTransform, 22, 10);
            }

            var resBox = UIFactory.CreateOrnamentalPanel(vbox, "RoRes", Color.white, stretch: false, raycast: false);
            UIFactory.SetLayoutHeight(resBox, preferred: 110f, min: 82f, flexible: 1f);
            _roBanner = UIFactory.CreateText(resBox, "", 25, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
            UIFactory.AddTextShadow(_roBanner);
            UIFactory.Stretch(_roBanner.rectTransform, 16, 10);
        }

        private void BuildKnightsTourAnim(Transform stage)
        {
            var sq = CreateAnimSquare(stage, 0.86f);
            int n = 5;
            _ktGridImgs = new Image[n, n];
            _ktGridTexts = new Text[n, n];
            var tileSp = ArtLibrary.WallGoTileObsidian;
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var cell = tileSp != null
                        ? UIFactory.CreateImage(sq, $"KTC_{r}_{c}", tileSp, Color.white, stretch: false, raycast: false)
                        : UIFactory.CreatePanel(sq, $"KTC_{r}_{c}", UIFactory.PanelLight, stretch: false, raycast: false);
                    var a = ResponsiveLayoutMath.ComputeGridCellAnchors(r, c, n, 0.03f);
                    UIFactory.SetNormalizedAnchors(cell, a.MinX, a.MinY, a.MaxX, a.MaxY);
                    var txt = UIFactory.CreateText(cell, "", 26, UIFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
                    UIFactory.AddTextOutline(txt);
                    UIFactory.Stretch(txt.rectTransform, 2, 2);
                    _ktGridImgs[r, c] = cell.GetComponent<Image>();
                    _ktGridTexts[r, c] = txt;
                }
            }

            var kSp = ArtLibrary.DevilKnightPiece;
            _ktKnightRt = kSp != null
                ? UIFactory.CreateImage(sq, "AnimKnight", kSp, Color.white, stretch: false, raycast: false, sliced: false, preserveAspect: true)
                : UIFactory.CreatePanel(sq, "AnimKnight", UIFactory.Gold, stretch: false, raycast: false);
        }

        private static RectTransform CreateAnimSquare(Transform parent, float fillRatio, Sprite boardSprite = null)
        {
            var holder = new GameObject("SquareHolder", typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            float pad = (1f - fillRatio) * 0.5f;
            UIFactory.SetNormalizedAnchors(holder.GetComponent<RectTransform>(), pad, pad, 1f - pad, 1f - pad);

            var sq = boardSprite != null
                ? UIFactory.CreateImage(holder.transform, "AnimSquare", boardSprite, Color.white, stretch: true, raycast: false)
                : UIFactory.CreatePanel(holder.transform, "AnimSquare", UIFactory.BgDark, stretch: true, raycast: false);
            var arf = sq.gameObject.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 1f;
            return sq;
        }

        private static void CreateLegendChip(Transform parent, string label, Sprite runeSprite, Color fallbackBg)
        {
            var p = runeSprite != null
                ? UIFactory.CreateImage(parent, "Chip_" + label, runeSprite, Color.white, stretch: false, raycast: false)
                : UIFactory.CreatePanel(parent, "Chip_" + label, fallbackBg, stretch: false, raycast: false);
            var t = UIFactory.CreateText(p, label, 23, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 17);
            UIFactory.AddTextOutline(t);
            UIFactory.Stretch(t.rectTransform, 8, 4);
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
                case GameId.SniperHoldem: AnimateSniperHoldem(_animTime); break;
                case GameId.BigOrSmall: AnimateBigOrSmall(_animTime); break;
                case GameId.RemoveOne: AnimateRemoveOne(_animTime); break;
                default: AnimateKnightsTour(_animTime); break;
            }
        }

        private static void SetPieceAtGridPos(RectTransform rt, float row, float col, int gridSize)
        {
            float step = 1f / gridSize;
            float inset = step * 0.05f;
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
                    _wgGridImgs[r, c].color = Color.white;

            if (t < 1.8f)
            {
                float p = Mathf.SmoothStep(0f, 1f, t / 1.5f);
                SetPieceAtGridPos(_wgBluePiece, 1f, Mathf.Lerp(1f, 3f, p), 5);
                SetPieceAtGridPos(_wgGreenPiece, 3f, 1f, 5);
                _wgWallImg.color = new Color(1, 1, 1, 0f);
                _animCaption.text = "① 사각 악마 말: 상하좌우 한 방향으로 1~2칸 직진 (꺾기 불가)";
            }
            else if (t < 3.1f)
            {
                SetPieceAtGridPos(_wgBluePiece, 1f, 3f, 5);
                SetPieceAtGridPos(_wgGreenPiece, 3f, 1f, 5);
                float alpha = Mathf.SmoothStep(0f, 1f, (t - 1.8f) / 0.5f);
                _wgWallImg.color = new Color(1f, 1f, 1f, alpha);
                _animCaption.text = "② 이동 직후 내 말 주변 상하좌우 중 1곳에 성벽 설치!";
            }
            else if (t < 4.9f)
            {
                SetPieceAtGridPos(_wgBluePiece, 1f, 3f, 5);
                _wgWallImg.color = Color.white;
                float u = Mathf.Clamp01((t - 3.1f) / 1.4f);
                if (u < 0.5f)
                    SetPieceAtGridPos(_wgGreenPiece, Mathf.Lerp(3f, 4f, u * 2f), 1f, 5);
                else
                    SetPieceAtGridPos(_wgGreenPiece, 4f, Mathf.Lerp(1f, 2f, (u - 0.5f) * 2f), 5);
                _animCaption.text = "③ 원형 악마 말: 1칸 이동 후 90° 꺾어 1칸 이동! (직진 2칸 불가)";
            }
            else
            {
                SetPieceAtGridPos(_wgBluePiece, 1f, 3f, 5);
                SetPieceAtGridPos(_wgGreenPiece, 4f, 2f, 5);
                _wgWallImg.color = Color.white;
                for (int r = 0; r <= 2; r++)
                    for (int c = 0; c <= 3; c++)
                        _wgGridImgs[r, c].color = new Color32(140, 195, 255, 255);
                _animCaption.text = "④ 말이 완전히 분리되면 내 말이 속한 독립 영토 칸 수로 승리!";
            }
        }

        private void AnimateEquation(float t)
        {
            if (_eqTiles == null) return;
            var spNeutral = ArtLibrary.EquationRuneNeutral;
            var spGreen = ArtLibrary.GetEquationRune(TrafficLightColor.Green);
            var spYellow = ArtLibrary.GetEquationRune(TrafficLightColor.Yellow);
            var spRed = ArtLibrary.GetEquationRune(TrafficLightColor.Red);

            if (t < 3.0f)
            {
                string guess = "12345+-*=";
                Sprite[] sps = { spYellow, spYellow, spRed, spRed, spYellow, spRed, spYellow, spRed, spYellow };
                float reveal = t / 0.22f;
                for (int i = 0; i < 9; i++)
                {
                    _eqTileTexts[i].text = guess[i].ToString();
                    _eqTiles[i].sprite = i < reveal ? sps[i] : spNeutral;
                    _eqTiles[i].color = Color.white;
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
                    _eqTiles[i].sprite = i < reveal ? spGreen : spNeutral;
                    _eqTiles[i].color = Color.white;
                }
                _animCaption.text = "② 9칸 모두 초록색(2^5-16=16)을 먼저 맞히는 쪽이 즉시 승리!";
            }
        }

        private void AnimatePointGomoku(float t)
        {
            if (_gmGridImgs == null) return;
            var blueStone = ArtLibrary.GomokuStoneBlue;
            var redStone = ArtLibrary.GomokuStoneCrimson;

            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 5; c++)
                {
                    _gmGridImgs[r, c].color = new Color(0, 0, 0, 0);
                    _gmStoneImgs[r, c].sprite = null;
                    _gmStoneImgs[r, c].color = new Color(1, 1, 1, 0);
                    _gmGridTexts[r, c].text = "";
                }

            // Pre-existing Devil Go stones for context
            SetAnimStone(1, 2, blueStone);
            SetAnimStone(3, 2, redStone);

            if (t < 1.9f)
            {
                int lit = Mathf.Clamp(Mathf.FloorToInt(t / 0.55f) + 1, 1, 3);
                for (int i = 0; i < lit; i++)
                {
                    _gmGridImgs[2, 1 + i].color = new Color32(236, 192, 74, 225);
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
                    _gmGridImgs[2, 1 + i].color = new Color32(236, 192, 74, 225);
                    _gmGridTexts[2, 1 + i].text = $"P{i + 1}";
                    _gmGridTexts[2, 1 + i].color = UIFactory.TextDark;
                }
                float pulse = 0.88f + 0.12f * Mathf.PingPong(t * 4f, 1f);
                _gmBidP1.localScale = Vector3.one * pulse;
                _gmBidP2.localScale = Vector3.one * pulse;
                _gmBanner.text = "P2 교차점 동시 개봉: 선공 6pt  VS  후공 6pt (동점!!)";
                _animCaption.text = "② 양측이 세 점에 포인트를 비밀 배팅 → P2에서 6pt 동점 발생!";
            }
            else
            {
                _gmBidP1.localScale = Vector3.one;
                _gmBidP2.localScale = Vector3.one;
                SetAnimStone(2, 1, blueStone);
                SetAnimStone(2, 2, redStone);
                SetAnimStone(2, 3, blueStone);
                _gmBanner.text = "동점 = 3점을 고르지 않은 비선택자(후공 P2 빨강) 착수!";
                _animCaption.text = "③ 핵심 함정: 동점 시 비선택자가 돌을 차지합니다! (정확히 5목 승리)";
            }
        }

        private void SetAnimStone(int r, int c, Sprite sp)
        {
            _gmStoneImgs[r, c].sprite = sp;
            _gmStoneImgs[r, c].color = Color.white;
        }

        private void AnimateGradation(float t)
        {
            if (_grBlackCup == null) return;
            if (t < 2.0f)
            {
                _grBlackText.text = "선공 제출:\n검정 성배 [ ? ]\n(1번? 아니면 7번?)";
                _grOppText.text = "후공 고민 중...\n'7번 최강패인가?!'";
                _grResultBanner.text = "검정 성배는 1번(최약)과 7번(최강)의 겉 색상이 완전히 같습니다!";
                _animCaption.text = "① 선공이 검정 성배를 제출 (후공은 겉 색상만 확인 가능!)";
            }
            else if (t < 3.8f)
            {
                _grBlackText.text = "선공 제출:\n검정 성배 [ ? ]";
                _grOppText.text = "후공 대응:\n6번 진회색 성배\n(강한 패 [7] 소모!)";
                _grResultBanner.text = "후공이 검정 성배를 7번으로 오해해 자신의 강패 6번을 투입!";
                _animCaption.text = "② 후공이 겉 색상만 보고 대응 성배를 선택합니다.";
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
                _shCardA.color = new Color32(190, 255, 215, 255);
                _shTextA.text = "플레이어 A\n7 트리플\n(현재 최강 1등 패!)";
                _shCardB.color = Color.white;
                _shTextB.text = "플레이어 B\n8 투페어\n(2등 패)";
                UIFactory.SetNormalizedAnchors(_shCrosshair, 0.34f, 0.56f, 0.66f, 0.98f);
                _shResultBanner.text = "공유 카드 4장 공개 완료 → 쇼다운 직전 '족보 저격' 시작!";
                _animCaption.text = "① 쇼다운 직전, 7 트리플(A)이 8 투페어(B)를 앞서는 상황!";
            }
            else if (t < 3.8f)
            {
                float p = Mathf.SmoothStep(0f, 1f, (t - 2.0f) / 1.0f);
                float minX = Mathf.Lerp(0.34f, 0.08f, p);
                float minY = Mathf.Lerp(0.56f, 0.14f, p);
                UIFactory.SetNormalizedAnchors(_shCrosshair, minX, minY, minX + 0.34f, minY + 0.72f);
                _shResultBanner.text = "플레이어 B 선언: '7 트리플' 저격!!";
                _animCaption.text = "② 2등 패를 든 B가 상대의 '7 트리플'을 정확히 저격 선언!";
            }
            else
            {
                UIFactory.SetNormalizedAnchors(_shCrosshair, 0.08f, 0.14f, 0.42f, 0.86f);
                _shCardA.color = new Color32(255, 130, 142, 255);
                _shTextA.text = "플레이어 A\n✕ 저격 피격!\n(죽은 패 — 최하위)";
                _shCardB.color = new Color32(255, 232, 160, 255);
                _shTextB.text = "플레이어 B\n★ 8 투페어 생존!\n팟 전체 획득!";
                _shResultBanner.text = "저격 성공! 1등 패가 무효화되어 2등 패 B가 역전 승리합니다!";
                _animCaption.text = "③ 저격 적중 시 포카드도 죽은 패! 75칩 달성 시 즉시 생존 이탈!";
            }
        }

        private void AnimateBigOrSmall(float t)
        {
            if (_bsHiddenCard == null) return;
            if (t < 2.0f)
            {
                _bsHiddenCard.sprite = ArtLibrary.SniperCardBack;
                _bsHiddenText.text = "?";
                _bsBanner.text = "딜러 카드 [3] 공개! 대결자 P1이 카드 1장을 비공개 제출...";
                _animCaption.text = "① 딜러 카드 [3]이 낮으므로 P2는 P1이 큰 카드를 냈을 거라 예상!";
            }
            else if (t < 4.0f)
            {
                _bsHiddenCard.sprite = ArtLibrary.SniperCardBack;
                _bsHiddenText.text = "BIG\n베팅 6칩!";
                _bsBanner.text = "베팅자 P2: '당연히 3보다 크겠지!' → BIG에 6칩 과감히 베팅!";
                _animCaption.text = "② 베팅자는 BIG / SMALL 예측과 함께 0~전액까지 자유 베팅!";
            }
            else
            {
                _bsHiddenCard.sprite = ArtLibrary.SniperCardHole;
                _bsHiddenText.text = "트랩!\n[ 0 ]";
                _bsBanner.text = "역심리 트랩 대성공! P1이 일부러 [0]을 던져 P2의 6칩을 폭파!";
                _animCaption.text = "③ 맞히면 베팅 2배, 틀리면 전액 상실! 상대 칩 0개 시 즉시 승리!";
            }
        }

        private void AnimateRemoveOne(float t)
        {
            if (_roPlayerTexts == null) return;
            if (t < 2.1f)
            {
                _roPlayerBgs[0].color = Color.white; _roPlayerTexts[0].text = "P1 공개 패:  [ 1 ]   ·   [ 4 ]";
                _roPlayerBgs[1].color = Color.white; _roPlayerTexts[1].text = "P2 공개 패:  [ 1 ]   ·   [ 2 ]";
                _roPlayerBgs[2].color = Color.white; _roPlayerTexts[2].text = "P3 공개 패:  [ 1 ]   ·   [ 5 ]";
                _roBanner.text = "1단계: 전원 2장씩 동시 공개! [1]이 3명 모두에게 겹쳐 있습니다!";
                _animCaption.text = "① 먼저 손패(1~8)에서 2장을 동시 공개해 상대 패를 확인합니다.";
            }
            else if (t < 4.0f)
            {
                _roPlayerBgs[0].color = new Color32(255, 160, 170, 255); _roPlayerTexts[0].text = "P1 최종 선택:  [ 1 ]  (겹침 위험!)";
                _roPlayerBgs[1].color = new Color32(180, 255, 200, 255); _roPlayerTexts[1].text = "P2 최종 선택:  [ 2 ]  (하나 빼기!)";
                _roPlayerBgs[2].color = new Color32(255, 160, 170, 255); _roPlayerTexts[2].text = "P3 최종 선택:  [ 1 ]  (겹침 위험!)";
                _roBanner.text = "2단계 '하나 빼기': P1·P3는 [1] 선택, 눈치 빠른 P2는 [2] 선택!";
                _animCaption.text = "② 공개된 패를 보고 최종 사용할 1장만 남깁니다 (나머진 1턴 쿨타임)";
            }
            else
            {
                _roPlayerBgs[0].color = new Color32(255, 130, 140, 255); _roPlayerTexts[0].text = "P1 [ 1 ]  →  ✕ 중복 무효!";
                _roPlayerBgs[1].color = new Color32(255, 232, 150, 255); _roPlayerTexts[1].text = "P2 [ 2 ]  →  ★ 단독 최소 승리 (+2점!)";
                _roPlayerBgs[2].color = new Color32(255, 130, 140, 255); _roPlayerTexts[2].text = "P3 [ 1 ]  →  ✕ 중복 무효!";
                _roBanner.text = "중복 숫자 [1]은 전원 무효! 단독 최소 [2]를 낸 P2가 +2점 획득!";
                _animCaption.text = "③ 6R·12R 후 카드 전원 리셋! 고득점 틈새 숫자를 노려보세요!";
            }
        }

        private void AnimateKnightsTour(float t)
        {
            if (_ktGridImgs == null) return;
            GridPos[] demoPath = { new GridPos(0, 0), new GridPos(2, 1), new GridPos(4, 0), new GridPos(3, 2), new GridPos(1, 3), new GridPos(0, 1) };
            int step = Mathf.Clamp(Mathf.FloorToInt(t / 1.0f), 0, demoPath.Length - 1);

            for (int r = 0; r < 5; r++)
            {
                for (int c = 0; c < 5; c++)
                {
                    bool light = (r + c) % 2 == 0;
                    _ktGridImgs[r, c].color = light ? new Color32(226, 206, 174, 255) : new Color32(142, 150, 174, 255);
                    _ktGridTexts[r, c].text = "";
                }
            }

            for (int i = 0; i <= step; i++)
            {
                var p = demoPath[i];
                _ktGridImgs[p.Row, p.Col].color = i == step ? new Color32(255, 224, 128, 255) : new Color32(118, 152, 222, 255);
                _ktGridTexts[p.Row, p.Col].text = i == step ? "" : (i + 1).ToString();
            }

            float segT = (t % 1.0f);
            var cur = demoPath[step];
            var prev = step > 0 ? demoPath[step - 1] : cur;
            float pLerp = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(segT * 2.2f));
            SetPieceAtGridPos(_ktKnightRt, Mathf.Lerp(prev.Row, cur.Row, pLerp), Mathf.Lerp(prev.Col, cur.Col, pLerp), 5);
            _animCaption.text = step < 2
                ? "① 나이트는 체스 규칙대로 'ㄱ'자(2칸+1칸)로만 이동합니다!"
                : (step < 4 ? "② 외곽과 모서리 칸을 먼저 밟는 것이 막다른 길을 피하는 핵심!" : "③ 한 번 밟은 칸은 재방문 불가! 6×6 → 7×7 → 8×8 완전 정복에 도전!");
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
                UIFactory.ApplyButtonTheme(_pillImgs[i], _pillTexts[i],
                    active ? UIFactory.Gold : UIFactory.PanelLight,
                    active ? UIFactory.TextDark : UIFactory.TextMain);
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
            UIFactory.ApplyButtonTheme(_nextBtnImg, _nextBtnText,
                isLast ? UIFactory.Emerald : UIFactory.Gold, UIFactory.TextDark);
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
                        DiagramSubtitle = "7×7 성채에서 벽을 세워 가장 넓은 독립 영토를 차지하라!",
                        DiagramBullets = "• 매 턴 [악마 말 이동] → [인접 1칸 성벽 설치]를 번갈아 진행합니다.\n• 사각 악마 말 = 상하좌우 1~2칸 직진  |  원형 악마 말 = 1칸 또는 90° 꺾기\n• 제자리(0칸) 이동 금지! 모든 말이 분리되면 내 영토 총 칸 수로 승리!",
                        AnimTitle = "사각(직진) vs 원형(꺾기) 악마 말 이동과 성벽 설치 시연",
                        ControlSteps = new[]
                        {
                            "내 차례에 파란/빨간/초록 내 악마 말을 터치하면 이동 가능 칸이 초록빛으로 빛납니다.",
                            "빛나는 칸 중 1곳을 터치해 이동하세요. (3인전은 벽 부수기 스킬 1회 사용 가능)",
                            "하단 [▲ 위 / ▶ 오른쪽 / ▼ 아래 / ◀ 왼쪽 성벽] 버튼을 눌러 성벽을 세우면 턴 종료!"
                        },
                        ProTip = "상대 사각 악마 말 앞에 ㄱ자 성벽을 먼저 세우면 코너에 가둬 대영토를 선점할 수 있습니다."
                    };

                case GameId.EquationTrafficLight:
                    return new TutContent
                    {
                        GameName = "수식 신호등 (Equation Traffic Light)",
                        DiagramSubtitle = "상대의 9칸 비밀 등식을 초록·노랑·빨강 룬 힌트로 먼저 해독하라!",
                        DiagramBullets = "• 양측이 9칸짜리 참인 등식(예: 2^5-16=16)을 비밀로 설정합니다.\n• 연산 우선순위: 거듭제곱(^) → 곱셈/나눗셈(* /) → 덧셈/뺄셈(+ -)\n• ★ 핵심: 정답은 참인 등식이어야 하지만, 추측은 문법이 틀려도 9칸만 채우면 제출 가능!",
                        AnimTitle = "자유 문법 스캔 → 9칸 올-그린(All Green) 해독 시연",
                        ControlSteps = new[]
                        {
                            "준비 단계: 하단 키패드로 참인 9칸 등식을 입력하거나 [랜덤 자동 입력] 후 확정하세요.",
                            "추측 단계: 1~2턴에는 '12345+-*=' 처럼 문법을 무시하고 숫자와 기호를 대량 스캔하세요.",
                            "초록(위치 일치) · 노랑(포함됨) · 빨강(없음) 룬 단서로 상대 비밀 수식을 먼저 맞히면 승리!"
                        },
                        ProTip = "첫 턴에 '123456789'를 던지면 정답에 들어가는 모든 숫자를 단 1턴에 파악할 수 있습니다."
                    };

                case GameId.PointGomoku:
                    return new TutContent
                    {
                        GameName = "포인트 오목 (Point Gomoku)",
                        DiagramSubtitle = "연속 3점을 지목하고 10pt 비밀 배팅으로 악마 바둑알을 쟁취하라!",
                        DiagramBullets = "• 매 라운드 10pt 지급 (남은 포인트는 절반 버림으로 다음 라운드 이월).\n• 선공이 가로·세로·대각선 연속 빈 3점을 지정 → 양측이 각 점에 최소 1pt 이상 비밀 배팅!\n• ★ 핵심 함정: 동점이면 3점을 고르지 않은 [비선택자]가 착수! 정확히 5목만 승리 (6목 불가)!",
                        AnimTitle = "연속 3점 지정 → 비밀 배팅 → 동점=비선택자 승 시연",
                        ControlSteps = new[]
                        {
                            "선공 차례: 15×15 오목판에서 가로·세로·대각선으로 이어진 빈 교차점 3곳을 터치해 확정하세요.",
                            "비밀 배팅: 하단 [- / +] 버튼으로 P1·P2·P3 세 점에 포인트를 분배해 제출하세요.",
                            "높은 포인트를 건 쪽이 악마 돌을 착수! (동점은 비선택자 승) 먼저 정확히 5목을 완성하면 승리!"
                        },
                        ProTip = "내가 선공일 땐 동점 시 지므로 핵심 요충지에는 상대보다 1pt 더 높게(예: 6-2-2) 배팅하세요."
                    };

                case GameId.Gradation:
                    return new TutContent
                    {
                        GameName = "그라데이션 (Gradation)",
                        DiagramSubtitle = "겉 색상은 대칭! 7개 성배에 오름차순(합≤30)으로 숫자를 숨겨라!",
                        DiagramBullets = "• 1번=7번(검정) · 2번=6번(진회) · 3번=5번(연회) · 4번(유일한 흰색) 대칭 명도 구조!\n• 1번→7번 갈수록 숫자가 크거나 같아야 하며, 0~9 각 최대 2개, 총합 30 이하로 배치.\n• 선공이 낸 성배의 [겉 색상]만 보고 후공이 대응 → 동시 개봉해 큰 숫자가 +1점 (7라운드)!",
                        AnimTitle = "검정 성배 미끼(1번=0 vs 7번=최강) 블러핑 시연",
                        ControlSteps = new[]
                        {
                            "비밀 배치: 각 성배의 [+ / -]로 오름차순·합계 30 이하 배치를 맞추고 확정하세요.",
                            "선공 차례: 7개 성배 중 1개를 제출하면 상대에게는 오직 [성배의 겉 색상]만 공개됩니다.",
                            "후공 차례: 상대 색상(예: 검정=1번 미끼 vs 7번 최강)을 간파해 최적의 성배로 맞대응하세요!"
                        },
                        ProTip = "1번 검정에 [0]을 숨겨 먼저 던져 상대의 6~7번 강패를 빼내는 미끼 작전이 매우 강력합니다."
                    };

                case GameId.BigOrSmall:
                    return new TutContent
                    {
                        GameName = "빅 스몰 (Big or Small)",
                        DiagramSubtitle = "딜러 카드보다 크냐(BIG) 작냐(SMALL) — 5초 만에 익히는 1:1 베팅 심리전!",
                        DiagramBullets = "• 총 18라운드 동안 [대결 플레이어]와 [베팅 플레이어] 역할을 번갈아 진행합니다.\n• 대결자는 0~10 카드 중 1장을 숨기고, 베팅자는 딜러 카드(1~9) 대비 BIG / SMALL을 예측 베팅!\n• 적중 시 베팅 2배, 실패 시 전액 상실, 동점이면 반환! 상대 칩을 0개로 만들면 즉시 승리!",
                        AnimTitle = "딜러 [3] 역심리 트랩 — 일부러 [0]을 던져 베팅 폭파 시연",
                        ControlSteps = new[]
                        {
                            "대결 차례: 상단 딜러 카드(1~9)를 보고 내 남은 0~10 카드 중 1장을 터치해 비공개 제출하세요.",
                            "베팅 차례: 숨겨진 카드가 딜러보다 클지(BIG) 작을지(SMALL) 고르고 칩을 베팅해 확정하세요.",
                            "하단 '상대 남은 카드 추적'을 보며 후반부 확정 타이밍에 올인 역전을 노리세요!"
                        },
                        ProTip = "딜러 카드가 1~2 또는 8~9일 때 상대가 크게 베팅하기 쉬우므로, 일부러 0이나 10으로 역트랩을 걸면 치명타를 줄 수 있습니다."
                    };

                case GameId.RemoveOne:
                    return new TutContent
                    {
                        GameName = "하나 빼기 (Remove One)",
                        DiagramSubtitle = "2장을 공개하고 1장을 빼라! 겹치지 않는 가장 작은 숫자가 승점 독식!",
                        DiagramBullets = "• 전원 1~8 카드 중 2장을 동시 공개한 뒤, 상대 패를 보고 최종 1장만 선택(하나 빼기)합니다.\n• ★ 핵심: 2명 이상 겹친 숫자는 전부 무효! 남은 단독 숫자 중 가장 작은 숫자가 [카드 숫자만큼] 득점!\n• 사용한 1장은 소모, 안 쓴 1장은 다음 1라운드 쿨타임! 6R·12R 종료 후 전원 카드 리셋!",
                        AnimTitle = "2장 공개 → 중복 회피 '하나 빼기' → 단독 최소 숫자 승리 시연",
                        ControlSteps = new[]
                        {
                            "1단계: 손패(1~8)에서 2장을 터치해 선택한 뒤 [2장 동시 제출] 버튼을 누르세요.",
                            "2단계: 상단 보드에서 모든 플레이어의 공개 패 2장을 확인해 겹칠 숫자를 파악하세요.",
                            "3단계: 하단 타로 카드 2장 중 최종 사용할 1장을 터치! (나머지 1장은 다음 턴 쿨타임)"
                        },
                        ProTip = "초반엔 1~3이 서로 겹쳐 폭파되기 쉬우므로 4~6 같은 중간 숫자를 끼워 넣어 한 번에 고득점을 노리세요."
                    };

                case GameId.KnightsTour:
                    return new TutContent
                    {
                        GameName = "기사의 여행 (The Knight's Tour)",
                        DiagramSubtitle = "악마 나이트를 'ㄱ'자로 움직여 체스판 모든 칸을 한 번씩만 밟아라!",
                        DiagramBullets = "• 1단계(6×6 · 36칸) → 2단계(7×7 · 49칸) → 3단계(8×8 · 64칸) 오프라인 두뇌 퍼즐 챌린지!\n• 체스 나이트의 'ㄱ'자 이동(2칸+1칸)으로 이미 밟은 칸을 피하며 모든 칸을 완주하면 클리어.\n• ★ 7×7 홀수 판 비밀: 반드시 모서리와 같은 색(황금빛 칸)에서 출발해야 수학적으로 완주 가능!",
                        AnimTitle = "악마 나이트 'ㄱ'자 이동과 외곽 우선 순회 시연",
                        ControlSteps = new[]
                        {
                            "원하는 출발 칸을 터치해 악마 나이트를 배치하세요. (7×7은 황금빛 모서리 색 칸만 출발 가능)",
                            "초록빛으로 표시된 'ㄱ'자 이동 가능 칸 중 하나를 터치해 순차적으로 모든 칸을 방문하세요.",
                            "막다른 길에 걸리면 [← 한 수 무르기] 또는 [★ 전략 힌트(워른스도르프 법칙)]를 활용하세요!"
                        },
                        ProTip = "다음 이동 후보 중 '앞으로 갈 수 있는 칸이 가장 적은 외곽/모서리 칸'을 먼저 밟는 워른스도르프 법칙이 필승 해법입니다."
                    };

                default:
                    return new TutContent
                    {
                        GameName = "저격 홀덤 (Sniper Hold'em)",
                        DiagramSubtitle = "40장 타로 덱 + 쇼다운 직전 '족보 저격'으로 1등 패를 폭파하라!",
                        DiagramBullets = "• 1~10 숫자 × 4장 = 40장 덱 (무늬 없음 → 플러시 없음). 75칩 달성 시 즉시 생존 이탈!\n• 공유 카드 4장 공개 후, 쇼다운 직전에 각자 상대의 예상 족보 1개(예: 7 트리플)를 저격 선언!\n• ★ 핵심: 저격에 적중당한 족보는 포카드라도 [죽은 패]가 되며, 살아남은 최고 패가 팟 독식!",
                        AnimTitle = "1등 패(7 트리플) 저격 무효화 → 2등 패 역전 승리 시연",
                        ControlSteps = new[]
                        {
                            "베팅 라운드: 공유 카드와 내 타로 패 2장을 보고 [체크 / 콜 / 레이즈 / 폴드]를 선택하세요.",
                            "저격 선언: 쇼다운 직전 [족보 종류]와 [기준 숫자(풀하우스는 트리플 숫자!)]를 골라 저격하세요.",
                            "상대 1등 패를 저격해 무효화하고 팟을 쟁취! 75칩을 모으면 즉시 생존 확정됩니다!"
                        },
                        ProTip = "너무 노골적인 1등 패는 저격 1순위! 가끔은 한 단계 낮은 2등 패로 생존해 역전승을 노리세요."
                    };
            }
        }
    }
}
