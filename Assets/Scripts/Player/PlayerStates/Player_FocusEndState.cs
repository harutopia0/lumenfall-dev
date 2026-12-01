using UnityEngine;

/// <summary>
/// Plays the stand-down ending animation when Focus stops cleanly before returning to idle.
/// </summary>
public class Player_FocusEndState : Player_FocusState
{
    /// <summary>
    /// Initializes a new Focus end state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_FocusEndState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Disables Focus charge overlay VFX upon entering the end transition.
    /// </summary>
    public override void Enter()
    {
        base.Enter();
        player.playerVfx.SetFocusCharging(false);
    }

    /// <summary>
    /// Returns to <see cref="Player.idleState"/> once the end animation trigger completes.
    /// </summary>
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
