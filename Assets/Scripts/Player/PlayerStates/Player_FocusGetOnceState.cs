using UnityEngine;

public class Player_FocusGetOnceState : PlayerState
{
    public override bool CanDashDuringState => false;

    public Player_FocusGetOnceState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        player.SetVelocity(0f, 0f);
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        player.SetVelocity(0f, 0f);
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (triggerCalled)
        {
            bool hasEnoughSoul = player.soul == null || player.soul.HasEnoughSoul(Player_Soul.FocusSoulCost);
            if (input.Player.Focus.IsPressed() && player.health.CanHeal() && hasEnoughSoul)
            {
                stateMachine.ChangeState(player.focusGetState);
            }
            else
            {
                stateMachine.ChangeState(player.idleState);
            }
        }
    }
}
