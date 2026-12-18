using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Handles mid-air Super Dash manual deceleration and trail dissipation before regaining aerial control.
/// </summary>
public class Player_AstralSurgeBrakeState : PlayerState
{
    public override bool CanGaleStepDuringState => false;

    public Player_AstralSurgeBrakeState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        stateTimer = player.astralSurgeBrakeMaxDuration;

        EventBus.Publish(new CameraShakeEvent(player.astralSurgeBrakeCameraTrauma));
        player.playerVfx.PlayAstralSurgeTrailEndVfx(player.transform.position, player.transform.rotation, player.facingDir);
        player.playerAudio?.PlayAstralSurgeBrake();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        float factor = Mathf.Pow(player.astralSurgeBrakeDeceleration, Time.fixedDeltaTime / 0.02f);
        float nextX = rb.linearVelocity.x * factor;
        if (Mathf.Abs(nextX) < 0.05f) nextX = 0f;
        rb.linearVelocity = new Vector2(nextX, 0f);
    }

    public override void Update()
    {
        base.Update();

        if (triggerCalled || stateTimer <= 0f)
        {
            stateMachine.ChangeState(player.groundDetected ? (EntityState)player.idleState : player.fallState);
        }
    }

    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
        player.canAirGaleStep = true;
        player.canSeraphJump = true;
    }
}
