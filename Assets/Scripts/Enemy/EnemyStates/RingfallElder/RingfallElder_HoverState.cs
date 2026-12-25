using UnityEngine;

/// <summary>
/// Continuous horizontal pendulum-sweep hover state for <see cref="Boss_RingfallElder"/>
/// (export_alt <c>GG_Ghost_Hu :: Movement</c>: Left &lt;-&gt; Right arena sweep, speedMax = 8, attack wait 1.0..1.5 s).
/// </summary>
public class RingfallElder_HoverState : EnemyState
{
    private readonly Boss_RingfallElder boss;
    private Vector2 currentVel;
    private float attackTimer;

    public RingfallElder_HoverState(Boss_RingfallElder boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        base.Enter();
        currentVel = rb != null ? rb.linearVelocity : Vector2.zero;
        attackTimer = Random.Range(1.0f, 1.5f);
        boss.EnemyAudio?.SetMovementLoop(true);
    }

    public override void Update()
    {
        base.Update();
        boss.TickRoarLock(Time.deltaTime);

        if (boss.IsRoarLocked)
        {
            boss.EnemyAudio?.SetMovementLoop(false);
            return;
        }

        if (boss.Target == null)
        {
            if (boss.TryDetectPlayer(out Transform detected, boss.DetectionRadius))
            {
                boss.SetTarget(detected);
            }
            else
            {
                return;
            }
        }

        boss.ForceFaceTarget(boss.Target.position);

        Vector2 endpoint = boss.SweepingLeft ? boss.LeftEndpoint : boss.RightEndpoint;
        if (Mathf.Abs(boss.transform.position.x - endpoint.x) <= 1.2f)
        {
            boss.SweepingLeft = !boss.SweepingLeft;
        }

        attackTimer -= Time.deltaTime;
        if (attackTimer <= 0f)
        {
            boss.PickNextAttack();
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (boss.IsRoarLocked)
        {
            boss.SetMovementVelocity(0f, 0f, allowFlip: false);
            return;
        }
        Vector2 endpoint = boss.SweepingLeft ? boss.LeftEndpoint : boss.RightEndpoint;
        Vector2 targetPoint = boss.ClampFlyingPosition(
            endpoint,
            boss.ArenaBounds,
            Enemy.FlyingTerrainClearance);

        // export_alt GG_Ghost_Hu :: Movement -> ChaseObject(speedMax = 8.0, acceleration = 0.5 per 0.02s step)
        float accel = 0.5f * (Time.fixedDeltaTime / 0.02f);
        if (rb != null)
        {
            currentVel = rb.linearVelocity;
        }

        currentVel.x += boss.transform.position.x < targetPoint.x ? accel : -accel;
        currentVel.x = Mathf.Clamp(currentVel.x, -8f, 8f);

        currentVel.y += boss.transform.position.y < targetPoint.y ? accel : -accel;
        currentVel.y = Mathf.Clamp(currentVel.y, -8f, 8f);

        if (boss.ArenaBounds.IsResolved)
        {
            if (boss.transform.position.y >= boss.ArenaBounds.CeilingY - 1.2f && currentVel.y > 0f)
            {
                currentVel.y = 0f;
            }
            else if (boss.transform.position.y <= boss.ArenaBounds.FloorY + 2.0f && currentVel.y < 0f)
            {
                currentVel.y = 0f;
            }
        }

        currentVel = boss.DeflectFlyVelocityFromWalls(currentVel, Enemy.FlyingTerrainClearance);
        boss.SetMovementVelocity(currentVel.x, currentVel.y, allowFlip: false);
    }
}
