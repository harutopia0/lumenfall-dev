using UnityEngine;

/// <summary>
/// Plays the <c>Focus Get Once</c> finishing animation (5f @ 21.74fps = 0.23s) when healing completes
/// and stops (full HP, out of Lumen, or button released), matching export_alt <c>Focus Get Finish</c>.
/// </summary>
public class Player_LumenMendGetOnceState : Player_LumenMendState
{
    public Player_LumenMendGetOnceState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        stateTimer = MEND_GET_ONCE_DURATION;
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
