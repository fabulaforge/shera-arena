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
        EstiloUIArena.ApplyCanvas(canvas);
        canvas.sortingOrder = 2000;

        Image backdrop = EstiloUIArena.MakeImage("Backdrop", uiRoot.transform, EstiloUIArena.White, EstiloUIArena.Overlay);
        backdrop.raycastTarget = true;
        Stretch(backdrop.rectTransform);

        Text title = EstiloUIArena.MakeText("Elige una mejora", uiRoot.transform, 40, TextAnchor.MiddleCenter, EstiloUIArena.TextPrimary);
        title.text = "Elige una mejora";
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 0.72f);
        titleRect.sizeDelta = new Vector2(900f, 100f);

        Color[] accents = { EstiloUIArena.Danger, EstiloUIArena.Resume, EstiloUIArena.Accent };
        for (int i = 0; i < ChoiceNames.Length; i++)
        {
            int index = i;
            Button button = EstiloUIArena.MakeButton("Choice " + (i + 1), uiRoot.transform, "", accents[i], () => Select(index));
            RectTransform buttonRect = button.GetComponent<RectTransform>();
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0.51f);
            buttonRect.anchoredPosition = new Vector2((i - 1) * 390f, 0f);
            buttonRect.sizeDelta = new Vector2(340f, 250f);

            Text label = button.GetComponentInChildren<Text>();
            label.fontSize = 24;
            label.text = ChoiceNames[i] + "\n\n" + ChoiceDescriptions[i];
            label.rectTransform.offsetMin = new Vector2(18f, 18f);
            label.rectTransform.offsetMax = new Vector2(-18f, -18f);
        }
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