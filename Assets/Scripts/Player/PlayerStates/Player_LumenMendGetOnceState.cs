using UnityEngine;

/// <summary>
/// Plays the post-heal recovery beat after the first Focus mask and transitions into continuous healing if held.
/// </summary>
public class Player_LumenMendGetOnceState : Player_LumenMendState
{
    private bool isDrainingNextMask;

    public Player_LumenMendGetOnceState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        isDrainingNextMask = input.Player.Focus.IsPressed()
            && player.health.CanHeal()
            && HasEnoughLumenForFullCost();

        if (isDrainingNextMask)
        {
            BeginLumenDrain(MEND_GET_LOOP_DURATION);
        }
    }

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
            else if (!StepLumenDrain(Time.deltaTime))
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
            && HasAvailableLumen(RemainingDrainCost))
        {
            TransferLumenDrainTo(player.lumenMendGetState);
            stateMachine.ChangeState(player.lumenMendGetState);
            return;
        }

        stateMachine.ChangeState(player.idleState);
    }
}
