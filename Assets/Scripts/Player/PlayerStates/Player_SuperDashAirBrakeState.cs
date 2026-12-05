using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Handles mid-air Super Dash manual deceleration and trail dissipation before regaining aerial control.
/// </summary>
public class Player_SuperDashAirBrakeState : PlayerState
{
    /// <summary>
    /// Gets whether dashing is permitted during air-brake recovery; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    /// <summary>
    /// Initializes a new Super Dash air-brake state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_SuperDashAirBrakeState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Keeps zero gravity, triggers camera shake, spawns trail-end VFX/SFX, and starts exponential horizontal braking.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        stateTimer = player.superDashAirBrakeMaxDuration;

        EventBus.Publish(new CameraShakeEvent(player.superDashAirBrakeCameraTrauma));
        player.playerVfx.PlaySuperDashTrailEndVfx(player.transform.position, player.transform.rotation, player.facingDir);
        player.playerAudio?.PlaySuperDashAirBrake();
    }

    /// <summary>
    /// Applies frame-rate-independent exponential horizontal deceleration matching <c>DecelerateV2 (0.9f @ 50Hz)</c>.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        float factor = Mathf.Pow(player.superDashAirBrakeDeceleration, Time.fixedDeltaTime / 0.02f);
        float nextX = rb.linearVelocity.x * factor;
        if (Mathf.Abs(nextX) < 0.05f) nextX = 0f;
        rb.linearVelocity = new Vector2(nextX, 0f);
    }

    /// <summary>
    /// Transitions into <see cref="Player.idleState"/> or <see cref="Player.fallState"/> once air-brake completes.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (triggerCalled || stateTimer <= 0f)
        {
            stateMachine.ChangeState(player.groundDetected ? (EntityState)player.idleState : player.fallState);
        }
    }

    /// <summary>
    /// Restores default gravity and refreshes aerial movement charges upon regaining control.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
        player.canAirDash = true;
        player.canDoubleJump = true;
    }
}
