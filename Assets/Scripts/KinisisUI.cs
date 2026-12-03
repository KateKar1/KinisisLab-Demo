using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;
//Βοηθητική κλάση της διεπαφής: περιέχει την παλέτα χρωμάτων της εφαρμογής και κοινές συναρτήσεις για τη δημιουργία των στοιχείων της διεπαφής (κείμενα, κουμπιά, πεδία εισαγωγής, κάρτες), εξασφαλίζοντας ενιαία εμφάνιση σε όλες τις οθόνες. Επιπλέον, εφαρμόζει τις ρυθμίσεις προσβασιμότητας για το μέγεθος του κειμένου και την υψηλή αντίθεση.
public static class KinisisUI
{
    static KinisisTheme theme;

    public static KinisisTheme Theme
    {
        get
        {
            if (theme == null)
            {
                theme = Resources.Load<KinisisTheme>("KinisisTheme");
                if (theme == null) Debug.LogError("KinisisUI: βάλε το KinisisTheme μέσα σε φάκελο Assets/Resources.");
            }
            return theme;
        }
    }

    public static readonly Color PageEdge = Hex("#080D1A");
    public static readonly Color PageCenter = Hex("#0F1E3A");
    public static readonly Color Card = new Color(17 / 255f, 24 / 255f, 39 / 255f, 0.9f);
    public static readonly Color Field = Hex("#0D1726");
    public static readonly Color Cyan = Hex("#22D3EE");
    public static readonly Color Amber = Hex("#F59E0B");
    public static readonly Color Green = Hex("#34D399");
    public static readonly Color Error = Hex("#F87171");
    public static readonly Color Title = Hex("#F0F9FF");
    public static readonly Color Body = Hex("#94A3B8");
    public static readonly Color Faint = Hex("#475569");
    public static readonly Color Disabled = new Color(69 / 255f, 85 / 255f, 108 / 255f, 0.4f);
    public static readonly Color Disc = new Color(12 / 255f, 22 / 255f, 40 / 255f, 0.95f);
    public static readonly Color RayColor = Hex("#2E476B");
    public static readonly Color CardEdge = WithAlpha(Cyan, 0.25f);

    class TextEntry
    {
        public TextMeshProUGUI tmp;
        public float baseSize;
        public Color beforeContrast;
        public bool contrastApplied;
    }

    static readonly List<TextEntry> texts = new List<TextEntry>();

    public static GameObject NewCanvas(string name, int order)
    {
        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        return root;
    }

    public static RectTransform Frame(Transform parent, string name = "Frame")
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1920, 1080);
        return rt;
    }

    public static void Background(Transform parent)
    {
        var bg = Img(parent, "Background", PageEdge);
        bg.raycastTarget = true;
        Stretch(bg.rectTransform);

        if (Theme != null && Theme.glow != null)
        {
            var center = Img(parent, "CenterGradient", PageCenter);
            center.sprite = Theme.glow;
            Stretch(center.rectTransform);
        }
    }

    public static Image Img(Transform parent, string name, Color color, Sprite sprite = null)
    {
        var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(parent, false);
        img.color = color;
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    public static Image Rounded(Transform parent, string name, Color color, float roundness)
    {
        var img = Img(parent, name, color);
        if (Theme != null && Theme.rounded != null)
        {
            img.sprite = Theme.rounded;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = roundness;
        }
        return img;
    }

    public static Image Circle(Transform parent, string name, Color color) =>
        Img(parent, name, color, Theme != null ? Theme.circle : null);

    public static Image Glow(Transform parent, string name, Color color) =>
        Img(parent, name, color, Theme != null ? Theme.glow : null);

    public static TextMeshProUGUI Label(Transform parent, float x, float y, float w, float h, string text,
                                        float size, Color color, bool bold = false,
                                        TextAlignmentOptions align = TextAlignmentOptions.Left, float spacing = 0f)
    {
        var tmp = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        tmp.transform.SetParent(parent, false);

        if (bold && Theme != null && Theme.boldFont != null)
        {
            tmp.font = Theme.boldFont;
            tmp.fontStyle = FontStyles.Normal;
        }
        else
        {
            if (Theme != null && Theme.font != null) tmp.font = Theme.font;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        }

        tmp.text = text;
        tmp.enableAutoSizing = true;
        tmp.color = color;
        tmp.alignment = align;
        tmp.characterSpacing = spacing;
        tmp.raycastTarget = false;
        TopLeft(tmp.rectTransform, x, y, w, h);

        var entry = new TextEntry { tmp = tmp, baseSize = size };
        texts.Add(entry);
        ApplyText(entry);
        return tmp;
    }

    public static void RefreshText()
    {
        for (int i = texts.Count - 1; i >= 0; i--)
        {
            if (texts[i].tmp == null) { texts.RemoveAt(i); continue; }
            ApplyText(texts[i]);
        }
    }

    static void ApplyText(TextEntry e)
    {
        float scale = AccessibilitySettings.TextScale;
        e.tmp.fontSizeMax = e.baseSize * scale;
        e.tmp.fontSizeMin = e.baseSize * 0.6f;
        e.tmp.fontSize = e.baseSize * scale;

        if (AccessibilitySettings.HighContrast)
        {
            if (!e.contrastApplied)
            {
                Color c = Contrast(e.tmp.color);
                if (c != e.tmp.color)
                {
                    e.beforeContrast = e.tmp.color;
                    e.tmp.color = c;
                    e.contrastApplied = true;
                }
            }
        }
        else if (e.contrastApplied)
        {
            if (e.tmp.color == WithAlpha(Title, e.beforeContrast.a))
                e.tmp.color = e.beforeContrast;
            e.contrastApplied = false;
        }
    }

    public static Button OnClick(Graphic target, UnityAction action)
    {
        target.raycastTarget = true;
        var b = target.gameObject.AddComponent<Button>();
        b.targetGraphic = target;
        b.onClick.AddListener(action);
        return b;
    }

    public static TextMeshProUGUI TextButton(Transform parent, float x, float y, float w, float h, string text,
                                             float size, Color color, TextAlignmentOptions align, UnityAction action)
    {
        var t = Label(parent, x, y, w, h, text, size, color, true, align);
        OnClick(t, action);
        return t;
    }

    public static TMP_InputField InputBox(Transform parent, float x, float y, float w, float h,
                                          string placeholder, float size, int limit = 12)
    {
        var holder = Img(parent, "Input", Color.clear);
        holder.raycastTarget = true;
        TopLeft(holder.rectTransform, x, y, w, h);

        var area = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        area.SetParent(holder.transform, false);
        Stretch(area);

        var hint = Label(area, 0, 0, w, h, placeholder, size, Faint, false, TextAlignmentOptions.MidlineLeft);
        Stretch(hint.rectTransform);
        var value = Label(area, 0, 0, w, h, "", size, Title, false, TextAlignmentOptions.MidlineLeft);
        Stretch(value.rectTransform);

        var field = holder.gameObject.AddComponent<TMP_InputField>();
        field.targetGraphic = holder;
        field.textViewport = area;
        field.textComponent = value;
        field.placeholder = hint;
        field.characterLimit = limit;
        field.customCaretColor = true;
        field.caretColor = Cyan;
        field.caretWidth = 2;
        field.selectionColor = WithAlpha(Cyan, 0.3f);
        if (Theme != null && Theme.font != null) field.fontAsset = Theme.font;
        return field;
    }

    public static RectTransform Star(Transform parent, float diameter, float rayLength, Image[] rays, out Image dot)
    {
        var star = new GameObject("Star", typeof(RectTransform)).GetComponent<RectTransform>();
        star.SetParent(parent, false);

        var edge = Circle(star, "Edge", WithAlpha(Cyan, 0.15f));
        Center(edge.rectTransform, 0, 0, diameter, diameter);
        var disc = Circle(star, "Disc", Disc);
        Center(disc.rectTransform, 0, 0, diameter - 4, diameter - 4);

        for (int i = 0; i < 8; i++)
        {
            var r = Img(star, "Ray" + i, RayColor);
            var rt = r.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(4f, rayLength);
            rt.localRotation = Quaternion.Euler(0f, 0f, -45f * i);
            if (rays != null && i < rays.Length) rays[i] = r;
        }

        dot = Circle(star, "CenterDot", Color.white);
        float d = Mathf.Max(10f, diameter * 0.06f);
        Center(dot.rectTransform, 0, 0, d, d);
        return star;
    }

    public static void TopLeft(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x + w / 2f, -(y + h / 2f));
    }

    public static void Center(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, y);
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

    public static Color Contrast(Color c)
    {
        Color.RGBToHSV(c, out float h, out float sat, out float v);
        if (sat < 0.35f && v > 0.2f && v < 0.85f) return WithAlpha(Title, c.a);
        return c;
    }

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }
}