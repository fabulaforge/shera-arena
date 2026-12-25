using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Play-mode check that settings change volume, day/night and camera values.</summary>
public static class PruebaAjustesArena
{
    static double waitUntil;
    static int phase;
    static float volumenPrevio;
    static bool nochePrevia;
    static float sensibilidadPrevia;
    static bool invertirPrevio;
    static bool pantallaPrevia;
    static bool vsyncPrevio;
    static float campoPrevio;

    [MenuItem("Tools/Arena/Probar ajustes")]
    public static void Ejecutar()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("PruebaAjustesArena: entra en Play para revisar los ajustes.");
            return;
        }

        AjustesArena.Cargar();
        volumenPrevio = AjustesArena.Volumen;
        nochePrevia = AjustesArena.Noche;
        sensibilidadPrevia = AjustesArena.Sensibilidad;
        invertirPrevio = AjustesArena.InvertirY;
        pantallaPrevia = AjustesArena.PantallaCompleta;
        vsyncPrevio = AjustesArena.VSync;
        campoPrevio = AjustesArena.CampoVision;

        phase = 0;
        waitUntil = EditorApplication.timeSinceStartup + 0.3;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorApplication.update -= Tick;
            RestaurarPrevios();
            return;
        }
        if (EditorApplication.timeSinceStartup < waitUntil) return;

        if (phase == 0)
        {
            if (!ArenaFlow.IsMenuOpen)
            {
                Fail("La prueba debe empezar en el menú principal.");
                return;
            }
            Button ajustes = FindButton("Ajustes");
            if (!ajustes)
            {
                Fail("El menú principal no muestra Ajustes.");
                return;
            }
            ajustes.onClick.Invoke();
            phase = 1;
            waitUntil = EditorApplication.timeSinceStartup + 0.25;
            return;
        }

        if (phase == 1)
        {
            if (!MenuAjustesArena.IsOpen || !GameObject.Find("Panel de ajustes") || !GameObject.Find("Barra de sonido"))
            {
                Fail("No se abrió el panel de ajustes desde el menú principal.");
                return;
            }

            Slider volumen = FindSlider("Barra de sonido");
            if (!volumen)
            {
                Fail("Falta la barra de sonido.");
                return;
            }
            volumen.value = 0.35f;
            if (Mathf.Abs(AudioListener.volume - 0.35f) > 0.01f || Mathf.Abs(AjustesArena.Volumen - 0.35f) > 0.01f)
            {
                Fail("La barra de sonido no cambió el volumen.");
                return;
            }

            Button dia = FindButton("Dia");
            if (!dia)
            {
                Fail("Falta el botón Día.");
                return;
            }
            dia.onClick.Invoke();
            NocheArena arena = Object.FindAnyObjectByType<NocheArena>();
            if (!arena || arena.noche || AjustesArena.Noche)
            {
                Fail("El botón Día no puso la arena de día.");
                return;
            }
            if (arena.luna && Mathf.Abs(arena.luna.intensity - arena.intensidad) > 0.05f)
            {
                Fail("La luz de día no se aplicó en la arena.");
                return;
            }

            Button noche = FindButton("Noche");
            if (!noche)
            {
                Fail("Falta el botón Noche.");
                return;
            }
            noche.onClick.Invoke();
            if (!arena.noche || !AjustesArena.Noche)
            {
                Fail("El botón Noche no puso la arena de noche.");
                return;
            }
            if (!GameObject.Find("Fuego nocturno"))
            {
                Fail("Las antorchas no se encendieron de noche.");
                return;
            }

            Slider sensibilidad = FindSlider("Barra de sensibilidad");
            Slider campo = FindSlider("Barra de campo de vision");
            if (!sensibilidad || !campo)
            {
                Fail("Faltan las barras de sensibilidad o campo de visión.");
                return;
            }
            sensibilidad.value = 1.8f;
            campo.value = 64f;
            if (Mathf.Abs(AjustesArena.Sensibilidad - 1.8f) > 0.02f || Mathf.Abs(AjustesArena.CampoVision - 64f) > 0.2f)
            {
                Fail("La sensibilidad o el campo de visión no se aplicaron.");
                return;
            }

            Button invertir = FindButton("Invertir eje Y");
            Button vsync = FindButton("Sincronizacion vertical");
            if (!invertir || !vsync)
            {
                Fail("Faltan los interruptores de invertir eje o sincronización vertical.");
                return;
            }
            bool invertirAntes = AjustesArena.InvertirY;
            invertir.onClick.Invoke();
            if (AjustesArena.InvertirY == invertirAntes)
            {
                Fail("Invertir eje Y no cambió.");
                return;
            }
            bool vsyncAntes = AjustesArena.VSync;
            vsync.onClick.Invoke();
            if (AjustesArena.VSync == vsyncAntes || QualitySettings.vSyncCount != (AjustesArena.VSync ? 1 : 0))
            {
                Fail("La sincronización vertical no se aplicó.");
                return;
            }

            Button volver = FindButton("Volver");
            if (!volver)
            {
                Fail("Falta Volver en ajustes.");
                return;
            }
            volver.onClick.Invoke();
            phase = 2;
            waitUntil = EditorApplication.timeSinceStartup + 0.25;
            return;
        }

        if (phase == 2)
        {
            if (MenuAjustesArena.IsOpen)
            {
                Fail("Volver no cerró los ajustes.");
                return;
            }
            ArenaFlow flow = Object.FindAnyObjectByType<ArenaFlow>();
            MethodInfo startNew = typeof(ArenaFlow).GetMethod("StartNew", BindingFlags.Instance | BindingFlags.NonPublic);
            if (!flow || startNew == null)
            {
                Fail("No se pudo iniciar la partida.");
                return;
            }
            startNew.Invoke(flow, null);
            phase = 3;
            waitUntil = EditorApplication.timeSinceStartup + 0.45;
            return;
        }

        if (phase == 3)
        {
            PausaArena pause = Object.FindAnyObjectByType<PausaArena>();
            MethodInfo pauseMethod = typeof(PausaArena).GetMethod("Pause", BindingFlags.Instance | BindingFlags.NonPublic);
            if (!pause || pauseMethod == null)
            {
                Fail("Falta la pausa.");
                return;
            }
            pauseMethod.Invoke(pause, null);
            Button ajustes = FindButton("Ajustes");
            if (!PausaArena.IsPaused || !ajustes)
            {
                Fail("La pausa no muestra Ajustes.");
                return;
            }
            ajustes.onClick.Invoke();
            phase = 4;
            waitUntil = EditorApplication.timeSinceStartup + 0.25;
            return;
        }

        EditorApplication.update -= Tick;
        if (!MenuAjustesArena.IsOpen)
        {
            FailAndRestore("La pausa no abrió los ajustes.");
            return;
        }
        if (Mathf.Abs(AjustesArena.Volumen - 0.35f) > 0.01f)
        {
            FailAndRestore("El volumen no se conservó al abrir ajustes desde la pausa.");
            return;
        }

        Button diaPausa = FindButton("Dia");
        if (diaPausa) diaPausa.onClick.Invoke();
        NocheArena arenaPausa = Object.FindAnyObjectByType<NocheArena>();
        if (!arenaPausa || arenaPausa.noche)
        {
            FailAndRestore("Desde la pausa, Día no cambió la arena.");
            return;
        }

        MovimientoArena movimiento = Object.FindAnyObjectByType<MovimientoArena>();
        Camera camara = Camera.main;
        if (camara) camara.fieldOfView = AjustesArena.CampoVision;
        if (!movimiento || !camara || Mathf.Abs(camara.fieldOfView - 64f) > 0.2f)
        {
            FailAndRestore("El campo de visión no quedó listo para la cámara.");
            return;
        }

        MenuAjustesArena.Cerrar();
        RestaurarPrevios();
        Debug.Log("PruebaAjustesArena OK: menú y pausa abren ajustes, volumen, día, noche, sensibilidad, cámara y vsync funcionan.");
    }

    static Button FindButton(string name)
    {
        GameObject found = GameObject.Find(name);
        return found ? found.GetComponent<Button>() : null;
    }

    static Slider FindSlider(string name)
    {
        GameObject found = GameObject.Find(name);
        return found ? found.GetComponent<Slider>() : null;
    }

    static void Fail(string message)
    {
        EditorApplication.update -= Tick;
        RestaurarPrevios();
        Debug.LogError("PruebaAjustesArena: " + message);
    }

    static void FailAndRestore(string message)
    {
        RestaurarPrevios();
        Debug.LogError("PruebaAjustesArena: " + message);
    }

    static void RestaurarPrevios()
    {
        AjustesArena.EstablecerVolumen(volumenPrevio);
        AjustesArena.EstablecerNoche(nochePrevia);
        AjustesArena.EstablecerSensibilidad(sensibilidadPrevia);
        AjustesArena.EstablecerInvertirY(invertirPrevio);
        AjustesArena.EstablecerPantallaCompleta(pantallaPrevia);
        AjustesArena.EstablecerVSync(vsyncPrevio);
        AjustesArena.EstablecerCampoVision(campoPrevio);
        if (MenuAjustesArena.IsOpen) MenuAjustesArena.Cerrar();
    }
}
