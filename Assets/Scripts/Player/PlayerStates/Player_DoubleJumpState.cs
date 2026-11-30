using UnityEngine;

public class Player_DoubleJumpState : Player_AiredState
{
    private bool isJumpCut;

    public Player_DoubleJumpState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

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

        player.playerVfx?.PlayDoubleJumpWingsVfx();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        if (!isJumpCut && !input.Player.Jump.IsPressed() && rb.linearVelocity.y > 0)
        {
            isJumpCut = true;
            player.SetVelocity(rb.linearVelocity.x, rb.linearVelocity.y * player.jumpCutMultiplier);
        }
    }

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
