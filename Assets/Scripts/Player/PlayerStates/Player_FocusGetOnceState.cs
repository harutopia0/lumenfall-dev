using UnityEngine;

/// <summary>
/// Plays the post-heal recovery beat after the first Focus mask and transitions into continuous healing if held.
/// </summary>
public class Player_FocusGetOnceState : Player_FocusState
{
    private bool isDrainingNextMask;

    /// <summary>
    /// Initializes a new Focus single-heal recovery state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_FocusGetOnceState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Begins progressive SOUL drain for the next mask immediately when Focus stays held and more healing is available.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        isDrainingNextMask = input.Player.Focus.IsPressed()
            && player.health.CanHeal()
            && HasEnoughSoulForFullCost();

        if (isDrainingNextMask)
        {
            BeginSoulDrain(FOCUS_GET_LOOP_DURATION);
        }
    }

    /// <summary>
    /// Steps any active continuation drain, stops draining without cutting the clip if released,
    /// and transitions either to <see cref="Player.focusGetState"/> or <see cref="Player.idleState"/> on trigger.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (isDrainingNextMask)
        {
            if (!input.Player.Focus.IsPressed())
            {
                isDrainingNextMask = false;
                RefundIfWithinReactionGrace();
            }
            else if (!StepSoulDrain(Time.deltaTime))
            {
                isDrainingNextMask = false;
            }
        }

        if (triggerCalled)
        {
            CompleteRecoveryPhase();
        }
    }

    private void CompleteRecoveryPhase()
    {
        if (isDrainingNextMask
            && input.Player.Focus.IsPressed()
            && player.health.CanHeal()
            && HasAvailableSoul(RemainingDrainCost))
        {
            TransferSoulDrainTo(player.focusGetState);
            stateMachine.ChangeState(player.focusGetState);
            return;
        }

        stateMachine.ChangeState(player.idleState);
    }
}
