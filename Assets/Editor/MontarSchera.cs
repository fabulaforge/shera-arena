using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using System.IO;
public static class MontarSchera {
 [System.Serializable] public class Pieza {public string name,c;public float[] p;public int[] t;}
 [System.Serializable] public class Datos {public Pieza[] pieces;}
 const string d="Assets/Schera/";
 [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Montar;}
 [MenuItem("Tools/Arena/Montar Schera")]
 static void Montar(){
 var s=SceneManager.GetActiveScene();
 if(s.path!="Assets/Scenes/SampleScene.unity"||s.isDirty||EditorApplication.isPlayingOrWillChangePlaymode||File.Exists(d+"Schera.prefab"))return;
 var actor=GameObject.Find("Arena romana/Maniqui 1.40 m");
 if(!actor||!actor.GetComponent<MovimientoArena>())return;
 var datos=JsonUtility.FromJson<Datos>(File.ReadAllText(d+"Schera.json"));
 var root=new GameObject("Schera");
 var mats=new Dictionary<string,Material>();
 foreach(var g in datos.pieces.GroupBy(x=>x.name)){
 var o=new GameObject(g.Key);o.transform.SetParent(root.transform,false);
 var mesh=new Mesh{name=g.Key,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
 var verts=new List<Vector3>();var groups=new List<int[]>();var materials=new List<Material>();
 foreach(var sub in g.GroupBy(x=>x.c)){
 var indices=new List<int>();
 foreach(var a in sub){
 int k=verts.Count;
 for(int i=0;i<a.p.Length;i+=3)verts.Add(new Vector3(a.p[i],a.p[i+1],-a.p[i+2]));
 for(int i=a.t.Length-1;i>=0;i--)indices.Add(k+a.t[i]);
 }
 groups.Add(indices.ToArray());
 if(!mats.TryGetValue(sub.Key,out var mat)){
 mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
 ColorUtility.TryParseHtmlString("#"+sub.Key,out Color col);
 mat.SetColor("_BaseColor",col);mat.SetFloat("_Cull",0);
 mat.SetFloat("_Smoothness",.34f);
 mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",col.linear*.22f);
 AssetDatabase.CreateAsset(mat,d+sub.Key+".mat");mats.Add(sub.Key,mat);
 }
 materials.Add(mat);
 }
 mesh.SetVertices(verts);mesh.subMeshCount=groups.Count;
 for(int i=0;i<groups.Count;i++)mesh.SetTriangles(groups[i],i);
 mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,d+g.Key+".asset");
 o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterials=materials.ToArray();
 }
 var prefab=PrefabUtility.SaveAsPrefabAsset(root,d+"Schera.prefab");
 Object.DestroyImmediate(root);
 if(!prefab)return;
 foreach(Transform child in actor.transform)child.gameObject.SetActive(false);
 var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,actor.transform);
 model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;
 actor.name="Schera - Jugadora";EditorUtility.SetDirty(actor);
 EditorSceneManager.MarkSceneDirty(s);AssetDatabase.SaveAssets();
 if(EditorSceneManager.SaveScene(s))Debug.Log("Schera instalada con WASD");
 if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(actor.transform.position+Vector3.up*.75f,Quaternion.Euler(6,-14,0),1.05f);
 }
}
