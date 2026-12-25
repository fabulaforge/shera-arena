using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>Shared settings overlay for the main menu and pause.</summary>
[DefaultExecutionOrder(-900)]
public sealed class MenuAjustesArena : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    static MenuAjustesArena instance;
    Action onClose;
    GameObject canvasRoot;
    Text volumenValor;
    Text sensibilidadValor;
    Text campoValor;
    Slider volumen;
    Slider sensibilidad;
    Slider campo;
    Button dia;
    Button noche;
    Button invertir;
    Button pantalla;
    Button vsync;
    AudioSource preview;
    AudioClip previewClip;
    float ultimoPreview = -10f;
    bool building;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        IsOpen = false;
    }

    public static void Abrir(int sortingOrder, Action cerrado)
    {
        Ensure();
        instance.Show(sortingOrder, cerrado);
    }

    public static void Cerrar()
    {
        if (instance) instance.Hide();
    }

    static void Ensure()
    {
        if (instance) return;
        var go = new GameObject("MenuAjustesArena");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MenuAjustesArena>();
    }

    void Update()
    {
        if (!IsOpen) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Hide();
    }

    void Show(int sortingOrder, Action cerrado)
    {
        AjustesArena.Cargar();
        onClose = cerrado;
        EnsureEventSystem();
        if (!canvasRoot) Build();
        Canvas canvas = canvasRoot.GetComponent<Canvas>();
        canvas.sortingOrder = sortingOrder;
        canvasRoot.SetActive(true);
        IsOpen = true;
        if (PausaArena.IsPaused) AudioListener.pause = false;
        Refresh();
    }

    void Hide()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (canvasRoot) canvasRoot.SetActive(false);
        if (PausaArena.IsPaused) AudioListener.pause = true;
        Action closed = onClose;
        onClose = null;
        closed?.Invoke();
    }

    void Build()
    {
        building = true;
        canvasRoot = new GameObject("Ajustes Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasRoot.transform.SetParent(transform, false);
        Canvas canvas = canvasRoot.GetComponent<Canvas>();
        EstiloUIArena.ApplyCanvas(canvas);

        Image overlay = EstiloUIArena.MakeImage("Fondo de ajustes", canvasRoot.transform, EstiloUIArena.White, EstiloUIArena.Overlay);
        overlay.raycastTarget = true;
        EstiloUIArena.Stretch(overlay.rectTransform);

        Image card = EstiloUIArena.MakeImage("Panel de ajustes", canvasRoot.transform, EstiloUIArena.RoundedSoft, EstiloUIArena.Panel);
        EstiloUIArena.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(760f, 900f), Vector2.zero);

        Text title = EstiloUIArena.MakeText("Titulo de ajustes", card.transform, 40, TextAnchor.MiddleCenter, EstiloUIArena.TextPrimary);
        EstiloUIArena.Place(title.rectTransform, new Vector2(0.5f, 0.94f), new Vector2(680f, 56f), Vector2.zero);
        title.text = "Ajustes";

        volumenValor = MakeRowLabel(card.transform, "Volumen", 0.86f);
        volumen = EstiloUIArena.MakeSlider("Barra de sonido", card.transform, 0f, 1f, AjustesArena.Volumen, OnVolumen);
        EstiloUIArena.Place(volumen.GetComponent<RectTransform>(), new Vector2(0.5f, 0.80f), new Vector2(640f, 36f), Vector2.zero);

        sensibilidadValor = MakeRowLabel(card.transform, "Sensibilidad del ratón", 0.73f);
        sensibilidad = EstiloUIArena.MakeSlider("Barra de sensibilidad", card.transform, AjustesArena.SensibilidadMin, AjustesArena.SensibilidadMax, AjustesArena.Sensibilidad, OnSensibilidad);
        EstiloUIArena.Place(sensibilidad.GetComponent<RectTransform>(), new Vector2(0.5f, 0.67f), new Vector2(640f, 36f), Vector2.zero);

        campoValor = MakeRowLabel(card.transform, "Campo de visión", 0.60f);
        campo = EstiloUIArena.MakeSlider("Barra de campo de vision", card.transform, AjustesArena.CampoMin, AjustesArena.CampoMax, AjustesArena.CampoVision, OnCampo);
        EstiloUIArena.Place(campo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.54f), new Vector2(640f, 36f), Vector2.zero);

        Text arenaLabel = EstiloUIArena.MakeText("Etiqueta arena", card.transform, 24, TextAnchor.MiddleLeft, EstiloUIArena.TextMuted);
        EstiloUIArena.Place(arenaLabel.rectTransform, new Vector2(0.5f, 0.47f), new Vector2(640f, 32f), Vector2.zero);
        arenaLabel.text = "Iluminación de la arena";

        dia = EstiloUIArena.MakeButton("Dia", card.transform, "Día", EstiloUIArena.Neutral, () =>
        {
            AjustesArena.EstablecerNoche(false);
            Refresh();
        });
        EstiloUIArena.Place(dia.GetComponent<RectTransform>(), new Vector2(0.32f, 0.40f), new Vector2(280f, 56f), Vector2.zero);
        noche = EstiloUIArena.MakeButton("Noche", card.transform, "Noche", EstiloUIArena.Neutral, () =>
        {
            AjustesArena.EstablecerNoche(true);
            Refresh();
        });
        EstiloUIArena.Place(noche.GetComponent<RectTransform>(), new Vector2(0.68f, 0.40f), new Vector2(280f, 56f), Vector2.zero);

        invertir = MakeToggle(card.transform, "Invertir eje Y", 0.32f, () => AjustesArena.EstablecerInvertirY(!AjustesArena.InvertirY));
        pantalla = MakeToggle(card.transform, "Pantalla completa", 0.24f, () => AjustesArena.EstablecerPantallaCompleta(!AjustesArena.PantallaCompleta));
        vsync = MakeToggle(card.transform, "Sincronizacion vertical", 0.16f, () => AjustesArena.EstablecerVSync(!AjustesArena.VSync));
        Text vsyncText = vsync.GetComponentInChildren<Text>();
        if (vsyncText) vsyncText.text = "Sincronización vertical";

        Button restore = EstiloUIArena.MakeButton("Restaurar valores", card.transform, "Restaurar valores", EstiloUIArena.Skip, Restaurar);
        EstiloUIArena.Place(restore.GetComponent<RectTransform>(), new Vector2(0.30f, 0.07f), new Vector2(250f, 56f), Vector2.zero);
        Button back = EstiloUIArena.MakeButton("Volver", card.transform, "Volver", EstiloUIArena.Resume, Hide);
        EstiloUIArena.Place(back.GetComponent<RectTransform>(), new Vector2(0.70f, 0.07f), new Vector2(250f, 56f), Vector2.zero);

        preview = canvasRoot.AddComponent<AudioSource>();
        preview.playOnAwake = false;
        preview.spatialBlend = 0f;
        preview.ignoreListenerPause = true;
        previewClip = Resources.Load<AudioClip>("SheraAudio/EspadaPiedra");
        building = false;
    }

    Text MakeRowLabel(Transform parent, string label, float y)
    {
        Text text = EstiloUIArena.MakeText(label, parent, 24, TextAnchor.MiddleLeft, EstiloUIArena.TextPrimary);
        EstiloUIArena.Place(text.rectTransform, new Vector2(0.5f, y), new Vector2(640f, 32f), Vector2.zero);
        text.text = label;
        return text;
    }

    Button MakeToggle(Transform parent, string name, float y, UnityEngine.Events.UnityAction action)
    {
        Button button = EstiloUIArena.MakeButton(name, parent, name, EstiloUIArena.Neutral, () =>
        {
            action();
            Refresh();
        });
        EstiloUIArena.Place(button.GetComponent<RectTransform>(), new Vector2(0.5f, y), new Vector2(640f, 52f), Vector2.zero);
        return button;
    }

    void OnVolumen(float value)
    {
        if (building) return;
        AjustesArena.EstablecerVolumen(value);
        RefreshLabels();
        if (Time.unscaledTime - ultimoPreview > 0.12f && preview && previewClip)
        {
            preview.PlayOneShot(previewClip, 1f);
            ultimoPreview = Time.unscaledTime;
        }
    }

    void OnSensibilidad(float value)
    {
        if (building) return;
        AjustesArena.EstablecerSensibilidad(value);
        RefreshLabels();
    }

    void OnCampo(float value)
    {
        if (building) return;
        AjustesArena.EstablecerCampoVision(value);
        RefreshLabels();
    }

    void Restaurar()
    {
        AjustesArena.Restaurar();
        Refresh();
    }

    void Refresh()
    {
        building = true;
        if (volumen) volumen.value = AjustesArena.Volumen;
        if (sensibilidad) sensibilidad.value = AjustesArena.Sensibilidad;
        if (campo) campo.value = AjustesArena.CampoVision;
        building = false;
        RefreshLabels();
        PaintChoice(dia, !AjustesArena.Noche);
        PaintChoice(noche, AjustesArena.Noche);
        PaintToggle(invertir, "Invertir eje Y", AjustesArena.InvertirY);
        PaintToggle(pantalla, "Pantalla completa", AjustesArena.PantallaCompleta);
        PaintToggle(vsync, "Sincronización vertical", AjustesArena.VSync);
        AjustesArena.AplicarArena();
    }

    void RefreshLabels()
    {
        if (volumenValor) volumenValor.text = "Volumen  " + Mathf.RoundToInt(AjustesArena.Volumen * 100f) + "%";
        if (sensibilidadValor) sensibilidadValor.text = "Sensibilidad del ratón  " + AjustesArena.Sensibilidad.ToString("0.00") + "x";
        if (campoValor) campoValor.text = "Campo de visión  " + Mathf.RoundToInt(AjustesArena.CampoVision);
    }

    static void PaintChoice(Button button, bool active)
    {
        EstiloUIArena.PaintButton(button, active ? EstiloUIArena.Accent : EstiloUIArena.Neutral, true);
    }

    static void PaintToggle(Button button, string label, bool active)
    {
        if (!button) return;
        EstiloUIArena.PaintButton(button, active ? EstiloUIArena.Resume : EstiloUIArena.Neutral, true);
        Text text = button.GetComponentInChildren<Text>();
        if (text) text.text = label + (active ? "  ·  Si" : "  ·  No");
    }

    static void EnsureEventSystem()
    {
        EventSystem eventSystem = FindAnyObjectByType<EventSystem>();
        if (!eventSystem)
            eventSystem = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();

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
}
