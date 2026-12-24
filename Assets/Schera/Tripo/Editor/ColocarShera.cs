using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class ColocarShera
{
    const string carpeta="Assets/Schera/Tripo/";
    const string informe="Temp/montajeShera.txt";
    static void Log(string t)=>File.AppendAllText(informe,t+"\n");
    [InitializeOnLoadMethod] static void Inicio()
    {
        EditorApplication.delayCall+=()=>{
            if(!File.Exists("Temp/colocarShera")||EditorApplication.isPlayingOrWillChangePlaymode)return;
            File.Delete("Temp/colocarShera");
            try { Montar(); } catch(Exception e){ Log(e.ToString()); }
        };
    }

    static AnimatorController Preparar(float segundos)
    {
        string path=carpeta+"ScheraAnimada.fbx";
        var importer=(ModelImporter)AssetImporter.GetAtPath(path);
        var clips=importer.clipAnimations;
        var hit=clips.First(c=>c.name=="slash");
        hit.firstFrame=33;hit.lastFrame=59;
        hit.loopTime=false;hit.loopPose=false;
        importer.clipAnimations=clips;
        importer.SaveAndReimport();
        var motions=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .Where(c=>!c.name.StartsWith("__")).ToDictionary(c=>c.name);
        var controller=AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath(carpeta+"Arena.controller"));
        var graph=controller.layers[0].stateMachine;
        AnimatorState Add(string n,string key,int y,float speed=1){
            var s=graph.AddState(n,new Vector3(300,y,0));
            s.motion=motions[key];s.speed=speed;s.iKOnFeet=false;
            Log($"{n} {s.motion.name} {motions[key].length/speed:F3}s");
            return s;
        }
        graph.defaultState=Add("Reposo","idle",40);
        Add("Correr","run",120,1.12f);
        Add("Corte","slash",200,motions["slash"].length/segundos);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    static Transform Armar(Animator a)
    {
        Transform H(HumanBodyBones b)=>a.GetBoneTransform(b);
        var mano=H(HumanBodyBones.RightHand);
        var indice=H(HumanBodyBones.RightIndexProximal);
        var chico=H(HumanBodyBones.RightLittleProximal);
        var medio=H(HumanBodyBones.RightMiddleProximal);
        var basePalma=(indice.position+chico.position)*.5f;
        var filo=(indice.position-chico.position).normalized;
        var frente=(medio.position-mano.position).normalized;
        var normal=Vector3.Cross(filo,frente).normalized;
        if(Vector3.Dot(normal,a.transform.right)>0) normal=-normal;
        var punto=new GameObject("Empunadura").transform;
        punto.SetPositionAndRotation(Vector3.Lerp(mano.position,basePalma,.79f)+normal*.018f,Quaternion.LookRotation(normal,filo));
        punto.SetParent(mano,true);
        var original=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Schera/Schera.prefab")
            .GetComponentsInChildren<MeshFilter>(true).Single(m=>m.name=="Espada");
        var espada=Object.Instantiate(original.gameObject,punto,false);
        espada.name="Espada";
        Vector3 eje=new Vector3(.55f,.56f,-Mathf.Sqrt(1-.55f*.55f-.56f*.56f));
        Vector3 lateral=new Vector3(.56f,-.55f,0).normalized;
        var rot=Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(lateral,eje),eje));
        espada.transform.localRotation=rot;
        espada.transform.localPosition=-(rot*new Vector3(-.13f,.91f,-.26f));
        espada.SetActive(true);
        return punto;
    }

    static void Montar()
    {
        var escena=SceneManager.GetActiveScene();
        Log($"Escena {escena.path} cambios {escena.isDirty}");
        if(escena.path!="Assets/Scenes/SampleScene.unity"||escena.isDirty) return;
        var actor=GameObject.Find("Schera - Jugadora");
        var anterior=actor.GetComponentInChildren<MarchaSchera>();
        if(!actor.GetComponent<MovimientoArena>()||!anterior||actor.GetComponent<CorteSchera>())throw new Exception("Revisar jugadora");
        var ctrl=Preparar(.64f);
        var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(carpeta+"Schera_Rig.fbx"),actor.transform);
        try{
            go.name="Shera - Tripo";
            go.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.Euler(0,180,0));
            var sm=go.GetComponentInChildren<SkinnedMeshRenderer>();
            var a=go.GetComponent<Animator>();
            if(!a||!a.isHuman||!a.avatar.isValid)throw new Exception("Avatar invalido");
            var medida=new Mesh();
            sm.BakeMesh(medida);
            var vertices=medida.vertices.Select(p=>go.transform.InverseTransformPoint(sm.transform.TransformPoint(p))).ToArray();
            Object.DestroyImmediate(medida);
            float min=vertices.Min(v=>v.y),alto=vertices.Max(v=>v.y)-min;
            Log($"Altura FBX {alto}, base {min}");
            if(alto<.9f||alto>1.1f)throw new Exception("Escala inesperada");
            var scale=1.40f/alto;
            go.transform.localScale=Vector3.one*scale;
            go.transform.localPosition=Vector3.up*(-min*scale);
            sm.sharedMaterials=sm.sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Schera/c2c0ce.mat")).ToArray();
            sm.updateWhenOffscreen=true;
            var grip=Armar(a);
            a.applyRootMotion=false;
            a.runtimeAnimatorController=ctrl;
            foreach(var o in new Object[]{go,go.transform,sm,a})PrefabUtility.RecordPrefabInstancePropertyModifications(o);
            var combate=actor.AddComponent<CorteSchera>();
            combate.modelo=a;combate.empunadura=grip;
            EditorUtility.SetDirty(combate);
            var old=anterior.transform;
            while(old.parent!=actor.transform && old.parent!=null) old=old.parent;
            if(old.parent!=actor.transform)throw new Exception("Jerarquia inesperada");
            Undo.DestroyObjectImmediate(old.gameObject);
            EditorSceneManager.MarkSceneDirty(escena);
            if(!EditorSceneManager.SaveScene(escena))throw new Exception("No guardado");
            Log($"Guardado {alto*scale:F4}m, antiguas {actor.GetComponentsInChildren<MarchaSchera>().Length}, empunadura {grip.lossyScale}, mallas {actor.GetComponentsInChildren<Renderer>().Length}");
            if(SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(actor.transform.position+Vector3.up*.73f,Quaternion.Euler(8,-22,0),1.05f);
        } catch{ if(!actor.GetComponent<CorteSchera>())Object.DestroyImmediate(go);throw; }
    }
}
