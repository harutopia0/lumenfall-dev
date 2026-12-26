using UnityEngine;

/// <summary>
/// Idle / Move decision state for <see cref="Enemy_MarrowDuelist"/> (Soul Warrior / Mage Knight).
/// Paces toward or away from the player and selects DashSlash, CastOrb, SideTele, UpTeleStomp, or Evade.
/// </summary>
public class MarrowDuelist_IdleMoveState : EnemyState
{
    private readonly Enemy_MarrowDuelist boss;
    private float decisionTimer;
    private int moveDir;

    public MarrowDuelist_IdleMoveState(Enemy_MarrowDuelist boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        base.Enter();
        decisionTimer = Random.Range(boss.DecisionIntervalMin, boss.DecisionIntervalMax);
        boss.SetExclusiveAnimBool("idle");
        boss.EnemyAudio?.SetMovementLoop(false);
    }

    public override void Exit()
    {
        base.Exit();
        boss.SetAnimBoolSafe("idle", false);
        boss.SetAnimBoolSafe("run", false);
        boss.SetAnimBoolSafe("runBack", false);
        boss.EnemyAudio?.SetMovementLoop(false);
    }

    public override void Update()
    {
        base.Update();
        boss.TickRoarLock(Time.deltaTime);

        if (boss.IsRoarLocked)
        {
            moveDir = 0;
            boss.SetExclusiveAnimBool("idle");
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
                boss.SetExclusiveAnimBool("idle");
                return;
            }
        }

        boss.ForceFaceTarget(boss.Target.position);
        float dx = boss.Target.position.x - boss.transform.position.x;
        float absDx = Mathf.Abs(dx);

        // Reactive evade if player gets too close
        if (absDx <= boss.EvadeTriggerDistance && boss.CanEvade())
        {
            boss.MarkEvadeUsed();
            if (Random.value < 0.35f)
            {
                boss.EvadeState.Configure(televade: true);
            }
            else
            {
                boss.EvadeState.Configure(televade: false);
            }
            stateMachine.ChangeState(boss.EvadeState);
            return;
        }

        // Choose walk direction (approach or back off)
        if (absDx > boss.PreferredMaxDistance)
        {
            moveDir = dx >= 0f ? 1 : -1;
            boss.SetExclusiveAnimBool("run");
            boss.EnemyAudio?.SetMovementLoop(true);
        }
        else if (absDx < boss.PreferredMinDistance && !boss.HitsArenaEdgeOrWall(dx >= 0f ? -1 : 1, 1.3f))
        {
            moveDir = dx >= 0f ? -1 : 1;
            boss.SetExclusiveAnimBool("runBack");
            boss.EnemyAudio?.SetMovementLoop(true);
        }
        else
        {
            moveDir = 0;
            boss.SetExclusiveAnimBool("idle");
            boss.EnemyAudio?.SetMovementLoop(false);
        }

        decisionTimer -= Time.deltaTime;
        if (decisionTimer <= 0f)
        {
            boss.PickNextAttack();
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        float vy = rb != null ? rb.linearVelocity.y : 0f;
        float vx = boss.IsRoarLocked ? 0f : moveDir * boss.MoveSpeed;
        boss.SetMovementVelocity(vx, vy, allowFlip: false);
    }
}
