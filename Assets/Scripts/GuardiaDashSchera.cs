using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class GuardiaDashSchera : MonoBehaviour
{
    public float dashDistance = 2.2f;
    public float dashDuration = .25f;
    public float dashCooldown = 1.2f;
    public float invulnerabilityDuration = .18f;
    public int guardHits = 3;
    public float guardBreakDuration = 4f;

    const int GuardImpactCount = 3;
    const float GuardBreakSeconds = 4f;

    public bool Blocking { get; private set; }
    public bool IsInvulnerable => Time.time < invulnerableUntil;
    public bool IsDashing => dashRemaining > 0f;
    public int GuardHitsRemaining => hitsRemaining;
    public float GuardBreakRemaining => Mathf.Max(0f, breakUntil - Time.time);

    CharacterController controller;
    int hitsRemaining;
    float dashRemaining, invulnerableUntil, nextDash, breakUntil;
    Vector3 dashDirection;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        hitsRemaining = GuardImpactCount;
    }

    void Update() {
        if (PausaArena.IsPaused || LevelChoiceArena.IsChoosing || ArenaFlow.IsMenuOpen) return;
        var movement = GetComponent<MovimientoArena>();
        var mouse = Mouse.current;
        var keyboard = Keyboard.current;
        bool requested = Application.isFocused && mouse != null && mouse.rightButton.isPressed && (!movement || !movement.Orbitando);
        Blocking = requested && Time.time >= breakUntil;

        if (Application.isFocused && keyboard != null && keyboard.spaceKey.wasPressedThisFrame && Time.time >= nextDash)
        {
            Vector3 input = Vector3.zero;
            if (keyboard.wKey.isPressed) input += transform.forward;
            if (keyboard.sKey.isPressed) input -= transform.forward;
            if (keyboard.dKey.isPressed) input += transform.right;
            if (keyboard.aKey.isPressed) input -= transform.right;
            dashDirection = input.sqrMagnitude > .001f ? input.normalized : transform.forward;
            dashRemaining = Mathf.Max(.01f, dashDuration);
            var rounds = Object.FindAnyObjectByType<ArenaRoundManager>();
            nextDash = Time.time + Mathf.Max(.01f, dashCooldown * (rounds ? rounds.DashMultiplier : 1f));
            invulnerableUntil = Time.time + Mathf.Max(0f, invulnerabilityDuration);
        }

        if (dashRemaining > 0f && controller && controller.enabled)
        {
            float step = Mathf.Min(Time.deltaTime, dashRemaining);
            Vector3 displacement = dashDirection * (Mathf.Max(0f, dashDistance) / Mathf.Max(.01f, dashDuration)) * step;
            if (movement) displacement = movement.LimitarDesplazamiento(displacement);
            controller.Move(displacement);
            dashRemaining -= step;
        }
    }

    public bool TryBlock(GameObject attacker)
    {
        if (!Blocking || Time.time < breakUntil || hitsRemaining <= 0) return false;
        if (attacker)
        {
            Vector3 attackerDirection = Vector3.ProjectOnPlane(attacker.transform.position - transform.position, Vector3.up).normalized;
            if (Vector3.Dot(transform.forward, attackerDirection) <= .1f) return false;
        }
        hitsRemaining = Mathf.Max(0, hitsRemaining - 1);
        if (hitsRemaining == 0)
        {
            Blocking = false;
            breakUntil = Time.time + GuardBreakSeconds;
        }
        return true;
    }

    void LateUpdate()
    {
        if (hitsRemaining == 0 && Time.time >= breakUntil) hitsRemaining = GuardImpactCount;
    }
}
