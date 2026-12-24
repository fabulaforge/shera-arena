using UnityEngine;

// Capa visual de espera sobre el avatar humanoide. Se evalúa antes del agarre.
internal sealed class PosturaVisualShera
{
    readonly Transform caderas, espalda, pecho, cuello;
    readonly Transform[] muslo = new Transform[2], pierna = new Transform[2], pie = new Transform[2];
    readonly Transform[] huesos = new Transform[12];
    readonly Vector3[] posiciones = new Vector3[12];
    readonly Quaternion[] giros = new Quaternion[12];
    bool aplicada;
    float reloj, peso;

    public PosturaVisualShera(Animator anim)
    {
        caderas=anim.GetBoneTransform(HumanBodyBones.Hips);
        espalda=anim.GetBoneTransform(HumanBodyBones.Spine);
        pecho=anim.GetBoneTransform(HumanBodyBones.Chest);
        cuello=anim.GetBoneTransform(HumanBodyBones.Neck);
        for(int i=0;i<2;i++)
        {
            muslo[i]=anim.GetBoneTransform(i==0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            pierna[i]=anim.GetBoneTransform(i==0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            pie[i]=anim.GetBoneTransform(i==0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
        }
        huesos[0]=caderas; huesos[1]=pecho; huesos[2]=cuello; huesos[9]=espalda;
        huesos[10]=anim.GetBoneTransform(HumanBodyBones.LeftShoulder);
        huesos[11]=anim.GetBoneTransform(HumanBodyBones.RightShoulder);
        for(int i=0;i<2;i++) { huesos[3+i*3]=muslo[i]; huesos[4+i*3]=pierna[i]; huesos[5+i*3]=pie[i]; }
    }

    // Restaurar antes de que el Animator evalúe el siguiente fotograma.
    public void Restaurar()
    {
        if(!aplicada) return;
        for(int i=0;i<huesos.Length;i++)
            if(huesos[i]) huesos[i].SetLocalPositionAndRotation(posiciones[i],giros[i]);
        aplicada=false;
    }

    public void Aplicar(Transform raiz, bool enEspera, float dt, float progreso, int variante, bool pesado = false)
    {
        if(!caderas || !pecho || !muslo[0] || !muslo[1] || !pierna[0] || !pierna[1] || !pie[0] || !pie[1]) return;
        reloj+=dt;
        peso=Mathf.MoveTowards(peso,enEspera ? 1f : 0f,dt*5f);
        float pulso=Mathf.Sin(Mathf.PI*Mathf.Clamp01(progreso));
        if(peso<=0 && pulso<.001f) return;
        for(int i=0;i<huesos.Length;i++)
            if(huesos[i]) { posiciones[i]=huesos[i].localPosition; giros[i]=huesos[i].localRotation; }
        aplicada=true;
        Vector3 p0=pie[0].position, p1=pie[1].position;
        Quaternion r0=pie[0].rotation, r1=pie[1].rotation;
        Vector3 k0=pierna[0].position, k1=pierna[1].position;
        float aire=Mathf.Sin(reloj*2.1f), balance=Mathf.Sin(reloj*1.15f);
        float lado=variante==1 ? -1f : variante==2 ? 1f : 0f;
        float giro=lado*pulso*Mathf.Cos(Mathf.PI*progreso);
        caderas.position+=peso*(Vector3.down*(.038f+.003f*aire)+raiz.right*(.005f*balance))
            +Vector3.down*((.014f+(pesado ? .105f : 0f))*pulso);
        caderas.rotation=Quaternion.AngleAxis(-peso*4f,raiz.right)*Quaternion.AngleAxis(7f*giro,Vector3.up)*caderas.rotation;
        if(espalda) espalda.rotation=Quaternion.AngleAxis(-peso*(3.2f+.3f*aire),raiz.right)*espalda.rotation;
        pecho.rotation=Quaternion.AngleAxis(-peso*(4.6f+.8f*aire)+(pesado ? -32f : 4f)*pulso,raiz.right)
            *Quaternion.AngleAxis(10f*giro,Vector3.up)*pecho.rotation;
        if(cuello) cuello.rotation=Quaternion.AngleAxis(-peso*(1.3f+.2f*aire),raiz.right)*cuello.rotation;
        if(huesos[10]) huesos[10].rotation=Quaternion.AngleAxis(-peso*2.5f,raiz.right)*huesos[10].rotation;
        if(huesos[11]) huesos[11].rotation=Quaternion.AngleAxis(-peso*2.5f,raiz.right)*huesos[11].rotation;
        Resolver(muslo[0],pierna[0],pie[0],p0,r0,k0);
        Resolver(muslo[1],pierna[1],pie[1],p1,r1,k1);
    }

    static void Resolver(Transform a,Transform b,Transform c,Vector3 destino,Quaternion giro,Vector3 rodilla)
    {
        float l1=Vector3.Distance(a.position,b.position), l2=Vector3.Distance(b.position,c.position);
        Vector3 delta=destino-a.position;
        if(l1<.001f || l2<.001f || delta.sqrMagnitude<.000001f) return;
        float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(l1-l2)+.0001f,l1+l2-.0001f);
        Vector3 eje=delta.normalized;
        Vector3 polo=Vector3.ProjectOnPlane(rodilla-a.position,eje).normalized;
        if(polo.sqrMagnitude<.01f) polo=Vector3.ProjectOnPlane(b.position-a.position,eje).normalized;
        float x=(l1*l1+d*d-l2*l2)/(2*d);
        Vector3 meta=a.position+eje*x+polo*Mathf.Sqrt(Mathf.Max(0,l1*l1-x*x));
        a.rotation=Quaternion.FromToRotation(b.position-a.position,meta-a.position)*a.rotation;
        b.rotation=Quaternion.FromToRotation(c.position-b.position,a.position+eje*d-b.position)*b.rotation;
        c.rotation=giro;
    }
}
