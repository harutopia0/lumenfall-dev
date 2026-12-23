using Lumenfall.Core;

/// <summary>
/// Handles wall collision crystal-shatter recovery at the end of Super Dash flight before transitioning to wall slide.
/// </summary>
public class Player_AstralSurgeImpactState : PlayerState
{
    private const float MaxDuration = 0.45f;

    public override bool CanGaleStepDuringState => false;

    public Player_AstralSurgeImpactState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        stateTimer = MaxDuration;
        rb.gravityScale = 0;
        player.SetVelocity(0, 0);

        player.playerVfx.PlayAstralSurgeBreakVfx(player.transform.position, player.transform.rotation, player.facingDir);
        player.playerVfx.PlayAstralSurgeWallHitVfx(player.transform.position, player.facingDir);
        player.playerAudio?.PlayAstralSurgeImpact();
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Big));
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        player.SetVelocity(0, 0);
    }

    public override void Update()
    {
        base.Update();

        if (triggerCalled || stateTimer <= 0f)
        {
            stateMachine.ChangeState((player.abilities == null || player.abilities.HasBriarGrip)
                ? (EntityState)player.briarClingState
                : player.fallState);
        }
    }

    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
    }
}
