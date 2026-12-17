using System;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Dark-Fantasy Gilded Obsidian & Antique Gold Responsive Mobile/Tablet UI Factory.
    /// Integrates Diablo/WoW-grade 2.5D frames, ancient scrolls, wax-sealed postcards,
    /// gilded leaf banners, crisp Korean NanumGothic TTF fonts with high-legibility sizing,
    /// strict raycastTarget discipline, childControlHeight = true, and sub-Canvas overlays.
    /// </summary>
    public static class UIFactory
    {
        public static readonly Color BgDark = new Color32(14, 17, 26, 255);
        public static readonly Color BgBackdrop = new Color32(9, 11, 18, 255);
        public static readonly Color Panel = new Color32(23, 28, 42, 255);
        public static readonly Color PanelLight = new Color32(34, 42, 62, 255);
        public static readonly Color Gold = new Color32(228, 188, 86, 255);
        public static readonly Color GoldDim = new Color32(148, 118, 52, 255);
        public static readonly Color Crimson = new Color32(228, 72, 90, 255);
        public static readonly Color Blue = new Color32(82, 166, 255, 255);
        public static readonly Color Emerald = new Color32(52, 212, 120, 255);
        public static readonly Color Amber = new Color32(245, 168, 42, 255);
        public static readonly Color Purple = new Color32(172, 114, 255, 255);
        public static readonly Color TextMain = new Color32(246, 243, 234, 255);
        public static readonly Color TextMuted = new Color32(190, 198, 216, 255);
        public static readonly Color TextDark = new Color32(22, 16, 10, 255);
        public static readonly Color TextScrollInk = new Color32(36, 24, 14, 255);

        private static Font _regularFont;
        private static Font _boldFont;

        public static Font RegularFont
        {
            get
            {
                if (_regularFont == null)
                {
                    _regularFont = Resources.Load<Font>("Fonts/MindArenaKR-Regular");
                    if (_regularFont == null)
                        _regularFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_regularFont == null)
                        _regularFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return _regularFont;
            }
        }

        public static Font BoldFont
        {
            get
            {
                if (_boldFont == null)
                {
                    _boldFont = Resources.Load<Font>("Fonts/MindArenaKR-Bold");
                    if (_boldFont == null)
                        _boldFont = RegularFont;
                }
                return _boldFont;
            }
        }

        public static Font DefaultFont => RegularFont;

        public static LayoutElement SetLayoutHeight(Component target, float preferred, float min = -1f, float flexible = 0f)
        {
            var le = target.GetComponent<LayoutElement>();
            if (le == null) le = target.gameObject.AddComponent<LayoutElement>();
            le.minHeight = min >= 0f ? min : preferred;
            le.preferredHeight = preferred;
            le.flexibleHeight = flexible;
            return le;
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color bgColor, bool stretch = true, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            if (stretch)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            var img = go.GetComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = raycast;
            return rt;
        }

        public static RectTransform CreateImage(Transform parent, string name, Sprite sprite, Color tint,
            bool stretch = true, bool raycast = false, bool sliced = false, bool preserveAspect = false)
        {
            var rt = CreatePanel(parent, name, sprite != null ? tint : Panel, stretch, raycast);
            var img = rt.GetComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
                img.preserveAspect = preserveAspect && !sliced;
            }
            return rt;
        }

        /// <summary>
        /// Creates a Diablo/WoW 9-sliced gilded-obsidian panel frame.
        /// </summary>
        public static RectTransform CreateOrnamentalPanel(Transform parent, string name, Color? tint = null,
            bool stretch = false, bool raycast = false)
        {
            var sp = ArtLibrary.PanelFrame9Slice;
            return CreateImage(parent, name, sp, tint ?? Color.white, stretch, raycast, sliced: sp != null);
        }

        /// <summary>
        /// Creates a gilded vintage postcard frame (with bottom-right crimson devil wax seal).
        /// </summary>
        public static RectTransform CreatePostcardPanel(Transform parent, string name, bool stretch = false, bool raycast = false)
        {
            var sp = ArtLibrary.CardPostcardFrame;
            return CreateImage(parent, name, sp, Color.white, stretch, raycast, sliced: false, preserveAspect: false);
        }

        /// <summary>
        /// Creates an ornate ancient scroll (족자/두루마리) description card with warm parchment interior
        /// and crisp dark espresso ink text safely nested inside the scroll rollers.
        /// </summary>
        public static (RectTransform Card, Text Label) CreateScrollCard(
            Transform parent, string name, string text, int fontSize = 26,
            float preferredHeight = 220f, float minHeight = -1f, float flexible = 0f,
            TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Bold)
        {
            var sp = ArtLibrary.CardScrollParchment;
            var card = CreateImage(parent, name, sp, Color.white, stretch: false, raycast: false, sliced: false, preserveAspect: false);
            SetLayoutHeight(card, preferredHeight, minHeight, flexible);

            var lbl = CreateText(card, text, fontSize, sp != null ? TextScrollInk : TextMain, align, style, bestFit: true, minBestFit: 20);
            lbl.lineSpacing = 1.22f;
            // Normalized insets keep text 100% clear of the top/bottom ebony scroll rollers and side fringes
            lbl.rectTransform.anchorMin = new Vector2(0.085f, 0.16f);
            lbl.rectTransform.anchorMax = new Vector2(0.915f, 0.84f);
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;
            return (card, lbl);
        }

        /// <summary>
        /// Creates a sculpted gilded autumn-leaf & vine banner plaque (나뭇잎 장식 카드/배너).
        /// </summary>
        public static (RectTransform Banner, Text Label) CreateLeafBanner(
            Transform parent, string name, string text, int fontSize = 26, Color? textColor = null,
            float height = 68f, FontStyle style = FontStyle.Bold)
        {
            var sp = ArtLibrary.CardLeafBanner;
            var banner = CreateImage(parent, name, sp, Color.white, stretch: false, raycast: false, sliced: false, preserveAspect: false);
            SetLayoutHeight(banner, height);

            var lbl = CreateText(banner, text, fontSize, textColor ?? Gold, TextAnchor.MiddleCenter, style, bestFit: true, minBestFit: 19);
            lbl.rectTransform.anchorMin = new Vector2(0.08f, 0.12f);
            lbl.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;
            AddTextShadow(lbl, 1.5f, -1.5f);
            return (banner, lbl);
        }

        public static Shadow AddTextShadow(Graphic target, float x = 1.6f, float y = -1.6f, byte alpha = 210)
        {
            var sh = target.gameObject.GetComponent<Shadow>();
            if (sh == null) sh = target.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color32(6, 8, 12, alpha);
            sh.effectDistance = new Vector2(x, y);
            return sh;
        }

        public static Outline AddTextOutline(Graphic target, Color? color = null, float dist = 1.8f)
        {
            var ol = target.gameObject.GetComponent<Outline>();
            if (ol == null) ol = target.gameObject.AddComponent<Outline>();
            ol.effectColor = color ?? new Color32(10, 12, 18, 235);
            ol.effectDistance = new Vector2(dist, -dist);
            return ol;
        }

        /// <summary>
        /// Creates crisp text using real Regular / Bold TTF weights (NEVER algorithmic faux-bold!)
        /// with enlarged mobile-friendly bestFit floor and disabled raycastTarget.
        /// </summary>
        public static Text CreateText(Transform parent, string text, int fontSize, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal,
            bool bestFit = false, int minBestFit = -1)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = (style == FontStyle.Bold || style == FontStyle.BoldAndItalic) ? BoldFont : RegularFont;
            t.fontStyle = (style == FontStyle.Italic || style == FontStyle.BoldAndItalic) ? FontStyle.Italic : FontStyle.Normal;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.lineSpacing = 1.18f;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            if (bestFit)
            {
                t.resizeTextForBestFit = true;
                int floor = minBestFit > 0 ? minBestFit : Mathf.Max(18, fontSize - 8);
                t.resizeTextMinSize = Mathf.Min(floor, fontSize);
                t.resizeTextMaxSize = fontSize;
            }
            return t;
        }

        /// <summary>
        /// Maps semantic UI colors onto our QA-approved Diablo/WoW 2.5D button sprites
        /// without muddying the gilded antique-gold rims.
        /// </summary>
        public static void ApplyButtonTheme(Image img, Text label, Color semanticBg, Color requestedTextColor)
        {
            var darkBtn = ArtLibrary.ButtonFrame9Slice;
            var goldBtn = ArtLibrary.ButtonGold9Slice;
            if (darkBtn == null && goldBtn == null)
            {
                img.color = semanticBg;
                if (label != null) label.color = requestedTextColor;
                return;
            }

            bool isGoldHero = ColorApprox(semanticBg, Gold) || ColorApprox(semanticBg, Amber);
            bool isEmeraldHero = ColorApprox(semanticBg, Emerald);
            bool isCrimson = ColorApprox(semanticBg, Crimson);
            bool isBlue = ColorApprox(semanticBg, Blue);
            bool isPurple = ColorApprox(semanticBg, Purple);
            bool isDimBg = ColorApprox(semanticBg, BgDark) || ColorApprox(semanticBg, Panel);

            if (isGoldHero && goldBtn != null)
            {
                img.sprite = goldBtn;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                if (label != null) label.color = TextDark;
            }
            else if (isEmeraldHero && goldBtn != null)
            {
                img.sprite = goldBtn;
                img.type = Image.Type.Sliced;
                img.color = new Color32(142, 245, 178, 255);
                if (label != null) label.color = TextDark;
            }
            else if (darkBtn != null)
            {
                img.sprite = darkBtn;
                img.type = Image.Type.Sliced;
                if (isCrimson)
                    img.color = new Color32(255, 132, 146, 255);
                else if (isBlue)
                    img.color = new Color32(150, 208, 255, 255);
                else if (isPurple)
                    img.color = new Color32(224, 176, 255, 255);
                else if (isDimBg)
                    img.color = new Color32(168, 174, 192, 255);
                else
                    img.color = Color.white;

                if (label != null) label.color = requestedTextColor;
            }
            else
            {
                img.color = semanticBg;
                if (label != null) label.color = requestedTextColor;
            }
        }

        private static bool ColorApprox(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.08f &&
                   Mathf.Abs(a.g - b.g) < 0.08f &&
                   Mathf.Abs(a.b - b.b) < 0.08f;
        }

        public static Button CreateButton(Transform parent, string label, Color bg, Color textColor,
            Action onClick, int fontSize = 27, float height = 78f)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = true;

            var le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.08f, 1.06f, 1.02f, 1f);
            colors.pressedColor = new Color(0.80f, 0.78f, 0.76f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.60f, 0.72f);
            colors.fadeDuration = 0.06f;
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var txt = CreateText(go.transform, label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 18);
            var trt = txt.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(18, 6);
            trt.offsetMax = new Vector2(-18, -6);

            ApplyButtonTheme(img, txt, bg, textColor);
            if (txt.color != TextDark)
                AddTextShadow(txt, 1.4f, -1.4f, 195);

            return btn;
        }

        public static InputField CreateInputField(Transform parent, string placeholder, int fontSize = 26, float height = 68f)
        {
            var go = new GameObject("InputField", typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            var frame = ArtLibrary.PanelFrame9Slice;
            if (frame != null)
            {
                img.sprite = frame;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = PanelLight;
            }
            img.raycastTarget = true;

            var le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            var ph = CreateText(go.transform, placeholder, fontSize, TextMuted, TextAnchor.MiddleLeft);
            Stretch(ph.rectTransform, 22, 6);
            var txt = CreateText(go.transform, "", fontSize, TextMain, TextAnchor.MiddleLeft);
            Stretch(txt.rectTransform, 22, 6);

            var field = go.GetComponent<InputField>();
            field.textComponent = txt;
            field.placeholder = ph;
            return field;
        }

        public static RectTransform CreateVBox(Transform parent, string name, float spacing = 12f, int pad = 18)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            var v = go.GetComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return go.GetComponent<RectTransform>();
        }

        public static RectTransform CreateHBox(Transform parent, string name, float spacing = 12f, float height = 78f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var h = go.GetComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            return go.GetComponent<RectTransform>();
        }

        /// <summary>
        /// Creates a smooth vertical ScrollView with RectMask2D and ContentSizeFitter so content
        /// never overlaps or clips off-screen on compact or landscape tablet windows.
        /// </summary>
        public static (ScrollRect Scroll, RectTransform Content) CreateScrollView(Transform parent, string name, float spacing = 14f, int pad = 20)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(RectMask2D));
            root.transform.SetParent(parent, false);
            var rootRt = root.GetComponent<RectTransform>();
            Stretch(rootRt);

            var bg = root.GetComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.001f); // Transparent raycast catcher for drag scrolling
            bg.raycastTarget = true;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(root.transform, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            var v = contentGo.GetComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = root.GetComponent<ScrollRect>();
            sr.viewport = rootRt;
            sr.content = contentRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 32f;

            return (sr, contentRt);
        }

        /// <summary>
        /// Creates a dedicated nested Canvas + GraphicRaycaster overlay so modal clicks never trigger
        /// mesh/layout rebuilds on complex underlying boards (e.g., 225-cell Gomoku).
        /// </summary>
        public static RectTransform CreateSubCanvasOverlay(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt);

            var canvas = go.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;
            return rt;
        }

        /// <summary>
        /// Creates a flex container holding a guaranteed 1:1 square board via AspectRatioFitter(FitInParent).
        /// Cells placed inside BoardSquare using normalized anchors align 1:1 with visuals on every tablet/phone.
        /// </summary>
        public static (RectTransform OuterHolder, RectTransform BoardSquare) CreateSquareBoardContainer(
            Transform parent, string name, Color outerBg, Color boardBg, float minHeight = 520f, float pad = 16f, Sprite boardSprite = null)
        {
            var outer = CreateOrnamentalPanel(parent, name, Color.white, stretch: false, raycast: false);
            SetLayoutHeight(outer, preferred: 880f, min: minHeight, flexible: 1f);

            var inset = new GameObject("BoardInset", typeof(RectTransform));
            inset.transform.SetParent(outer, false);
            var insetRt = inset.GetComponent<RectTransform>();
            Stretch(insetRt, pad, pad);

            var square = boardSprite != null
                ? CreateImage(insetRt, "BoardSquare", boardSprite, Color.white, stretch: true, raycast: false, sliced: false, preserveAspect: false)
                : CreatePanel(insetRt, "BoardSquare", boardBg, stretch: true, raycast: false);
            var fitter = square.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1f;

            return (outer, square);
        }

        public static void SetNormalizedAnchors(RectTransform rt, float minX, float minY, float maxX, float maxY)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void Stretch(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        public static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
        }

        public static (RectTransform Bar, Text Title, Text Subtitle) BuildTopBarWithRefs(
            Transform parent, string title, string subtitle, Action onBack, Action onHelp = null)
        {
            var bar = CreateOrnamentalPanel(parent, "TopBar", Color.white, stretch: false, raycast: false);
            SetLayoutHeight(bar, 118f);

            var backBtn = CreateButton(bar, "← 로비", PanelLight, Gold, onBack, 25, 68f);
            var brt = backBtn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0, 0.5f);
            brt.anchorMax = new Vector2(0, 0.5f);
            brt.pivot = new Vector2(0, 0.5f);
            brt.anchoredPosition = new Vector2(18, 0);
            brt.sizeDelta = new Vector2(158, 68);

            float rightPad = onHelp != null ? 182f : 24f;
            var t = CreateText(bar, title, 36, Gold, TextAnchor.MiddleCenter, FontStyle.Bold, bestFit: true, minBestFit: 22);
            AddTextShadow(t, 1.8f, -1.8f);
            t.rectTransform.anchorMin = new Vector2(0, 0.48f);
            t.rectTransform.anchorMax = new Vector2(1, 0.94f);
            t.rectTransform.offsetMin = new Vector2(184, 0);
            t.rectTransform.offsetMax = new Vector2(-rightPad, 0);

            var sub = CreateText(bar, subtitle, 24, TextMain, TextAnchor.MiddleCenter, FontStyle.Normal, bestFit: true, minBestFit: 18);
            AddTextShadow(sub, 1.2f, -1.2f, 180);
            sub.rectTransform.anchorMin = new Vector2(0, 0.08f);
            sub.rectTransform.anchorMax = new Vector2(1, 0.48f);
            sub.rectTransform.offsetMin = new Vector2(184, 0);
            sub.rectTransform.offsetMax = new Vector2(-rightPad, 0);

            if (onHelp != null)
            {
                var helpBtn = CreateButton(bar, "? 규칙", Emerald, TextDark, onHelp, 25, 68f);
                var hrt = helpBtn.GetComponent<RectTransform>();
                hrt.anchorMin = new Vector2(1, 0.5f);
                hrt.anchorMax = new Vector2(1, 0.5f);
                hrt.pivot = new Vector2(1, 0.5f);
                hrt.anchoredPosition = new Vector2(-18, 0);
                hrt.sizeDelta = new Vector2(154, 68);
            }

            return (bar, t, sub);
        }

        public static RectTransform BuildTopBar(Transform parent, string title, string subtitle, Action onBack, Action onHelp = null)
        {
            return BuildTopBarWithRefs(parent, title, subtitle, onBack, onHelp).Bar;
        }
    }
}
