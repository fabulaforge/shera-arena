using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[DefaultExecutionOrder(-1000)]
[DisallowMultipleComponent]
public sealed class PausaArena : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    const string PlayerObjectName = "Schera - Jugadora";
    static PausaArena activePause;
    static bool sceneCallbackRegistered;

    float savedTimeScale;
    bool savedAudioPaused;
    CursorLockMode savedCursorLockState;
    bool savedCursorVisible;
    bool stateSaved;
    GameObject menuRoot;
    Text heading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        // SubsystemRegistration also runs when domain reload is disabled.
        IsPaused = false;
        activePause = null;
        sceneCallbackRegistered = false;

        // A previous play session may have ended while paused.
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterSceneCallback()
    {
        if (sceneCallbackRegistered) return;
        SceneManager.sceneLoaded += OnSceneLoaded;
        sceneCallbackRegistered = true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void InstallForCurrentScene()
    {
        AttachToNamedPlayer(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (activePause) activePause.RestoreState();
        AttachToNamedPlayer(scene);
    }

    static void AttachToNamedPlayer(Scene scene)
    {
        GameObject player = GameObject.Find(PlayerObjectName);
        if (!player || !player.scene.IsValid() || player.scene != scene)
        {
            Debug.LogWarning("PausaArena: no se encontró el objeto '" + PlayerObjectName + "' en la escena cargada.");
            return;
        }

        if (!player.GetComponent<PausaArena>()) player.AddComponent<PausaArena>();
    }

    void Awake()
    {
        BuildMenu();
    }

    void Update()
    {
        if (!ArenaFlow.IsMenuOpen && !LevelChoiceArena.IsChoosing && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (IsPaused) Resume();
            else Pause();
        }
    }

    void OnDisable()
    {
        if (activePause == this) RestoreState();
    }

    void OnDestroy()
    {
        if (activePause == this) RestoreState();
    }

    void Pause()
    {
        if (IsPaused) return;

        savedTimeScale = Time.timeScale;
        savedAudioPaused = AudioListener.pause;
        savedCursorLockState = Cursor.lockState;
        savedCursorVisible = Cursor.visible;
        stateSaved = true;
        activePause = this;
        IsPaused = true;

        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (heading) heading.text = "Pausa";
        if (menuRoot) menuRoot.SetActive(true);
    }

    void Resume()
    {
        if (activePause == this) RestoreState();
    }

    void RestoreState()
    {
        if (!stateSaved)
        {
            if (activePause == this)
            {
                activePause = null;
                IsPaused = false;
            }
            return;
        }

        // Clear the paused flag before restoring globals so repeated teardown calls are harmless.
        stateSaved = false;
        if (activePause == this) activePause = null;
        IsPaused = false;
        Time.timeScale = savedTimeScale;
        AudioListener.pause = savedAudioPaused;
        Cursor.lockState = savedCursorLockState;
        Cursor.visible = savedCursorVisible;
        if (menuRoot) menuRoot.SetActive(false);
    }

    void BuildMenu()
    {
        EnsureEventSystem();

        var canvasObject = new GameObject("PausaArena Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        menuRoot = new GameObject("Panel de pausa", typeof(RectTransform), typeof(Image));
        menuRoot.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = menuRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        menuRoot.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        heading = CreateText("Título", menuRoot.transform, font, 42, TextAnchor.MiddleCenter, Color.white);
        SetRect(heading.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), new Vector2(440f, 80f), Vector2.zero);
        heading.text = "Pausa";

        CreateButton("Continuar", menuRoot.transform, font, "Continuar", true, Resume, 0.55f);
        CreateButton("Ajustes", menuRoot.transform, font, "Ajustes", false, null, 0.43f);
        CreateButton("Salir del juego", menuRoot.transform, font, "Salir del juego", true, QuitGame, 0.31f);
        menuRoot.SetActive(false);
    }

    static void EnsureEventSystem()
    {
        EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (!eventSystem)
        {
            GameObject eventObject = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem = eventObject.GetComponent<EventSystem>();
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

    void CreateButton(string objectName, Transform parent, Font font, string label, bool interactable, UnityEngine.Events.UnityAction action, float y)
    {
        var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        SetRect(buttonObject.GetComponent<RectTransform>(), new Vector2(0.5f, y), new Vector2(0.5f, y), new Vector2(360f, 68f), Vector2.zero);

        Image image = buttonObject.GetComponent<Image>();
        image.color = interactable ? new Color(0.16f, 0.23f, 0.31f, 0.96f) : new Color(0.18f, 0.18f, 0.18f, 0.8f);
        Button button = buttonObject.GetComponent<Button>();
        button.interactable = interactable;
        if (action != null) button.onClick.AddListener(action);

        Text text = CreateText("Texto", buttonObject.transform, font, 26, TextAnchor.MiddleCenter, interactable ? Color.white : new Color(0.62f, 0.62f, 0.62f));
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        text.text = label;
    }

    static Text CreateText(string objectName, Transform parent, Font font, int size, TextAnchor alignment, Color color)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 position)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}