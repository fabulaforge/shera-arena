using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using System.Collections.Generic;
using System.IO;
public static class RigSchera {
 const string ruta="Assets/Schera/";
 static List<Transform> huesos;
 static Transform raiz;
 static Transform H(string n,Transform parent,float x,float y,float z){
   var b=new GameObject(n).transform;b.SetParent(parent,false);b.position=raiz.TransformPoint(new Vector3(x,y,z));b.rotation=raiz.rotation;huesos.Add(b);return b;
 }
 [MenuItem("Tools/Arena/Preparar esqueleto")]
 static void Preparar(){
   var escena=SceneManager.GetActiveScene();
   if(escena.isDirty||escena.path!="Assets/Scenes/SampleScene.unity"||EditorApplication.isPlayingOrWillChangePlaymode)return;
   var modelo=GameObject.Find("Schera - Jugadora/Schera");
   if(!modelo||modelo.GetComponent<MarchaSchera>()||File.Exists(ruta+"ScheraRig.prefab"))return;
   var tmp=Object.Instantiate(modelo);tmp.name="ScheraRig";raiz=tmp.transform;raiz.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
   var r=tmp.AddComponent<MarchaSchera>();huesos=new List<Transform>();
   r.pelvis=H("Cadera",raiz,0,.68f,0);r.pecho=H("Torso",r.pelvis,0,.12f+.68f,0);r.cuello=H("Cuello",r.pecho,0,1.15f,0);
   r.faldon=H("Faldon",r.pelvis,0,.76f,-.08f);
   r.capa=new Transform[4];for(int i=0;i<4;i++)r.capa[i]=H("Capa "+i,i==0?r.pecho:r.capa[i-1],0,1.05f-.235f*i,.05f+.044f*i);
   r.muslo=new Transform[2];r.pantorrilla=new Transform[2];r.pie=new Transform[2];r.brazo=new Transform[2];r.codo=new Transform[2];r.mano=new Transform[2];
   for(int i=0;i<2;i++){
     float s=i==0?-1:1;string lado=i==0?" D":" I";
     r.muslo[i]=H("Muslo"+lado,r.pelvis,s*.085f,.68f,0);
     r.pantorrilla[i]=H("Rodilla"+lado,r.muslo[i],s*.12f,.37f,-s*.07f);
     r.pie[i]=H("Tobillo"+lado,r.pantorrilla[i],s*.12f,.07f,-s*.07f);
     r.brazo[i]=H("Hombro"+lado,r.pecho,s*.16f,1.02f,0);
     r.codo[i]=H("Codo"+lado,r.brazo[i],s*.21f,.84f,-.05f);
     r.mano[i]=H("Muneca"+lado,r.codo[i],i==0?-.13f:.12f,i==0?.91f:.95f,i==0?-.26f:-.22f);
   }
   var piezas=JsonUtility.FromJson<MontarSchera.Datos>(File.ReadAllText(ruta+"Schera.json")).pieces;
   foreach(var mf in tmp.GetComponentsInChildren<MeshFilter>()){
     var mesh=Object.Instantiate(mf.sharedMesh);var mr=mf.GetComponent<MeshRenderer>();
     var todas=piezas.Where(p=>p.name==mf.name).ToList();
     List<BoneWeight> pesos=new List<BoneWeight>();
     foreach(var mat in mr.sharedMaterials)foreach(var pieza in todas.Where(p=>p.c==mat.name)){
       int idx=todas.IndexOf(pieza);
       for(int j=0;j<pieza.p.Length;j+=3){
         float y=pieza.p[j+1];
         Transform a=r.pecho,b=null;float w=0;
         if(mf.name=="Cabeza"||mf.name=="Cabello")a=r.cuello;
         else if(mf.name=="Espada")a=r.mano[0];
         else if(mf.name=="Capa"){
           float z=Mathf.Clamp((1.05f-y)/.235f,0,3);int k=(int)z;
           a=r.capa[k];b=r.capa[Mathf.Min(k+1,3)];w=z-k;
         }else if(idx<3){b=r.pelvis;w=Mathf.InverseLerp(.95f,.8f,y);}
         else if(idx<9)a=r.pelvis;
         else if(idx<14)a=r.faldon;
         else{
           int i=idx>=49?1:0,k=idx-35*i;
           if(k==17){a=r.muslo[i];b=r.pelvis;w=Mathf.InverseLerp(.56f,.7f,y);}
           else if(k==20)a=r.pie[i];
           else if(k>=18&&k<=29)a=r.pantorrilla[i];
           else if(k==30)a=r.brazo[i];
           else if(k>=31&&k<=34)a=r.codo[i];
           else if(k>=35&&k<=39)a=r.mano[i];
           else if(k>=40){a=r.pecho;b=r.brazo[i];w=.4f;}
         }
         pesos.Add(new BoneWeight{boneIndex0=huesos.IndexOf(a),weight0=1-w,boneIndex1=b?huesos.IndexOf(b):0,weight1=w});
       }
     }
     if(pesos.Count!=mesh.vertexCount){Object.DestroyImmediate(tmp);throw new System.Exception("Pesos incompatibles "+mesh.name);}
     mesh.bindposes=huesos.Select(t=>t.worldToLocalMatrix*mf.transform.localToWorldMatrix).ToArray();mesh.boneWeights=pesos.ToArray();
     AssetDatabase.CreateAsset(mesh,ruta+mf.name+"Rig.asset");
     var go=mf.gameObject;var materiales=mr.sharedMaterials;
     Object.DestroyImmediate(mr);Object.DestroyImmediate(mf);
     var skin=go.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=mesh;skin.sharedMaterials=materiales;skin.bones=huesos.ToArray();skin.rootBone=raiz;skin.localBounds=new Bounds(Vector3.up*.85f,Vector3.one*3.7f);
   }
   for(int i=0;i<2;i++)foreach(var joint in new[]{r.pantorrilla[i],r.pie[i],r.codo[i],r.mano[i]}){
      var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);Object.DestroyImmediate(ball.GetComponent<Collider>());
      ball.name="Union";ball.transform.SetParent(joint,false);
      ball.transform.localScale=Vector3.one*(joint==r.pantorrilla[i]?.113f:.086f);
      ball.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(ruta+"242230.mat");
   }
   var prefab=PrefabUtility.SaveAsPrefabAsset(tmp,ruta+"ScheraRig.prefab");Object.DestroyImmediate(tmp);if(!prefab)return;
   var padre=modelo.transform.parent;
   modelo.SetActive(false);PrefabUtility.RecordPrefabInstancePropertyModifications(modelo);
   var rig=(GameObject)PrefabUtility.InstantiatePrefab(prefab,padre);
   rig.transform.localPosition=Vector3.zero;rig.transform.localRotation=Quaternion.identity;
   EditorSceneManager.MarkSceneDirty(escena);AssetDatabase.SaveAssets();
   if(EditorSceneManager.SaveScene(escena)){
     Debug.Log("Rig Schera guardado: "+huesos.Count);
   }
 }
}
