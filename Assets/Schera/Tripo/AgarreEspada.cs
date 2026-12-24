using UnityEngine;

// El Animator genera la pose base. Los últimos ajustes se hacen antes del barrido de la hoja.
[DefaultExecutionOrder(-90)]
[RequireComponent(typeof(CorteSchera))]
public sealed class AgarreEspada : MonoBehaviour
{
    CorteSchera ataque;
    Transform brazo, antebrazo, mano, mango;
    public Transform palmaIzquierda;
    Transform brazoI, codoI, manoI;
    public const float Separacion = .071f;
    Transform[] dedos;
    Quaternion[] cerrados;
    float carrera;
    float inclinacion = 1f;
    PosturaVisualShera postura;
    void Update() => postura?.Restaurar();
    void OnDisable() => postura?.Restaurar();
    void OnEnable()
    {
        ataque = GetComponent<CorteSchera>();
        var a = ataque.modelo;
        if (!a || !a.isHuman || !ataque.empunadura) { enabled = false; return; }
        brazo = a.GetBoneTransform(HumanBodyBones.RightUpperArm);
        antebrazo = a.GetBoneTransform(HumanBodyBones.RightLowerArm);
        mano = a.GetBoneTransform(HumanBodyBones.RightHand);
        mango = ataque.empunadura;
        brazoI = a.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        codoI = a.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        manoI = a.GetBoneTransform(HumanBodyBones.LeftHand);
        cerrados=null;
        carrera=0;
        postura=new PosturaVisualShera(a);
    }

    // Capturar el cierre una vez. La pose humana completa nunca sustituye la animación.
    void CapturarDedos(Animator anim)
    {
        var todos=anim.GetComponentsInChildren<Transform>();
        var posiciones=System.Array.ConvertAll(todos,b=>b.localPosition);
        var giros=System.Array.ConvertAll(todos,b=>b.localRotation);
        dedos=System.Array.FindAll(todos,b=>b!=mano && b!=manoI &&
            (b.IsChildOf(mano)||b.IsChildOf(manoI)) && b!=mango && b!=palmaIzquierda &&
            !b.IsChildOf(mango) && !b.IsChildOf(palmaIzquierda));
        using(var handler=new HumanPoseHandler(anim.avatar,anim.transform))
        {
            var pose=new HumanPose();
            handler.GetHumanPose(ref pose);
            var nombres=HumanTrait.MuscleName;
            for(int i=0;i<nombres.Length;i++)
            {
                string n=nombres[i];
                if(!(n.Contains("Index")||n.Contains("Middle")||n.Contains("Ring")||
                     n.Contains("Little")||n.Contains("Thumb")))continue;
                pose.muscles[i]=n.Contains("Spread") ? 0f : n.Contains("Thumb") ? -.32f :
                    n.Contains("1 Stretched") ? -.5f : n.Contains("2 Stretched") ? -.74f : -.48f;
            }
            handler.SetHumanPose(ref pose);
            cerrados=System.Array.ConvertAll(dedos,b=>b.localRotation);
            for(int i=0;i<todos.Length;i++)todos[i].SetLocalPositionAndRotation(posiciones[i],giros[i]);
        }
    }

    void LateUpdate()
    {
        var anim=ataque.modelo;
        if(!anim || !anim.isInitialized || !palmaIzquierda) return;
        if(cerrados==null) CapturarDedos(anim);
        for(int i=0;i<dedos.Length;i++) dedos[i].localRotation=cerrados[i];

        var state=anim.GetCurrentAnimatorStateInfo(0);
        postura?.Aplicar(transform,!ataque.Atacando && !state.IsName("Correr"),
                         Time.deltaTime,ataque.Progreso,ataque.Paso,ataque.Pesado);
        carrera=Mathf.MoveTowards(carrera,state.IsName("Correr") ? 1f : 0f,Time.deltaTime*6f);
        float t=ataque.Progreso;
        float pesado=ataque.Pesado ? 1f : 0f;
        bool ascendente=ataque.CorteAscendente;
        float destino=ataque.CorteAscendente ? -1f : 1f;
        inclinacion=Mathf.MoveTowards(inclinacion,destino,Time.deltaTime*8);
        float alzar=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.35f,t));
        float bajar=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.70f,t));
        float volver=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.70f,1,t));
        // El personaje de la arena mira hacia -Z local. El pecho define la guardia.
        var arriba=Vector3.up;
        var frenteJugador=-transform.forward;
        var frentePecho=Vector3.Cross(brazo.position-brazoI.position,arriba).normalized;
        var delante=Vector3.RotateTowards(frenteJugador,frentePecho,12f*Mathf.Deg2Rad*(1-alzar+volver),0);
        var lado=Vector3.Cross(arriba,delante).normalized;
        var centro=(brazo.position+brazoI.position)*.5f;
        float paso=Mathf.Sin(state.normalizedTime*4*Mathf.PI)*carrera;
        var guardia=centro+delante*(.35f+.01f*paso)+lado*.09f-arriba*(.16f+.012f*paso);
        // Los dos arcos quedan delante del pecho. El bloqueo sube por el lado de salida.
        float defensa=Mathf.SmoothStep(0,1,ataque.PesoBloqueo);
        var bloqueo=centro+delante*.325f+lado*(.064f*inclinacion)-arriba*.045f;
        guardia=Vector3.Lerp(guardia,bloqueo,defensa);
        // Tres trayectorias visuales nuevas en el espacio frontal del avatar.
        float variante=ataque.Paso==1 ? -1f : ataque.Paso==2 ? 1f : 0f;
        float ajusteFrontal=!ataque.Pesado && ataque.Paso==3 ? 1f : 0f;
        var inicio=centro+delante*(.292f-.035f*pesado+.018f*ajusteFrontal)+lado*(variante*(.105f+.035f*pesado))+arriba*(.142f+.09f*pesado+.018f*ajusteFrontal);
        var fin=centro+delante*(.342f+.055f*pesado)-lado*(variante*(.094f+.035f*pesado))-arriba*(.142f+.09f*pesado+.025f*ajusteFrontal);
        var pos=Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(guardia,inicio,alzar),fin,bajar),guardia,volver);
        pos+=delante*(Mathf.Sin(bajar*Mathf.PI)*(.059f+.075f*pesado-.027f*ajusteFrontal));
        var ejeGuardia=Quaternion.AngleAxis(-52f+7f*carrera+paso*2,lado)*delante;
        var ejeBloqueo=(delante*.59f+arriba*.73f+lado*(.48f*inclinacion)).normalized;
        ejeGuardia=Vector3.Slerp(ejeGuardia,ejeBloqueo,defensa);
        // En el frontal, la preparación queda a 6,5 grados de la vertical hacia delante.
        float inclinacionFrontal=6.5f*Mathf.Deg2Rad;
        var alto=ataque.Paso==3
            ? (arriba*Mathf.Cos(inclinacionFrontal)+delante*Mathf.Sin(inclinacionFrontal)).normalized
            : (delante*(.48f-.12f*pesado)+arriba*(.82f+.18f*pesado)+lado*(variante*(.54f+.12f*pesado))).normalized;
        var bajo=(delante*(.78f+.12f*pesado)-arriba*(.43f+.18f*pesado)-lado*(variante*(.56f+.12f*pesado))).normalized;
        var eje=Vector3.Slerp(ejeGuardia,alto,alzar);
        eje=Vector3.Slerp(eje,bajo,bajar);
        eje=Vector3.Slerp(eje,ejeGuardia,volver);
        if (ataque.Pesado)
        {
            var origen = transform.position + delante*.38f + arriba*1.8f;
            if (ContactoFisicoShera.BuscarSuelo(origen, 3f, out var suelo))
            {
                float carga = Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.32f,t));
                float avance = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.70f,t));
                float retorno = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.78f,1,t));
                var manoAlta = centro + arriba*.23f - delante*.045f;
                var manoMedia = centro + delante*.27f + arriba*.12f;
                var ejeAlto = (-delante*.94f + arriba*.34f).normalized;
                var ejeMedio = (delante*.55f + arriba*.84f).normalized;
                var ejePiso = (delante*.12f - arriba*.993f).normalized;
                var manoPiso = suelo.point - ejePiso*.834f - arriba*.004f;
                float primera = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.50f,t));
                float segunda = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.50f,.70f,t));
                pos = Vector3.Lerp(Vector3.Lerp(guardia,manoAlta,carga),manoMedia,primera);
                pos = Vector3.Lerp(pos,manoPiso,segunda);
                pos = Vector3.Lerp(pos,guardia,retorno);
                eje = Vector3.Slerp(ejeGuardia,ejeAlto,carga);
                eje = Vector3.Slerp(eje,ejeMedio,primera);
                eje = Vector3.Slerp(eje,ejePiso,segunda);
                eje = Vector3.Slerp(eje,ejeGuardia,retorno);
            }
        }
        var r=RotarPalma(mango,eje,brazo.position-pos,lado);
        var l=RotarPalma(palmaIzquierda,eje,brazoI.position-pos,-lado);
        Vector3 dr=r*Vector3.Scale(mango.localPosition,mano.lossyScale);
        Vector3 dl=l*Vector3.Scale(palmaIzquierda.localPosition,manoI.lossyScale)+eje*Separacion;
        for(int i=0;i<4;i++){
            pos=Limitar(pos,dr,brazo,antebrazo,mano);
            pos=Limitar(pos,dl,brazoI,codoI,manoI);
        }
        Resolver(brazo,antebrazo,mano,pos-dr,lado*.82f-arriba+delante*.18f,r,1);
        Resolver(brazoI,codoI,manoI,pos-dl,-lado*.82f-arriba+delante*.18f,l,1);
    }

    static Quaternion RotarPalma(Transform punto, Vector3 eje, Vector3 hombro, Vector3 fuera)
    {
        // Gira la muñeca alrededor del mango sin soltarlo.
        var muneca=Quaternion.Inverse(punto.localRotation)*-punto.localPosition;
        var rumbo=Vector3.ProjectOnPlane(hombro+fuera*.12f,eje).normalized;
        var baseRot=Quaternion.LookRotation(rumbo,eje);
        float giro=Mathf.Atan2(muneca.x,muneca.z)*Mathf.Rad2Deg;
        return baseRot*Quaternion.AngleAxis(-giro,Vector3.up)*Quaternion.Inverse(punto.localRotation);
    }

    static Vector3 Limitar(Vector3 pos,Vector3 offset,Transform a,Transform b,Transform c)
    {
        float largo=Vector3.Distance(a.position,b.position)+Vector3.Distance(b.position,c.position);
        return a.position+offset+Vector3.ClampMagnitude(pos-offset-a.position,largo*.93f);
    }

    static void Resolver(Transform a,Transform b,Transform c,Vector3 destino,Vector3 polo,Quaternion giro,float peso)
    {
        Vector3 vector=Vector3.Lerp(c.position,destino,peso)-a.position;
        var dir=vector.normalized;
        float superior=Vector3.Distance(a.position,b.position);
        float inferior=Vector3.Distance(b.position,c.position);
        float d=Mathf.Clamp(vector.magnitude,Mathf.Abs(superior-inferior)+.0001f,superior+inferior-.0001f);
        float x=(d*d+superior*superior-inferior*inferior)/(2*d);
        var lateral=Vector3.ProjectOnPlane(Vector3.Slerp((b.position-a.position).normalized,polo,peso),dir).normalized;
        var medio=dir*x+lateral*Mathf.Sqrt(Mathf.Max(0,superior*superior-x*x));
        var inicial=c.rotation;
        Orientar(a,b,medio,1);
        Orientar(b,c,a.position+dir*d-b.position,1);
        c.rotation=Quaternion.Slerp(inicial,giro,peso);
    }

    static void Orientar(Transform hueso,Transform hijo,Vector3 dir,float peso)
    {
        var delta=Quaternion.FromToRotation(hijo.position-hueso.position,dir);
        hueso.rotation=Quaternion.Slerp(Quaternion.identity,delta,peso)*hueso.rotation;
    }
}
