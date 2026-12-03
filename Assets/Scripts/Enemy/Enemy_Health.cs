using System;
using UnityEngine;

/// <summary>
/// Manages enemy hit points, damage flash/knockback dispatch, hit callbacks, and death state transitions.
/// </summary>
[RequireComponent(typeof(Enemy))]
public class Enemy_Health : Entity_Health
{
    [Header("Enemy HP")]
    [Tooltip("Maximum hit points (Hollow Knight baseline: 8 for Crawlid/Tiktik/Vengefly, 15 for Aspid/Wandering Husk).")]
    [SerializeField] private float maxHp = 8f;

    [Tooltip("Current remaining hit points.")]
    [SerializeField] private float currentHp;

    [Tooltip("Optional normalized threshold used to classify heavy hits.")]
    [SerializeField] private float heavyDamageThreshold = 0.4f;

    private Enemy enemy;

    /// <summary>Raised when the enemy survives an incoming hit, passing the attacker transform.</summary>
    public event Action<Transform> OnHit;

    /// <summary>Gets the maximum hit point capacity.</summary>
    public float MaxHp => maxHp;

    /// <summary>Gets the remaining hit points.</summary>
    public float CurrentHp => currentHp;

    /// <summary>
    /// Caches owning enemy reference and initializes full hit points.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        enemy = GetComponent<Enemy>();
        currentHp = maxHp;
    }

    /// <summary>
    /// Configures the default HP preset when resetting or initializing an enemy archetype in the editor.
    /// </summary>
    /// <param name="defaultMaxHp">Target baseline max HP.</param>
    public void InitializeDefaultHp(float defaultMaxHp)
    {
        if (defaultMaxHp <= 0f) return;
        maxHp = defaultMaxHp;
        currentHp = defaultMaxHp;
    }

    /// <summary>
    /// Applies incoming damage, triggers white damage flash and hit recoil impulse, and raises <see cref="OnHit"/> or dies.
    /// </summary>
    /// <param name="damage">Damage amount dealt to the enemy.</param>
    /// <param name="damageDealer">Transform of the attacking entity or projectile.</param>
    public override void TakeDamage(float damage, Transform damageDealer)
    {
        if (isDead || damage <= 0f) return;

        lastDamageDealer = damageDealer;
        GetComponent<Entity_VFX>()?.PlayOnDamageVfx();
        ReduceHp(damage);

        if (isDead) return;

        bool airborne = enemy.rb != null && Mathf.Approximately(enemy.rb.gravityScale, 0f);
        enemy.ApplyHitKnockback(damageDealer, airborne);
        OnHit?.Invoke(damageDealer);
    }

    /// <summary>
    /// Subtracts HP and triggers <see cref="Entity_Health.Die"/> when hit points drop to zero or below.
    /// </summary>
    /// <param name="damage">Damage value to subtract.</param>
    protected override void ReduceHp(float damage)
    {
        currentHp -= damage;
        if (currentHp <= 0f)
        {
            currentHp = 0f;
            enemy.NotifyDeathHit(lastDamageDealer);
            Die();
        }
    }

    /// <summary>
    /// Evaluates whether <paramref name="damage"/> qualifies as heavy damage relative to <see cref="maxHp"/>.
    /// </summary>
    /// <param name="damage">Incoming damage amount.</param>
    /// <returns><c>true</c> if the damage ratio meets or exceeds <see cref="heavyDamageThreshold"/>.</returns>
    protected override bool IsHeavyDamage(float damage) => maxHp > 0f && (damage / maxHp) >= heavyDamageThreshold;

    private Transform lastDamageDealer;
}
