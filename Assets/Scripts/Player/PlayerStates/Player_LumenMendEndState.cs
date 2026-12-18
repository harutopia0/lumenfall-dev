using UnityEngine;

/// <summary>
/// Plays the stand-down ending animation when Focus stops cleanly before returning to idle.
/// </summary>
public class Player_LumenMendEndState : Player_LumenMendState
{
    public Player_LumenMendEndState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        player.playerVfx.SetLumenMendCharging(false);
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (triggerCalled)
        {
            stateMachine.ChangeState(player.idleState);
        }
    }
}
