using UnityEngine;

/// <summary>
/// Executes a fixed-speed horizontal dash at zero gravity until duration expiry or forward wall contact.
/// </summary>
public class Player_DashState : PlayerState
{
    private float originalGravityScale;
    private float dashTimer;
    private int dashDir;

    /// <summary>
    /// Gets whether dashing is permitted while already dashing; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    /// <summary>
    /// Initializes a new horizontal dash state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_DashState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Records dash cooldown/air-dash usage, locks gravity, updates facing and wall detection, and spawns dash VFX.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        player.ResetFallTimer();
        player.lastDashTime = Time.time;
        if (!player.groundDetected)
        {
            player.canAirDash = false;
        }

        dashDir = player.moveInput.x != 0 ? (int)Mathf.Sign(player.moveInput.x) : player.facingDir;
        dashTimer = player.dashDuration;

        originalGravityScale = rb.gravityScale;
        rb.gravityScale = 0;

        player.SetVelocity(player.dashSpeed * dashDir, 0);
        player.HandleFlip(dashDir);
        player.RefreshWallDetection();

        player.playerVfx.PlayDashVfx(player.transform.position, player.transform.rotation, player.facingDir);
        player.playerAudio?.PlayDash();
        if (player.groundDetected)
        {
            player.playerVfx.PlayDashPuffVfx(player.GetFeetPosition(), player.facingDir);
        }
    }

    /// <summary>
    /// Advances the dash timer and maintains constant horizontal dash speed.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        dashTimer -= Time.fixedDeltaTime;

        player.SetVelocity(player.dashSpeed * dashDir, 0);
    }

    /// <summary>
    /// Aborts on forward wall contact or exits cleanly into run, dash-to-idle, or fall states upon timer completion.
    /// </summary>
    public override void Update()
    {
        base.Update();

        CancelDashIfNeeded();

        if (dashTimer < 0)
        {
            if (player.groundDetected)
            {
                if (player.moveInput.x != 0)
                    stateMachine.ChangeState(player.runState);
                else
                    stateMachine.ChangeState(player.dashToIdleState);
            }
            else
            {
                stateMachine.ChangeState(player.fallState);
            }
        }
    }

    /// <summary>
    /// Clears horizontal momentum and restores the player's pre-dash gravity scale.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        player.SetVelocity(0, 0);

        rb.gravityScale = originalGravityScale;
    }

    private void CancelDashIfNeeded()
    {
        if (player.wallDetected && player.facingDir == dashDir)
        {
            if (player.groundDetected)
            {
                stateMachine.ChangeState(player.idleState);
            }
            else
            {
                stateMachine.ChangeState(player.wallSlideState);
            }
        }
    }
}
