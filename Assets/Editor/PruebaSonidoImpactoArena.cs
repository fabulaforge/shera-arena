using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>Play-mode check that creature hit sounds play only when a creature loses health.</summary>
public static class PruebaSonidoImpactoArena
{
    static double waitUntil;
    static int phase;
    static int playsBeforeSkip;

    [MenuItem("Tools/Arena/Probar sonido impacto")]
    public static void Ejecutar()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("PruebaSonidoImpactoArena: entra en Play para revisar el sonido de impacto.");
            return;
        }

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
            return;
        }
        if (EditorApplication.timeSinceStartup < waitUntil) return;

        if (phase == 0)
        {
            ArenaFlow flow = Object.FindAnyObjectByType<ArenaFlow>();
            MethodInfo startNew = typeof(ArenaFlow).GetMethod("StartNew", BindingFlags.Instance | BindingFlags.NonPublic);
            if (!flow || startNew == null)
            {
                Fail("No se pudo iniciar la partida.");
                return;
            }
            startNew.Invoke(flow, null);
            phase = 1;
            waitUntil = EditorApplication.timeSinceStartup + 0.4;
            return;
        }

        if (phase == 1)
        {
            ArenaRoundManager rounds = Object.FindAnyObjectByType<ArenaRoundManager>();
            if (!rounds || !rounds.CurrentEnemy)
            {
                Fail("No apareció la criatura de la ronda 1.");
                return;
            }

            int before = SonidoImpactoCriatura.Reproducciones;
            HealthComponent hp = rounds.CurrentEnemy.GetComponent<HealthComponent>();
            int life = hp.Current;
            if (!rounds.CurrentEnemy.TryReceiveDamage(rounds.player.gameObject, 10) || hp.Current >= life)
            {
                Fail("El golpe no bajó la vida del Goblin.");
                return;
            }
            if (SonidoImpactoCriatura.Reproducciones != before + 1 || SonidoImpactoCriatura.UltimoClip != "01_Goblin")
            {
                Fail("El Goblin no reprodujo su sonido de impacto.");
                return;
            }

            playsBeforeSkip = SonidoImpactoCriatura.Reproducciones;
            if (!rounds.SkipRound())
            {
                Fail("No se pudo saltar a la ronda 2.");
                return;
            }
            phase = 2;
            waitUntil = EditorApplication.timeSinceStartup + 0.4;
            return;
        }

        ArenaRoundManager after = Object.FindAnyObjectByType<ArenaRoundManager>();
        EditorApplication.update -= Tick;
        if (!after || !after.CurrentEnemy || after.CurrentEnemy.gameObject.name != "Kobold garrotero")
        {
            Debug.LogError("PruebaSonidoImpactoArena: la ronda 2 no instanció al Kobold.");
            return;
        }
        if (SonidoImpactoCriatura.Reproducciones != playsBeforeSkip)
        {
            Debug.LogError("PruebaSonidoImpactoArena: el salto reprodujo un sonido de impacto.");
            return;
        }

        HealthComponent kobold = after.CurrentEnemy.GetComponent<HealthComponent>();
        int lifeBefore = kobold.Current;
        if (!after.CurrentEnemy.TryReceiveDamage(after.player.gameObject, 10) || kobold.Current >= lifeBefore)
        {
            Debug.LogError("PruebaSonidoImpactoArena: el golpe no bajó la vida del Kobold.");
            return;
        }
        if (SonidoImpactoCriatura.UltimoClip != "02_Kobold")
        {
            Debug.LogError("PruebaSonidoImpactoArena: el Kobold no reprodujo su propio sonido.");
            return;
        }

        int loaded = 0;
        string[] clips =
        {
            "01_Goblin", "02_Kobold", "03_Lobo", "04_Esqueleto", "05_Orco",
            "06_GoblinExplorador", "07_Jabali", "08_KoboldOscuro", "09_Bandido", "10_Troll",
            "11_Lagarto", "12_Hiena", "13_Hobgoblin", "14_Escorpion", "15_Ogro",
            "16_Caballero", "17_JabaliAcorazado", "18_Minotauro", "19_TrollBerserker", "20_SenorOrco"
        };
        foreach (string clip in clips)
            if (Resources.Load<AudioClip>("SheraAudio/Criaturas/" + clip)) loaded++;
        if (loaded != 20)
        {
            Debug.LogError("PruebaSonidoImpactoArena: faltan clips, cargados=" + loaded);
            return;
        }

        Debug.Log("PruebaSonidoImpactoArena OK: 20 clips cargados, impacto al perder vida y silencio al saltar de ronda.");
    }

    static void Fail(string message)
    {
        EditorApplication.update -= Tick;
        Debug.LogError("PruebaSonidoImpactoArena: " + message);
    }
}
