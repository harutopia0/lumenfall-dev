using UnityEngine;

/// <summary>
/// Reactive Evade / Televade state for <see cref="Enemy_MarrowDuelist"/>
/// (export_alt <c>Evade Antic -> Evade (25 decelerate) -> Recover</c> OR <c>Evade Tele -> TeleportState</c>).
/// </summary>
public class MarrowDuelist_EvadeState : EnemyState
{
    private readonly Enemy_MarrowDuelist boss;
    private bool useTelevade;
    private int phase; // 0 = antic, 1 = evade/televade, 2 = recover
    private float timer;
    private float currentVx;
    private int evadeDir;

    public MarrowDuelist_EvadeState(Enemy_MarrowDuelist boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public void Configure(bool televade) => useTelevade = televade;

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        currentVx = 0f;
        timer = boss.EvadeAnticDuration;
        if (boss.Target != null) boss.ForceFaceTarget(boss.Target.position);
        evadeDir = -boss.facingDir;
        boss.SetExclusiveAnimBool("evadeAntic");
    }

    public override void Exit()
    {
        base.Exit();
        boss.SetInvulnerable(false);
        boss.SetBodyVisible(true);
        boss.ClearAllAnimBools();
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;

        if (phase == 0 && timer <= 0f)
        {
            phase = 1;
            currentVx = evadeDir * boss.EvadeSpeed;
            if (useTelevade)
            {
                boss.SetExclusiveAnimBool("evadeTele");
                boss.SpawnTeleVfx();
                boss.PlayTeleportSfx();
                timer = 0.22f;
            }
            else
            {
                boss.SetExclusiveAnimBool("evade");
                boss.PlayDashSfx();
                timer = boss.EvadeDuration;
            }
        }
        else if (phase == 1 && timer <= 0f)
        {
            if (useTelevade)
            {
                boss.TeleportState.Configure(upStomp: Random.value < 0.5f);
                stateMachine.ChangeState(boss.TeleportState);
                return;
            }
            phase = 2;
            timer = boss.EvadeRecoverDuration;
            boss.SetExclusiveAnimBool("evadeRecover");
        }
        else if (phase == 2 && timer <= 0f)
        {
            stateMachine.ChangeState(boss.IdleMoveState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        float vy = rb != null ? rb.linearVelocity.y : 0f;
        if (phase == 1)
        {
            if (boss.HitsArenaEdgeOrWall(evadeDir, 1.3f))
            {
                currentVx = 0f;
            }
            else if (!useTelevade)
            {
                currentVx = Mathf.MoveTowards(currentVx, 0f, 50f * Time.fixedDeltaTime);
            }
            boss.SetMovementVelocity(currentVx, vy, allowFlip: false);
        }
        else
        {
            boss.SetMovementVelocity(0f, vy, allowFlip: false);
        }
    }
}
