using UnityEditor;
using UnityEngine;
using System.IO;
[InitializeOnLoad]
static class VerCorte {
    static int paso;
    static int frame;
    static double inicio;
    static void Log(string s)=>File.AppendAllText("Temp/pruebaShera.txt",s+"\n");
    static VerCorte(){
        if(File.Exists("Temp/testShera"))EditorApplication.update+=Test;
    }
    static void Test(){
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(!EditorApplication.isPlayingOrWillChangePlaymode){
            if(!File.Exists("Temp/testShera"))return;
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)return;
            EditorApplication.isPlaying=true;
            return;
        }
        if(!EditorApplication.isPlaying||Time.frameCount==frame)return;
        frame=Time.frameCount;
        var c=Object.FindFirstObjectByType<CorteSchera>();
        if(!c||!c.modelo||!c.modelo.isInitialized||!c.empunadura)return;
        var a=c.modelo;
        var s=a.GetCurrentAnimatorStateInfo(0);
        var e=c.empunadura;
        var punta=c.transform.InverseTransformPoint(e.position+e.up*.887f);
        if(paso==0){
            Log($"Reposo {s.IsName("Reposo")} corte {a.HasState(0,Animator.StringToHash("Base Layer.Corte"))} human {a.isHuman} punta {punta} mano {c.transform.InverseTransformPoint(e.position)}");
            File.Delete("Temp/testShera");
            paso=1;
        }
        if(paso==1&&c.Atacando){inicio=Time.timeAsDouble;paso=2;}
        if(paso==2&&c.Atacando&&s.IsName("Corte")){
            Log($"Corte {s.normalizedTime:F3} punta {punta}");paso=3;
        }
        if(paso==3&&c.Atacando&&s.normalizedTime>.54f){
            Log($"Impacto {s.normalizedTime:F3} punta {punta}");paso=4;
        }
        if(paso>=2&&!c.Atacando&&Time.timeAsDouble-inicio>.95){
            Log($"FIN fase {paso} clics {c.Ataques} reposo {s.IsName("Reposo")} punta {punta}");
            EditorApplication.update-=Test;
        }
    }
}
