using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Channels the initial Focus mask heal while draining SOUL progressively over the channel clip.
/// Releasing Focus early or taking damage aborts the channel and keeps the drained SOUL spent.
/// </summary>
public class Player_LumenMendChargeState : Player_LumenMendState
{
    public Player_LumenMendChargeState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        BeginLumenDrain(MEND_STARTUP_DURATION + MEND_ACTIVE_DRAIN_DURATION, MEND_STARTUP_DURATION, FIRST_REACTION_GRACE_DURATION);
        player.playerVfx.SetLumenMendCharging(true);
        player.playerAudio?.SetLumenMendChargingLoop(true);
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (!input.Player.Focus.IsPressed())
        {
            RefundIfWithinReactionGrace();
            stateMachine.ChangeState(player.lumenMendEndState);
            return;
        }

        if (!StepLumenDrain(Time.deltaTime))
        {
            stateMachine.ChangeState(player.lumenMendEndState);
            return;
        }

        if (IsLumenDrainComplete)
        {
            if (CompleteLumenDrain())
            {
                player.health.Heal(1);
                player.playerAudio?.PlayLumenMendHeal();
                player.entityVfx?.PlayHealFlash();
                player.playerVfx.PlayLumenMendBurstVfx(player.transform.position);
                EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Small));

                if (input.Player.Focus.IsPressed() && player.health.CanHeal() && HasEnoughLumenForFullCost())
                {
                    stateMachine.ChangeState(player.lumenMendGetState);
                }
                else
                {
                    stateMachine.ChangeState(player.lumenMendGetOnceState);
                }
            }
            else
            {
                stateMachine.ChangeState(player.lumenMendEndState);
            }
        }
    }

    public override void Exit()
    {
        base.Exit();
        player.playerVfx.SetLumenMendCharging(false);
        player.playerAudio?.SetLumenMendChargingLoop(false);
    }
}
