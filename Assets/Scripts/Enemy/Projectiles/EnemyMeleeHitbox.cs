using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reusable melee attack hitbox attached to a child trigger collider on melee mini-bosses and bosses.
/// Deduplicates damage hits per swing activation.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class EnemyMeleeHitbox : MonoBehaviour
{
    [SerializeField] private LayerMask whatIsPlayer;
    [SerializeField] private float defaultDamage = 1f;

    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
    private readonly Collider2D[] overlapBuffer = new Collider2D[4];
    private Collider2D triggerCol;
    private ContactFilter2D playerFilter;
    private float activeDamage;
    private float activeTimer;
    private bool isActive;

    private void Awake()
    {
        triggerCol = GetComponent<Collider2D>();
        triggerCol.isTrigger = true;
        triggerCol.enabled = false;

        if (whatIsPlayer == 0)
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) whatIsPlayer = 1 << playerLayer;
        }

        playerFilter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = whatIsPlayer,
            useTriggers = true
        };
    }

    /// <summary>Activates the melee hitbox for <paramref name="duration"/> seconds (0 = manual Deactivate).</summary>
    public void Activate(float damage = -1f, float duration = 0f)
    {
        activeDamage = damage > 0f ? damage : defaultDamage;
        activeTimer = duration;
        isActive = true;
        hitTargets.Clear();
        if (triggerCol != null) triggerCol.enabled = true;
    }

    /// <summary>Immediately disables the melee hitbox and clears swing state.</summary>
    public void Deactivate()
    {
        isActive = false;
        activeTimer = 0f;
        hitTargets.Clear();
        if (triggerCol != null) triggerCol.enabled = false;
    }

    private void FixedUpdate()
    {
        if (!isActive || triggerCol == null || !triggerCol.enabled) return;

        if (activeTimer > 0f)
        {
            activeTimer -= Time.fixedDeltaTime;
            if (activeTimer <= 0f)
            {
                Deactivate();
                return;
            }
        }

        int count = Physics2D.OverlapCollider(triggerCol, playerFilter, overlapBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D col = overlapBuffer[i];
            if (col == null) continue;
            IDamageable target = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
            if (target == null || hitTargets.Contains(target)) continue;
            if (target is Entity_Health h && h.IsDead) continue;

            hitTargets.Add(target);
            target.TakeDamage(activeDamage, transform);
        }
    }
}
