using UnityEngine;

public static class ColArquitectura
{
    static readonly Color piedra = new Color(.57f, .52f, .43f);
    static readonly Color clara = new Color(.72f, .66f, .54f);
    static readonly Color oro = new Color(.82f, .59f, .19f);

    static Vector3 Punto(float radio, float angulo, float y)
    {
        float a = angulo * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(a) * radio, y, Mathf.Cos(a) * radio);
    }

    static void Caja(ColMesh m, Vector3 p, Vector3 s, float ang, Color c)
    {
        m.Box(p, s, Quaternion.Euler(0, ang, 0), c);
    }

    public static void Crear(Transform root)
    {
        for (int sector = 0; sector < 12; sector++)
        {
            var go = new GameObject("Sector " + sector);
            go.transform.SetParent(root, false);
            go.transform.localRotation = Quaternion.Euler(0, sector * 30f, 0);
            var m = new ColMesh();

            for (int fila = 0; fila < 6; fila++)
            {
                float y = 2.58f + fila * .50f;
                float r = 8.2f + fila * .9f;
                for (int i = 0; i < 10; i++)
                {
                    float a0 = -13f + i * 2.6f, a1 = a0 + 2.6f;
                    Vector3 pi = Punto(r - .45f, a0, y + .38f);
                    Vector3 po = Punto(r + .42f, a0, y + .38f);
                    Vector3 qi = Punto(r - .45f, a1, y + .38f);
                    Vector3 qo = Punto(r + .42f, a1, y + .38f);
                    Color c = ((fila + i) % 4 == 0) ? clara : piedra;
                    m.Quad(pi, po, qo, qi, c);
                    m.Quad(Punto(r - .45f, a0, y - .15f), pi, qi, Punto(r - .45f, a1, y - .15f), piedra);
                    m.Quad(po, Punto(r + .42f, a0, y), Punto(r + .42f, a1, y), qo, piedra);
                }

                float backR = r + .34f;
                for (int i = 0; i < 10; i++)
                {
                    float a0 = -13f + i * 2.6f, a1 = a0 + 2.6f;
                    m.Quad(Punto(backR, a0, y + .38f), Punto(backR, a1, y + .38f),
                        Punto(backR, a1, y + .72f), Punto(backR, a0, y + .72f), clara);
                }

                foreach (float a in new[] { -14f, 14f })
                    Caja(m, Punto(r, a, y + .25f), new Vector3(r*.035f, .5f, .92f), a, piedra);
            }

            const int arcos=4;
            for(int j=0;j<arcos;j++){
                float ang=-15f+(j+.5f)*30f/arcos;
                var q=Quaternion.Euler(0,ang,0);
                var origen=Punto(13.42f,ang,6.65f);
                Vector3 V(float x,float y){return origen+q*new Vector3(x,y,0);}
                m.Box(V(-.877f,-.96f),new Vector3(.34f,2f,.54f),q,clara);
                m.Box(V(-.877f,-.04f),new Vector3(.44f,.14f,.64f),q,oro);
                for(int k=0;k<11;k++){
                    float t=(k+.5f)*Mathf.PI/11;
                    var giro=q*Quaternion.Euler(0,0,t*Mathf.Rad2Deg-90);
                    m.Box(V(.862f*Mathf.Cos(t),.862f*Mathf.Sin(t)),new Vector3(.252f,.23f,.54f),giro,k==5?clara:piedra);
                }
                m.Box(V(0,1.1f),new Vector3(1.8f,.19f,.64f),q,clara);
                m.Box(V(0,-1.36f),new Vector3(1.8f,.46f,.6f),q,piedra);
            }
            Color banderola = sector % 2 == 0 ? new Color(.65f, .12f, .09f) : new Color(.12f, .22f, .5f);
            m.Cylinder(Punto(14.1f, 0, 8.05f), new Vector3(.07f, 2.2f, .07f), Quaternion.identity, oro);
            m.Quad(new Vector3(-.62f, 8.15f, 14.08f), new Vector3(.62f, 8.15f, 14.08f),
                new Vector3(.48f, 7.35f, 14.08f), new Vector3(-.42f, 7.35f, 14.08f), banderola);

            if (sector == 0) CrearPalco(m,go.transform);
            m.Bake(go.transform, "Piedra y arquitectura");
        }
    }

    static void CrearPalco(ColMesh m,Transform sector)
    {
        Caja(m, new Vector3(0, 2.72f, 7.15f), new Vector3(3.2f, .28f, 2.3f), 0, oro);
        Caja(m, new Vector3(0, 3.25f, 6.55f), new Vector3(1.45f, 1.0f, .35f), 0, new Color(.48f, .12f, .08f));
        Caja(m, new Vector3(0, 3.62f, 6.78f), new Vector3(1.5f, .18f, .72f), 0, oro);

        foreach (float x in new[] { -1.18f, 1.18f })
        foreach (float z in new[] { 6.45f, 7.95f })
            m.Cylinder(new Vector3(x, 4.15f, z), new Vector3(.22f, 2.7f, .22f), Quaternion.identity, clara);
        Caja(m, new Vector3(0, 5.55f, 7.2f), new Vector3(2.9f, .22f, 2.0f), 0, new Color(.48f,.06f,.11f));

        var emperador=new ColMesh();
        ColPublico.ConstruirPersona(emperador,3,true);
        for(int i=0;i<12;i++){
            float a=i*Mathf.PI/6;
            emperador.Ball(new Vector3(.165f*Mathf.Cos(a),1.87f,.155f*Mathf.Sin(a)),new Vector3(.10f,.055f,.07f),Quaternion.identity,oro);
        }
        var cuerpo=emperador.Bake(sector,"Emperador con laureles").transform;
        cuerpo.localPosition=new Vector3(0,3.21f,7.36f);
        cuerpo.localRotation=Quaternion.Euler(0,180,0);
        Caja(m,new Vector3(0,3.52f,7.4f),new Vector3(.97f,.3f,.68f),0,oro);
        Caja(m,new Vector3(0,4.03f,7.73f),new Vector3(1f,1.25f,.13f),0,oro);
    }
}
