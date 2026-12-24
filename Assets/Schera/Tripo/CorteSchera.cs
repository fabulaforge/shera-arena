using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public interface IObjetivoCorte
{
    void RecibirCorte(GameObject atacante, int dano);
}

[DefaultExecutionOrder(-50)]
public sealed class CorteSchera : MonoBehaviour, IObjetivoCorte
{
    public Animator modelo;
    public Transform empunadura;
    public int dano = 10;
    public float duracion = .64f;
    public bool Atacando { get; private set; }
    public int Ataques { get; private set; }
    float tiempo;
    bool corriendo;
    readonly HashSet<IObjetivoCorte> alcanzados = new HashSet<IObjetivoCorte>();
    static readonly int Corte = Animator.StringToHash("Base Layer.Corte");
    static readonly int Correr = Animator.StringToHash("Base Layer.Correr");
    static readonly int Reposo = Animator.StringToHash("Base Layer.Reposo");

    public bool Bloqueando => GetComponent<GuardiaDashSchera>() && GetComponent<GuardiaDashSchera>().Blocking;
    public float PesoBloqueo => Bloqueando ? 1f : 0f;
    public bool Pesado { get; private set; }
    float DuracionActual => Pesado ? duracion * 1.65f : duracion;
    public float Progreso => Atacando ? Mathf.Clamp01(tiempo / DuracionActual) : 0f;
    public int Paso { get; private set; }
    public bool CorteAscendente => Paso == 2;
    public int CortesBloqueados { get; private set; }
    public int DanoRecibido { get; private set; }
    public event System.Action<GameObject, int> Impacto;
    public event System.Action<GameObject> Bloqueo;

    public bool Cubre(Vector3 origen)
    {
        var dir = Vector3.ProjectOnPlane(origen - transform.position, Vector3.up);
        return Bloqueando && Vector3.Dot(transform.forward, dir) > 0;
    }

    public bool TryReceiveDamage(GameObject attacker, int points)
    {
        if (!isActiveAndEnabled || points <= 0 || attacker == gameObject) return false;
        var defense = GetComponent<GuardiaDashSchera>();
        if (defense && defense.IsInvulnerable) return false;
        if (defense && defense.TryBlock(attacker))
        {
            CortesBloqueados++;
            Bloqueo?.Invoke(attacker);
            return false;
        }
        DanoRecibido += points;
        Impacto?.Invoke(attacker, points);
        var health = GetComponent<HealthComponent>();
        var rounds = Object.FindAnyObjectByType<ArenaRoundManager>();
        int adjusted = rounds ? Mathf.Max(1, Mathf.RoundToInt(points * rounds.IncomingMultiplier)) : points;
        return health && health.ApplyDamage(adjusted);
    }

    public void RecibirCorte(GameObject atacante, int puntos) => TryReceiveDamage(atacante, puntos);

    void Update() {
        if (PausaArena.IsPaused || LevelChoiceArena.IsChoosing || ArenaFlow.IsMenuOpen) return;
        if (!modelo || !modelo.isActiveAndEnabled) return;
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (Application.isFocused && keyboard != null && keyboard.eKey.wasPressedThisFrame) Atacar(true);
        else if (Application.isFocused && mouse != null && mouse.leftButton.wasPressedThisFrame) Atacar(false);
        if (!Atacando) return;
        tiempo += Time.deltaTime;
        if (tiempo >= DuracionActual)
        {
            Atacando = false;
            Pesado = false;
            modelo.CrossFadeInFixedTime(corriendo ? Correr : Reposo, .13f, 0, 0);
        }
    }

    public bool Atacar(bool pesado = false)
    {
        if (!modelo || !modelo.isActiveAndEnabled || !modelo.HasState(0, Corte) || Atacando) return false;
        Pesado = pesado;
        Paso = 3;
        tiempo = 0;
        alcanzados.Clear();
        Atacando = true;
        Ataques++;
        modelo.CrossFadeInFixedTime(Corte, .065f, 0, 0);
        return true;
    }

    public void Locomocion(bool mover)
    {
        if (corriendo == mover) return;
        corriendo = mover;
        if (!Atacando && modelo && modelo.isActiveAndEnabled) modelo.CrossFadeInFixedTime(mover ? Correr : Reposo, .14f, 0, 0);
    }

    void LateUpdate() {
        if (PausaArena.IsPaused || LevelChoiceArena.IsChoosing || ArenaFlow.IsMenuOpen) return;
        if (!Atacando || !empunadura || Progreso < (Pesado ? .34f : .42f) || Progreso > (Pesado ? .76f : .69f)) return;
        Vector3 inicio = empunadura.position + empunadura.up * .095f;
        foreach (var collider in Physics.OverlapCapsule(inicio, empunadura.position + empunadura.up * .834f, .115f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            if (collider.transform.IsChildOf(transform)) continue;
            var target = collider.GetComponentInParent<IObjetivoCorte>();
            if (target != null && alcanzados.Add(target))
            {
                if (Pesado) GetComponent<ContactoFisicoShera>()?.Contactar(collider, true);
                var rounds = Object.FindAnyObjectByType<ArenaRoundManager>();
                int amount = Pesado ? dano * 2 : dano;
                if (rounds) amount = Mathf.CeilToInt(amount * rounds.DamageMultiplier - .0001f);
                target.RecibirCorte(gameObject, amount);
            }
        }
    }

    void OnDisable()
    {
        Paso = 0;
        Pesado = false;
        corriendo = Atacando = false;
        alcanzados.Clear();
    }
}
