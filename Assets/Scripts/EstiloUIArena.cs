using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared modern look for combat HUD, pause and arena menus.</summary>
public static class EstiloUIArena
{
    public static readonly Color Overlay = new Color(0.03f, 0.05f, 0.09f, 0.78f);
    public static readonly Color Panel = new Color(0.07f, 0.10f, 0.16f, 0.88f);
    public static readonly Color PanelSoft = new Color(0.10f, 0.14f, 0.22f, 0.72f);
    public static readonly Color TextPrimary = new Color(0.95f, 0.97f, 1f, 1f);
    public static readonly Color TextMuted = new Color(0.72f, 0.80f, 0.90f, 1f);
    public static readonly Color Accent = new Color(0.28f, 0.78f, 0.92f, 1f);
    public static readonly Color Resume = new Color(0.16f, 0.62f, 0.58f, 0.96f);
    public static readonly Color Skip = new Color(0.86f, 0.58f, 0.18f, 0.96f);
    public static readonly Color Danger = new Color(0.72f, 0.22f, 0.28f, 0.96f);
    public static readonly Color Neutral = new Color(0.18f, 0.28f, 0.42f, 0.96f);
    public static readonly Color Disabled = new Color(0.22f, 0.24f, 0.28f, 0.82f);
    public static readonly Color Track = new Color(0.05f, 0.07f, 0.11f, 0.92f);
    public static readonly Color PlayerA = new Color(0.18f, 0.86f, 0.52f, 1f);
    public static readonly Color PlayerB = new Color(0.42f, 0.98f, 0.78f, 1f);
    public static readonly Color EnemyA = new Color(0.96f, 0.28f, 0.38f, 1f);
    public static readonly Color EnemyB = new Color(1f, 0.55f, 0.32f, 1f);
    public static readonly Color GuardA = new Color(0.22f, 0.72f, 0.98f, 1f);
    public static readonly Color GuardB = new Color(0.55f, 0.92f, 1f, 1f);

    static Font font;
    static Sprite rounded;
    static Sprite roundedSoft;
    static Sprite playerFill;
    static Sprite enemyFill;
    static Sprite guardFill;
    static Sprite white;

    public static Font Font
    {
        get
        {
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static Sprite Rounded => rounded ? rounded : rounded = MakeRounded(64, 18, Color.white);
    public static Sprite RoundedSoft => roundedSoft ? roundedSoft : roundedSoft = MakeRounded(64, 24, Color.white);
    public static Sprite White => white ? white : white = MakeSolid(Color.white);
    public static Sprite PlayerFill => playerFill ? playerFill : playerFill = MakeGradient(PlayerA, PlayerB);
    public static Sprite EnemyFill => enemyFill ? enemyFill : enemyFill = MakeGradient(EnemyA, EnemyB);
    public static Sprite GuardFill => guardFill ? guardFill : guardFill = MakeGradient(GuardA, GuardB);

    public static void ApplyCanvas(Canvas canvas)
    {
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (!scaler) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        if (!canvas.GetComponent<GraphicRaycaster>()) canvas.gameObject.AddComponent<GraphicRaycaster>();
    }

    public static Image MakeImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.type = sprite && sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static Text MakeText(string name, Transform parent, int size, TextAnchor alignment, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text text = go.GetComponent<Text>();
        text.font = Font;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.55f);
        outline.effectDistance = new Vector2(1.2f, -1.2f);
        return text;
    }

    public static Button MakeButton(string name, Transform parent, string label, Color color, UnityEngine.Events.UnityAction action, bool interactable = true)
    {
        Image image = MakeImage(name, parent, Rounded, interactable ? color : Disabled);
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.interactable = interactable;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.7f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        if (action != null) button.onClick.AddListener(action);

        Text text = MakeText("Texto", image.transform, 26, TextAnchor.MiddleCenter, interactable ? TextPrimary : TextMuted);
        Stretch(text.rectTransform);
        text.text = label;
        return button;
    }

    public static Slider MakeSlider(string name, Transform parent, float min, float max, float value, UnityEngine.Events.UnityAction<float> onChanged)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Slider));
        root.transform.SetParent(parent, false);
        Slider slider = root.GetComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight;

        Image background = MakeImage("Fondo", root.transform, Rounded, Track);
        Stretch(background.rectTransform);
        background.raycastTarget = true;
        background.rectTransform.offsetMin = new Vector2(0f, 12f);
        background.rectTransform.offsetMax = new Vector2(0f, -12f);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(root.transform, false);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0.28f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.72f);
        fillAreaRect.offsetMin = new Vector2(10f, 0f);
        fillAreaRect.offsetMax = new Vector2(-10f, 0f);

        Image fill = MakeImage("Fill", fillArea.transform, Rounded, Accent);
        Stretch(fill.rectTransform);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(root.transform, false);
        RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
        Stretch(handleAreaRect);
        handleAreaRect.offsetMin = new Vector2(12f, 0f);
        handleAreaRect.offsetMax = new Vector2(-12f, 0f);

        Image handle = MakeImage("Handle", handleArea.transform, Rounded, TextPrimary);
        handle.raycastTarget = true;
        handle.rectTransform.sizeDelta = new Vector2(24f, 24f);

        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.value = value;
        if (onChanged != null) slider.onValueChanged.AddListener(onChanged);
        return slider;
    }

    public static void PaintButton(Button button, Color color, bool interactable)
    {
        if (!button) return;
        button.interactable = interactable;
        Image image = button.GetComponent<Image>();
        if (image) image.color = interactable ? color : Disabled;
        Text text = button.GetComponentInChildren<Text>();
        if (text) text.color = interactable ? TextPrimary : TextMuted;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static void Place(RectTransform rect, Vector2 anchor, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    static Sprite MakeSolid(Color color)
    {
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite MakeGradient(Color left, Color right)
    {
        const int w = 64;
        const int h = 16;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            float shine = Mathf.Lerp(0.82f, 1.12f, v);
            for (int x = 0; x < w; x++)
            {
                Color c = Color.Lerp(left, right, x / (float)(w - 1));
                c.r = Mathf.Clamp01(c.r * shine);
                c.g = Mathf.Clamp01(c.g * shine);
                c.b = Mathf.Clamp01(c.b * shine);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite MakeRounded(int size, int radius, Color color)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float r = radius;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Min(x, size - 1 - x);
            float dy = Mathf.Min(y, size - 1 - y);
            float alpha = 1f;
            if (dx < r && dy < r)
            {
                float dist = Vector2.Distance(new Vector2(dx, dy), new Vector2(r, r));
                alpha = Mathf.Clamp01(r - dist + 0.5f);
            }
            Color pixel = color;
            pixel.a *= alpha;
            tex.SetPixel(x, y, pixel);
        }
        tex.Apply(false, true);
        var border = new Vector4(radius, radius, radius, radius);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }
}
