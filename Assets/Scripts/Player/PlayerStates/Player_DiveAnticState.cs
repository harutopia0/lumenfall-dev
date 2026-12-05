using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Handles Desolate Dive anticipation hop/hover before transitioning into downward dive plummet.
/// </summary>
public class Player_DiveAnticState : PlayerState
{
    /// <summary>
    /// Gets whether dashing is permitted during Dive anticipation; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    /// <summary>
    /// Initializes a new Desolate Dive anticipation state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_DiveAnticState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Reads Dive timing configuration, suspends gravity, applies upward lift + smooth DecelerateV2(0.95), and enables Q Charge VFX.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        player.ResetFallTimer();
        Player_Spells spells = player.spells;
        stateTimer = spells.DiveAnticDuration;

        rb.gravityScale = 0f;
        float initialLift = player.groundDetected ? spells.DiveHopForce : spells.DiveAirLiftForce;
        rb.linearVelocity = new Vector2(0f, initialLift);

        player.playerVfx.SetDiveChargeVfx(true);
        EventBus.Publish(new CameraShakeEvent(0.18f));
        player.playerAudio?.PlayDiveAntic();
    }

    /// <summary>
    /// Smoothly decelerates vertical lift using <c>DecelerateV2 (0.95f @ 50Hz)</c> before falling.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        float factor = Mathf.Pow(player.spells.DiveAnticDeceleration, Time.fixedDeltaTime / 0.02f);
        float nextY = rb.linearVelocity.y * factor;
        if (Mathf.Abs(nextY) < 0.05f) nextY = 0f;
        rb.linearVelocity = new Vector2(0f, nextY);
    }

    /// <summary>
    /// Transitions to <see cref="Player.diveFallState"/> once anticipation time elapses.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (stateTimer <= 0f)
        {
            stateMachine.ChangeState(player.diveFallState);
        }
    }

    /// <summary>
    /// Disables Q Charge VFX and restores gravity scale upon exiting anticipation.
    /// </summary>
    public override void Exit()
    {
        base.Exit();
        player.playerVfx.SetDiveChargeVfx(false);
        rb.gravityScale = player.defaultGravityScale;
    }
}
