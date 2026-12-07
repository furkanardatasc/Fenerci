using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fenerci
{
    /// <summary>Dil değişince metni kendiliğinden güncelleyen etiket.</summary>
    public class LocText : MonoBehaviour
    {
        public string key;
        public string prefix = "", suffix = "";
        Text text;
        void Awake() { text = GetComponent<Text>(); }
        void OnEnable() { Loc.Changed += Refresh; Refresh(); }
        void OnDisable() { Loc.Changed -= Refresh; }
        public void Refresh() { if (text == null) text = GetComponent<Text>(); if (text) text.text = prefix + Loc.Get(key) + suffix; }
    }

    /// <summary>uGUI nesnelerini kodla kurmak için yardımcılar. Referans çözünürlük 1280x720 (yatay telefon).</summary>
    public static class UIKit
    {
        public static readonly Color Ink = new Color(0.91f, 0.89f, 0.82f);
        public static readonly Color InkDim = new Color(0.91f, 0.89f, 0.82f, 0.55f);
        public static readonly Color Panel = new Color(0.03f, 0.035f, 0.06f, 0.92f);
        public static readonly Color ButtonBg = new Color(0.06f, 0.065f, 0.1f, 0.85f);
        public static readonly Color Accent = new Color(1f, 0.74f, 0.42f);

        static Font font;
        public static Font Font => font ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static Canvas Canvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1280, 720);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            s.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Image(Transform parent, Color c, Sprite s = null, string name = "img")
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c; img.sprite = s;
            img.raycastTarget = false;
            return img;
        }

        public static Text Text(Transform parent, string content, int size, TextAnchor anchor, Color color, FontStyle style = FontStyle.Normal, string name = "text")
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.text = content; t.fontSize = size; t.alignment = anchor; t.color = color; t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Text LText(Transform parent, string key, int size, TextAnchor anchor, Color color, FontStyle style = FontStyle.Normal)
        {
            var t = Text(parent, Loc.Get(key), size, anchor, color, style, key);
            t.gameObject.AddComponent<LocText>().key = key;
            return t;
        }

        public static void Shadowed(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.8f); s.effectDistance = new Vector2(2, -2);
        }

        /// <summary>Dokunmaya uygun büyük buton. key null ise label sabit metindir.</summary>
        public static Button Button(Transform parent, string key, Action onClick, Vector2 size, int fontSize = 30, string label = null)
        {
            var rt = Rect(parent, "btn_" + (key ?? label));
            rt.sizeDelta = size;
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = size.x; le.preferredHeight = size.y;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = ButtonBg;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.91f, 0.89f, 0.82f, 0.35f); outline.effectDistance = new Vector2(1.5f, -1.5f);
            var b = rt.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = new Color(1.3f, 1.3f, 1.4f); cb.pressedColor = new Color(1.8f, 1.6f, 1.3f); cb.selectedColor = Color.white;
            cb.colorMultiplier = 2f; cb.fadeDuration = 0.08f;
            b.colors = cb;
            b.onClick.AddListener(() => { Sfx.I?.Play("ui", 0.7f); onClick?.Invoke(); });
            var t = key != null ? LText(rt, key, fontSize, TextAnchor.MiddleCenter, Ink) : Text(rt, label, fontSize, TextAnchor.MiddleCenter, Ink);
            Stretch(t.rectTransform);
            return b;
        }

        public static Slider Slider(Transform parent, float value, Action<float> onChange, Vector2 size)
        {
            var rt = Rect(parent, "slider");
            rt.sizeDelta = size;
            var le = rt.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = size.x; le.preferredHeight = size.y;
            var bg = Image(rt, new Color(1, 1, 1, 0.12f), null, "bg");
            var bgr = bg.rectTransform; bgr.anchorMin = new Vector2(0, 0.4f); bgr.anchorMax = new Vector2(1, 0.6f); bgr.offsetMin = bgr.offsetMax = Vector2.zero;
            var fillArea = Rect(rt, "fillArea"); fillArea.anchorMin = new Vector2(0, 0.4f); fillArea.anchorMax = new Vector2(1, 0.6f); fillArea.offsetMin = fillArea.offsetMax = Vector2.zero;
            var fill = Image(fillArea, Accent, null, "fill"); fill.rectTransform.sizeDelta = Vector2.zero;
            var handleArea = Rect(rt, "handleArea"); Stretch(handleArea); handleArea.offsetMin = new Vector2(size.y / 2, 0); handleArea.offsetMax = new Vector2(-size.y / 2, 0);
            var handle = Image(handleArea, Ink, Art.Disc, "handle"); handle.rectTransform.sizeDelta = new Vector2(size.y, size.y);
            handle.raycastTarget = true;
            var s = rt.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = 0; s.maxValue = 1; s.value = value;
            s.onValueChanged.AddListener(v => onChange?.Invoke(v));
            // bütün çubuğa dokunulabilsin diye görünmez yakalama alanı
            var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
            return s;
        }

        public static RectTransform Column(Transform parent, string name, float spacing, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect(parent, name);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childAlignment = align;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = v.childForceExpandHeight = false;
            var f = rt.gameObject.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize; f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            return rt;
        }

        public static RectTransform Row(Transform parent, string name, float spacing)
        {
            var rt = Rect(parent, name);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            var f = rt.gameObject.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize; f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            return rt;
        }

        /// <summary>Layout içinde sabit boyutlu metin.</summary>
        public static Text Fixed(Text t, float w, float h)
        {
            var le = t.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = h;
            return t;
        }
    }
}
