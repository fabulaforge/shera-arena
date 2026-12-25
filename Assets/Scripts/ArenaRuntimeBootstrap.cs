using UnityEngine;

public static class ArenaRuntimeBootstrap
{
    const string ManagerName = "Arena Runtime Manager";
    static bool installing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterSceneLoads()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        Install();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void InstallInitialScene()
    {
        Install();
    }

    static void Install()
    {
        if (installing) return;
        EnsureArenaFloor();
        if (Object.FindAnyObjectByType<ArenaRoundManager>()) return;
        installing = true;
        try
        {
            GameObject playerObject = GameObject.Find("Schera - Jugadora");
            if (!playerObject) return;

            GuardiaDashSchera defense = playerObject.GetComponent<GuardiaDashSchera>();
            if (!defense) defense = playerObject.AddComponent<GuardiaDashSchera>();

            Transform spawn = null;
            GameObject foundSpawn = GameObject.Find("Punto de aparición");
            if (foundSpawn) spawn = foundSpawn.transform;
            else
            {
                GameObject point = new GameObject("Punto de aparición");
                // Umbral is at z=8.33; the arena side of the gate is toward -Z.
                point.transform.position = new Vector3(0f, 0f, 5.53f);
                spawn = point.transform;
            }

            GameObject managerObject = new GameObject(ManagerName);
            ArenaRoundManager manager = managerObject.AddComponent<ArenaRoundManager>();
            manager.player = playerObject.transform;
            manager.spawnPoint = spawn;
            managerObject.AddComponent<CombatHUD>();
            managerObject.AddComponent<ArenaFlow>().Initialize(manager);
        }
        finally
        {
            installing = false;
        }
    }

    static void EnsureArenaFloor()
    {
        GameObject arena = GameObject.Find("Arena romana");
        if (!arena) return;
        BoxCollider floor = arena.GetComponent<BoxCollider>();
        if (!floor) floor = arena.AddComponent<BoxCollider>();
        floor.isTrigger = false;
        floor.size = new Vector3(15f, 2f, 15f);
        floor.center = new Vector3(0f, -1f, 0f);
    }
}
