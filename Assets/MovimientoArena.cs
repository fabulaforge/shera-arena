using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class MovimientoArena : MonoBehaviour
{
    public float velocidad = 3.5f;
    const float Radio = 6.32f;
    CharacterController cuerpo;
    CorteSchera combate;
    float reloj = -1;
    int paso = -1;
    float maximo;
    Vector3 origen;
    readonly Vector3[] ruta = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right, new Vector3(1, 0, 1), new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, -1), Vector3.forward, Vector3.back };

    void Start()
    {
        cuerpo = GetComponent<CharacterController>();
        if (Application.isFocused && !ArenaFlow.IsMenuOpen) Cursor.lockState = CursorLockMode.Locked;
        combate = GetComponent<CorteSchera>();
        origen = transform.position;
#if UNITY_EDITOR
        if (UnityEditor.SessionState.GetBool("PruebaSchera", false))
        {
            UnityEditor.SessionState.SetBool("PruebaSchera", false);
            reloj = 0;
        }
#endif
    }

    Camera camara;
    float zoom = .42f, actual = .42f, yaw, pitch = 13f;
    bool preparada;
    public bool Orbitando { get; private set; }
    Vector3 frenteCam => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

    void LateUpdate() {
        if (PausaArena.IsPaused || LevelChoiceArena.IsChoosing || ArenaFlow.IsMenuOpen) return;
        if (!camara) camara = Camera.main;
        if (!camara) return;
        ColocarCamara();
    }

    void OnDisable() { Cursor.lockState = CursorLockMode.None; }
    void OnApplicationFocus(bool foco) { if (!foco) Cursor.lockState = CursorLockMode.None; }

    void LeerCamara()
    {
        if (!preparada)
        {
            yaw = transform.eulerAngles.y + 180;
            preparada = true;
            zoom = actual = .42f;
            pitch = 13;
            Debug.Log("Tercera persona activa");
        }
        var mouse = Mouse.current;
        var k = Keyboard.current;
        if (!Application.isFocused) return;
        if (k != null && k.tabKey.wasPressedThisFrame)
        {
            Orbitando = !Orbitando;
            if (!Orbitando) { yaw = transform.eulerAngles.y + 180; pitch = 13f; }
            Cursor.lockState = CursorLockMode.None;
        }
        else if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) Cursor.lockState = CursorLockMode.Locked;
        float rueda = mouse != null ? mouse.scroll.ReadValue().y : 0;
        if (Mathf.Abs(rueda) > 2) rueda /= 120;
        zoom = Mathf.Clamp01(zoom + Mathf.Clamp(rueda, -3, 3) * .075f);
        if (mouse != null && Cursor.lockState == CursorLockMode.Locked && (!Orbitando || mouse.rightButton.isPressed))
        {
            Vector2 d = mouse.delta.ReadValue();
            float sensibilidad = AjustesArena.Sensibilidad;
            yaw += d.x * .18f * sensibilidad;
            float ejeY = AjustesArena.InvertirY ? d.y : -d.y;
            pitch = Mathf.Clamp(pitch + ejeY * .14f * sensibilidad, 3, 55);
        }
        if (k != null)
        {
            if (k.pageUpKey.isPressed) zoom = Mathf.MoveTowards(zoom, 1, Time.unscaledDeltaTime);
            if (k.pageDownKey.isPressed) zoom = Mathf.MoveTowards(zoom, 0, Time.unscaledDeltaTime);
            if (k.homeKey.wasPressedThisFrame) { yaw = transform.eulerAngles.y + 180; pitch = 13; zoom = .42f; }
        }
    }

    void ColocarCamara()
    {
        actual = Mathf.Lerp(actual, zoom, 1 - Mathf.Exp(-12 * Time.unscaledDeltaTime));
        var punto = transform.position + Vector3.up * Mathf.Lerp(1.03f, .735f, actual);
        float distancia = Mathf.Lerp(5.6f, 1.94f, actual);
        var dir = frenteCam;
        float angulo = (pitch + Mathf.Lerp(8, 0, actual)) * Mathf.Deg2Rad;
        Vector3 plano = new Vector3(punto.x, 0, punto.z);
        float proy = Vector3.Dot(plano, dir);
        float margen = proy + Mathf.Sqrt(Mathf.Max(0, 6.48f * 6.48f - plano.sqrMagnitude + proy * proy));
        if (distancia * Mathf.Cos(angulo) > margen)
        {
            float sobre = Mathf.Atan2(3.28f - punto.y, Mathf.Max(.1f, margen));
            float dentro = Mathf.Acos(Mathf.Clamp01(margen / distancia));
            angulo = Mathf.Max(angulo, Mathf.Min(sobre, dentro));
        }
        var rot = Quaternion.Euler(angulo * Mathf.Rad2Deg, yaw, 0);
        camara.transform.SetPositionAndRotation(punto - rot * Vector3.forward * distancia, rot);
        camara.fieldOfView = AjustesArena.CampoVision;
        camara.nearClipPlane = .045f;
    }

    void Update() {
        if (PausaArena.IsPaused || LevelChoiceArena.IsChoosing || ArenaFlow.IsMenuOpen) return;
        LeerCamara();
        var k = Keyboard.current;
        if (k != null && k.f6Key.wasPressedThisFrame && Application.isFocused)
        {
            cuerpo.enabled = false; transform.position = origen; cuerpo.enabled = true;
            yaw = 0; reloj = 0; paso = -1; maximo = 0;
        }
        Vector3 dir = Vector3.zero;
        if (k != null && Application.isFocused)
        {
            dir.x = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
            dir.z = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
        }
        if (dir != Vector3.zero) { reloj = -1; dir = Quaternion.Euler(0, yaw, 0) * dir; }
        float dt = Time.deltaTime;
        if (reloj >= 0)
        {
            int index = reloj < 4.8f ? (int)(reloj / .6f) : reloj < 7.2f ? 8 : reloj < 9 ? 9 : 10;
            if (index != paso) { Debug.Log("Schera prueba " + index + " posicion " + transform.position + " radio max " + maximo); paso = index; }
            if (index < 10) dir = ruta[index]; else reloj = -1;
            if (reloj >= 0) reloj += dt;
        }
        dir.Normalize();
        if (combate) combate.Locomocion(dir.sqrMagnitude > 0);
        // El modelo mira hacia -Z local. Desplazarse no cambia la orientación.
        if (!Orbitando) transform.rotation = Quaternion.Euler(0f, yaw + 180f, 0f);
        Vector3 plano = Vector3.ProjectOnPlane(transform.position, Vector3.up);
        var destino = Vector3.ClampMagnitude(plano + dir * velocidad * dt, Radio);
        cuerpo.Move(destino - plano + Vector3.down * (2 * dt));
        ClampArena();
        maximo = Mathf.Max(maximo, Vector3.ProjectOnPlane(transform.position, Vector3.up).magnitude);
    }

    public Vector3 LimitarDesplazamiento(Vector3 desplazamiento)
    {
        Vector3 plano = Vector3.ProjectOnPlane(transform.position + desplazamiento, Vector3.up);
        Vector3 limitado = Vector3.ClampMagnitude(plano, Radio);
        return limitado - Vector3.ProjectOnPlane(transform.position, Vector3.up);
    }

    void ClampArena()
    {
        Vector3 plano = Vector3.ProjectOnPlane(transform.position, Vector3.up);
        if (plano.magnitude > Radio + .0001f || transform.position.y < -.4f)
        {
            cuerpo.enabled = false;
            transform.position = Vector3.ClampMagnitude(plano, Radio) + Vector3.up * origen.y;
            cuerpo.enabled = true;
        }
    }
}
