using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object=UnityEngine.Object;
public static class RevisarSchera {
  const string path="Assets/Schera/Tripo/ScheraAnimada.fbx";
  [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Run;}
  static void Run(){
    if(!File.Exists("Temp/analizarShera")||EditorApplication.isPlayingOrWillChangePlaymode)return;
    File.Delete("Temp/analizarShera");
    using var f=new StreamWriter("Temp/analisisShera.txt");
    try{
      var imp=(ModelImporter)AssetImporter.GetAtPath(path);
      imp.isReadable=true;imp.optimizeGameObjects=false;imp.importAnimation=true;imp.animationType=ModelImporterAnimationType.Human;
      imp.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
      imp.animationCompression=ModelImporterAnimationCompression.Optimal;
      var clips=imp.defaultClipAnimations;
      foreach(var c in clips){
        f.WriteLine($"{c.name} {c.firstFrame} {c.lastFrame}");
        c.name=c.name.Split('.')[0]; if(c.name.Contains("sword guard"))c.name="guard";
        c.loopTime=c.name=="idle"||c.name=="walk"||c.name=="run"||c.name=="guard";
        c.loopPose=c.loopTime;c.lockRootRotation=true;c.keepOriginalOrientation=true;
        c.keepOriginalPositionXZ=false;c.lockRootPositionXZ=false;c.lockRootHeightY=true;c.heightFromFeet=true;c.keepOriginalPositionY=false;
      }
      imp.clipAnimations=clips;imp.SaveAndReimport();
      var go=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));go.hideFlags=HideFlags.HideAndDontSave;
      var a=go.GetComponent<Animator>();a.applyRootMotion=false; a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
      try{
       f.WriteLine($"human {a.isHuman} {a.avatar.isValid} {go.GetComponentInChildren<SkinnedMeshRenderer>().bounds} {go.transform.localScale}");
       Transform Bone(HumanBodyBones b)=>a.GetBoneTransform(b);
       var hand=Bone(HumanBodyBones.RightHand);
       var middle=Bone(HumanBodyBones.RightMiddleProximal);
       var index=Bone(HumanBodyBones.RightIndexProximal);
       var ring=Bone(HumanBodyBones.RightLittleProximal);
       f.WriteLine($"palm {hand.position} {middle.position} {index.position} {ring.position} {hand.lossyScale}");
       foreach(var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__"))){
        f.WriteLine($"CLIP {clip.name} {clip.length} {clip.frameRate} {clip.isHumanMotion} {clip.averageSpeed}");
        var graph=PlayableGraph.Create("TestShera");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        try{
         var p=AnimationClipPlayable.Create(graph,clip);
         AnimationPlayableOutput.Create(graph,"Out",a).SetSourcePlayable(p);graph.Play();
         for(int i=0;i<=clip.length*10;i++){
           p.SetTime(i/10.0);graph.Evaluate(0);
           var dir=(index.position-ring.position).normalized;
           f.WriteLine($"{i} {hand.position:F2} {dir:F2} {Bone(HumanBodyBones.Hips).position:F2} {Bone(HumanBodyBones.RightFoot).position.y:F2}");
           if(clip.name!="slash" && i>=1)break;
         }
        }finally{graph.Destroy();}
       }
      }finally{Object.DestroyImmediate(go);}
    }catch(Exception e){f.WriteLine(e);}
  }
}
