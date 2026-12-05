using UnityEngine;

public class Player_RunState : Player_GroundedState
{
    public Player_RunState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        player.playerAudio?.SetFootstepsRunning(true);
    }

    public override void Exit()
    {
        player.playerAudio?.SetFootstepsRunning(false);
        base.Exit();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        player.SetVelocity(player.moveInput.x * player.moveSpeed, rb.linearVelocity.y);
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (player.moveInput.x == 0 || (player.moveInput.x == player.facingDir && player.wallDetected))
        {
            stateMachine.ChangeState(player.idleState);
            return;
        }
    }
}
