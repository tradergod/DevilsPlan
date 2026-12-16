using System;
using UnityEngine;
using UnityEngine.UI;

namespace MindArena.UI
{
    /// <summary>
    /// Procedural Dark-Obsidian & Gold Mobile UI factory (1080x1920 Portrait UGUI).
    /// Zero external prefab/font dependencies — runs immediately on Unity 2022.3 LTS & Unity 6.
    /// </summary>
    public static class UIFactory
    {
        public static readonly Color BgDark = new Color32(14, 17, 26, 255);
        public static readonly Color Panel = new Color32(23, 28, 42, 255);
        public static readonly Color PanelLight = new Color32(34, 42, 62, 255);
        public static readonly Color Gold = new Color32(218, 178, 76, 255);
        public static readonly Color GoldDim = new Color32(140, 112, 46, 255);
        public static readonly Color Crimson = new Color32(224, 68, 86, 255);
        public static readonly Color Blue = new Color32(74, 158, 255, 255);
        public static readonly Color Emerald = new Color32(46, 204, 113, 255);
        public static readonly Color Amber = new Color32(245, 166, 35, 255);
        public static readonly Color Purple = new Color32(165, 105, 255, 255);
        public static readonly Color TextMain = new Color32(240, 244, 252, 255);
        public static readonly Color TextMuted = new Color32(162, 173, 196, 255);
        public static readonly Color TextDark = new Color32(18, 22, 32, 255);

        private static Font _cachedFont;

        public static Font DefaultFont
        {
            get
            {
                if (_cachedFont == null)
                {
                    _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_cachedFont == null)
                        _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return _cachedFont;
            }
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color bgColor, bool stretch = true)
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
            go.GetComponent<Image>().color = bgColor;
            return rt;
        }

        public static Text CreateText(Transform parent, string text, int fontSize, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Button CreateButton(Transform parent, string label, Color bg, Color textColor,
            Action onClick, int fontSize = 26, float height = 74f)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = bg;

            var le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var txt = CreateText(go.transform, label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            var trt = txt.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8, 4);
            trt.offsetMax = new Vector2(-8, -4);
            return btn;
        }

        public static InputField CreateInputField(Transform parent, string placeholder, int fontSize = 26, float height = 70f)
        {
            var go = new GameObject("InputField", typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = PanelLight;
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            var ph = CreateText(go.transform, placeholder, fontSize, TextMuted, TextAnchor.MiddleLeft);
            Stretch(ph.rectTransform, 16, 4);
            var txt = CreateText(go.transform, "", fontSize, TextMain, TextAnchor.MiddleLeft);
            Stretch(txt.rectTransform, 16, 4);

            var field = go.GetComponent<InputField>();
            field.textComponent = txt;
            field.placeholder = ph;
            return field;
        }

        public static RectTransform CreateVBox(Transform parent, string name, float spacing = 14f, int pad = 20)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            var v = go.GetComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.childControlWidth = true;
            v.childControlHeight = false;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return go.GetComponent<RectTransform>();
        }

        public static RectTransform CreateHBox(Transform parent, string name, float spacing = 12f, float height = 74f)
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

        public static RectTransform BuildTopBar(Transform parent, string title, string subtitle, Action onBack, Action onHelp = null)
        {
            var bar = CreatePanel(parent, "TopBar", Panel, false);
            var le = bar.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 110f;
            le.preferredHeight = 110f;

            var backBtn = CreateButton(bar, "← 로비", PanelLight, Gold, onBack, 24, 64f);
            var brt = backBtn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0, 0.5f);
            brt.anchorMax = new Vector2(0, 0.5f);
            brt.pivot = new Vector2(0, 0.5f);
            brt.anchoredPosition = new Vector2(18, 0);
            brt.sizeDelta = new Vector2(146, 64);

            float rightPad = onHelp != null ? 166f : 24f;
            var t = CreateText(bar, title, 32, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.anchorMin = new Vector2(0, 0.48f);
            t.rectTransform.anchorMax = new Vector2(1, 0.95f);
            t.rectTransform.offsetMin = new Vector2(174, 0);
            t.rectTransform.offsetMax = new Vector2(-rightPad, 0);

            var sub = CreateText(bar, subtitle, 20, TextMuted, TextAnchor.MiddleCenter);
            sub.rectTransform.anchorMin = new Vector2(0, 0.06f);
            sub.rectTransform.anchorMax = new Vector2(1, 0.48f);
            sub.rectTransform.offsetMin = new Vector2(174, 0);
            sub.rectTransform.offsetMax = new Vector2(-rightPad, 0);

            if (onHelp != null)
            {
                var helpBtn = CreateButton(bar, "? 규칙", PanelLight, Emerald, onHelp, 22, 64f);
                var hrt = helpBtn.GetComponent<RectTransform>();
                hrt.anchorMin = new Vector2(1, 0.5f);
                hrt.anchorMax = new Vector2(1, 0.5f);
                hrt.pivot = new Vector2(1, 0.5f);
                hrt.anchoredPosition = new Vector2(-18, 0);
                hrt.sizeDelta = new Vector2(138, 64);
            }

            return bar;
        }
    }
}
