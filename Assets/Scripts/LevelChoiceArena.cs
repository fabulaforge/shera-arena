using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Displays the three round-upgrade choices and temporarily freezes the game.</summary>
public static class LevelChoiceArena
{
    public static bool IsChoosing { get; private set; }

    static Action<int> choiceCallback;
    static GameObject uiRoot;
    static bool createdEventSystem;
    static float previousTimeScale;
    static CursorLockMode previousCursorLockState;
    static bool previousCursorVisible;

    static readonly string[] ChoiceNames = { "Daño", "Armadura", "Dash" };
    static readonly string[] ChoiceDescriptions =
    {
        "Aumenta el daño infligido un 5% por rango.",
        "Reduce el daño recibido por rango.",
        "Reduce la recarga del dash un 1,5% por rango."
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        if (uiRoot) UnityEngine.Object.Destroy(uiRoot);
        uiRoot = null;
        choiceCallback = null;
        IsChoosing = false;
        createdEventSystem = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterSceneCallback()
    {
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    /// <summary>Opens the upgrade selection. Callback indices are damage 0, armor 1, dash 2.</summary>
    public static void Show(Action<int> callback)
    {
        if (IsChoosing) return;

        IsChoosing = true;
        choiceCallback = callback;
        previousTimeScale = Time.timeScale;
        previousCursorLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        EnsureEventSystem();
        BuildUI();
    }

    static void EnsureEventSystem()
    {
        EventSystem eventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        if (!eventSystem)
        {
            GameObject eventObject = new GameObject("LevelChoice EventSystem", typeof(EventSystem));
            eventSystem = eventObject.GetComponent<EventSystem>();
            createdEventSystem = true;
        }

        foreach (BaseInputModule module in eventSystem.GetComponents<BaseInputModule>())
        {
            if (!(module is InputSystemUIInputModule)) module.enabled = false;
        }

        InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (!inputModule)
        {
            inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }
        inputModule.enabled = true;
    }

    static void BuildUI()
    {
        uiRoot = new GameObject("LevelChoiceArena UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = uiRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;

        CanvasScaler scaler = uiRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Image backdrop = CreateImage("Backdrop", uiRoot.transform, new Color(0f, 0f, 0f, 0.82f));
        Stretch(backdrop.rectTransform);

        Text title = CreateText("Elige una mejora", uiRoot.transform, 40, TextAnchor.MiddleCenter);
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 0.72f);
        titleRect.sizeDelta = new Vector2(900f, 100f);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        for (int i = 0; i < ChoiceNames.Length; i++)
        {
            int index = i;
            GameObject buttonObject = new GameObject("Choice " + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(uiRoot.transform, false);
            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0.51f);
            buttonRect.anchoredPosition = new Vector2((i - 1) * 390f, 0f);
            buttonRect.sizeDelta = new Vector2(340f, 250f);

            Image buttonImage = buttonObject.GetComponent<Image>();
            buttonImage.color = new Color(0.12f, 0.2f, 0.29f, 1f);
            Button button = buttonObject.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.12f, 0.2f, 0.29f, 1f);
            colors.highlightedColor = new Color(0.22f, 0.38f, 0.52f, 1f);
            colors.pressedColor = new Color(0.08f, 0.14f, 0.21f, 1f);
            button.colors = colors;
            button.onClick.AddListener(() => Select(index));

            Text label = CreateText(ChoiceNames[i] + "\n\n" + ChoiceDescriptions[i], buttonObject.transform, 25, TextAnchor.MiddleCenter);
            label.font = font;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(18f, 18f);
            label.rectTransform.offsetMax = new Vector2(-18f, -18f);
            label.raycastTarget = false;
        }
    }

    static Image CreateImage(string objectName, Transform parent, Color color)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    static Text CreateText(string value, Transform parent, int size, TextAnchor alignment)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.text = value;
        text.raycastTarget = false;
        return text;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static void Select(int index)
    {
        if (!IsChoosing || index < 0 || index >= ChoiceNames.Length) return;
        Action<int> callback = choiceCallback;
        Restore();
        callback?.Invoke(index);
    }

    static void OnSceneUnloaded(Scene scene)
    {
        if (IsChoosing) Restore();
    }

    static void Restore()
    {
        if (!IsChoosing) return;
        IsChoosing = false;
        choiceCallback = null;
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLockState;
        Cursor.visible = previousCursorVisible;
        if (uiRoot) UnityEngine.Object.Destroy(uiRoot);
        uiRoot = null;

        if (createdEventSystem)
        {
            EventSystem eventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            if (eventSystem && eventSystem.gameObject.name == "LevelChoice EventSystem")
                UnityEngine.Object.Destroy(eventSystem.gameObject);
            createdEventSystem = false;
        }
    }
}