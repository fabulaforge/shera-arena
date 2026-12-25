using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ArenaRoundManager : MonoBehaviour
{
    static readonly string[] EnemyNames =
    {
        "Goblin saqueador", "Kobold garrotero", "Lobo salvaje", "Esqueleto guardia",
        "Orco veterano", "Goblin explorador", "Jabalí de guerra", "Kobold oscuro",
        "Bandido duelista", "Troll de cantera", "Hombre lagarto centinela", "Hiena carroñera",
        "Hobgoblin escudero", "Escorpión cavernario", "Ogro verdugo", "Caballero maldito",
        "Jabalí acorazado", "Minotauro gladiador", "Troll berserker", "Señor de guerra orco"
    };


    public static int TotalRounds => EnemyNames.Length;
    public const int CheckpointInterval = 5;
    public Transform player;
    public Transform spawnPoint;
    public RoundState State { get; private set; }
    public bool Defeated { get; private set; }
    public bool Victorious { get; private set; }
    public ArenaEnemy CurrentEnemy => enemy;
    public bool CanSkipRound =>
        State != null && !Defeated && !Victorious && !advancing &&
        State.checkpointRound >= 1 && State.checkpointRound < TotalRounds && enemy;

    public int DamageRanks { get; private set; }
    public int ArmorRanks { get; private set; }
    public int DashRanks { get; private set; }
    public float DamageMultiplier => 1f + .05f * DamageRanks;
    public float IncomingMultiplier => 100f / (100f + 3f * ArmorRanks);
    public float DashMultiplier => Mathf.Max(.65f, 1f - .015f * DashRanks);

    ICheckpointStore store;
    HealthComponent playerHealth;
    ArenaEnemy enemy;
    bool advancing;


    public static int MaxHealth(int round)
    {
        return Mathf.Clamp(100 + 8 * (Mathf.Clamp(round, 1, TotalRounds) - 1), 1, TotalRounds * 8 + 100);
    }

    public void Begin(bool resume)
    {
        Begin(resume, DificultadArena.Normal);
    }

    public void Begin(bool resume, int difficulty)
    {
        store = new PlayerPrefsCheckpointStore();
        State = resume ? store.Load() : new RoundState { difficulty = DificultadArena.Clamp(difficulty) };
        State.difficulty = DificultadArena.Clamp(State.difficulty);
        DamageRanks = State.damageRanks;
        ArmorRanks = State.armorRanks;
        DashRanks = State.dashRanks;

        if (!player)
        {
            GameObject found = GameObject.Find("Schera - Jugadora");
            if (found) player = found.transform;
        }
        if (!spawnPoint)
        {
            GameObject found = GameObject.Find("Punto de aparición");
            if (found) spawnPoint = found.transform;
        }
        if (!player)
        {
            Debug.LogError("ArenaRoundManager: falta Schera - Jugadora.", this);
            enabled = false;
            return;
        }

        playerHealth = player.GetComponent<HealthComponent>();
        if (!playerHealth) playerHealth = player.gameObject.AddComponent<HealthComponent>();
        int initialRound = Mathf.Clamp(State.checkpointRound, 1, TotalRounds);
        int initialMax = MaxHealth(initialRound);
        playerHealth.SetMax(initialMax);
        playerHealth.Restore(Mathf.Clamp(State.savedPlayerHealth, 0, initialMax));
        playerHealth.Died += OnPlayerDied;
        if (playerHealth.IsDead) OnPlayerDied(playerHealth);

        if (!Defeated)
        {
            if (State.checkpointRound <= TotalRounds) StartRound(State.checkpointRound);
            else Victorious = true;
        }
    }

    public static RoundDefinition Definition(int round)
    {
        return Definition(round, DificultadArena.Normal);
    }

    public static RoundDefinition Definition(int round, int difficulty)
    {
        round = Mathf.Clamp(round, 1, TotalRounds);
        difficulty = DificultadArena.Clamp(difficulty);

        return new RoundDefinition
        {
            round = round,
            name = EnemyNames[round - 1],
            enemyHealth = Mathf.Max(1, DificultadArena.Vida(round, difficulty)),
            enemyDamage = Mathf.Max(1, DificultadArena.Dano(round, difficulty))
        };
    }

    void StartRound(int round)
    {
        if (round > TotalRounds)
        {
            Victorious = true;
            return;
        }

        if (enemy) Destroy(enemy.gameObject);
        Vector3 position = spawnPoint ? spawnPoint.position : player.position + player.forward * 2f;
        // Spawn on the arena surface. The capsule is centred above the feet.
        float floorY = position.y;
        float nearest = float.PositiveInfinity;
        foreach (RaycastHit hit in Physics.RaycastAll(position + Vector3.up * .4f, Vector3.down, 5f,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.normal.y < .7f || hit.collider.GetComponentInParent<CorteSchera>()) continue;
            if (hit.distance < nearest) { nearest = hit.distance; floorY = hit.point.y; }
        }
        if (float.IsPositiveInfinity(nearest))
            Debug.LogWarning("No se encontró suelo bajo la aparición de la criatura.");
        position.y = floorY + .025f;
        GameObject creature = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        creature.GetComponent<CapsuleCollider>().center = Vector3.up;
        var body = creature.AddComponent<Rigidbody>();
        body.useGravity = true;
        body.constraints = RigidbodyConstraints.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        RoundDefinition definition = Definition(round, State != null ? State.difficulty : DificultadArena.Normal);
        creature.name = definition.name;
        Vector3 face = player.position - position;
        face.y = 0f;
        creature.transform.SetPositionAndRotation(position, face.sqrMagnitude > .001f ? Quaternion.LookRotation(face) : Quaternion.identity);
        HealthComponent hp = creature.AddComponent<HealthComponent>();
        hp.SetMax(definition.enemyHealth);
        hp.Restore(definition.enemyHealth);
        if (round == 1 || round == 6) GoblinModeloArena.Crear(creature);
        if (round == 2 || round == 8) GoblinModeloArena.Crear(creature, true, round == 8);
        if (round == 3) CriaturaModeloArena.Crear(creature, "Lobo/Lobo", "Lobo/Lobo_Color", 1.05f);
        if (round == 4) CriaturaModeloArena.Crear(creature, "Esqueleto/Esqueleto", "Esqueleto/Esqueleto_Color", 1.55f);
        if (round == 5) CriaturaModeloArena.Crear(creature, "Orco/Orco", "Orco/Orco_Color", 1.70f);
        if (round == 7) CriaturaModeloArena.Crear(creature, "Jabali/Jabali", "Jabali/Jabali_Color", 0.95f);
        if (round == 9) CriaturaModeloArena.Crear(creature, "Bandido/Bandido", "Bandido/Bandido_Color", 1.66f);
        if (round == 10) CriaturaModeloArena.Crear(creature, "Troll/Troll", "Troll/Troll_Color", 1.84f);
        if (round == 11) CriaturaModeloArena.Crear(creature, "Lagarto/Lagarto", "Lagarto/Lagarto_Color", 1.66f);
        if (round == 12) CriaturaModeloArena.Crear(creature, "Hiena/Hiena", "Hiena/Hiena_Color", 0.90f);
        if (round == 13) CriaturaModeloArena.Crear(creature, "Hobgoblin/Hobgoblin", "Hobgoblin/Hobgoblin_Color", 1.59f);
        if (round == 14) CriaturaModeloArena.Crear(creature, "Escorpion/Escorpion", "Escorpion/Escorpion_Color", 0.85f);
        if (round == 15) CriaturaModeloArena.Crear(creature, "Ogro/Ogro", "Ogro/Ogro_Color", 2.05f);
        if (round == 16) CriaturaModeloArena.Crear(creature, "Caballero/Caballero", "Caballero/Caballero_Color", 1.65f);
        if (round == 17) CriaturaModeloArena.Crear(creature, "JabaliAcorazado/JabaliAcorazado", "JabaliAcorazado/JabaliAcorazado_Color", 1.00f);
        if (round == 18) CriaturaModeloArena.Crear(creature, "Minotauro/Minotauro", "Minotauro/Minotauro_Color", 1.89f);
        if (round == 19) CriaturaModeloArena.Crear(creature, "TrollBerserker/TrollBerserker", "TrollBerserker/TrollBerserker_Color", 1.84f);
        if (round == 20) CriaturaModeloArena.Crear(creature, "SenorOrco/SenorOrco", "SenorOrco/SenorOrco_Color", 1.87f);
        enemy = creature.AddComponent<ArenaEnemy>();
        enemy.player = player;
        enemy.damage = definition.enemyDamage;
        creature.AddComponent<SonidoImpactoCriatura>().Preparar(round);
        hp.Died += OnEnemyDied;
    }

    /// <summary>Temporary tour control: leave the current creature and start the next round.</summary>
    public bool SkipRound()
    {
        if (!CanSkipRound) return false;

        advancing = true;
        if (enemy)
        {
            HealthComponent hp = enemy.GetComponent<HealthComponent>();
            if (hp) hp.Died -= OnEnemyDied;
            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
            enemy = null;
        }

        State.checkpointRound++;
        StartRound(State.checkpointRound);
        advancing = false;
        return CurrentEnemy;
    }

    void OnEnemyDied(HealthComponent dead)
    {
        if (advancing || !enemy || dead.gameObject != enemy.gameObject || Defeated) return;
        advancing = true;
        State.clearedRounds = Mathf.Max(State.clearedRounds, State.checkpointRound);
        State.checkpointRound++;

        if (State.checkpointRound > TotalRounds)
        {
            State.checkpointRound = TotalRounds + 1;
            Victorious = true;
            if (enemy) enemy.gameObject.SetActive(false);
            GetComponent<ArenaFlow>()?.Victory();
            SaveCheckpoint();
            advancing = false;
            return;
        }

        // The cleared round is the final round when incrementing the next round beyond 20.
        // All other cleared rounds offer a choice before the next enemy is spawned.
        LevelChoiceArena.Show(index =>
        {
            ApplyChoice(index);
            if (State.checkpointRound % CheckpointInterval == 0) SaveCheckpoint();
            StartRound(State.checkpointRound);
            advancing = false;
        });
    }

    void ApplyChoice(int index)
    {
        switch (index)
        {
            case 0: DamageRanks = Mathf.Clamp(DamageRanks + 1, 0, 1000); break;
            case 1: ArmorRanks = Mathf.Clamp(ArmorRanks + 1, 0, 1000); break;
            case 2: DashRanks = Mathf.Clamp(DashRanks + 1, 0, 1000); break;
            default: return;
        }


        if (playerHealth)
        {
            playerHealth.SetMax(playerHealth.Max + 8);
            playerHealth.Restore(playerHealth.Current + 8);
        }

    }

    void SaveCheckpoint()
    {
        State.damageRanks = DamageRanks;
        State.armorRanks = ArmorRanks;
        State.dashRanks = DashRanks;
        if (playerHealth) State.savedPlayerHealth = playerHealth.Current;
        store.Save(State);

    }

    void OnPlayerDied(HealthComponent _)
    {
        Defeated = true;
        if (enemy) enemy.enabled = false;
        GetComponent<ArenaFlow>()?.GameOver();
    }

    void OnDestroy()
    {
        if (playerHealth) playerHealth.Died -= OnPlayerDied;
    }
}
