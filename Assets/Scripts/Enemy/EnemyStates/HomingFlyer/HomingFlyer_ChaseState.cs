using UnityEngine;

/// <summary>
/// Homing pursuit state for <see cref="Enemy_HomingFlyer"/> (Folly / Mage Balloon).
/// Smoothly accelerates toward the player and retains aggro for <c>AttentionSpan</c> (6 s) out of sight.
/// </summary>
public class HomingFlyer_ChaseState : EnemyState
{
    private const float StopDecelDuration = 1.0f;

    private readonly Enemy_HomingFlyer flyer;
    private Vector2 currentVel;
    private float outOfSightTimer;
    private int lastFacingDir;
    private float turnAnimTimer;
    private bool isStopping;
    private float stopTimer;

    public bool IsStopping => isStopping;

    public HomingFlyer_ChaseState(Enemy_HomingFlyer flyer, StateMachine stateMachine, string animBoolName)
        : base(flyer, stateMachine, animBoolName)
    {
        this.flyer = flyer;
    }

    public override void Enter()
    {
        base.Enter();
        currentVel = rb != null ? rb.linearVelocity : Vector2.zero;
        outOfSightTimer = flyer.AttentionSpan;
        lastFacingDir = flyer.facingDir;
        turnAnimTimer = 0f;
        isStopping = false;
        stopTimer = 0f;
        flyer.SetExclusiveAnimBool("chase");
        flyer.EnemyAudio?.SetMovementLoop(true);
    }

    public override void Exit()
    {
        base.Exit();
        flyer.SetAnimBoolSafe("chase", false);
        flyer.SetAnimBoolSafe("turnToChase", false);
        flyer.EnemyAudio?.SetMovementLoop(false);
    }

    public override void Update()
    {
        base.Update();
        if (flyer.facingDir != lastFacingDir)
        {
            lastFacingDir = flyer.facingDir;
            if (flyer.HasAnimParam("turnToChase"))
            {
                turnAnimTimer = 0.17f;
                flyer.SetExclusiveAnimBool("turnToChase");
            }
        }
        else if (turnAnimTimer > 0f)
        {
            turnAnimTimer -= Time.deltaTime;
            if (turnAnimTimer <= 0f)
            {
                flyer.SetExclusiveAnimBool("chase");
            }
        }

        if (flyer.Target == null)
        {
            stateMachine.ChangeState(flyer.IdleState);
            return;
        }

        float dist = Vector2.Distance(flyer.transform.position, flyer.Target.position);
        bool hasLos = dist <= flyer.DetectionRadius && flyer.HasLineOfSight(flyer.transform.position, flyer.Target.position);
        if (isStopping)
        {
            if (hasLos)
            {
                isStopping = false;
                outOfSightTimer = flyer.AttentionSpan;
                flyer.SetExclusiveAnimBool("chase");
                flyer.EnemyAudio?.SetMovementLoop(true);
                return;
            }

            stopTimer -= Time.deltaTime;
            if (stopTimer <= 0f)
            {
                flyer.SetTarget(null);
                stateMachine.ChangeState(flyer.IdleState);
            }
            return;
        }

        if (hasLos)
        {
            outOfSightTimer = flyer.AttentionSpan;
        }
        else
        {
            outOfSightTimer -= Time.deltaTime;
            if (outOfSightTimer <= 0f)
            {
                isStopping = true;
                stopTimer = StopDecelDuration;
                flyer.SetExclusiveAnimBool("idle");
                flyer.EnemyAudio?.SetMovementLoop(false);
            }
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (flyer.Target == null) return;

        if (isStopping)
        {
            currentVel = Vector2.MoveTowards(currentVel, Vector2.zero, flyer.ChaseAcceleration * 1.2f * Time.fixedDeltaTime);
            currentVel = flyer.DeflectFlyVelocityFromWalls(currentVel, 1.05f);
            flyer.SetMovementVelocity(currentVel.x, currentVel.y, allowFlip: false);
            return;
        }

        Vector2 dir = ((Vector2)flyer.Target.position - (Vector2)flyer.transform.position).normalized;
        Vector2 desired = dir * flyer.MoveSpeed;
        currentVel = Vector2.MoveTowards(currentVel, desired, flyer.ChaseAcceleration * Time.fixedDeltaTime);
        currentVel = flyer.DeflectFlyVelocityFromWalls(currentVel, 1.05f);
        flyer.SetMovementVelocity(currentVel.x, currentVel.y, allowFlip: true);
    }
}
