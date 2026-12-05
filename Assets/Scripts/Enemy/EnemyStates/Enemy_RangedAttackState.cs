using System;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Immutable configuration payload for <see cref="Enemy_RangedAttackState"/>.
/// </summary>
public readonly struct RangedAttackConfig
{
    /// <summary>Pooled prefab carrying <see cref="EnemyProjectile"/>.</summary>
    public GameObject ProjectilePrefab { get; }

    /// <summary>Pooled muzzle spit flash VFX spawned when firing.</summary>
    public GameObject ProjectileMuzzleVfxPrefab { get; }

    /// <summary>Optional muzzle transform (defaults to enemy root).</summary>
    public Transform FirePoint { get; }

    /// <summary>Fallback delay before firing if no animation event arrives first.</summary>
    public float WindupDuration { get; }

    /// <summary>Brief follow-through duration after firing.</summary>
    public float RecoveryDuration { get; }

    /// <summary>Initial launch speed of spawned projectiles.</summary>
    public float ProjectileSpeed { get; }

    /// <summary>Health masks deducted when a projectile hits the player.</summary>
    public float ProjectileDamage { get; }

    /// <summary>Gravity scale applied to fired projectiles.</summary>
    public float ProjectileGravityScale { get; }

    /// <summary>Maximum launch-speed multiplier permitted when solving arcs to elevated targets.</summary>
    public float MaxBallisticSpeedBoost { get; }

    /// <summary>Angular offset in degrees applied to align muzzle VFX sprite orientation with launch direction.</summary>
    public float MuzzleVfxAngleOffset { get; }

    /// <summary>
    /// Initializes a new <see cref="RangedAttackConfig"/> instance.
    /// </summary>
    /// <param name="projectilePrefab">Pooled prefab carrying <see cref="EnemyProjectile"/>.</param>
    /// <param name="projectileMuzzleVfxPrefab">Pooled muzzle spit flash VFX spawned when firing.</param>
    /// <param name="firePoint">Optional muzzle transform (defaults to enemy root).</param>
    /// <param name="windupDuration">Fallback delay before firing if no animation event arrives first.</param>
    /// <param name="recoveryDuration">Brief follow-through duration after firing.</param>
    /// <param name="projectileSpeed">Initial launch speed of spawned projectiles.</param>
    /// <param name="projectileDamage">Health masks deducted when a projectile hits the player.</param>
    /// <param name="projectileGravityScale">Gravity scale applied to fired projectiles.</param>
    /// <param name="maxBallisticSpeedBoost">Maximum launch-speed multiplier permitted when solving arcs to elevated targets.</param>
    /// <param name="muzzleVfxAngleOffset">Angular offset in degrees applied to align muzzle VFX sprite orientation with launch direction.</param>
    public RangedAttackConfig(
        GameObject projectilePrefab,
        GameObject projectileMuzzleVfxPrefab,
        Transform firePoint,
        float windupDuration = 0.85f,
        float recoveryDuration = 0.25f,
        float projectileSpeed = 9f,
        float projectileDamage = 1f,
        float projectileGravityScale = 0.75f,
        float maxBallisticSpeedBoost = 1.35f,
        float muzzleVfxAngleOffset = 180f)
    {
        ProjectilePrefab = projectilePrefab;
        ProjectileMuzzleVfxPrefab = projectileMuzzleVfxPrefab;
        FirePoint = firePoint;
        WindupDuration = windupDuration;
        RecoveryDuration = recoveryDuration;
        ProjectileSpeed = projectileSpeed;
        ProjectileDamage = projectileDamage;
        ProjectileGravityScale = projectileGravityScale;
        MaxBallisticSpeedBoost = maxBallisticSpeedBoost;
        MuzzleVfxAngleOffset = muzzleVfxAngleOffset;
    }
}

/// <summary>
/// Ranged attack wind-up and projectile release state for <see cref="Enemy_Puffcap"/>,
/// supporting both Animator events and a safe fallback timer so missing events never stall AI.
/// </summary>
public class Enemy_RangedAttackState : EnemyState
{
    private const float ProjectileZOffset = -0.015f;

    private readonly Func<EnemyState> getReturnHoverState;
    private readonly RangedAttackConfig config;

    private Transform target;
    private Collider2D targetCollider;
    private float elapsed;
    private float postFireTimer;
    private bool hasFired;

    /// <summary>
    /// Initializes a ranged spit attack state.
    /// </summary>
    /// <param name="enemy">Owning enemy controller.</param>
    /// <param name="stateMachine">Parent state machine.</param>
    /// <param name="animBoolName">Animator bool active during wind-up and fire.</param>
    /// <param name="getReturnHoverState">Factory returning spacing state resumed after firing.</param>
    /// <param name="config">Immutable ranged projectile and muzzle VFX configuration.</param>
    public Enemy_RangedAttackState(
        Enemy enemy,
        StateMachine stateMachine,
        string animBoolName,
        Func<EnemyState> getReturnHoverState,
        in RangedAttackConfig config) : base(enemy, stateMachine, animBoolName)
    {
        this.getReturnHoverState = getReturnHoverState;
        this.config = config;
    }

    /// <summary>
    /// Assigns the target transform aimed at when the projectile fires.
    /// </summary>
    /// <param name="playerTarget">Tracked player transform.</param>
    public void SetTarget(Transform playerTarget)
    {
        target = playerTarget;
        targetCollider = playerTarget != null ? playerTarget.GetComponent<Collider2D>() : null;
    }

    /// <summary>
    /// Resets wind-up timers and faces the player.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        elapsed = 0f;
        postFireTimer = config.RecoveryDuration;
        hasFired = false;

        if (rb != null) rb.gravityScale = 0f;
        if (target != null) enemy.HandleFlip(target.position.x - enemy.transform.position.x);
    }

    /// <summary>
    /// Fires the projectile upon receiving an <c>AttackTrigger</c> animation event if not yet fired.
    /// </summary>
    /// <param name="triggerName">Named animation trigger string.</param>
    public override void AnimationTrigger(string triggerName)
    {
        base.AnimationTrigger(triggerName);
        if (!hasFired && triggerName == "AttackTrigger")
        {
            FireProjectile();
        }
    }

    /// <summary>
    /// Slows movement during wind-up, triggers fallback shot if no animation event fired, and exits after recovery.
    /// </summary>
    public override void Update()
    {
        base.Update();

        enemy.SetMovementVelocity(0f, 0f, allowFlip: false);

        if (!hasFired)
        {
            elapsed += Time.deltaTime;
            if (elapsed >= config.WindupDuration)
            {
                FireProjectile();
            }
            return;
        }

        postFireTimer -= Time.deltaTime;
        if (postFireTimer <= 0f || triggerCalled)
        {
            EnemyState nextState = getReturnHoverState != null ? getReturnHoverState() : null;
            if (nextState != null) stateMachine.ChangeState(nextState);
        }
    }

    private void FireProjectile()
    {
        hasFired = true;
        enemy.EnemyAudio?.PlayAttack();
        if (config.ProjectilePrefab == null) return;

        Vector3 spawnPos = config.FirePoint != null ? config.FirePoint.position : enemy.transform.position;
        Vector2 launchVelocity = ResolveLaunchVelocity(spawnPos);
        Vector3 projectilePos = new Vector3(spawnPos.x, spawnPos.y, ProjectileZOffset);

        GameObject instance = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(config.ProjectilePrefab, projectilePos, Quaternion.identity)
            : UnityEngine.Object.Instantiate(config.ProjectilePrefab, projectilePos, Quaternion.identity);

        if (config.ProjectileMuzzleVfxPrefab != null)
        {
            float angle = Mathf.Atan2(launchVelocity.y, launchVelocity.x) * Mathf.Rad2Deg + config.MuzzleVfxAngleOffset;
            Quaternion muzzleRot = Quaternion.Euler(0f, 0f, angle);
            if (PoolManager.HasInstance)
            {
                PoolManager.Instance.Spawn(config.ProjectileMuzzleVfxPrefab, projectilePos, muzzleRot);
            }
            else
            {
                UnityEngine.Object.Instantiate(config.ProjectileMuzzleVfxPrefab, projectilePos, muzzleRot);
            }
        }

        if (instance == null) return;

        EnemyProjectile projectile = instance.GetComponent<EnemyProjectile>();
        if (projectile != null)
        {
            projectile.Initialize(launchVelocity, config.ProjectileDamage, config.ProjectileGravityScale);
        }
    }

    private Vector2 ResolveLaunchVelocity(Vector3 spawnPos)
    {
        if (target == null)
        {
            return new Vector2(enemy.facingDir * config.ProjectileSpeed, 0f);
        }

        Vector3 aimTarget = target.position;
        if (targetCollider != null && targetCollider.enabled)
        {
            aimTarget = targetCollider.bounds.center;
        }

        return BallisticUtility.SolveLowArcVelocity(
            spawnPos,
            aimTarget,
            config.ProjectileSpeed,
            config.ProjectileGravityScale,
            config.MaxBallisticSpeedBoost);
    }
}
