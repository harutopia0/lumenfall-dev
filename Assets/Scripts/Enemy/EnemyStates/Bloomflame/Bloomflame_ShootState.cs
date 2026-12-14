using UnityEngine;

/// <summary>
/// Fireball projectile attack state for <see cref="Enemy_BloomflameBase"/>.
/// Calls <see cref="Enemy_BloomflameBase.FireProjectilePattern"/> so each tier fires its own spread.
/// </summary>
public class Bloomflame_ShootState : EnemyState
{
    private const float ThrowClipDuration = 0.25f;

    private readonly Enemy_BloomflameBase flame;
    private int phase; // 0 = antic, 1 = recover
    private float timer;
    private bool returnedToIdle;

    public Bloomflame_ShootState(Enemy_BloomflameBase flame, StateMachine stateMachine, string animBoolName)
        : base(flame, stateMachine, animBoolName)
    {
        this.flame = flame;
    }

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        returnedToIdle = false;
        timer = flame.ShootAnticDuration;
        if (flame.Target != null) flame.ForceFaceTarget(flame.Target.position);
        flame.SetExclusiveAnimBool("throwAntic");
    }

    public override void Exit()
    {
        base.Exit();
        flame.ClearAllAnimBools();
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;

        if (phase == 0 && timer <= 0f)
        {
            phase = 1;
            returnedToIdle = false;
            timer = flame.ShootRecoverDuration;
            if (flame.Target != null) flame.ForceFaceTarget(flame.Target.position);
            flame.SetExclusiveAnimBool("throw");

            // export_alt Shoot L1/R1..L3/R3 fire horizontally along facingDir (0, +-45, +-22.5 deg)
            flame.FireProjectilePattern(new Vector2(flame.facingDir, 0f));
        }
        else if (phase == 1 && !returnedToIdle && timer <= flame.ShootRecoverDuration - ThrowClipDuration)
        {
            returnedToIdle = true;
            flame.SetExclusiveAnimBool("idle");
        }

        if (phase == 1 && timer <= 0f)
        {
            stateMachine.ChangeState(flame.TeleportState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        flame.SetMovementVelocity(0f, 0f, allowFlip: false);
    }
}
