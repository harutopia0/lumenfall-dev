using UnityEngine;

/// <summary>
/// Executes Monarch Wings mid-air double jump with variable jump-cut and wing burst VFX.
/// </summary>
public class Player_DoubleJumpState : Player_AiredState
{
    private bool isJumpCut;

    /// <summary>
    /// Initializes a new double jump state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_DoubleJumpState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Consumes the mid-air jump charge, applies upward impulse (with jump-cut if released early), and plays wing VFX.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        isJumpCut = false;
        player.canDoubleJump = false;

        if (!input.Player.Jump.IsPressed())
        {
            isJumpCut = true;
            player.SetVelocity(rb.linearVelocity.x, player.doubleJumpForce * player.jumpCutMultiplier);
        }
        else
        {
            player.SetVelocity(rb.linearVelocity.x, player.doubleJumpForce);
        }

        player.playerVfx.PlayDoubleJumpWingsVfx();
        player.playerAudio?.PlayDoubleJump();
    }

    /// <summary>
    /// Applies jump-cut scaling if Jump is released while still ascending, alongside airborne steering.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        if (!isJumpCut && !input.Player.Jump.IsPressed() && rb.linearVelocity.y > 0)
        {
            isJumpCut = true;
            player.SetVelocity(rb.linearVelocity.x, rb.linearVelocity.y * player.jumpCutMultiplier);
        }
    }

    /// <summary>
    /// Transitions into <see cref="Player.fallState"/> once vertical velocity becomes downward.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (rb.linearVelocity.y < 0)
        {
            stateMachine.ChangeState(player.fallState);
        }
    }
}
