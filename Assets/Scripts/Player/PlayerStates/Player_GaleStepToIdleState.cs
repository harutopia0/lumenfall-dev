using UnityEngine;

public class Player_GaleStepToIdleState : Player_GroundedState
{
    public Player_GaleStepToIdleState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        player.SetVelocity(0, 0);
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        player.SetVelocity(0, 0);
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (player.moveInput.x != 0)
        {
            stateMachine.ChangeState(player.runState);
            return;
        }

        if (!player.groundDetected && !player.IsRidingLift)
        {
            stateMachine.ChangeState(player.fallState);
            return;
        }

        if (triggerCalled)
        {
            stateMachine.ChangeState(player.idleState);
        }
    }

    public override void Exit()
    {
        base.Exit();
    }
}
