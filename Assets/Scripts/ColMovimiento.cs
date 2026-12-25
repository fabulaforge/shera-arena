using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public sealed class ColMovimiento : MonoBehaviour
{
    struct Gesto { public Transform cuerpo; public Quaternion baseRot; public float fase, velocidad, amplitud; }
    readonly List<Gesto> gestos = new List<Gesto>();
    static ColMovimiento activo;
    readonly List<Mesh> meshes = new List<Mesh>();
    internal static Material pintura;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegistrarEscena() { SceneManager.sceneLoaded -= Montar; SceneManager.sceneLoaded += Montar; }
    static void Montar(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "SampleScene") return;
        var arena = GameObject.Find("Arena romana");
        if (!arena || arena.transform.Find("Coliseo")) return;
        var shader = Resources.Load<Shader>("ColiseoColor"); if (!shader) { Debug.LogError("Falta ColiseoColor"); return; }
        var root = new GameObject("Coliseo");
        root.transform.SetParent(arena.transform,false);
        activo = root.AddComponent<ColMovimiento>();
        pintura = new Material(shader) {enableInstancing=true};
        ColArquitectura.Crear(root.transform);
        ColPublico.Crear(root.transform);
        Debug.Log($"Coliseo preparado con {activo.gestos.Count} espectadores.");
    }
    internal static void Guardar(Mesh mesh) { activo.meshes.Add(mesh); }
    public static void Registrar(Transform persona,int variante,float fase)
    {
        activo.gestos.Add(new Gesto {cuerpo=persona,baseRot=persona.localRotation,fase=fase,velocidad=.72f+.053f*(variante%12),amplitud=1f+.18f*(variante%8)});
    }
    void LateUpdate()
    {
        float t=Time.time;
        foreach(var g in gestos) {
            float f=t*g.velocidad+g.fase;
            g.cuerpo.localRotation=g.baseRot*Quaternion.Euler(Mathf.Sin(f)*g.amplitud,Mathf.Sin(.67f*f+g.fase)*1.3f,Mathf.Cos(.83f*f)*.85f);
        }
    }
    void OnDestroy(){foreach(var mesh in meshes) Destroy(mesh); if(activo==this){Destroy(pintura);activo=null;}}
}
public sealed class ColMesh
{
    readonly List<Vector3> verts=new List<Vector3>();
    readonly List<Color> colors=new List<Color>();
    readonly List<int> tris=new List<int>();
    void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color) {
        int i=verts.Count;
        verts.Add(a);verts.Add(b);verts.Add(c);verts.Add(d);
        for(int k=0;k<4;k++)colors.Add(color);
        tris.Add(i);tris.Add(i+1);tris.Add(i+2);tris.Add(i);tris.Add(i+2);tris.Add(i+3);
    }
    public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color){Face(a,b,c,d,color);}
    public void Box(Vector3 center, Vector3 size,Quaternion rot,Color color){
        Vector3 x=rot*Vector3.right*size.x*.5f,y=rot*Vector3.up*size.y*.5f,z=rot*Vector3.forward*size.z*.5f;
        void Side(Vector3 n,Vector3 u,Vector3 v){Vector3 p=center+n;Face(p-u-v,p+u-v,p+u+v,p-u+v,color);}
        Side(x,y,z);Side(-x,z,y);Side(y,z,x);Side(-y,x,z);Side(z,x,y);Side(-z,y,x);
    }
    public void Ball(Vector3 center,Vector3 size,Quaternion rot,Color color){Round(center,size,rot,color,true);}
    public void Cylinder(Vector3 center,Vector3 size,Quaternion rot,Color color){Round(center,size,rot,color,false);}
    void Round(Vector3 center,Vector3 size,Quaternion rot,Color color,bool ball){
        int rows=ball?4:1, sides=ball?8:10;
        Vector3 Point(int row,int side){
            float lat=Mathf.PI*(row/(float)rows-.5f),lon=side*2*Mathf.PI/sides;
            float r=ball?Mathf.Cos(lat):1f;
            return center+rot*Vector3.Scale(size*.5f,new Vector3(r*Mathf.Cos(lon),Mathf.Sin(lat),r*Mathf.Sin(lon)));
        }
        for(int j=0;j<rows;j++)for(int i=0;i<sides;i++){
            var a=Point(j,i);var b=Point(j+1,i);var c=Point(j+1,i+1);var d=Point(j,i+1);
            Face(a,b,c,d,color);
            if(!ball){var h=rot*Vector3.up*(size.y*.5f);Face(center+h,c,b,center+h,color);Face(center-h,a,d,center-h,color);}
        }
    }
    public GameObject Bake(Transform parent,string name){
        var mesh=new Mesh{name=name,indexFormat=verts.Count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
        mesh.SetVertices(verts);mesh.SetColors(colors);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        ColMovimiento.Guardar(mesh);
        var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=ColMovimiento.pintura;return go;
    }
}


