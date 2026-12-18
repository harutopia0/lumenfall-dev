using UnityEngine;

public class Player_AstralSurgeChargeCancelState : PlayerState
{
    public override bool CanGaleStepDuringState => false;

    public Player_AstralSurgeChargeCancelState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        player.SetVelocity(0, rb.linearVelocity.y);
    }

    public override void Update()
    {
        base.Update();

        if (triggerCalled)
        {
            stateMachine.ChangeState(player.idleState);
        }
    }
}
