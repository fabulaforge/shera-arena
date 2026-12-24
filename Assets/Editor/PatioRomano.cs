using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public static class PatioRomano {
 const string folder="Assets/PatioEntrada";
 const float R=7f;
 static System.Random rng;
 static float Pick(float a,float b)=>a+(b-a)*(float)rng.NextDouble();
 static Vector3 P(float r,float a,float y)=>new Vector3(r*Cos(a),y,r*Sin(a));
 static List<Vector3> v;
 static List<int>[] faces;
 static Material[] mats;
 static GameObject root;

 [InitializeOnLoadMethod] static void Schedule(){
   if(!AssetDatabase.IsValidFolder(folder)) EditorApplication.delayCall+=Build;
 }
 [MenuItem("Tools/Crear patio romano")]
 static void Build(){
   var scene=SceneManager.GetActiveScene();
   if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!="Assets/Scenes/SampleScene.unity" || scene.isDirty || AssetDatabase.IsValidFolder(folder)) return;
   var shader=Shader.Find("Universal Render Pipeline/Lit");
   if(!shader)return;
   var old=GameObject.Find("Arena romana"); if(!old)return; AssetDatabase.CreateFolder("Assets","PatioEntrada");
   rng=new System.Random(47);
   root=new GameObject("Arena romana");
   mats=new Material[9];
   for(int i=0;i<mats.Length;i++){
     float c=i==8?.24f:.49f+i*.031f;
     var m=new Material(shader);
     m.SetColor("_BaseColor",new Color(c,c*.954f,c*.87f));
     m.SetFloat("_Smoothness",.12f);
     AssetDatabase.CreateAsset(m,folder+"/Caliza"+i+".mat");
     mats[i]=m;
   }
   Begin();
   Stone(.001f,.51f,0,2*PI,-.18f,0,4,32);
   for(int j=0;j<13;j++){
     float r=.53f+j*(R-.53f)/13;
     Ring(r,.53f+(j+1)*(R-.53f)/13,-.16f,0,j%4==0?.63f:.91f,false);
   }
   Finish("Adoquinado");
   Begin();
   for(int j=0;j<6;j++){
     float d=j==0?.13f:j==5?.11f:0;
     Ring(R-d,R+.68f+d,j*.43f,(j+1)*.43f,j==5?.89f:1.22f,true);
   }
   for(int j=0;j<12;j++){
     if(j==3)continue; float a=j*PI/6;
     for(int k=0;k<6;k++)Stone(R-.30f,R+.72f,a-.055f,a+.055f,k*.43f,k*.43f+.418f,4+k%3,2);
     Stone(R-.38f,R+.8f,a-.065f,a+.065f,2.58f,2.78f,6,3);
   }
   Finish("Muro perimetral");
   var bed=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
   bed.name="Base de mortero";
   bed.transform.SetParent(root.transform);
   bed.transform.localScale=new Vector3(14.5f,.15f,14.5f);
   bed.transform.position=Vector3.down*.166f;
   bed.GetComponent<Renderer>().sharedMaterial=Paint("Tierra",new Color(.41f,.29f,.18f));
   Object.DestroyImmediate(bed.GetComponent<CapsuleCollider>());
   var floor=root.AddComponent<BoxCollider>();
   floor.size=new Vector3(15,.3f,15); floor.center=Vector3.down*.15f;
   for(int i=0;i<48;i++){
     if(i>=11 && i<=13)continue; float a=i*PI/24;
     var o=new GameObject("Limite "+i);
     o.transform.SetParent(root.transform);
     o.transform.position=P(R+.25f,a,1.3f);
     o.transform.rotation=Quaternion.Euler(0,-a*Rad2Deg,0);
     o.AddComponent<BoxCollider>().size=new Vector3(.8f,2.7f,1.05f);
   }
   Details(); Object.DestroyImmediate(old); var cam=Camera.main;
   if(cam){ cam.transform.position=new Vector3(0,4.5f,-6.1f); cam.transform.LookAt(Vector3.up*.55f); cam.fieldOfView=65; }
   EditorSceneManager.MarkSceneDirty(scene);
   AssetDatabase.SaveAssets();
   if(EditorSceneManager.SaveScene(scene)) Debug.Log("Patio romano guardado: "+v.Count);
   if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(Vector3.zero,Quaternion.Euler(42,24,0),10);
 }

 static Material Paint(string name,Color c,float metal=0){
   var m=new Material(mats[0]);m.SetColor("_BaseColor",c);m.SetFloat("_Metallic",metal);
   AssetDatabase.CreateAsset(m,folder+"/"+name+".mat");return m;
 }
 static GameObject Part(Transform t,string name,Material m,float x,float y,float z,float w,float h,float d,bool round=false,bool solid=false){
   var o=GameObject.CreatePrimitive(round?PrimitiveType.Sphere:PrimitiveType.Cube);
   o.name=name;o.transform.SetParent(t,false);o.transform.localPosition=new Vector3(x,y,z);
   o.transform.localScale=new Vector3(w,h,d);o.GetComponent<Renderer>().sharedMaterial=m;
   if(!solid)Object.DestroyImmediate(o.GetComponent<Collider>());return o;
 }
 static void Details(){
   var iron=Paint("Hierro",new Color(.19f,.22f,.26f),.52f);
   var brass=Paint("Bronce",new Color(.76f,.46f,.19f),.48f);
   var clay=Paint("Arcilla",new Color(.79f,.52f,.31f));
   var g=new GameObject("Rastrillo cerrado").transform;g.SetParent(root.transform);g.position=new Vector3(0,0,7.24f);
   var box=g.gameObject.AddComponent<BoxCollider>();box.center=Vector3.up*1.33f;box.size=new Vector3(2.56f,2.66f,.15f);
   var tip=new Mesh();
   tip.vertices=new[]{Vector3.zero,new Vector3(-.069f,.24f,-.064f),new Vector3(.069f,.24f,-.064f),new Vector3(.069f,.24f,.064f),new Vector3(-.069f,.24f,.064f)};
   tip.triangles=new[]{0,1,2,0,2,3,0,3,4,0,4,1,1,4,3,1,3,2};tip.RecalculateNormals();
   AssetDatabase.CreateAsset(tip,folder+"/Punta.asset");
   for(int j=0;j<7;j++){
     float y=.35f+j*.375f;
     Part(g,"Travesano",iron,0,y,-.044f,2.61f,.079f,.06f);
     for(int i=0;i<10;i++){
       float x=(i-4.5f)*.27f;
       Part(g,"Remache",brass,x,y,-.08f,.063f,.063f,.042f,true);
       if(j!=0)continue;
       Part(g,"Barrote",iron,x,1.42f,0,.093f,2.4f,.105f);
       var p=Part(g,"Punta",iron,x,0,0,1,1,1);p.GetComponent<MeshFilter>().sharedMesh=tip;
     }
   }
   foreach(int sign in new[]{-1,1}){
     for(int k=0;k<7;k++)Part(root.transform,"Jamba",mats[3+k%4],sign*1.54f,.21f+k*.42f,7.16f,.49f,.411f,1.1f,false,true);
     Part(root.transform,"Guia",iron,sign*1.29f,1.31f,7.24f,.09f,2.62f,.23f,false,true);
   }
   Part(root.transform,"Dintel",mats[6],0,2.82f,7.16f,3.74f,.38f,1.2f,false,true);
   Part(root.transform,"Umbral",mats[2],0,-.11f,8.33f,2.64f,.21f,2.68f,false,true);
   var b=new GameObject("Maniqui 1.40 m").transform;b.SetParent(root.transform);b.position=Vector3.left;
   Part(b,"Cabeza",clay,0,1.29f,0,.176f,.22f,.194f,true);
   Part(b,"Cuello",clay,0,1.17f,0,.11f,.145f,.11f,true);
   Part(b,"Torso",clay,0,.975f,0,.355f,.386f,.218f,true);
   Part(b,"Cintura",clay,0,.81f,0,.252f,.23f,.18f,true);
   Part(b,"Pelvis",clay,0,.715f,0,.306f,.2f,.206f,true);
   foreach(int i in new[]{-1,1}){
     Part(b,"Muslo",clay,i*.092f,.535f,0,.148f,.39f,.16f,true);
     Part(b,"Rodilla",clay,i*.10f,.36f,0,.112f,.116f,.119f,true);
     Part(b,"Pierna",clay,i*.11f,.214f,0,.114f,.329f,.126f,true);
     Part(b,"Pie",clay,i*.115f,.052f,-.047f,.127f,.104f,.226f,true);
     Part(b,"Hombro",clay,i*.167f,1.077f,0,.131f,.14f,.15f,true);
     Part(b,"Brazo",clay,i*.199f,.975f,0,.102f,.268f,.11f,true).transform.localRotation=Quaternion.Euler(0,0,i*12);
     Part(b,"Codo",clay,i*.221f,.856f,0,.085f,.088f,.088f,true);
     Part(b,"Antebrazo",clay,i*.225f,.761f,-.024f,.087f,.221f,.09f,true).transform.localRotation=Quaternion.Euler(12,0,0);
     Part(b,"Mano",clay,i*.225f,.623f,-.05f,.073f,.138f,.091f,true);
   }
   b.localRotation=Quaternion.Euler(0,-22,0);
 }
 static void Begin(){   v=new List<Vector3>(); faces=new List<int>[9];
   for(int i=0;i<9;i++)faces[i]=new List<int>();
 }
 static void Finish(string title){
   var mesh=new Mesh{name=title,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
   mesh.SetVertices(v);mesh.subMeshCount=9;
   for(int i=0;i<9;i++)mesh.SetTriangles(faces[i],i);
   mesh.RecalculateNormals();mesh.RecalculateBounds();
   AssetDatabase.CreateAsset(mesh,folder+"/"+title+".asset");
   var go=new GameObject(title);go.transform.SetParent(root.transform);
   go.AddComponent<MeshFilter>().sharedMesh=mesh;
   go.AddComponent<MeshRenderer>().sharedMaterials=mats;
 }
 static void Ring(float inner,float outer,float bottom,float top,float length,bool wall){
   float r=(inner+outer)/2;
   int n=RoundToInt(2*PI*r/length);
   float step=(wall?2*PI-PI/8:2*PI)/n,start=wall?PI/2+PI/16:Pick(0,step),a=start;
   for(int i=1;i<=n;i++){
     float end=start+step*(i==n?i:i+Pick(-.13f,.13f));
     Stone(inner+(wall?Pick(-.028f,.028f):Pick(.018f,.036f)),outer-(wall?.006f:Pick(.018f,.035f)),a+(wall?.006f:Pick(.016f,.036f))/r,end-(wall?.006f:Pick(.016f,.036f))/r,bottom,top+Pick(-.008f,.005f),rng.Next(0,8),3);
     a=end;
   }
 }
 static void Tri(Vector3 a,Vector3 b,Vector3 c,int m){
   var f=faces[m];f.Add(v.Count);v.Add(a);f.Add(v.Count);v.Add(b);f.Add(v.Count);v.Add(c);
 }
 static void Stone(float ri,float ro,float a,float b,float y,float h,int color,int n){
   var pts=new List<Vector3>();
   for(int j=0;j<=n;j++)pts.Add(P(ri,Lerp(a,b,j/(float)n),h));
   for(int j=n;j>=0;j--)pts.Add(P(ro,Lerp(a,b,j/(float)n),h));
   var mid=P((ri+ro)/2,(a+b)/2,h);
   if(n==32)mid=Vector3.up*h;
   var lip=new Vector3[pts.Count];
   for(int i=0;i<pts.Count;i++){
     lip[i]=Vector3.Lerp(pts[i],mid,Pick(.046f,.105f))+Vector3.up*Pick(-.005f,.005f);
     pts[i]+=Vector3.down*Pick(.019f,.043f);
   }
   for(int i=0;i<pts.Count;i++){
     int j=(i+1)%pts.Count;
     var p=pts[i];var q=pts[j];var u=lip[i];var w=lip[j];
     var l=new Vector3(p.x,y,p.z);var t=new Vector3(q.x,y,q.z);
     Tri(mid,u,w,color);Tri(u,p,q,color);Tri(u,q,w,color);
     Tri(p,l,t,color);Tri(p,t,q,color);
   }
 }
}


