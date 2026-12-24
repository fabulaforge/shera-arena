using UnityEngine;
using UnityEngine.Rendering;
[ExecuteAlways]
public class NocheArena : MonoBehaviour {
 public bool noche=true;
 public Light luna;
 public Camera vista;
 public Color sol,cielo;
 public float intensidad,ambiente,reflejo;
 public CameraClearFlags fondo;
 public AmbientMode modo;
 public GameObject[] fuegos;
 public Light[] luces;
 bool? anterior;
 void OnEnable(){anterior=null;}
 void OnValidate(){anterior=null;}
 void Update(){
   if(!luna || !vista || fuegos==null || fuegos.Length==0)return;
   if(anterior!=noche)Aplicar();
   if(Application.isPlaying && noche)
     for(int i=0;i<fuegos.Length;i++){
       float f=Mathf.PerlinNoise(i*7.6f,Time.time*5);
       if(luces!=null && i<luces.Length && luces[i]) luces[i].intensity=7+f*3;
       if(fuegos[i]) fuegos[i].transform.localScale=new Vector3(1,.88f+.24f*f,1);
     }
 }
 public void Aplicar(){
   anterior=noche;
   luna.color=noche?new Color(.55f,.69f,1):sol;
   luna.intensity=noche?.39f:intensidad;
   vista.clearFlags=noche?CameraClearFlags.SolidColor:fondo;
   vista.backgroundColor=noche?new Color(.034f,.055f,.126f):cielo;
   RenderSettings.ambientMode=noche?AmbientMode.Flat:modo;
   RenderSettings.ambientLight=noche?new Color(.18f,.225f,.34f):colorAmbiente;
   RenderSettings.ambientIntensity=noche?1:ambiente;
   RenderSettings.reflectionIntensity=noche?.09f:reflejo;
   if(fuegos!=null) for(int i=0;i<fuegos.Length;i++) if(fuegos[i]) fuegos[i].SetActive(noche);
 }
 public Color colorAmbiente;
}
