using UnityEngine;
using UnityEditor;

public static class PruebaSchera {
 [MenuItem("Tools/Arena/Probar movimiento Schera")]
 static void Iniciar(){
   if(EditorApplication.isPlayingOrWillChangePlaymode || !Object.FindFirstObjectByType<MarchaSchera>())return;
   EditorApplication.isPlaying=true;
 }
}
