using UnityEngine;

/// <summary>
/// Soul Orb casting state for <see cref="Enemy_MarrowDuelist"/> (export_alt Fire Speed = 20).
/// </summary>
public class MarrowDuelist_CastOrbState : EnemyState
{
    private readonly Enemy_MarrowDuelist boss;
    private float timer;
    private bool hasFired;

    public MarrowDuelist_CastOrbState(Enemy_MarrowDuelist boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        base.Enter();
        hasFired = false;
        timer = boss.CastAnticDuration;
        if (boss.Target != null) boss.ForceFaceTarget(boss.Target.position);
        boss.PlayMagicPrepareSfx();
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;
        if (!hasFired && timer <= 0f)
        {
            hasFired = true;
            timer = boss.CastCooldownDuration;
            boss.FireSoulOrb();
            boss.SetExclusiveAnimBool("idle");
        }
        else if (hasFired && timer <= 0f)
        {
            stateMachine.ChangeState(boss.IdleMoveState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        float vy = rb != null ? rb.linearVelocity.y : 0f;
        boss.SetMovementVelocity(0f, vy, allowFlip: false);
    }
}
