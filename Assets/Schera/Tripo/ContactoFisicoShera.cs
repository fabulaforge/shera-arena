using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(150)]
[DisallowMultipleComponent]
public sealed class ContactoFisicoShera : MonoBehaviour
{
    static Collider suelo;
    public static Collider Suelo
    {
        get
        {
            if (!suelo)
            {
                var objeto = GameObject.Find("Suelo físico de la arena");
                if (objeto) suelo = objeto.GetComponent<Collider>();
            }
            return suelo;
        }
    }
    CorteSchera combate;
    AudioSource fuente;
    AudioClip[] pasos;
    AudioClip impacto;
    Vector3 anterior;
    float velocidad, ultimoPaso = -10;
    int ultimoImpacto = -1, variante;
    public int Impactos { get; private set; }
    public int Pasos { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Inicio()
    {
        Instalar();
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneLoaded += AlCargar;
    }
    static void AlCargar(Scene escena, LoadSceneMode modo) => Instalar();
    static void Instalar()
    {
        foreach (var jugador in Object.FindObjectsByType<MovimientoArena>(FindObjectsSortMode.None))
            if (jugador.GetComponent<CorteSchera>() && !jugador.GetComponent<ContactoFisicoShera>())
                jugador.gameObject.AddComponent<ContactoFisicoShera>();
    }
    public static bool BuscarSuelo(Vector3 origen, float distancia, out RaycastHit hit)
    {
        hit = default;
        return Suelo && Suelo.Raycast(new Ray(origen, Vector3.down), out hit, distancia);
    }
    void Start()
    {
        combate = GetComponent<CorteSchera>();
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = .8f;
        fuente.dopplerLevel = 0;
        fuente.volume = .72f;
        pasos = new[] { Resources.Load<AudioClip>("SheraAudio/PasoPiedra01"),
                         Resources.Load<AudioClip>("SheraAudio/PasoPiedra02") };
        impacto = Resources.Load<AudioClip>("SheraAudio/EspadaPiedra");
        anterior = transform.position;
        var anim = combate.modelo;
        if (anim && anim.isHuman)
        {
            PrepararPie(anim, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes);
            PrepararPie(anim, HumanBodyBones.RightFoot, HumanBodyBones.RightToes);
        }
        if (combate.empunadura)
        {
            var mango = combate.empunadura;
            var sensor = CrearSensor(mango, mango.position + mango.up * .465f,
                                     Quaternion.FromToRotation(Vector3.up, mango.up), true);
            var c = sensor.gameObject.AddComponent<CapsuleCollider>();
            c.isTrigger = true; c.direction = 1; c.radius = .012f; c.height = .764f;
        }
    }
    void PrepararPie(Animator anim, HumanBodyBones hueso, HumanBodyBones dedos)
    {
        var pie = anim.GetBoneTransform(hueso);
        if (!pie) return;
        var punta = anim.GetBoneTransform(dedos);
        var pos = punta ? Vector3.Lerp(pie.position, punta.position, .65f) - Vector3.up * .025f
                        : pie.position - Vector3.up * .065f;
        var sensor = CrearSensor(pie, pos, Quaternion.identity, false);
        var c = sensor.gameObject.AddComponent<SphereCollider>();
        c.isTrigger = true; c.radius = .035f;
    }
    SensorContactoShera CrearSensor(Transform padre, Vector3 pos, Quaternion rot, bool espada)
    {
        var obj = new GameObject(espada ? "Sensor de hoja" : "Sensor de apoyo");
        obj.transform.SetParent(padre, false);
        obj.transform.SetPositionAndRotation(pos, rot);
        var escala = padre.lossyScale;
        obj.transform.localScale = new Vector3(1 / Mathf.Max(.001f, Mathf.Abs(escala.x)),
            1 / Mathf.Max(.001f, Mathf.Abs(escala.y)), 1 / Mathf.Max(.001f, Mathf.Abs(escala.z)));
        var rb = obj.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        var sensor = obj.AddComponent<SensorContactoShera>();
        sensor.Inicializar(this, espada);
        return sensor;
    }
    void Update()
    {
        float dt = Time.deltaTime;
        if (dt > 0) velocidad = Vector3.ProjectOnPlane(transform.position - anterior, Vector3.up).magnitude / dt;
        anterior = transform.position;
    }

    public void Contactar(Collider otro, bool espada)
    {
        if (!otro || !fuente || !combate || otro.transform == combate.transform || otro.transform.IsChildOf(combate.transform)) return;
        if (espada)
        {
            if (!combate.Atacando || !combate.Pesado || ultimoImpacto == combate.Ataques) return;
            ultimoImpacto = combate.Ataques;
            if (otro == Suelo && !otro.isTrigger)
            {
                Impactos++;
                if (impacto) fuente.PlayOneShot(impacto, .9f);
            }
            return;
        }
        if (otro != Suelo || otro.isTrigger) return;
        if (velocidad > .2f && Time.time - ultimoPaso > .18f && pasos != null)
        {
            ultimoPaso = Time.time;
            var clip = pasos[variante++ % pasos.Length];
            if (clip) { Pasos++; fuente.PlayOneShot(clip, .65f); }
        }
    }
}

public sealed class SensorContactoShera : MonoBehaviour
{
    ContactoFisicoShera propietario;
    bool espada;
    public void Inicializar(ContactoFisicoShera dueno, bool esEspada) { propietario = dueno; espada = esEspada; }
    void OnTriggerEnter(Collider otro) { if (propietario) propietario.Contactar(otro, espada); }
    void OnTriggerStay(Collider otro) { if (espada && propietario) propietario.Contactar(otro, true); }
}
