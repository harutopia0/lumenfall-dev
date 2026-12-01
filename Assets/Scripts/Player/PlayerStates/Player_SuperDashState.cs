using UnityEngine;

/// <summary>
/// Sustains high-speed horizontal Super Dash flight at zero gravity until cancelled mid-air or halted by a forward wall.
/// </summary>
public class Player_SuperDashState : PlayerState
{
    private int launchDir;

    /// <summary>
    /// Gets whether regular dashing is permitted during Super Dash flight; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    /// <summary>
    /// Initializes a new Super Dash flight state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_SuperDashState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Suspends gravity, restores air dash, flips away from a wall if wall-charged, refreshes sensors, and activates flight VFX.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        rb.gravityScale = 0;
        player.canAirDash = true;

        if (player.wallDetected)
        {
            player.Flip();
        }
        else
        {
            player.RefreshWallDetection();
        }

        launchDir = player.facingDir;

        player.playerVfx.PlaySuperDashBurstVfx(player.transform.position, player.transform.rotation, launchDir);
        player.playerVfx.SetSuperDashTrail(true);
    }

    /// <summary>
    /// Drives constant horizontal flight speed along <see cref="launchDir"/>.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        player.SetVelocity(launchDir * player.superDashSpeed, 0);
    }

    /// <summary>
    /// Handles manual Jump/Dash air-brake cancellation and forward wall-impact detection.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (input.Player.Jump.WasPressedThisFrame() || input.Player.Dash.WasPressedThisFrame())
        {
            stateMachine.ChangeState(player.superDashAirBrakeState);
            return;
        }

        if (player.wallDetected && player.facingDir == launchDir)
        {
            stateMachine.ChangeState(player.superDashHitWallState);
            return;
        }
    }

    /// <summary>
    /// Disables Super Dash trail VFX and restores default gravity scale upon exit.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        player.playerVfx.SetSuperDashTrail(false);
        rb.gravityScale = player.defaultGravityScale;
    }
}
