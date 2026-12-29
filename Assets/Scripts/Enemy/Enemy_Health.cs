using System;
using UnityEngine;

/// <summary>
/// Manages enemy hit points, damage flash/knockback dispatch, hit callbacks, and death state transitions.
/// </summary>
public class Enemy_Health : Entity_Health
{
    [Header("Enemy HP")]
    [Tooltip("Maximum hit points (configured per enemy/boss archetype from export_alt).")]
    [SerializeField] private float maxHp = 8f;

    [Tooltip("Current remaining hit points.")]
    [SerializeField] private float currentHp;

    [Tooltip("Optional normalized threshold used to classify heavy hits.")]
    [SerializeField] private float heavyDamageThreshold = 0.4f;

    [Tooltip("Post-hit evasion i-frame window in seconds to prevent duplicate rapid hits.")]
    [SerializeField] private float hitEvasionDuration = 0.2f;

    [Tooltip("When true, this enemy or boss ignores environmental spike hazards.")]
    [SerializeField] private bool immuneToSpikeHazards;

    private Enemy enemy;
    private float evasionByHitRemaining;

    /// <summary>Raised when the enemy survives an incoming hit, passing the attacker transform.</summary>
    public event Action<Transform> OnHit;

    /// <summary>Optional interceptor evaluated before lethal death; returning true cancels death (e.g., Beast knockdown).</summary>
    public Func<bool> InterceptLethalHit { get; set; }

    /// <summary>When true, incoming damage is ignored cleanly (e.g., hidden in bush or mid-teleport).</summary>
    public bool IsInvulnerable { get; set; }

    /// <summary>Gets whether this enemy is currently in its post-hit evasion window.</summary>
    public bool IsEvadingHit => evasionByHitRemaining > 0f;

    /// <summary>Gets the maximum hit point capacity.</summary>
    public float MaxHp => maxHp;

    /// <summary>Gets the remaining hit points.</summary>
    public float CurrentHp => currentHp;

    /// <summary>Gets whether this enemy ignores environmental spike hazard damage.</summary>
    public bool ImmuneToSpikeHazards => immuneToSpikeHazards;

    /// <summary>Configures whether this enemy ignores environmental spike hazards.</summary>
    public void SetImmuneToSpikeHazards(bool value) => immuneToSpikeHazards = value;

    /// <summary>Restores full HP and clears dead/evasion state for multi-phase or knockdown revives.</summary>
    public void ResetFullHealth()
    {
        isDead = false;
        currentHp = maxHp;
        evasionByHitRemaining = 0f;
    }

    /// <summary>Restores up to <paramref name="amount"/> HP without exceeding <see cref="MaxHp"/>.</summary>
    public void Heal(float amount)
    {
        if (isDead || amount <= 0f) return;
        currentHp = Mathf.Min(maxHp, currentHp + amount);
    }

    /// <summary>
    /// Caches owning enemy reference and initializes full hit points.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        enemy = GetComponent<Enemy>();
        currentHp = maxHp;

        if (TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = isDead;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                if (!val) return;
                isDead = true;
                currentHp = 0f;
                gameObject.SetActive(false);
            };
        }
    }

    private void Update()
    {
        if (evasionByHitRemaining > 0f)
        {
            evasionByHitRemaining -= Time.deltaTime;
        }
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
        TakeDamage(damage, damageDealer, ignoreEvasion: false);
    }

    /// <summary>
    /// Applies incoming damage with optional hit-evasion bypass (for multi-hit spells).
    /// </summary>
    /// <param name="damage">Damage amount dealt to the enemy.</param>
    /// <param name="damageDealer">Transform of the attacking entity or projectile.</param>
    /// <param name="ignoreEvasion">When true, bypasses the post-hit evasion window.</param>
    public void TakeDamage(float damage, Transform damageDealer, bool ignoreEvasion)
    {
        TakeDamageWithKnockback(damage, damageDealer, ignoreEvasion, knockbackMagnitude: 1f);
    }

    /// <summary>
    /// Applies incoming damage with optional hit-evasion bypass and knockback magnitude scaling,
    /// returning <c>true</c> if damage actually landed.
    /// </summary>
    public bool TakeDamageWithKnockback(float damage, Transform damageDealer, bool ignoreEvasion, float knockbackMagnitude)
    {
        if (isDead || IsInvulnerable || damage <= 0f) return false;
        if (!ignoreEvasion && evasionByHitRemaining > 0f) return false;

        lastDamageDealer = damageDealer;
        GetComponent<Entity_VFX>()?.PlayOnDamageVfx();
        ReduceHp(damage);

        if (isDead) return true;

        if (!ignoreEvasion && hitEvasionDuration > 0f)
        {
            evasionByHitRemaining = hitEvasionDuration;
        }

        bool airborne = enemy.rb != null && Mathf.Approximately(enemy.rb.gravityScale, 0f);
        enemy.ApplyHitKnockback(damageDealer, airborne);
        enemy.ScaleActiveHitKnockback(knockbackMagnitude);
        OnHit?.Invoke(damageDealer);
        enemy.EnemyAudio?.PlayHit();
        return true;
    }

    /// <summary>
    /// Applies environmental spike damage matching export_alt Cave Spikes (AttackTypes.Generic,
    /// Ignore Invuln = true, upward knockback, no player Lumen gain, no kill freeze).
    /// </summary>
    public bool TakeEnvironmentalSpikeDamage(float damage, Transform hazardSource, Vector2 knockbackDir, float knockbackMagnitude = 1f)
    {
        if (isDead || IsInvulnerable || immuneToSpikeHazards || damage <= 0f) return false;

        lastDamageDealer = hazardSource;
        GetComponent<Entity_VFX>()?.PlayOnDamageVfx();
        ReduceHp(damage);

        if (isDead) return true;

        enemy?.ApplyDirectionalHitKnockback(knockbackDir, knockbackMagnitude);
        OnHit?.Invoke(hazardSource);
        enemy?.EnemyAudio?.PlayHit();
        return true;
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
            if (InterceptLethalHit != null && InterceptLethalHit())
            {
                return;
            }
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
