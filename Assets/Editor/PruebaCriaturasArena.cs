using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Directed check of creature resources, rigs, textures, capsules and floor contact.</summary>
public static class PruebaCriaturasArena
{
    static readonly string[] ResourcesPaths =
    {
        "Lobo/Lobo", "Esqueleto/Esqueleto", "Orco/Orco", "Jabali/Jabali",
        "Bandido/Bandido", "Troll/Troll", "Lagarto/Lagarto", "Hiena/Hiena",
        "Hobgoblin/Hobgoblin", "Escorpion/Escorpion", "Ogro/Ogro", "Caballero/Caballero",
        "JabaliAcorazado/JabaliAcorazado", "Minotauro/Minotauro", "TrollBerserker/TrollBerserker",
        "SenorOrco/SenorOrco"
    };

    static readonly float[] Heights =
    {
        1.05f, 1.55f, 1.70f, 0.95f, 1.66f, 1.84f, 1.66f, 0.90f,
        1.59f, 0.85f, 2.05f, 1.65f, 1.00f, 1.89f, 1.84f, 1.87f
    };

    [MenuItem("Tools/Arena/Probar criaturas")]
    public static void Ejecutar()
    {
        var report = new StringBuilder();
        int failures = 0;
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "PruebaSueloCriaturas";
        floor.transform.position = new Vector3(0f, -.15f, 0f);
        floor.transform.localScale = new Vector3(15f, .3f, 15f);

        for (int i = 0; i < ResourcesPaths.Length; i++)
        {
            string resource = ResourcesPaths[i];
            string texturePath = resource + "_Color";
            GameObject prefab = Resources.Load<GameObject>(resource);
            Texture2D texture = Resources.Load<Texture2D>(texturePath);
            if (!prefab)
            {
                failures++;
                report.AppendLine("FALTA modelo " + resource);
                continue;
            }
            if (!texture)
            {
                failures++;
                report.AppendLine("FALTA textura " + texturePath);
            }

            bool idle = false, attack = false;
            foreach (AnimationClip clip in Resources.LoadAll<AnimationClip>(resource))
            {
                if (!clip) continue;
                if (clip.name.IndexOf("Idle", System.StringComparison.OrdinalIgnoreCase) >= 0) idle = true;
                if (clip.name.IndexOf("Attack", System.StringComparison.OrdinalIgnoreCase) >= 0) attack = true;
            }
            if (!idle || !attack)
            {
                failures++;
                report.AppendLine("FALTAN clips " + resource + " idle=" + idle + " attack=" + attack);
            }

            var skins = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            int bones = 0;
            foreach (SkinnedMeshRenderer skin in skins) bones += skin.bones != null ? skin.bones.Length : 0;
            if (skins.Length == 0 || bones == 0)
            {
                failures++;
                report.AppendLine("FALTA rig " + resource + " skins=" + skins.Length + " bones=" + bones);
            }

            GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = "Prueba " + resource;
            enemy.transform.position = new Vector3(i * .2f, .025f, 0f);
            enemy.GetComponent<CapsuleCollider>().center = Vector3.up;
            var body = enemy.AddComponent<Rigidbody>();
            body.useGravity = true;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            CriaturaModeloArena.Crear(enemy, resource, texturePath, Heights[i]);

            CapsuleCollider capsule = enemy.GetComponent<CapsuleCollider>();
            float expected = Mathf.Max(.55f, Heights[i]);
            if (!capsule || Mathf.Abs(capsule.height - expected) > .02f || Mathf.Abs(capsule.center.y - expected * .5f) > .02f)
            {
                failures++;
                report.AppendLine("CAPSULA mal ajustada " + resource);
            }

            Renderer visual = null;
            foreach (Renderer renderer in enemy.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.gameObject == enemy) continue;
                visual = renderer;
                break;
            }
            Texture assigned = null;
            Material bodyMat = null;
            if (visual && visual.sharedMaterials != null && visual.sharedMaterials.Length > 0)
                bodyMat = visual.sharedMaterials[0];
            else if (visual) bodyMat = visual.sharedMaterial;
            if (bodyMat)
            {
                assigned = bodyMat.GetTexture("_BaseMap");
                if (!assigned) assigned = bodyMat.GetTexture("_MainTex");
                if (!assigned) assigned = bodyMat.mainTexture;
            }
            if (!visual || assigned != texture)
            {
                failures++;
                report.AppendLine("TEXTURA no aplicada " + resource);
            }

            float feet = visual ? visual.bounds.min.y : enemy.transform.position.y;
            if (feet < -.05f)
            {
                failures++;
                report.AppendLine("MALLA bajo el suelo " + resource + " y=" + feet.ToString("0.000"));
            }

            Object.DestroyImmediate(enemy);
        }

        Object.DestroyImmediate(floor);
        if (failures == 0) Debug.Log("PruebaCriaturasArena OK: 16 criaturas con textura, rig, clips, capsula y pies sobre el suelo.\n" + report);
        else Debug.LogError("PruebaCriaturasArena fallos=" + failures + "\n" + report);
    }

    static GameObject[] falling;
    static double physicsUntil;
    static float savedTimeScale = 1f;

    [MenuItem("Tools/Arena/Probar suelo criaturas")]
    public static void EjecutarSuelo()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("PruebaSueloCriaturas: entra en Play para simular fisicas.");
            return;
        }

        LimpiarCaida();
        falling = new GameObject[ResourcesPaths.Length];
        for (int i = 0; i < ResourcesPaths.Length; i++)
        {
            GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = "Caida " + ResourcesPaths[i];
            enemy.transform.position = new Vector3(-3.6f + (i % 4) * 1.7f, 1.4f, -3.6f + (i / 4) * 1.7f);
            enemy.GetComponent<CapsuleCollider>().center = Vector3.up;
            var body = enemy.AddComponent<Rigidbody>();
            body.useGravity = true;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            CriaturaModeloArena.Crear(enemy, ResourcesPaths[i], ResourcesPaths[i] + "_Color", Heights[i]);
            enemy.AddComponent<ArenaEnemy>();
            falling[i] = enemy;
        }

        savedTimeScale = Time.timeScale;
        Time.timeScale = 1f;
        physicsUntil = EditorApplication.timeSinceStartup + 1.6;
        EditorApplication.update -= EsperarSuelo;
        EditorApplication.update += EsperarSuelo;
    }

    static void EsperarSuelo()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorApplication.update -= EsperarSuelo;
            Time.timeScale = savedTimeScale;
            LimpiarCaida();
            return;
        }
        if (EditorApplication.timeSinceStartup < physicsUntil) return;
        EditorApplication.update -= EsperarSuelo;
        Time.timeScale = savedTimeScale;

        int failures = 0;
        var report = new StringBuilder();
        for (int i = 0; i < falling.Length; i++)
        {
            GameObject enemy = falling[i];
            if (!enemy)
            {
                failures++;
                report.AppendLine("DESAPARECIO " + ResourcesPaths[i]);
                continue;
            }
            CapsuleCollider capsule = enemy.GetComponent<CapsuleCollider>();
            float bottom = capsule ? capsule.bounds.min.y : enemy.transform.position.y;
            if (enemy.transform.position.y < -.05f || bottom < -.08f)
            {
                failures++;
                report.AppendLine("ATRAVIESA suelo " + ResourcesPaths[i] + " y=" + enemy.transform.position.y.ToString("0.000") + " bottom=" + bottom.ToString("0.000"));
            }
            else if (enemy.transform.position.y > .35f)
            {
                failures++;
                report.AppendLine("NO ATERRIZA " + ResourcesPaths[i] + " y=" + enemy.transform.position.y.ToString("0.000"));
            }
        }

        LimpiarCaida();
        if (failures == 0) Debug.Log("PruebaSueloCriaturas OK: 16 criaturas cayeron y se quedaron sobre el piso.");
        else Debug.LogError("PruebaSueloCriaturas fallos=" + failures + "\n" + report);
    }

    static void LimpiarCaida()
    {
        if (falling == null) return;
        foreach (GameObject enemy in falling) if (enemy) Object.Destroy(enemy);
        falling = null;
    }
}
