using UnityEngine;

/// <summary>
/// Radial/spiral fireball burst state unlocked by <see cref="Enemy_BloomflameDread"/> (Grimmkin Nightmare).
/// </summary>
public class Bloomflame_SpiralState : EnemyState
{
    private const float ThrowClipDuration = 0.25f;

    private readonly Enemy_BloomflameBase flame;
    private int phase;
    private float timer;
    private bool returnedToIdle;

    public Bloomflame_SpiralState(Enemy_BloomflameBase flame, StateMachine stateMachine, string animBoolName)
        : base(flame, stateMachine, animBoolName)
    {
        this.flame = flame;
    }

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        returnedToIdle = false;
        timer = flame.SpiralAnticDuration;
        flame.SetExclusiveAnimBool("throwAntic");
        flame.PlaySpiralPrepareSfx();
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
            timer = flame.SpiralRecoverDuration;
            flame.SetExclusiveAnimBool("throw");
            flame.FireSpiralBurst();
        }
        else if (phase == 1 && !returnedToIdle && timer <= flame.SpiralRecoverDuration - ThrowClipDuration)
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
