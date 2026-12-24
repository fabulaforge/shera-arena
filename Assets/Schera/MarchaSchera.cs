using UnityEngine;
using static UnityEngine.Mathf;

// All bind coordinates are in metres, facing local -Z.
public sealed class MarchaSchera : MonoBehaviour {
 public Transform pelvis,pecho,cuello,faldon;
 public Transform[] muslo,pantorrilla,pie,brazo,codo,mano,capa;
 public float avance=1.58f, elevacion=.115f;
 Vector3 anterior,frente;
 Vector3[] apoyo=new Vector3[2], basePie=new Vector3[2];
 bool[] fijo=new bool[2];
 float fase,mezcla,viraje,tiempo,arrastre;
 float recorrido,pico,flexion,cronometro;
 int contactos;
 void OnEnable(){
   anterior=transform.position;frente=transform.forward;
   for(int i=0;i<2;i++){basePie[i]=transform.InverseTransformPoint(pie[i].position);fijo[i]=false;}
 }
 void LateUpdate(){
   float dt=Time.deltaTime;
   if(dt<=0)return;
   Vector3 delta=transform.position-anterior;delta.y=0;
   anterior=transform.position;
   float velocidad=delta.magnitude/dt;
   float giro=Vector3.SignedAngle(frente,transform.forward,Vector3.up)/dt;
   frente=transform.forward;
   tiempo+=dt;
   float giroAbs=Abs(giro);
   viraje=Lerp(viraje,Clamp(giro/540,-1,1),1-Exp(-11*dt));
   mezcla=MoveTowards(mezcla,Clamp01(velocidad/2.7f+giroAbs/600),dt*(velocidad>.1f?8:5));
   float zancada=Max(.8f,avance);
   fase=Repeat(fase+Max(delta.magnitude/zancada,Min(1.8f,giroAbs/200)*dt),1);
   float a=fase*2*PI, balance=Sin(a), impulso=Cos(a*2);
   float aire=Sin(tiempo*2.8f);
   pelvis.localPosition=new Vector3(.017f*mezcla*balance,.68f-.033f*mezcla+.016f*Cos(2*a-2f)*mezcla-.006f,.0f);
   pelvis.localRotation=Quaternion.Euler(0,7*mezcla*Cos(a),-2.7f*mezcla*balance);
   pecho.localRotation=Quaternion.Euler(-5*mezcla+aire*.7f,-11*mezcla*Cos(a)-viraje*6,1.8f*mezcla*balance-viraje*5);
   pecho.localPosition=new Vector3(0,.126f+.004f*aire,0);
   cuello.localRotation=Quaternion.Euler(3*mezcla-aire*.48f,3*mezcla*Cos(a)+viraje*12,viraje*3);
   faldon.localRotation=Quaternion.Euler(8*mezcla+6*mezcla*impulso,0,3*mezcla*balance);
   arrastre=Lerp(arrastre,mezcla,1-Exp(-6*dt));
   for(int j=0;j<capa.Length;j++){
     float onda=Sin(tiempo*4-j*.7f)+arrastre*Sin(a*2-j*.83f);
     capa[j].localRotation=Quaternion.Euler(-((j==0?21:3)*arrastre+onda*1.7f),-viraje*(5+j),balance*arrastre*1.8f);
   }
   for(int i=0;i<2;i++){
     float signo=i==0?-1:1;
     float vaiven=signo*mezcla*Sin(a+.45f);
     brazo[i].localRotation=Quaternion.Euler(vaiven*5+aire*.6f,-2*viraje,signo*(1.6f*mezcla+.6f*aire));
     codo[i].localRotation=Quaternion.Euler(-vaiven*3+Sin(tiempo*2.8f+.6f)*1.2f,0,0);
     mano[i].localRotation=Quaternion.Euler(Sin(tiempo*2.8f+.9f)*1.35f+vaiven*1.9f,signo*Sin(tiempo*2.2f)*1.1f,signo*aire*.85f);
     float p=Repeat(fase+i*.5f,1);
     float stance=.32f, half=zancada*stance*.5f;
     float u=Clamp01((p-stance)/(1-stance));
     float lift=Sin(PI*u);
     float avancePie=p<stance?Lerp(-half,half,p/stance):half*Cos(PI*u);
     Vector3 target=basePie[i];
     target.z=Lerp(target.z,avancePie,mezcla);
     target.y+=elevacion*lift*lift*mezcla;
     target.x+=signo*.012f*mezcla*lift;
     Vector3 world=transform.TransformPoint(target);
     if(p<stance && mezcla>.65f && giroAbs<130){
       if(!fijo[i]){apoyo[i]=world;contactos++;fijo[i]=true;}
       if((apoyo[i]-world).sqrMagnitude<.018f)world=apoyo[i];else apoyo[i]=world;
     }else fijo[i]=false;
     Resolver(i,world,mezcla*lift*Sin(2*PI*u)*23);
   }
   recorrido+=delta.magnitude;cronometro+=dt;
   if(cronometro>=2 && recorrido>.1f){
     Debug.Log($"Marcha Schera: recorrido {recorrido:F2} m, apoyos {contactos}, altura {pico:F3} m, flexion {flexion:F1} grados");
     recorrido=0;cronometro=pico=flexion=0;contactos=0;
   }
 }
 void Resolver(int i,Vector3 objetivo,float inclinacion){
   Transform t=muslo[i],k=pantorrilla[i],f=pie[i];
   Vector3 d=objetivo-t.position;
   float l1=k.localPosition.magnitude,l2=f.localPosition.magnitude;
   float dist=Clamp(d.magnitude,.06f,l1+l2-.0002f);
   Vector3 eje=d.normalized;
   Vector3 polo=Vector3.ProjectOnPlane(-transform.forward+transform.right*(i==0?-.1f:.1f),eje).normalized;
   float proy=(l1*l1+dist*dist-l2*l2)/(2*dist);
   Vector3 rodilla=t.position+eje*proy+polo*Sqrt(Max(0,l1*l1-proy*proy));
   t.rotation=Quaternion.FromToRotation(transform.rotation*k.localPosition,rodilla-t.position)*transform.rotation;
   k.rotation=Quaternion.FromToRotation(transform.rotation*f.localPosition,objetivo-k.position)*transform.rotation;
   f.rotation=transform.rotation*Quaternion.Euler(inclinacion,0,0);
   pico=Max(pico,f.position.y-transform.position.y-basePie[i].y);
   flexion=Max(flexion,Vector3.Angle(k.position-t.position,f.position-k.position));
 }
}


