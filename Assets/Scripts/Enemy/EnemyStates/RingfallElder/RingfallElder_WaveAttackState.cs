using UnityEngine;

/// <summary>
/// Simultaneous formation ring-summoning attack for <see cref="Boss_RingfallElder"/>
/// (export_alt <c>GG_Ghost_Hu :: Attacking</c>: Antic -> Ring Antic 0.55 s -> Attack Slam 0.25 s -> Recover).
/// </summary>
public class RingfallElder_WaveAttackState : EnemyState
{
    private readonly Boss_RingfallElder boss;
    private int phase; // 0 = ring antic (0.55s), 1 = attack slam (0.25s), 2 = recover (0.30s)
    private float timer;
    private bool slamImpulsePending;

    public RingfallElder_WaveAttackState(Boss_RingfallElder boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        timer = 0.55f;
        slamImpulsePending = false;
        boss.SetExclusiveAnimBool("attackAntic");
        boss.PlayAttackSfx();
        boss.SpawnExactFormationWave();
    }

    public override void Exit()
    {
        base.Exit();
        boss.ClearAllAnimBools();
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;

        if (phase == 0 && timer <= 0f)
        {
            phase = 1;
            timer = 0.25f;
            slamImpulsePending = true;
            boss.SetExclusiveAnimBool("attack");
        }
        else if (phase == 1 && timer <= 0f)
        {
            phase = 2;
            timer = 0.30f;
            boss.Flip();
            boss.SetExclusiveAnimBool("idle");
        }
        else if (phase == 2 && timer <= 0f)
        {
            stateMachine.ChangeState(boss.HoverState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        float decelFactor = Mathf.Pow(0.90f, Time.fixedDeltaTime / 0.02f);

        if (phase == 0)
        {
            Vector2 v = rb.linearVelocity * decelFactor;
            if (v.sqrMagnitude < 0.01f) v = Vector2.zero;
            boss.SetMovementVelocity(v.x, v.y, allowFlip: false);
        }
        else if (phase == 1)
        {
            if (slamImpulsePending)
            {
                slamImpulsePending = false;
                float vy = (boss.ArenaBounds.IsResolved && boss.transform.position.y <= boss.ArenaBounds.FloorY + 2.5f)
                    ? 0f
                    : -10f;
                boss.SetMovementVelocity(0f, vy, allowFlip: false);
                return;
            }

            float dampedY = rb.linearVelocity.y * decelFactor;
            if (boss.ArenaBounds.IsResolved && boss.transform.position.y <= boss.ArenaBounds.FloorY + 2.0f && dampedY < 0f)
            {
                dampedY = 0f;
            }
            boss.SetMovementVelocity(0f, dampedY, allowFlip: false);
        }
        else
        {
            Vector2 v = rb.linearVelocity * decelFactor;
            if (v.sqrMagnitude < 0.01f) v = Vector2.zero;
            boss.SetMovementVelocity(v.x, v.y, allowFlip: false);
        }
    }
}
