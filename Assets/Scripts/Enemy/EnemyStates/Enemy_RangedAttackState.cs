using System;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Ranged attack wind-up and projectile release state for <see cref="Enemy_AspidHunter"/>,
/// supporting both Animator events and a safe fallback timer so missing events never stall AI.
/// </summary>
public class Enemy_RangedAttackState : EnemyState
{
    private readonly Func<EnemyState> getReturnHoverState;
    private readonly GameObject projectilePrefab;
    private readonly Transform firePoint;
    private readonly float windupDuration;
    private readonly float recoveryDuration;
    private readonly float projectileSpeed;
    private readonly float projectileDamage;
    private readonly float projectileGravityScale;

    private Transform target;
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
    /// <param name="projectilePrefab">Pooled prefab carrying <see cref="EnemyProjectile"/>.</param>
    /// <param name="firePoint">Optional muzzle transform (defaults to enemy root).</param>
    /// <param name="windupDuration">Fallback delay before firing if no animation event arrives first.</param>
    /// <param name="recoveryDuration">Brief follow-through duration after firing.</param>
    /// <param name="projectileSpeed">Initial launch speed of spawned projectiles.</param>
    /// <param name="projectileDamage">Mask damage inflicted on player hit.</param>
    /// <param name="projectileGravityScale">Gravity scale applied to fired projectiles.</param>
    public Enemy_RangedAttackState(
        Enemy enemy,
        StateMachine stateMachine,
        string animBoolName,
        Func<EnemyState> getReturnHoverState,
        GameObject projectilePrefab,
        Transform firePoint,
        float windupDuration = 0.35f,
        float recoveryDuration = 0.25f,
        float projectileSpeed = 5.5f,
        float projectileDamage = 1f,
        float projectileGravityScale = 0f) : base(enemy, stateMachine, animBoolName)
    {
        this.getReturnHoverState = getReturnHoverState;
        this.projectilePrefab = projectilePrefab;
        this.firePoint = firePoint;
        this.windupDuration = windupDuration;
        this.recoveryDuration = recoveryDuration;
        this.projectileSpeed = projectileSpeed;
        this.projectileDamage = projectileDamage;
        this.projectileGravityScale = projectileGravityScale;
    }

    /// <summary>
    /// Assigns the target transform aimed at when the projectile fires.
    /// </summary>
    /// <param name="playerTarget">Tracked player transform.</param>
    public void SetTarget(Transform playerTarget)
    {
        target = playerTarget;
    }

    /// <summary>
    /// Resets wind-up timers and faces the player.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        elapsed = 0f;
        postFireTimer = recoveryDuration;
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
            if (elapsed >= windupDuration)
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
        if (projectilePrefab == null) return;

        Vector3 spawnPos = firePoint != null ? firePoint.position : enemy.transform.position;
        Vector2 aimDir = ResolveAimDirection(spawnPos);

        GameObject instance = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(projectilePrefab, spawnPos, Quaternion.identity)
            : UnityEngine.Object.Instantiate(projectilePrefab, spawnPos, Quaternion.identity);

        if (instance == null) return;

        EnemyProjectile projectile = instance.GetComponent<EnemyProjectile>();
        if (projectile != null)
        {
            projectile.Initialize(aimDir * projectileSpeed, projectileDamage, projectileGravityScale);
        }
    }

    private Vector2 ResolveAimDirection(Vector3 spawnPos)
    {
        if (target == null) return Vector2.right * enemy.facingDir;

        Vector3 aimTarget = target.position;
        Collider2D col = target.GetComponent<Collider2D>();
        if (col != null) aimTarget = col.bounds.center;

        Vector2 delta = (Vector2)(aimTarget - spawnPos);
        return delta.sqrMagnitude > 0.001f ? delta.normalized : Vector2.right * enemy.facingDir;
    }
}
