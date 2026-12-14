using UnityEngine;

/// <summary>
/// Horizontal dash-slash combo for <see cref="Enemy_MarrowDuelist"/>
/// (export_alt <c>Slash Antic 0.55s -> Dash 40 u/s (max 0.263s or DashSlashRange) -> Attack Slash (decelerate) -> Recover</c>).
/// </summary>
public class MarrowDuelist_DashSlashState : EnemyState
{
    private readonly Enemy_MarrowDuelist boss;
    private int phase; // 0 = antic, 1 = dash, 2 = slash, 3 = recover
    private float timer;
    private float currentVx;
    private int dashDir;

    public MarrowDuelist_DashSlashState(Enemy_MarrowDuelist boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        currentVx = 0f;
        timer = boss.SlashAnticDuration;
        if (boss.Target != null) boss.ForceFaceTarget(boss.Target.position);
        dashDir = boss.facingDir;
        boss.SetExclusiveAnimBool("attackAntic");
    }

    public override void Exit()
    {
        base.Exit();
        boss.SetAnimBoolSafe("attackAntic", false);
        boss.SetAnimBoolSafe("dash", false);
        boss.SetAnimBoolSafe("attackSlash", false);
        boss.SetAnimBoolSafe("idle", false);
        boss.DeactivateMeleeHitbox();
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;

        if (phase == 0 && timer <= 0f)
        {
            phase = 1;
            timer = boss.DashDuration;
            currentVx = dashDir * boss.DashSpeed;
            boss.SetExclusiveAnimBool("dash");
            boss.PlayDashSfx();
        }
        else if (phase == 1)
        {
            bool reachedTarget = boss.Target != null && (
                (dashDir > 0 && boss.transform.position.x >= boss.Target.position.x - 1.8f) ||
                (dashDir < 0 && boss.transform.position.x <= boss.Target.position.x + 1.8f));

            if (timer <= 0f || reachedTarget || boss.HitsArenaEdgeOrWall(dashDir, 1.3f))
            {
                phase = 2;
                timer = boss.SlashDuration;
                boss.SetExclusiveAnimBool("attackSlash");
                boss.ActivateMeleeHitbox();
                boss.PlaySwordSfx();
            }
        }
        else if (phase == 2 && timer <= 0f)
        {
            phase = 3;
            timer = boss.SlashRecoverDuration;
            boss.DeactivateMeleeHitbox();
            boss.SetExclusiveAnimBool("idle");
        }
        else if (phase == 3 && timer <= 0f)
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
            currentVx = dashDir * boss.DashSpeed;
        }
        else if (phase == 2 || phase == 3)
        {
            currentVx = Mathf.MoveTowards(currentVx, 0f, 110f * Time.fixedDeltaTime);
        }
        else
        {
            currentVx = 0f;
        }
        boss.SetMovementVelocity(currentVx, vy, allowFlip: false);
    }
}
