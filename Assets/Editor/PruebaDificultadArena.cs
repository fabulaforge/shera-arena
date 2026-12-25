using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Checks the three difficulty curves and the picker shown when a match starts.</summary>
public static class PruebaDificultadArena
{
    static double waitUntil;
    static int phase;

    [MenuItem("Tools/Arena/Probar dificultad")]
    public static void Ejecutar()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("PruebaDificultadArena: entra en Play para revisar la dificultad.");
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
            var report = new StringBuilder();
            int failures = RevisarTablas(report);
            if (failures > 0)
            {
                Fail(report.ToString());
                return;
            }

            ArenaFlow flow = Object.FindAnyObjectByType<ArenaFlow>();
            MethodInfo choose = typeof(ArenaFlow).GetMethod("ChooseDifficulty", BindingFlags.Instance | BindingFlags.NonPublic);
            if (!flow || choose == null)
            {
                Fail("No se pudo abrir la elección de dificultad.");
                return;
            }
            choose.Invoke(flow, null);
            phase = 1;
            waitUntil = EditorApplication.timeSinceStartup + 0.25;
            return;
        }

        if (phase == 1)
        {
            Button facil = FindButton("Fácil");
            Button normal = FindButton("Normal");
            Button dificil = FindButton("Difícil");
            if (!facil || !normal || !dificil)
            {
                Fail("Faltan los botones Fácil, Normal o Difícil.");
                return;
            }
            dificil.onClick.Invoke();
            phase = 2;
            waitUntil = EditorApplication.timeSinceStartup + 0.45;
            return;
        }

        ArenaRoundManager rounds = Object.FindAnyObjectByType<ArenaRoundManager>();
        EditorApplication.update -= Tick;
        if (!rounds || rounds.State == null || !rounds.CurrentEnemy)
        {
            Debug.LogError("PruebaDificultadArena: la partida difícil no creó la ronda 1.");
            return;
        }

        HealthComponent enemy = rounds.CurrentEnemy.GetComponent<HealthComponent>();
        RoundDefinition hard = ArenaRoundManager.Definition(1, DificultadArena.Dificil);
        RoundDefinition easy = ArenaRoundManager.Definition(1, DificultadArena.Facil);
        if (rounds.State.difficulty != DificultadArena.Dificil)
        {
            Debug.LogError("PruebaDificultadArena: la partida no guardó Difícil.");
            return;
        }
        if (!enemy || enemy.Max != hard.enemyHealth || rounds.CurrentEnemy.damage != hard.enemyDamage)
        {
            Debug.LogError("PruebaDificultadArena: la ronda 1 difícil no usó la vida y el daño de esa curva.");
            return;
        }
        if (hard.enemyHealth <= easy.enemyHealth || hard.enemyDamage <= easy.enemyDamage)
        {
            Debug.LogError("PruebaDificultadArena: Difícil no quedó por encima de Fácil.");
            return;
        }

        Debug.Log("PruebaDificultadArena OK: tablas de 20 rondas, selector al iniciar y ronda 1 en Difícil.");
    }

    static int RevisarTablas(StringBuilder report)
    {
        int failures = 0;
        int previousEasyDmg = 0, previousNormalDmg = 0, previousHardDmg = 0;
        for (int round = 1; round <= ArenaRoundManager.TotalRounds; round++)
        {
            RoundDefinition easy = ArenaRoundManager.Definition(round, DificultadArena.Facil);
            RoundDefinition normal = ArenaRoundManager.Definition(round, DificultadArena.Normal);
            RoundDefinition hard = ArenaRoundManager.Definition(round, DificultadArena.Dificil);
            if (easy.enemyHealth < 1 || normal.enemyHealth < 1 || hard.enemyHealth < 1 ||
                easy.enemyDamage < 1 || normal.enemyDamage < 1 || hard.enemyDamage < 1)
            {
                failures++;
                report.AppendLine("Ronda " + round + " tiene vida o daño no positivo.");
            }
            if (!(easy.enemyDamage <= normal.enemyDamage && normal.enemyDamage <= hard.enemyDamage))
            {
                failures++;
                report.AppendLine("Ronda " + round + " no escala el daño de Fácil a Difícil.");
            }
            if (!(easy.enemyHealth <= normal.enemyHealth && normal.enemyHealth <= hard.enemyHealth))
            {
                failures++;
                report.AppendLine("Ronda " + round + " no escala la vida de Fácil a Difícil.");
            }
            if (round > 1 && round != 6 && round != 11 && round != 16)
            {
                if (easy.enemyDamage < previousEasyDmg || normal.enemyDamage < previousNormalDmg || hard.enemyDamage < previousHardDmg)
                {
                    failures++;
                    report.AppendLine("Ronda " + round + " bajó el daño respecto a la anterior.");
                }
            }
            previousEasyDmg = easy.enemyDamage;
            previousNormalDmg = normal.enemyDamage;
            previousHardDmg = hard.enemyDamage;
        }

        RoundDefinition bossEasy = ArenaRoundManager.Definition(20, DificultadArena.Facil);
        RoundDefinition bossNormal = ArenaRoundManager.Definition(20, DificultadArena.Normal);
        RoundDefinition bossHard = ArenaRoundManager.Definition(20, DificultadArena.Dificil);
        if (bossEasy.enemyHealth >= bossNormal.enemyHealth || bossNormal.enemyHealth >= bossHard.enemyHealth)
        {
            failures++;
            report.AppendLine("El jefe no distingue las tres dificultades.");
        }
        int maxFinal = ArenaRoundManager.MaxHealth(20);
        if (bossHard.enemyDamage * 2 < maxFinal)
        {
            failures++;
            report.AppendLine("En Difícil, dos golpes del jefe no matan con la vida máxima.");
        }
        RoundDefinition hard18 = ArenaRoundManager.Definition(18, DificultadArena.Dificil);
        RoundDefinition hard19 = ArenaRoundManager.Definition(19, DificultadArena.Dificil);
        if (hard18.enemyDamage * 2 < 200 || hard19.enemyDamage * 2 < ArenaRoundManager.MaxHealth(19) - 8)
        {
            failures++;
            report.AppendLine("En Difícil, los últimos pisos no matan de dos golpes.");
        }
        if (ArenaRoundManager.Definition(1).enemyHealth != ArenaRoundManager.Definition(1, DificultadArena.Normal).enemyHealth)
        {
            failures++;
            report.AppendLine("Definition(round) dejó de usar Normal.");
        }
        return failures;
    }

    static Button FindButton(string name)
    {
        GameObject found = GameObject.Find(name);
        return found ? found.GetComponent<Button>() : null;
    }

    static void Fail(string message)
    {
        EditorApplication.update -= Tick;
        Debug.LogError("PruebaDificultadArena: " + message);
    }
}
