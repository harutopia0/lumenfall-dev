using UnityEngine;

/// <summary>
/// Channels the initial Focus mask heal while draining SOUL progressively over the channel clip.
/// Releasing Focus early or taking damage aborts the channel and keeps the drained SOUL spent.
/// </summary>
public class Player_FocusChargeState : Player_FocusState
{
    /// <summary>
    /// Initializes a new Focus charge state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_FocusChargeState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Begins Focus charging VFX and starts progressive SOUL drain over <see cref="Player.focusChargeTime"/>.
    /// </summary>
    public override void Enter()
    {
        base.Enter();
        BeginSoulDrain(player.focusChargeTime, FOCUS_STARTUP_DURATION, FIRST_REACTION_GRACE_DURATION);
        player.playerVfx.SetFocusCharging(true);
        player.playerAudio?.SetFocusChargingLoop(true);
    }

    /// <summary>
    /// Steps progressive SOUL consumption and triggers the first mask heal when the channel animation completes.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (!input.Player.Focus.IsPressed())
        {
            RefundIfWithinReactionGrace();
            stateMachine.ChangeState(player.focusEndState);
            return;
        }

        if (!StepSoulDrain(Time.deltaTime))
        {
            stateMachine.ChangeState(player.focusEndState);
            return;
        }

        if (triggerCalled)
        {
            if (CompleteSoulDrain())
            {
                player.health.Heal(1);
                player.playerAudio?.PlayFocusHeal();
                player.playerVfx.PlayFocusBurstVfx(player.transform.position);
                stateMachine.ChangeState(player.focusGetOnceState);
            }
            else
            {
                stateMachine.ChangeState(player.focusEndState);
            }
        }
    }

    /// <summary>
    /// Disables Focus charge overlay VFX and detaches damage interruption handlers.
    /// </summary>
    public override void Exit()
    {
        base.Exit();
        player.playerVfx.SetFocusCharging(false);
        player.playerAudio?.SetFocusChargingLoop(false);
    }
}
