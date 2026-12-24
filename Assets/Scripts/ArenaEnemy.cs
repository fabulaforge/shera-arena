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
    GoblinArenaVisual visual;
    Color originalColor;
    float nextAttack, attackAt;
    bool telegraphing;

    void Awake()
    {
        health = GetComponent<HealthComponent>();
        bodyRenderer = GetComponent<Renderer>();
        visual = GetComponent<GoblinArenaVisual>();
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
            if (visual) visual.Impact();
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
            if (visual) visual.BeginTelegraph(telegraphDuration);
            FacePlayer();
            if (bodyRenderer) bodyRenderer.material.color = Color.yellow;
        }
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

    public bool TryReceiveDamage(GameObject attacker, int amount)
    {
        return attacker != gameObject && health && health.ApplyDamage(amount);
    }

    public void RecibirCorte(GameObject attacker, int amount) => TryReceiveDamage(attacker, amount);
}
