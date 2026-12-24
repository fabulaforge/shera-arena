using System.IO;
using System.Linq;
using System;
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using Object=UnityEngine.Object;

[InitializeOnLoad]
static class ExportarSheraArmada
{
    const string folder="Temp/Armada/";
    static int frame,serie;
    static float inicio,ultimo;
    static Transform[] bones;
    static int[] parent;
    static Transform raiz;
    static void Log(string s)=>File.AppendAllText(folder+"log.txt",s+"\n");
    static ExportarSheraArmada(){
        if(File.Exists(folder+"ejecutar"))EditorApplication.update+=Tick;
    }
    static void V(BinaryWriter w,Vector3 p){w.Write(p.x);w.Write(p.y);w.Write(-p.z);}
    static void WriteMesh(string id,Mesh mesh,Matrix4x4 m,int hand=-1){
        using var w=new BinaryWriter(File.Create(folder+id+".bin"));
        var vertices=mesh.vertices;
        var normals=mesh.normals;
        var uv=mesh.uv;
        var triangles=mesh.triangles;
        var weights=mesh.boneWeights;
        Log($"{id} vertices {vertices.Length} indices {triangles.Length} normal {normals.Length} uv {uv.Length}");
        w.Write(vertices.Length);w.Write(triangles.Length);
        foreach(var p in vertices)V(w,m.MultiplyPoint3x4(p));
        var normal=m.inverse.transpose;
        foreach(var v in normals)V(w,normal.MultiplyVector(v).normalized);
        foreach(var u in uv){w.Write(u.x);w.Write(1f-u.y);}
        for(int j=0;j<vertices.Length;j++){
            var v=hand<0 ? weights[j] : new BoneWeight{boneIndex0=hand,weight0=1};
            w.Write((ushort)v.boneIndex0);w.Write((ushort)v.boneIndex1);w.Write((ushort)v.boneIndex2);w.Write((ushort)v.boneIndex3);
        }
        for(int j=0;j<vertices.Length;j++){
            var v=hand<0 ? weights[j] : new BoneWeight{boneIndex0=hand,weight0=1};
            w.Write(v.weight0);w.Write(v.weight1);w.Write(v.weight2);w.Write(v.weight3);
        }
        for(int j=0;j<triangles.Length;j+=3){w.Write((ushort)triangles[j]);w.Write((ushort)triangles[j+2]);w.Write((ushort)triangles[j+1]);}
    }

    static void Setup(CorteSchera c){
        raiz=c.transform;
        var sm=c.modelo.GetComponentInChildren<SkinnedMeshRenderer>();
        var arma=c.empunadura.GetComponentInChildren<MeshFilter>();
        bones=sm.bones;
        parent=new int[bones.Length];
        var hand=Array.IndexOf(bones,c.empunadura.parent);
        if(hand<0||bones.Any(b=>!b)) throw new Exception("Falta mano o hueso");
        var skin=sm.sharedMesh;
        var baseModel=raiz.worldToLocalMatrix*sm.localToWorldMatrix;
        var flip=Matrix4x4.Scale(new Vector3(1,1,-1));
        var bind=skin.bindposes;
        using var writer=new BinaryWriter(File.Create(folder+"bind.bin"));
        for(int i=0;i<bones.Length;i++) {
            var b=bones[i]; var p=b.parent; int j=-1;
            while(p && (j=Array.IndexOf(bones,p))<0)p=p.parent;
            parent[i]=j;
            var inv=Matrix4x4.Scale(b.lossyScale)*bind[i]*baseModel.inverse;
            var outMat=flip*inv*flip;
            for(int k=0;k<16;k++)writer.Write(outMat[k]);
            File.AppendAllText(folder+"huesos.txt",b.name+" "+j+"\n");
        }
        var mano=bones[hand];
        var invR=Matrix4x4.Scale(mano.lossyScale)*bind[hand]*baseModel.inverse;
        var rel=Matrix4x4.TRS(mano.position,mano.rotation,Vector3.one).inverse*arma.transform.localToWorldMatrix;
        var espada=invR.inverse*rel;
        WriteMesh("shera",skin,baseModel);
        WriteMesh("cuervo",arma.sharedMesh,espada,hand);
        Log($"mano={hand} escala={mano.lossyScale} raices={parent.Count(i=>i==-1)}");
    }
    static void Sample(float t){
        using var w=new BinaryWriter(File.Open(folder+serie+".bin",FileMode.Append));
        w.Write(t);
        for(int i=0;i<bones.Length;i++){
            var b=bones[i];
            var p=parent[i]<0?raiz:bones[parent[i]];
            var inv=Quaternion.Inverse(p.rotation);
            V(w,inv*(b.position-p.position));
            var q=inv*b.rotation;
            w.Write(-q.x);w.Write(-q.y);w.Write(q.z);w.Write(q.w);
        }
    }
    static void Tick(){
        if(EditorApplication.isUpdating||EditorApplication.isCompiling)return;
        if(!EditorApplication.isPlayingOrWillChangePlaymode){
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty){EditorApplication.update-=Tick;Log("Cambios pendientes");return;}
            EditorApplication.isPlaying=true;return;
        }
        if(!EditorApplication.isPlaying||Time.frameCount==frame||Time.time<.5f)return;
        frame=Time.frameCount;
        try{
            var c=Object.FindFirstObjectByType<CorteSchera>();
            if(!c||!c.modelo.isInitialized)return;
            if(bones==null){
                File.Delete(folder+"ejecutar");
                c.GetComponent<MovimientoArena>().enabled=false;
                Setup(c);inicio=Time.time;ultimo=-1;
            }
            float t=Time.time-inicio;
            if(t-ultimo>=.025f){Sample(t);ultimo=t;}
            if(t<(serie==0?1.5f:.88f))return;
            Sample(t+.001f);
            Log($"Clip {serie}, {t:F3}s");
            if(serie==3){Log("LISTO");EditorApplication.update-=Tick;EditorApplication.isPlaying=false;return;}
            serie++;inicio=Time.time;ultimo=0;Sample(0);
            if(!c.Atacar())throw new Exception("Corte interrumpido");
        }catch(Exception ex){Log(ex.ToString());EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
    }
}
