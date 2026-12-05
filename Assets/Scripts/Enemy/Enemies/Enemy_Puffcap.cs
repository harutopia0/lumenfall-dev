using UnityEngine;

/// <summary>
/// Ranged airborne enemy (<c>Puffcap</c>) that maintains spacing relative
/// to the player and spits pooled projectiles on cooldown.
/// </summary>
public class Enemy_Puffcap : Enemy
{
    [Header("Puffcap Spacing & Ranged Attack")]
    [Tooltip("Airborne patrol wander radius while idle hovering.")]
    [SerializeField] private float hoverWanderRadius = 2f;

    [Tooltip("Minimum comfortable distance before backing away from the player.")]
    [SerializeField] private float preferredMinDistance = 4.5f;

    [Tooltip("Maximum comfortable distance before flying closer to the player.")]
    [SerializeField] private float preferredMaxDistance = 8.5f;

    [Tooltip("Cooldown in seconds between projectile attacks.")]
    [SerializeField] private float fireCooldown = 1.8f;

    [Tooltip("Fallback wind-up delay before firing if no AttackTrigger animation event arrives earlier.")]
    [SerializeField] private float windupDuration = 0.85f;

    [Tooltip("Recovery follow-through duration after firing a projectile.")]
    [SerializeField] private float recoveryDuration = 0.25f;

    [Tooltip("Pooled projectile prefab spawned when spitting.")]
    [SerializeField] private GameObject projectilePrefab;

    [Tooltip("Pooled muzzle spit flash VFX spawned when firing.")]
    [SerializeField] private GameObject projectileMuzzleVfxPrefab;

    [Tooltip("Angular offset in degrees applied to muzzle VFX to align sprite orientation with projectile direction.")]
    [SerializeField] private float muzzleVfxAngleOffset = 180f;

    [Tooltip("Optional muzzle transform for projectile spawns (defaults to enemy root).")]
    [SerializeField] private Transform firePoint;

    [Tooltip("Launch speed of fired projectiles.")]
    [SerializeField] private float projectileSpeed = 9f;

    [Tooltip("Health masks deducted when a projectile hits the player.")]
    [SerializeField] private float projectileDamage = 1f;

    [Tooltip("Gravity scale applied to fired projectiles (0 = straight line, >0 = parabolic arc).")]
    [SerializeField] private float projectileGravityScale = 0.75f;

    [Tooltip("Maximum launch-speed multiplier permitted when solving arcs to elevated targets.")]
    [SerializeField] private float maxBallisticSpeedBoost = 1.35f;

    [Tooltip("Vertical sinusoidal bobbing speed amplitude during ranged spacing.")]
    [SerializeField] private float hoverBobAmplitude = 0.7f;

    [Tooltip("Oscillation frequency in radians per second during ranged spacing.")]
    [SerializeField] private float hoverBobFrequency = 3f;

    /// <summary>Idle airborne patrol hover state.</summary>
    public Enemy_FlyHoverState IdleHoverState { get; private set; }

    /// <summary>Combat spacing hover state.</summary>
    public Enemy_RangedHoverState RangedHoverState { get; private set; }

    /// <summary>Projectile wind-up and spit release state.</summary>
    public Enemy_RangedAttackState RangedAttackState { get; private set; }

    private void Reset()
    {
        moveSpeed = 3.2f;
        detectionRadius = 10f;
        loseAggroRadius = 14f;
        knockbackMultiplier = 0.7f;
        Enemy_Health hp = GetComponent<Enemy_Health>();
        if (hp != null) hp.InitializeDefaultHp(15f);
    }

    /// <summary>
    /// Initializes hover, spacing, ranged attack, and death states with zero-gravity physics.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        CreateStates();

        if (Health != null)
        {
            Health.OnHit += HandleHitAggro;
        }
    }

    private void CreateStates()
    {
        deadState = new Enemy_DeadState(this, stateMachine, "dead");
        IdleHoverState = new Enemy_FlyHoverState(this, stateMachine, "idle", EngageTarget, hoverWanderRadius);
        RangedAttackConfig attackConfig = new RangedAttackConfig(
            projectilePrefab,
            projectileMuzzleVfxPrefab,
            firePoint,
            windupDuration,
            recoveryDuration,
            projectileSpeed,
            projectileDamage,
            projectileGravityScale,
            maxBallisticSpeedBoost,
            muzzleVfxAngleOffset);

        RangedAttackState = new Enemy_RangedAttackState(
            this,
            stateMachine,
            "attack",
            () => RangedHoverState,
            attackConfig);
        RangedHoverState = new Enemy_RangedHoverState(
            this,
            stateMachine,
            "idle",
            IdleHoverState,
            RangedAttackState,
            preferredMinDistance,
            preferredMaxDistance,
            fireCooldown,
            moveSpeed,
            hoverBobAmplitude,
            hoverBobFrequency);
    }

    /// <summary>
    /// Initializes Puffcap in idle hover state.
    /// </summary>
    protected override void Start()
    {
        base.Start();
        stateMachine.Initalize(IdleHoverState);
    }

    private void OnDestroy()
    {
        if (Health != null)
        {
            Health.OnHit -= HandleHitAggro;
        }
    }

    /// <summary>
    /// Returns to idle hover state when the player dies.
    /// </summary>
    protected override void HandlePlayerDeath()
    {
        if (stateMachine.currentState == RangedHoverState || stateMachine.currentState == RangedAttackState)
        {
            stateMachine.ChangeState(IdleHoverState);
        }
    }

    private void EngageTarget(Transform playerTarget)
    {
        if (playerTarget == null || Health.IsDead) return;
        RangedHoverState.SetTarget(playerTarget);
        stateMachine.ChangeState(RangedHoverState);
    }

    private void HandleHitAggro(Transform attacker)
    {
        if (stateMachine.currentState != IdleHoverState) return;

        Transform resolved = ResolveAggroTargetFromAttacker(attacker);
        if (resolved != null) EngageTarget(resolved);
    }
}
