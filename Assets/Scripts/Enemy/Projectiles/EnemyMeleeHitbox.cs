using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reusable melee attack hitbox attached to a child trigger collider on melee mini-bosses and bosses.
/// Deduplicates damage hits per swing activation and supports <c>export_alt</c> <c>nail_clash_tink</c> parrying.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class EnemyMeleeHitbox : MonoBehaviour
{
    private static readonly List<EnemyMeleeHitbox> activeParryableHitboxes = new List<EnemyMeleeHitbox>(16);

    [SerializeField] private LayerMask whatIsPlayer;
    [SerializeField] private float defaultDamage = 1f;

    [Header("Parry / Nail Clash (export_alt Parity)")]
    [SerializeField] private bool canBeParried = false;
    [SerializeField] private float parryLockoutDuration = 0.15f;

    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
    private readonly Collider2D[] overlapBuffer = new Collider2D[4];
    private Collider2D triggerCol;
    private ContactFilter2D playerFilter;
    private float activeDamage;
    private float activeTimer;
    private float parryLockoutUntil;
    private bool isActive;

    /// <summary>Raised when a player slash clashes with this hitbox (does not cancel the enemy swing).</summary>
    public event Action OnParried;

    /// <summary>Gets all currently active melee hitboxes with <see cref="CanBeParried"/> enabled.</summary>
    public static IReadOnlyList<EnemyMeleeHitbox> ActiveParryableHitboxes => activeParryableHitboxes;

    /// <summary>Gets whether this hitbox can be parried by a player's basic nail slash.</summary>
    public bool CanBeParried => canBeParried;

    /// <summary>Gets the underlying trigger collider for clash overlap checks.</summary>
    public Collider2D TriggerCollider => triggerCol;

    /// <summary>Gets whether this hitbox is currently active, parryable, and outside its 0.15s post-parry lockout.</summary>
    public bool IsParryableActive =>
        isActive
        && canBeParried
        && triggerCol != null
        && triggerCol.enabled
        && Time.time >= parryLockoutUntil;

    /// <summary>Configures whether this melee hitbox can be parried at runtime or in tests.</summary>
    public void SetCanBeParried(bool value)
    {
        canBeParried = value;
        if (!canBeParried)
        {
            activeParryableHitboxes.Remove(this);
        }
        else if (isActive && !activeParryableHitboxes.Contains(this))
        {
            activeParryableHitboxes.Add(this);
        }
    }

    /// <summary>Records a parry clash, applying the 0.15s re-trigger lockout and notifying listeners.</summary>
    public void NotifyParried()
    {
        parryLockoutUntil = Time.time + parryLockoutDuration;
        OnParried?.Invoke();
    }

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

    private void OnDisable()
    {
        activeParryableHitboxes.Remove(this);
    }

    /// <summary>Activates the melee hitbox for <paramref name="duration"/> seconds (0 = manual Deactivate).</summary>
    public void Activate(float damage = -1f, float duration = 0f)
    {
        activeDamage = damage > 0f ? damage : defaultDamage;
        activeTimer = duration;
        isActive = true;
        hitTargets.Clear();
        if (triggerCol != null) triggerCol.enabled = true;
        if (canBeParried && !activeParryableHitboxes.Contains(this))
        {
            activeParryableHitboxes.Add(this);
        }
    }

    /// <summary>Immediately disables the melee hitbox and clears swing state.</summary>
    public void Deactivate()
    {
        isActive = false;
        activeTimer = 0f;
        hitTargets.Clear();
        activeParryableHitboxes.Remove(this);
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

            if (IsParryableActive)
            {
                Player p = col.GetComponent<Player>() ?? col.GetComponentInParent<Player>();
                if (p != null)
                {
                    Entity_Combat playerCombat = p.GetComponent<Entity_Combat>();
                    if (playerCombat != null && playerCombat.TryParryAgainstHitbox(this))
                    {
                        continue;
                    }
                }
            }

            IDamageable target = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
            if (target == null || hitTargets.Contains(target)) continue;
            if (target is Entity_Health h && h.IsDead) continue;

            hitTargets.Add(target);
            target.TakeDamage(activeDamage, transform);
        }
    }
}
