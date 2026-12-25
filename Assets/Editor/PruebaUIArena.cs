using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Play-mode check of modern HUD, pause buttons and skip between two rounds.</summary>
public static class PruebaUIArena
{
    static double waitUntil;
    static int phase;
    static GameObject firstEnemy;
    static string firstName;

    [MenuItem("Tools/Arena/Probar UI y salto")]
    public static void Ejecutar()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("PruebaUIArena: entra en Play para revisar la interfaz y el salto.");
            return;
        }

        phase = 0;
        waitUntil = EditorApplication.timeSinceStartup + 0.35;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorApplication.update -= Tick;
            return;
        }
        if (EditorApplication.timeSinceStartup < waitUntil) return;

        if (phase == 0)
        {
            ArenaFlow flow = Object.FindAnyObjectByType<ArenaFlow>();
            if (!flow)
            {
                Fail("No está ArenaFlow.");
                return;
            }
            MethodInfo startNew = typeof(ArenaFlow).GetMethod("StartNew", BindingFlags.Instance | BindingFlags.NonPublic);
            if (startNew == null)
            {
                Fail("No se pudo iniciar la partida.");
                return;
            }
            startNew.Invoke(flow, null);
            phase = 1;
            waitUntil = EditorApplication.timeSinceStartup + 0.45;
            return;
        }

        if (phase == 1)
        {
            var report = new StringBuilder();
            int failures = 0;
            ArenaRoundManager rounds = Object.FindAnyObjectByType<ArenaRoundManager>();
            CombatHUD hud = Object.FindAnyObjectByType<CombatHUD>();
            if (!rounds || !rounds.CurrentEnemy)
            {
                Fail("La ronda 1 no creó criatura.");
                return;
            }
            firstEnemy = rounds.CurrentEnemy.gameObject;
            firstName = firstEnemy.name;
            if (rounds.State == null || rounds.State.checkpointRound != 1)
            {
                failures++;
                report.AppendLine("Ronda inicial distinta de 1.");
            }
            if (!hud)
            {
                failures++;
                report.AppendLine("Falta CombatHUD.");
            }
            else
            {
                if (!GameObject.Find("HUD Card")) { failures++; report.AppendLine("Falta la tarjeta del HUD."); }
                if (!GameObject.Find("Player Bar Fill")) { failures++; report.AppendLine("Falta la barra de Shera."); }
                if (!GameObject.Find("Enemy Bar Fill")) { failures++; report.AppendLine("Falta la barra de la criatura."); }
                HealthComponent player = rounds.player ? rounds.player.GetComponent<HealthComponent>() : null;
                HealthComponent enemy = rounds.CurrentEnemy.GetComponent<HealthComponent>();
                RectTransform playerFill = FindFill("Player Bar Fill");
                RectTransform enemyFill = FindFill("Enemy Bar Fill");
                if (player && playerFill && Mathf.Abs(playerFill.sizeDelta.x - 384f * player.Current / (float)player.Max) > 2f)
                {
                    failures++;
                    report.AppendLine("La barra de Shera no coincide con su vida.");
                }
                if (enemy && enemyFill && Mathf.Abs(enemyFill.sizeDelta.x - 384f * enemy.Current / (float)enemy.Max) > 2f)
                {
                    failures++;
                    report.AppendLine("La barra de la criatura no coincide con su vida.");
                }
            }

            PausaArena pause = Object.FindAnyObjectByType<PausaArena>();
            if (!pause)
            {
                Fail("Falta PausaArena.");
                return;
            }
            MethodInfo pauseMethod = typeof(PausaArena).GetMethod("Pause", BindingFlags.Instance | BindingFlags.NonPublic);
            pauseMethod.Invoke(pause, null);
            if (!PausaArena.IsPaused)
            {
                failures++;
                report.AppendLine("La pausa no se abrió.");
            }
            if (rounds.State.checkpointRound != 1 || rounds.CurrentEnemy == null || rounds.CurrentEnemy.gameObject != firstEnemy)
            {
                failures++;
                report.AppendLine("Abrir la pausa cambió de ronda.");
            }

            Button resume = FindButton("Reanudar la partida");
            Button skip = FindButton("Saltar nivel");
            Button quit = FindButton("Salir del juego");
            Button settings = FindButton("Ajustes");
            if (!resume || !resume.gameObject.activeInHierarchy) { failures++; report.AppendLine("Falta Reanudar la partida."); }
            if (!skip || !skip.gameObject.activeInHierarchy) { failures++; report.AppendLine("Falta Saltar nivel."); }
            if (!quit || !quit.gameObject.activeInHierarchy) { failures++; report.AppendLine("Falta Salir del juego."); }
            if (!settings || !settings.gameObject.activeInHierarchy) { failures++; report.AppendLine("Falta Ajustes."); }
            if (resume && skip && settings && quit)
            {
                float resumeY = resume.transform.position.y;
                float skipY = skip.transform.position.y;
                float settingsY = settings.transform.position.y;
                float quitY = quit.transform.position.y;
                if (!(resumeY > skipY && skipY > settingsY && settingsY > quitY))
                {
                    failures++;
                    report.AppendLine("Salir del juego no quedó como última opción de la pausa.");
                }
            }
            if (GameObject.Find("Continuar"))
            {
                failures++;
                report.AppendLine("El menú de pausa todavía muestra botones antiguos.");
            }

            if (failures > 0)
            {
                Fail(report.ToString());
                return;
            }

            skip.onClick.Invoke();
            phase = 2;
            waitUntil = EditorApplication.timeSinceStartup + 0.45;
            return;
        }

        if (phase == 2)
        {
            ArenaRoundManager rounds = Object.FindAnyObjectByType<ArenaRoundManager>();
            var report = new StringBuilder();
            int failures = 0;
            if (PausaArena.IsPaused)
            {
                failures++;
                report.AppendLine("El salto no reanudó la partida.");
            }
            if (!rounds || rounds.State == null || rounds.State.checkpointRound != 2)
            {
                failures++;
                report.AppendLine("El salto no pasó a la ronda 2.");
            }
            if (!rounds || !rounds.CurrentEnemy || rounds.CurrentEnemy.gameObject.name != "Kobold garrotero")
            {
                failures++;
                report.AppendLine("La ronda 2 no instanció al Kobold.");
            }
            if (firstEnemy)
            {
                failures++;
                report.AppendLine("La criatura anterior sigue en la arena: " + firstName);
            }
            if (rounds && rounds.CurrentEnemy)
            {
                if (!rounds.CurrentEnemy.GetComponent<HealthComponent>())
                {
                    failures++;
                    report.AppendLine("La nueva criatura no tiene salud.");
                }
                if (!rounds.CurrentEnemy.GetComponentInChildren<Animator>() && !rounds.CurrentEnemy.GetComponent<GoblinArenaVisual>())
                {
                    failures++;
                    report.AppendLine("La nueva criatura no tiene animación.");
                }
            }

            PausaArena pause = Object.FindAnyObjectByType<PausaArena>();
            MethodInfo pauseMethod = typeof(PausaArena).GetMethod("Pause", BindingFlags.Instance | BindingFlags.NonPublic);
            pauseMethod.Invoke(pause, null);
            Button skip = FindButton("Saltar nivel");
            if (!skip || !skip.interactable)
            {
                failures++;
                report.AppendLine("Saltar nivel no siguió disponible en la segunda pausa.");
            }
            else skip.onClick.Invoke();

            phase = 3;
            waitUntil = EditorApplication.timeSinceStartup + 0.45;
            if (failures > 0)
            {
                Fail(report.ToString());
            }
            return;
        }

        ArenaRoundManager after = Object.FindAnyObjectByType<ArenaRoundManager>();
        EditorApplication.update -= Tick;
        if (!after || after.State == null || after.State.checkpointRound != 3 || !after.CurrentEnemy || after.CurrentEnemy.gameObject.name != "Lobo salvaje")
        {
            Debug.LogError("PruebaUIArena: el segundo salto no llegó al Lobo de la ronda 3.");
            return;
        }
        Debug.Log("PruebaUIArena OK: HUD moderno, pausa con Ajustes y salto de ronda 1 a 2 y de 2 a 3.");
    }

    static RectTransform FindFill(string name)
    {
        GameObject found = GameObject.Find(name);
        return found ? found.GetComponent<RectTransform>() : null;
    }

    static Button FindButton(string name)
    {
        GameObject found = GameObject.Find(name);
        return found ? found.GetComponent<Button>() : null;
    }

    static void Fail(string message)
    {
        EditorApplication.update -= Tick;
        Debug.LogError("PruebaUIArena: " + message);
    }
}
