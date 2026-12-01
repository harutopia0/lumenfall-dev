/// <summary>
/// Handles mid-air Super Dash manual deceleration and trail dissipation before entering fall state.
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
    /// Reduces forward speed to residual carry momentum and spawns the trail-end VFX.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        player.SetVelocity(player.facingDir * (player.moveSpeed * 0.4f), rb.linearVelocity.y);
        player.playerVfx.PlaySuperDashTrailEndVfx(player.transform.position, player.transform.rotation, player.facingDir);
    }

    /// <summary>
    /// Transitions into <see cref="Player.fallState"/> once the air-brake animation trigger completes.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (triggerCalled)
        {
            stateMachine.ChangeState(player.fallState);
        }
    }
}
