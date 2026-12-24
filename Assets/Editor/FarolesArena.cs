using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
public static class FarolesArena {
 [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Crear;}
 [MenuItem("Tools/Arena/Cambiar dia y noche")]
 static void Cambio(){
   var n=Object.FindFirstObjectByType<NocheArena>();
   if(!n)return;
   n.noche=!n.noche;n.Aplicar();EditorUtility.SetDirty(n);
   EditorSceneManager.MarkSceneDirty(n.gameObject.scene);SceneView.RepaintAll();
 }
 static Transform Pieza(Transform p,Material m,string nombre,Vector3 pos,Vector3 escala,PrimitiveType tipo=PrimitiveType.Cube){
   var o=GameObject.CreatePrimitive(tipo);
   Object.DestroyImmediate(o.GetComponent<Collider>());
   o.name=nombre;o.transform.SetParent(p,false);o.transform.localPosition=pos;o.transform.localScale=escala;
   o.GetComponent<Renderer>().sharedMaterial=m;return o.transform;
 }
 const string dir="Assets/PatioEntrada/";
 static Material Fuego(string id,Color color){
   var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.SetColor("_BaseColor",color);
   AssetDatabase.CreateAsset(m,dir+id+".mat");return m;
 }
 [MenuItem("Tools/Arena/Crear antorchas")]
 static void Crear(){
   var s=SceneManager.GetActiveScene();
   var arena=GameObject.Find("Arena romana");var sun=GameObject.Find("Directional Light");
   if(EditorApplication.isPlayingOrWillChangePlaymode || !arena || !sun || !Camera.main || s.isDirty || s.path!="Assets/Scenes/SampleScene.unity" || Object.FindFirstObjectByType<NocheArena>())return;
   var hierro=AssetDatabase.LoadAssetAtPath<Material>(dir+"Hierro.mat");
   var bronce=AssetDatabase.LoadAssetAtPath<Material>(dir+"Bronce.mat");
   var naranja=Fuego("Ascua",new Color(4,.19f,.008f));
   var oro=Fuego("Lumbre",new Color(5,2,.15f));
   var mesh=new Mesh();
   var v=new Vector3[41];var tri=new System.Collections.Generic.List<int>();
   for(int j=0;j<5;j++)for(int k=0;k<8;k++){
     float a=k*PI/4,r=new float[]{.08f,.135f,.1f,.056f,.026f}[j];
     int i=j*8+k,b=j*8+(k+1)%8;
     v[i]=new Vector3(Cos(a)*r+.032f*Sin(j*1.85f),j*.105f,Sin(a)*r);
     if(j<4)tri.AddRange(new[]{i,i+8,b,b,i+8,b+8});else tri.AddRange(new[]{i,40,b});
   }
   v[40]=new Vector3(.078f,.55f,0);mesh.vertices=v;mesh.triangles=tri.ToArray();mesh.RecalculateNormals();
   AssetDatabase.CreateAsset(mesh,dir+"Llama.asset");
   var grupo=new GameObject("Iluminacion de la arena");grupo.transform.SetParent(arena.transform);
   var n=grupo.AddComponent<NocheArena>();n.luna=sun.GetComponent<Light>();n.vista=Camera.main;
   n.sol=n.luna.color;n.intensidad=n.luna.intensity;n.fondo=n.vista.clearFlags;n.cielo=n.vista.backgroundColor;
   n.ambiente=RenderSettings.ambientIntensity;n.reflejo=RenderSettings.reflectionIntensity;n.modo=RenderSettings.ambientMode;n.colorAmbiente=RenderSettings.ambientLight;
   n.fuegos=new GameObject[6];n.luces=new Light[6];
   for(int i=0;i<6;i++){
     var t=new GameObject("Antorcha "+(i+1)).transform;t.SetParent(grupo.transform);
     t.rotation=Quaternion.Euler(0,60*i,0);t.position=t.rotation*new Vector3(0,1.45f,-6.68f);
     Pieza(t,hierro,"Placa",Vector3.zero,new Vector3(.27f,.48f,.08f));
     Pieza(t,bronce,"Soporte",new Vector3(0,0,.21f),new Vector3(.075f,.076f,.51f));
     Pieza(t,hierro,"Mango",new Vector3(0,.08f,.41f),new Vector3(.096f,.32f,.096f),PrimitiveType.Cylinder);
     for(int j=0;j<4;j++)Pieza(t,j==3?bronce:hierro,"Brasero",new Vector3(0,.29f+j*.042f,.41f),new Vector3(.19f+j*.055f,.024f,.19f+j*.055f),PrimitiveType.Cylinder);
     var f=n.fuegos[i]=new GameObject("Fuego nocturno");f.transform.SetParent(t,false);f.transform.localPosition=new Vector3(0,.422f,.41f);
     for(int j=-1;j<=1;j++){
       var l=Pieza(f.transform,j==0?naranja:oro,"Lengua de fuego",new Vector3(j*.07f,0,j==0?0:.068f),j==0?Vector3.one:Vector3.one*.59f);
       l.GetComponent<MeshFilter>().sharedMesh=mesh;l.localRotation=Quaternion.Euler(0,i*47,-j*14);
       l.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
     }
     var luz=new GameObject("Luz calida");luz.transform.SetParent(f.transform,false);luz.transform.localPosition=new Vector3(0,.21f,.14f);
     var li=n.luces[i]=luz.AddComponent<Light>();li.type=LightType.Point;li.color=new Color(1,.53f,.19f);li.range=5.6f;li.intensity=8.5f;
   }
   n.Aplicar();EditorUtility.SetDirty(n);EditorUtility.SetDirty(n.luna);EditorUtility.SetDirty(n.vista);
   EditorSceneManager.MarkSceneDirty(s);AssetDatabase.SaveAssets();
   if(EditorSceneManager.SaveScene(s))Debug.Log("Arena nocturna guardada");
 }
}
