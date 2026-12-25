using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Persistent arena settings: volume, day/night, camera and display.</summary>
public static class AjustesArena
{
    const string KeyVolumen = "Shera.Volumen";
    const string KeyNoche = "Shera.Noche";
    const string KeySensibilidad = "Shera.Sensibilidad";
    const string KeyInvertirY = "Shera.InvertirY";
    const string KeyPantalla = "Shera.PantallaCompleta";
    const string KeyVSync = "Shera.VSync";
    const string KeyCampo = "Shera.CampoVision";

    public const float SensibilidadMin = 0.4f;
    public const float SensibilidadMax = 2.5f;
    public const float CampoMin = 40f;
    public const float CampoMax = 75f;
    public const float CampoPredeterminado = 52f;

    public static float Volumen { get; private set; } = 1f;
    public static bool Noche { get; private set; } = true;
    public static float Sensibilidad { get; private set; } = 1f;
    public static bool InvertirY { get; private set; }
    public static bool PantallaCompleta { get; private set; } = true;
    public static bool VSync { get; private set; } = true;
    public static float CampoVision { get; private set; } = CampoPredeterminado;

    static bool loaded;
    static bool sceneHooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        loaded = false;
        sceneHooked = false;
        Volumen = 1f;
        Noche = true;
        Sensibilidad = 1f;
        InvertirY = false;
        PantallaCompleta = true;
        VSync = true;
        CampoVision = CampoPredeterminado;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void CargarAlInicio()
    {
        Cargar();
        AplicarAudio();
        AplicarPantalla(false);
        HookScene();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AplicarEscena()
    {
        Cargar();
        AplicarArena();
        HookScene();
    }

    static void HookScene()
    {
        if (sceneHooked) return;
        SceneManager.sceneLoaded += OnSceneLoaded;
        sceneHooked = true;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AplicarArena();
    }

    public static void Cargar()
    {
        if (loaded) return;
        Volumen = PlayerPrefs.HasKey(KeyVolumen) ? Mathf.Clamp01(PlayerPrefs.GetFloat(KeyVolumen, 1f)) : 1f;
        Noche = !PlayerPrefs.HasKey(KeyNoche) || PlayerPrefs.GetInt(KeyNoche, 1) == 1;
        Sensibilidad = Mathf.Clamp(PlayerPrefs.GetFloat(KeySensibilidad, 1f), SensibilidadMin, SensibilidadMax);
        InvertirY = PlayerPrefs.GetInt(KeyInvertirY, 0) == 1;
        PantallaCompleta = PlayerPrefs.HasKey(KeyPantalla) ? PlayerPrefs.GetInt(KeyPantalla, 1) == 1 : !Application.isEditor;
        VSync = !PlayerPrefs.HasKey(KeyVSync) || PlayerPrefs.GetInt(KeyVSync, 1) == 1;
        CampoVision = Mathf.Clamp(PlayerPrefs.GetFloat(KeyCampo, CampoPredeterminado), CampoMin, CampoMax);
        loaded = true;
    }

    public static void EstablecerVolumen(float valor)
    {
        Cargar();
        Volumen = Mathf.Clamp01(valor);
        AplicarAudio();
        Guardar();
    }

    public static void EstablecerNoche(bool noche)
    {
        Cargar();
        Noche = noche;
        AplicarArena();
        Guardar();
    }

    public static void EstablecerSensibilidad(float valor)
    {
        Cargar();
        Sensibilidad = Mathf.Clamp(valor, SensibilidadMin, SensibilidadMax);
        Guardar();
    }

    public static void EstablecerInvertirY(bool invertir)
    {
        Cargar();
        InvertirY = invertir;
        Guardar();
    }

    public static void EstablecerPantallaCompleta(bool completa)
    {
        Cargar();
        PantallaCompleta = completa;
        AplicarPantalla(true);
        Guardar();
    }

    public static void EstablecerVSync(bool activo)
    {
        Cargar();
        VSync = activo;
        AplicarPantalla(true);
        Guardar();
    }

    public static void EstablecerCampoVision(float valor)
    {
        Cargar();
        CampoVision = Mathf.Clamp(valor, CampoMin, CampoMax);
        Guardar();
    }

    public static void Restaurar()
    {
        Volumen = 1f;
        Noche = true;
        Sensibilidad = 1f;
        InvertirY = false;
        PantallaCompleta = !Application.isEditor;
        VSync = true;
        CampoVision = CampoPredeterminado;
        loaded = true;
        AplicarAudio();
        AplicarArena();
        AplicarPantalla(true);
        Guardar();
    }

    public static void AplicarAudio()
    {
        AudioListener.volume = Volumen;
    }

    public static void AplicarArena()
    {
        NocheArena arena = Object.FindAnyObjectByType<NocheArena>();
        if (!arena || !arena.luna || !arena.vista) return;
        arena.noche = Noche;
        arena.Aplicar();
    }

    public static void AplicarPantalla(bool forzar)
    {
        bool aplicarPantalla = forzar || PlayerPrefs.HasKey(KeyPantalla) || !Application.isEditor;
        bool aplicarVSync = forzar || PlayerPrefs.HasKey(KeyVSync) || !Application.isEditor;
        if (aplicarPantalla)
            Screen.fullScreenMode = PantallaCompleta ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        if (aplicarVSync)
            QualitySettings.vSyncCount = VSync ? 1 : 0;
    }

    static void Guardar()
    {
        PlayerPrefs.SetFloat(KeyVolumen, Volumen);
        PlayerPrefs.SetInt(KeyNoche, Noche ? 1 : 0);
        PlayerPrefs.SetFloat(KeySensibilidad, Sensibilidad);
        PlayerPrefs.SetInt(KeyInvertirY, InvertirY ? 1 : 0);
        PlayerPrefs.SetInt(KeyPantalla, PantallaCompleta ? 1 : 0);
        PlayerPrefs.SetInt(KeyVSync, VSync ? 1 : 0);
        PlayerPrefs.SetFloat(KeyCampo, CampoVision);
        PlayerPrefs.Save();
    }
}
