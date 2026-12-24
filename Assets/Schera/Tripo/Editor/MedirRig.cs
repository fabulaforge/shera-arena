using System.Linq;
using UnityEngine;
using UnityEditor;
public static class MedirRig {
 public const string dir="Assets/Schera/Tripo/";
 public static void Medir(){
  string path=dir+"Schera_Rig.fbx";
  var imp=(ModelImporter)AssetImporter.GetAtPath(path);
  imp.isReadable=true; imp.optimizeGameObjects=false; imp.importAnimation=false;
  imp.animationType=ModelImporterAnimationType.Human;
  imp.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
  imp.SaveAndReimport();
  var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
  var sm=model.GetComponentInChildren<SkinnedMeshRenderer>();
  var anim=model.GetComponentInChildren<Animator>();
  Debug.Log("MEDIR "+sm.sharedMesh.vertexCount+" bounds "+sm.bounds+" human "+(anim&&anim.isHuman));
  foreach(var t in model.GetComponentsInChildren<Transform>()) if(!t.name.Contains("Finger")&&!t.name.Contains("Middle")&&!t.name.Contains("Pinky")&&!t.name.Contains("Ring"))
    Debug.Log("POS "+t.name+" "+t.position.ToString("F4"));
 }
}
