using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class PrepararMovimiento
{
    [InitializeOnLoadMethod]
    static void Inicio() => EditorApplication.delayCall += Preparar;
    [MenuItem("Tools/Arena/Preparar movimiento")]
    static void Preparar()
    {
        Scene s = SceneManager.GetActiveScene();
        if (s.path != "Assets/Scenes/SampleScene.unity" || s.isDirty || EditorApplication.isPlayingOrWillChangePlaymode) return;
        var actor = GameObject.Find("Arena romana/Maniqui 1.40 m");
        if (!actor || actor.GetComponent<MovimientoArena>() || !Camera.main) return;
        var cc = actor.AddComponent<CharacterController>();
        cc.stepOffset = .1f;
        cc.radius = .27f;
        cc.height = 1.4f;
        cc.center = Vector3.up * .7f;
        cc.skinWidth = .028f;
        cc.minMoveDistance = 0;
        actor.AddComponent<MovimientoArena>();
        var cam = Camera.main;
        cam.transform.position = new Vector3(0,10,-10);
        cam.transform.LookAt(Vector3.zero);
        cam.fieldOfView = 67;
        EditorUtility.SetDirty(cam);
        EditorUtility.SetDirty(cam.transform);
        EditorSceneManager.MarkSceneDirty(s);
        if (EditorSceneManager.SaveScene(s)) Debug.Log("Movimiento WASD guardado");
    }
}
