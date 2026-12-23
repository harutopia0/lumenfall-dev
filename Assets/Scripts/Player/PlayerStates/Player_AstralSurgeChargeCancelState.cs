using UnityEngine;

public class Player_AstralSurgeChargeCancelState : PlayerState
{
    private const float MaxDuration = 0.40f;

    public override bool CanGaleStepDuringState => false;

    public Player_AstralSurgeChargeCancelState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        stateTimer = MaxDuration;
        player.SetVelocity(0, rb.linearVelocity.y);
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (triggerCalled || stateTimer <= 0f)
        {
            stateMachine.ChangeState(player.groundDetected ? (EntityState)player.idleState : player.fallState);
        }
    }
}
