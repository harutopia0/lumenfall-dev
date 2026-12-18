using UnityEngine;

/// <summary>
/// Executes Seraph Wings mid-air double jump with variable jump-cut and wing burst VFX.
/// </summary>
public class Player_SeraphJumpState : Player_AiredState
{
    private bool isJumpCut;

    public Player_SeraphJumpState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        isJumpCut = false;
        player.canSeraphJump = false;

        if (!input.Player.Jump.IsPressed())
        {
            isJumpCut = true;
            player.SetVelocity(rb.linearVelocity.x, player.seraphJumpForce * player.jumpCutMultiplier);
        }
        else
        {
            player.SetVelocity(rb.linearVelocity.x, player.seraphJumpForce);
        }

        player.playerVfx.PlaySeraphWingsVfx();
        player.playerAudio?.PlaySeraphJump();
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
