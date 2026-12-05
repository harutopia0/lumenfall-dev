using UnityEngine;

/// <summary>
/// Airborne spacing state for <see cref="Enemy_Puffcap"/> that backs away when the player gets too close,
/// advances when out of preferred range, and transitions to ranged spitting on cooldown.
/// </summary>
public class Enemy_RangedHoverState : EnemyState
{
    private readonly EnemyState idleHoverState;
    private readonly Enemy_RangedAttackState attackState;
    private readonly float preferredMinDistance;
    private readonly float preferredMaxDistance;
    private readonly float fireCooldown;
    private readonly float hoverSpeed;
    private readonly float bobAmplitude;
    private readonly float bobFrequency;

    private Transform target;
    private float fireTimer;
    private float bobTimer;

    /// <summary>
    /// Initializes a ranged spacing state.
    /// </summary>
    /// <param name="enemy">Owning enemy controller.</param>
    /// <param name="stateMachine">Parent state machine.</param>
    /// <param name="animBoolName">Animator bool active while spacing.</param>
    /// <param name="idleHoverState">Idle patrol hover state entered if player escapes.</param>
    /// <param name="attackState">Projectile fire state entered when cooldown elapses.</param>
    /// <param name="preferredMinDistance">Minimum distance before backing away from player.</param>
    /// <param name="preferredMaxDistance">Maximum distance before closing toward player.</param>
    /// <param name="fireCooldown">Seconds between ranged attacks.</param>
    /// <param name="hoverSpeed">Airborne spacing adjustment speed.</param>
    /// <param name="bobAmplitude">Vertical sinusoidal bobbing speed amplitude during ranged spacing.</param>
    /// <param name="bobFrequency">Oscillation frequency in radians per second.</param>
    public Enemy_RangedHoverState(
        Enemy enemy,
        StateMachine stateMachine,
        string animBoolName,
        EnemyState idleHoverState,
        Enemy_RangedAttackState attackState,
        float preferredMinDistance = 4.5f,
        float preferredMaxDistance = 8.5f,
        float fireCooldown = 1.8f,
        float hoverSpeed = 3.2f,
        float bobAmplitude = 0.7f,
        float bobFrequency = 3f) : base(enemy, stateMachine, animBoolName)
    {
        this.idleHoverState = idleHoverState;
        this.attackState = attackState;
        this.preferredMinDistance = preferredMinDistance;
        this.preferredMaxDistance = preferredMaxDistance;
        this.fireCooldown = fireCooldown;
        this.hoverSpeed = hoverSpeed;
        this.bobAmplitude = bobAmplitude;
        this.bobFrequency = bobFrequency;
    }

    /// <summary>
    /// Assigns the active player target before entering ranged combat.
    /// </summary>
    /// <param name="playerTarget">Tracked player transform.</param>
    public void SetTarget(Transform playerTarget)
    {
        target = playerTarget;
    }

    /// <summary>
    /// Resets airborne zero-gravity movement and primes the initial shot delay.
    /// </summary>
    public override void Enter()
    {
        base.Enter();
        if (rb != null) rb.gravityScale = 0f;
        fireTimer = Mathf.Min(fireTimer <= 0f ? fireCooldown * 0.45f : fireTimer, fireCooldown);
        enemy.EnemyAudio?.SetMovementLoop(true);
    }

    public override void Exit()
    {
        enemy.EnemyAudio?.SetMovementLoop(false);
        base.Exit();
    }

    /// <summary>
    /// Maintains spacing relative to the player and triggers <see cref="Enemy_RangedAttackState"/> when ready.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (target == null || Vector2.Distance(enemy.transform.position, target.position) > enemy.LoseAggroRadius)
        {
            stateMachine.ChangeState(idleHoverState);
            return;
        }

        Vector2 toTarget = (Vector2)(target.position - enemy.transform.position);
        float distance = toTarget.magnitude;
        enemy.HandleFlip(toTarget.x);

        bobTimer += Time.deltaTime;
        Vector2 desiredVel = ComputeSpacingVelocity(toTarget, distance);
        enemy.SetMovementVelocity(desiredVel.x, desiredVel.y, allowFlip: false);

        fireTimer -= Time.deltaTime;
        if (fireTimer <= 0f && enemy.HasLineOfSight(enemy.transform.position, target.position))
        {
            fireTimer = fireCooldown;
            attackState.SetTarget(target);
            stateMachine.ChangeState(attackState);
        }
    }

    private Vector2 ComputeSpacingVelocity(Vector2 toTarget, float distance)
    {
        Vector2 dir = distance > 0.001f ? toTarget / distance : Vector2.right * enemy.facingDir;
        float verticalBob = Mathf.Sin(bobTimer * bobFrequency) * bobAmplitude;

        if (distance < preferredMinDistance)
        {
            return new Vector2(-dir.x * hoverSpeed * 0.85f, -dir.y * hoverSpeed * 0.6f + verticalBob);
        }

        if (distance > preferredMaxDistance)
        {
            return new Vector2(dir.x * hoverSpeed, dir.y * hoverSpeed * 0.8f + verticalBob);
        }

        return new Vector2(0f, verticalBob);
    }
}
