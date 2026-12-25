using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public sealed class ArenaFlow : MonoBehaviour
{
    enum Entry { Main, New, Continue }
    static Entry nextEntry;
    public static bool IsMenuOpen { get; private set; }
    ArenaRoundManager rounds;
    GameObject canvasRoot;
    Transform panel;
    Texture2D splatter;
    Texture2D vignette;
    Font font;
    bool mainLayout;
    Camera previewCamera;
    GameObject previewRoot;
    Transform previewModel;
    Coroutine previewPreparation;
    Vector3 previousPosition;
    Quaternion previousRotation;
    Color previousBackground;
    CameraClearFlags previousClearFlags;
    int previousMask;
    float previousFov;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState() { nextEntry = Entry.Main; IsMenuOpen = false; }

    public void Initialize(ArenaRoundManager manager)
    {
        rounds = manager;
        Entry entry = nextEntry;
        nextEntry = Entry.Main;
        if (entry == Entry.New) ChooseDifficulty();
        else if (entry == Entry.Continue) StartContinue();
        else MainMenu();
    }

    public void GameOver()
    {
        Screen("GAME OVER", "Shera ha caído");
        ButtonAt("Reintentar", .52f, Retry);
        ButtonAt("Menú principal", .41f, () => Reload(Entry.Main));
        ButtonAt("Salir", .30f, Quit);
    }

    public void Victory()
    {
        Screen("VICTORIA", "Arena completada");
        ButtonAt("Menú principal", .48f, () => Reload(Entry.Main));
        ButtonAt("Salir", .37f, Quit);
    }

    static bool HasCheckpoint(out int round)
    {
        RoundState state = new PlayerPrefsCheckpointStore().Load();
        round = state.checkpointRound;
        return round >= 5 && round <= ArenaRoundManager.TotalRounds && state.clearedRounds > 0 && state.savedPlayerHealth > 0;
    }

    void MainMenu()
    {
        bool available = HasCheckpoint(out int round);
        Screen("SHERA", "ARENA", true);
        BotonPortada("Iniciar partida", .18f, () => {
            if (available) ConfirmNew(); else ChooseDifficulty();
        });
        string continueLabel = "Continuar";
        if (available)
        {
            RoundState saved = new PlayerPrefsCheckpointStore().Load();
            continueLabel = "Continuar · ronda " + round + " · " + DificultadArena.Nombre(saved.difficulty);
        }
        BotonPortada(available ? continueLabel : "Continuar", .40f, StartContinue, available);
        BotonPortada("Ajustes", .62f, AbrirAjustes);
        BotonPortada("Salir", .84f, Quit);
    }

    void AbrirAjustes()
    {
        MenuAjustesArena.Abrir(3200, null);
    }

    void BotonPortada(string label, float x, UnityEngine.Events.UnityAction action, bool enabled = true)
    {
        Color color = label.IndexOf("Salir", System.StringComparison.OrdinalIgnoreCase) >= 0 ? EstiloUIArena.Danger : EstiloUIArena.Neutral;
        Button button = EstiloUIArena.MakeButton(label, panel, label, color, action, enabled);
        RectTransform r = button.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(x, .12f);
        r.sizeDelta = new Vector2(340, 72);
        r.anchoredPosition = Vector2.zero;
    }

    void ConfirmNew()
    {
        Screen("NUEVA PARTIDA", "Se reemplazará el punto de guardado actual.");
        ButtonAt("Empezar de cero", .49f, ChooseDifficulty);
        ButtonAt("Cancelar", .38f, MainMenu);
    }

    void ChooseDifficulty()
    {
        Screen("DIFICULTAD", "Elige cómo de dura será la arena.");
        ButtonAt("Fácil", .54f, () => ComenzarPartida(DificultadArena.Facil));
        ButtonAt("Normal", .43f, () => ComenzarPartida(DificultadArena.Normal));
        ButtonAt("Difícil", .32f, () => ComenzarPartida(DificultadArena.Dificil));
        ButtonAt("Volver", .21f, MainMenu);
    }

    void Retry()
    {
        Reload(HasCheckpoint(out _) ? Entry.Continue : Entry.New);
    }

    void StartNew()
    {
        ComenzarPartida(DificultadArena.Normal);
    }

    void ComenzarPartida(int difficulty)
    {
        new PlayerPrefsCheckpointStore().Clear();
        CloseScreen();
        rounds.Begin(false, difficulty);
    }

    void StartContinue()
    {
        if (!HasCheckpoint(out _)) { MainMenu(); return; }
        CloseScreen();
        rounds.Begin(true);
    }

    void Reload(Entry entry)
    {
        nextEntry = entry;
        CloseScreen();
        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
        else SceneManager.LoadScene(scene.name);
    }

    static void Quit()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Screen(string title, string subtitle, bool preview = false)
    {
        if (canvasRoot) Destroy(canvasRoot);
        mainLayout = preview;
        if (preview) OpenPreview(); else ClosePreview();
        IsMenuOpen = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        EnsureEvents();
        font = EstiloUIArena.Font;
        canvasRoot = new GameObject("Arena Flow", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasRoot.GetComponent<Canvas>();
        EstiloUIArena.ApplyCanvas(canvas);
        canvas.sortingOrder = 3000;
        panel = canvasRoot.transform;
        Image background = ImageAt(panel, "Fondo", preview ? new Color(.03f,.05f,.09f,.08f) : EstiloUIArena.Overlay);
        Stretch(background.rectTransform);
        if (preview)
        {
            if (!vignette) vignette = MakeVignette();
            var shade = new GameObject("Viñeta", typeof(RectTransform), typeof(RawImage));
            shade.transform.SetParent(panel, false);
            RawImage image = shade.GetComponent<RawImage>();
            image.texture = vignette;
            image.raycastTarget = false;
            Stretch(image.rectTransform);
        }
        else
        {
            Image card = EstiloUIArena.MakeImage("Tarjeta", panel, EstiloUIArena.RoundedSoft, EstiloUIArena.Panel);
            Rect(card.rectTransform, .50f, 620, 520);
        }
        Text heading = TextAt(panel, title, preview ? 108 : 64, preview ? .90f : .74f, EstiloUIArena.TextPrimary);
        heading.fontStyle = FontStyle.Bold;
        TextAt(panel, subtitle, 26, preview ? .82f : .66f, EstiloUIArena.TextMuted);
        if (preview) return;
        Image line = ImageAt(panel, "Separador", EstiloUIArena.Accent);
        Rect(line.rectTransform, .62f, 280, 4);
    }

    void CloseScreen()
    {
        ClosePreview();
        if (canvasRoot) Destroy(canvasRoot);
        canvasRoot = null;
        IsMenuOpen = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDestroy()
    {
        ClosePreview();
        if (canvasRoot) Destroy(canvasRoot);
        if (splatter) Destroy(splatter);
        if (vignette) Destroy(vignette);
        if (IsMenuOpen) { IsMenuOpen = false; Time.timeScale = 1f; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }

    static void EnsureEvents()
    {
        var events = Object.FindAnyObjectByType<EventSystem>();
        if (!events) events = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        foreach (var module in events.GetComponents<BaseInputModule>())
            if (!(module is InputSystemUIInputModule)) module.enabled = false;
        var input = events.GetComponent<InputSystemUIInputModule>();
        if (!input) { input = events.gameObject.AddComponent<InputSystemUIInputModule>(); input.AssignDefaultActions(); }
        input.enabled = true;
    }

    void ButtonAt(string label, float y, UnityEngine.Events.UnityAction action, bool enabled = true)
    {
        Color color = label.IndexOf("Salir", System.StringComparison.OrdinalIgnoreCase) >= 0 ? EstiloUIArena.Danger : EstiloUIArena.Neutral;
        Button button = EstiloUIArena.MakeButton(label, panel, label, color, action, enabled);
        RectTransform r = button.GetComponent<RectTransform>();
        if (mainLayout)
        {
            float x = y > .5f ? .25f : y > .4f ? .5f : .75f;
            r.anchorMin = r.anchorMax = new Vector2(x, .12f);
            r.sizeDelta = new Vector2(350, 72);
            r.anchoredPosition = Vector2.zero;
        }
        else Rect(r, y, 420, 68);
    }

    Text TextAt(Transform parent, string value, int size, float y, Color color)
    {
        Text t = EstiloUIArena.MakeText("Texto", parent, size, TextAnchor.MiddleCenter, color);
        t.text = value;
        Rect(t.rectTransform, y, 1200, 100);
        return t;
    }
    static Image ImageAt(Transform parent, string name, Color color)
    {
        Image image = EstiloUIArena.MakeImage(name, parent, EstiloUIArena.White, color);
        image.raycastTarget = name == "Fondo";
        return image;
    }
    static void Rect(RectTransform r, float y, float w, float h)
    { r.anchorMin = r.anchorMax = new Vector2(.5f, y); r.sizeDelta = new Vector2(w,h); r.anchoredPosition = Vector2.zero; }
    static void Stretch(RectTransform r)
    { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

    void OpenPreview()
    {
        if (previewCamera || !rounds || !rounds.player) return;
        Camera camera = Camera.main;
        if (!camera) return;
        // Use an otherwise unused layer so only Shera is visible on the title screen.
        int layer = 31;
        foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (renderer.gameObject.layer == layer && !renderer.transform.IsChildOf(rounds.player)) return;
        previewCamera = camera;
        previousPosition = camera.transform.position;
        previousRotation = camera.transform.rotation;
        previousBackground = camera.backgroundColor;
        previousClearFlags = camera.clearFlags;
        previousMask = camera.cullingMask;
        previousFov = camera.fieldOfView;
        camera.cullingMask = 1 << layer;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.055f, .068f, .09f, 1);
        camera.fieldOfView = 38;
        previewRoot = new GameObject("Shera - Vista de portada");
        previewRoot.SetActive(false);
        GameObject copy = Instantiate(rounds.player.gameObject, previewRoot.transform, true);
        copy.name = "Shera - Copia de portada";
        previewModel = copy.transform;
        foreach (Transform part in copy.GetComponentsInChildren<Transform>(true))
            part.gameObject.layer = layer;
        // Remove gameplay components while the copy is inactive, before any of them can run.
        foreach (Component component in copy.GetComponentsInChildren<Component>(true))
            if (!(component is Transform) && !(component is Renderer) &&
                !(component is MeshFilter) && !(component is Animator)
                && !(component is CharacterController) && !(component is CorteSchera))
                Destroy(component);
        previewPreparation = StartCoroutine(ActivatePreview());
    }

    IEnumerator ActivatePreview()
    {
        yield return null; // Remove dependent behaviours before their required components.
        if (!previewModel) yield break;
        foreach (var controller in previewModel.GetComponentsInChildren<CharacterController>(true)) Destroy(controller);
        foreach (var cut in previewModel.GetComponentsInChildren<CorteSchera>(true)) Destroy(cut);
        yield return null;
        previewPreparation = null;
        if (!previewRoot || !previewModel) yield break;
        previewModel.rotation = Quaternion.AngleAxis(25f, Vector3.up) * previewModel.rotation;
        previewRoot.SetActive(true);
        Animator animator = previewModel.GetComponentInChildren<Animator>();
        if (animator)
        {
            animator.applyRootMotion = false;
            int idle = Animator.StringToHash("Base Layer.Reposo");
            if (animator.runtimeAnimatorController && animator.HasState(0, idle))
                animator.Play(idle, 0, 0f);
            animator.Update(0f);
            animator.enabled = false;
            if (animator.avatar && animator.avatar.isHuman)
            {
                Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine);
                Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
                if (spine) spine.rotation = Quaternion.AngleAxis(4f, previewModel.right) * spine.rotation;
                if (head) head.rotation = Quaternion.AngleAxis(-10f, Vector3.up) * head.rotation;
            }
        }
        FramePreview();
    }

    void FramePreview()
    {
        if (!previewCamera || !previewModel || !rounds || !rounds.player) return;
        Renderer[] renderers = previewModel.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        Vector3 front = -rounds.player.forward;
        front.y = 0;
        if (front.sqrMagnitude < .01f) front = Vector3.back;
        float distance = Mathf.Max(2.5f, bounds.size.y * 2f);
        Vector3 position = bounds.center + front.normalized * distance + Vector3.up * .08f;
        previewCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(bounds.center - position));
    }

    void ClosePreview()
    {
        if (previewPreparation != null) StopCoroutine(previewPreparation);
        previewPreparation = null;
        if (previewRoot)
        {
            previewRoot.SetActive(false);
            Destroy(previewRoot);
        }
        previewRoot = null;
        previewModel = null;
        if (!previewCamera) return;
        previewCamera.transform.SetPositionAndRotation(previousPosition, previousRotation);
        previewCamera.backgroundColor = previousBackground;
        previewCamera.clearFlags = previousClearFlags;
        previewCamera.cullingMask = previousMask;
        previewCamera.fieldOfView = previousFov;
        previewCamera = null;
    }

    static Texture2D MakeVignette()
    {
        const int w = 128, h = 72;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var pixels = new Color32[w*h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float dx = (x / (float)w - .5f) * 1.5f;
            float dy = (y / (float)h - .5f) * 1.4f;
            byte alpha = (byte)(Mathf.Clamp01((dx*dx + dy*dy) * .8f) * 175);
            pixels[y*w+x] = new Color32(7, 9, 14, alpha);
        }
        tex.SetPixels32(pixels); tex.Apply(); return tex;
    }

    static Texture2D MakeSplatter()
    {
        const int w = 320, h = 180;
        var random = new System.Random(42);
        var spots = new Vector3[65];
        for (int i = 0; i < spots.Length; i++)
        {
            float x = (float)random.NextDouble() * .33f;
            float y = (float)random.NextDouble() * .55f;
            if ((i & 1) == 0) { x = 1f - x; y = 1f - y; }
            spots[i] = new Vector3(x, y, .003f + (float)random.NextDouble() * (i < 14 ? .065f : .012f));
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var pixels = new Color32[w*h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float u = (float)x/w, v = (float)y/h, a = 0;
            foreach (var s in spots)
            {
                float d = Vector2.Distance(new Vector2(u,v), new Vector2(s.x,s.y));
                a = Mathf.Max(a, Mathf.Clamp01((s.z-d)*180f)*.72f);
            }
            pixels[y*w+x] = new Color(.42f,.055f,.045f,a);
        }
        tex.SetPixels32(pixels); tex.Apply(); return tex;
    }
}
