/// <summary>
/// Handles wall collision crystal-shatter recovery at the end of Super Dash flight before transitioning to wall slide.
/// </summary>
public class Player_SuperDashHitWallState : PlayerState
{
    /// <summary>
    /// Gets whether dashing is permitted during Super Dash wall impact; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    /// <summary>
    /// Initializes a new Super Dash wall impact state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_SuperDashHitWallState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Freezes movement at the impact point and spawns crystal-shatter VFX.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        rb.gravityScale = 0;
        player.SetVelocity(0, 0);

        player.playerVfx.PlaySuperDashBreakVfx(player.transform.position, player.transform.rotation, player.facingDir);
        player.playerVfx.PlaySuperDashWallHitVfx(player.transform.position, player.facingDir);
        player.playerAudio?.PlaySuperDashHitWall();
    }

    /// <summary>
    /// Keeps the player pinned against the wall during physics steps.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        player.SetVelocity(0, 0);
    }

    /// <summary>
    /// Transitions into <see cref="Player.wallSlideState"/> once impact animation completes.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (triggerCalled)
        {
            stateMachine.ChangeState(player.wallSlideState);
        }
    }

    /// <summary>
    /// Restores default gravity scale after leaving the wall impact state.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
    }
}
