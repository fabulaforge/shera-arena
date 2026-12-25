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
    Button skipButton;
    Text skipLabel;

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
        if (MenuAjustesArena.IsOpen) return;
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
        RefreshSkipButton();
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
        if (MenuAjustesArena.IsOpen) MenuAjustesArena.Cerrar();
        if (menuRoot) menuRoot.SetActive(false);
    }

    void BuildMenu()
    {
        EnsureEventSystem();

        var canvasObject = new GameObject("PausaArena Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        EstiloUIArena.ApplyCanvas(canvas);
        canvas.sortingOrder = 1000;

        menuRoot = new GameObject("Panel de pausa", typeof(RectTransform), typeof(Image));
        menuRoot.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = menuRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        Image overlay = menuRoot.GetComponent<Image>();
        overlay.sprite = EstiloUIArena.White;
        overlay.color = EstiloUIArena.Overlay;

        Image card = EstiloUIArena.MakeImage("Tarjeta de pausa", menuRoot.transform, EstiloUIArena.RoundedSoft, EstiloUIArena.Panel);
        EstiloUIArena.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(460f, 520f), Vector2.zero);

        heading = EstiloUIArena.MakeText("Título", card.transform, 40, TextAnchor.MiddleCenter, EstiloUIArena.TextPrimary);
        EstiloUIArena.Place(heading.rectTransform, new Vector2(0.5f, 0.88f), new Vector2(400f, 64f), Vector2.zero);
        heading.text = "Pausa";

        CreateButton("Reanudar la partida", card.transform, "Reanudar la partida", EstiloUIArena.Resume, Resume, 0.72f);
        skipButton = CreateButton("Saltar nivel", card.transform, "Saltar nivel", EstiloUIArena.Skip, SkipLevel, 0.56f);
        skipLabel = skipButton.GetComponentInChildren<Text>();
        CreateButton("Ajustes", card.transform, "Ajustes", EstiloUIArena.Neutral, OpenSettings, 0.40f);
        CreateButton("Salir del juego", card.transform, "Salir del juego", EstiloUIArena.Danger, QuitGame, 0.24f);
        menuRoot.SetActive(false);
    }

    void RefreshSkipButton()
    {
        ArenaRoundManager rounds = Object.FindAnyObjectByType<ArenaRoundManager>();
        bool canSkip = rounds && rounds.CanSkipRound;
        EstiloUIArena.PaintButton(skipButton, EstiloUIArena.Skip, canSkip);
        if (skipLabel) skipLabel.color = canSkip ? EstiloUIArena.TextPrimary : EstiloUIArena.TextMuted;
    }

    void OpenSettings()
    {
        if (!IsPaused) return;
        if (menuRoot) menuRoot.SetActive(false);
        MenuAjustesArena.Abrir(1200, () =>
        {
            if (IsPaused && menuRoot) menuRoot.SetActive(true);
        });
    }

    void SkipLevel()
    {
        if (!IsPaused) return;
        ArenaRoundManager rounds = Object.FindAnyObjectByType<ArenaRoundManager>();
        if (!rounds || !rounds.SkipRound())
        {
            RefreshSkipButton();
            return;
        }
        Resume();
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

    Button CreateButton(string objectName, Transform parent, string label, Color color, UnityEngine.Events.UnityAction action, float y)
    {
        Button button = EstiloUIArena.MakeButton(objectName, parent, label, color, action);
        EstiloUIArena.Place(button.GetComponent<RectTransform>(), new Vector2(0.5f, y), new Vector2(360f, 64f), Vector2.zero);
        return button;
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