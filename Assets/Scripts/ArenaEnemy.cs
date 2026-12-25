using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaEnemy : MonoBehaviour, ICombatTarget, IObjetivoCorte
{
    public float attackRange = ArenaReach.SheraBasic;
    public float telegraphDuration = .75f;
    public float attackInterval = 1.25f;
    public int damage = 8;
    public Transform player;

    HealthComponent health;
    CorteSchera playerCombat;
    Renderer bodyRenderer;
    IArenaVisual visual;
    Color originalColor;
    float nextAttack, attackAt;
    bool telegraphing;

    void Awake()
    {
        health = GetComponent<HealthComponent>();
        bodyRenderer = GetComponent<Renderer>();
        visual = GetComponent<GoblinArenaVisual>();
        if (visual == null) visual = GetComponent<CriaturaClipVisual>();
        if (bodyRenderer) originalColor = bodyRenderer.material.color;
    }

    void Update()
    {
        if (!player || !health || health.Current <= 0) return;
        float distance = Vector3.ProjectOnPlane(transform.position - player.position, Vector3.up).magnitude;
        if (telegraphing)
        {
            FacePlayer();
            if (Time.time < attackAt) return;
            telegraphing = false;
            if (visual != null) visual.Impact();
            if (bodyRenderer) bodyRenderer.material.color = originalColor;
            if (distance <= attackRange)
            {
                if (!playerCombat) playerCombat = player.GetComponentInParent<CorteSchera>();
                if (playerCombat) playerCombat.TryReceiveDamage(gameObject, Mathf.Max(0, damage));
            }
            nextAttack = Time.time + Mathf.Max(.1f, attackInterval);
        }
        else if (Time.time >= nextAttack && distance <= attackRange)
        {
            telegraphing = true;
            attackAt = Time.time + Mathf.Max(.1f, telegraphDuration);
            if (visual != null) visual.BeginTelegraph(telegraphDuration);
            FacePlayer();
            if (bodyRenderer) bodyRenderer.material.color = Color.yellow;
        }
    }

    void FixedUpdate()
    {
        KeepOnFloor();
    }

    void FacePlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > .001f)
        {
            Quaternion rotation = Quaternion.LookRotation(direction);
            var body = GetComponent<Rigidbody>();
            if (body) body.rotation = rotation;
            else transform.rotation = rotation;
        }
    }

    void KeepOnFloor()
    {
        Vector3 origin = transform.position + Vector3.up * 2.5f;
        float floorY = float.NegativeInfinity;
        foreach (RaycastHit hit in Physics.RaycastAll(origin, Vector3.down, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.normal.y < .7f || hit.collider.GetComponentInParent<CorteSchera>()) continue;
            if (hit.point.y > floorY) floorY = hit.point.y;
        }
        if (float.IsNegativeInfinity(floorY)) return;

        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        float bottom = capsule ? capsule.bounds.min.y : transform.position.y;
        if (bottom >= floorY - .01f && transform.position.y >= floorY - .01f) return;

        Vector3 grounded = transform.position;
        grounded.y += floorY + .02f - bottom;
        var body = GetComponent<Rigidbody>();
        if (body)
        {
            body.position = grounded;
            Vector3 velocity = body.linearVelocity;
            if (velocity.y < 0f)
            {
                velocity.y = 0f;
                body.linearVelocity = velocity;
            }
        }
        else transform.position = grounded;
    }

    public bool TryReceiveDamage(GameObject attacker, int amount)
    {
        bool hit = attacker != gameObject && health && health.ApplyDamage(amount);
        if (hit)
        {
            SonidoImpactoCriatura sonido = GetComponent<SonidoImpactoCriatura>();
            if (sonido) sonido.Reproducir();
        }
        return hit;
    }

    public void RecibirCorte(GameObject attacker, int amount) => TryReceiveDamage(attacker, amount);
}
