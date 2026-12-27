using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Loops subsequent Focus mask heals while the Focus button stays held, draining SOUL progressively per cycle
/// matching export_alt Spell Control (Focus Heal 0.20s beat -> Focus MP Drain 0.891s -> Focus Heal / Focus Get Finish).
/// </summary>
public class Player_LumenMendGetState : Player_LumenMendState
{
    private const float CHARGE_VFX_START_NORMALIZED_TIME = 7f / 13f;

    private static readonly int HashLumenMendGet = Animator.StringToHash("playerLumenMendGet");

    private bool chargeVfxStarted;

    public Player_LumenMendGetState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        chargeVfxStarted = false;
        if (!ResumeTransferredLumenDrain())
        {
            BeginLumenDrain(MEND_HEAL_BEAT_DURATION + MEND_ACTIVE_DRAIN_DURATION, MEND_HEAL_BEAT_DURATION, REACTION_GRACE_DURATION);
        }

        if (player.anim != null)
        {
            player.anim.Play(HashLumenMendGet, 0, 0f);
            player.anim.Update(0f);
        }
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (!chargeVfxStarted && DrainElapsed >= MEND_HEAL_BEAT_DURATION)
        {
            chargeVfxStarted = true;
            player.playerVfx.SetLumenMendCharging(true, CHARGE_VFX_START_NORMALIZED_TIME);
            player.playerAudio?.SetLumenMendChargingLoop(true);
        }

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
            HandleHealCompletion();
        }
    }

    private void HandleHealCompletion()
    {
        if (!CompleteLumenDrain())
        {
            stateMachine.ChangeState(player.lumenMendEndState);
            return;
        }

        player.health.Heal(1);
        player.playerAudio?.PlayLumenMendHeal();
        player.entityVfx?.PlayHealFlash();
        player.playerVfx.PlayLumenMendBurstVfx(player.transform.position);
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Small));
        player.playerVfx.SetLumenMendCharging(false);
        player.playerAudio?.SetLumenMendChargingLoop(false);

        if (input.Player.Focus.IsPressed() && player.health.CanHeal() && HasEnoughLumenForFullCost())
        {
            triggerCalled = false;
            chargeVfxStarted = false;
            if (player.anim != null)
            {
                player.anim.Play(HashLumenMendGet, 0, 0f);
                player.anim.Update(0f);
            }
            BeginLumenDrain(MEND_HEAL_BEAT_DURATION + MEND_ACTIVE_DRAIN_DURATION, MEND_HEAL_BEAT_DURATION, REACTION_GRACE_DURATION);
            return;
        }

        stateMachine.ChangeState(player.lumenMendGetOnceState);
    }

    public override void Exit()
    {
        base.Exit();
        chargeVfxStarted = false;
        player.playerVfx.SetLumenMendCharging(false);
        player.playerAudio?.SetLumenMendChargingLoop(false);
    }
}
