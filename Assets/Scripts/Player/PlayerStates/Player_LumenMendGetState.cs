using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Loops subsequent Focus mask heals while the Focus button stays held, draining SOUL progressively per cycle.
/// </summary>
public class Player_LumenMendGetState : Player_LumenMendState
{
    private const float CHARGE_START_NORMALIZED_TIME = 5f / 10f;
    private const float CHARGE_VFX_START_NORMALIZED_TIME = 7f / 13f;

    public Player_LumenMendGetState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        if (!ResumeTransferredLumenDrain())
        {
            BeginLumenDrain(MEND_GET_LOOP_DURATION * (1f - CHARGE_START_NORMALIZED_TIME));
        }

        player.playerVfx.SetLumenMendCharging(true, CHARGE_VFX_START_NORMALIZED_TIME);
        player.playerAudio?.SetLumenMendChargingLoop(true);
        EventBus.Publish(new CameraRumbleEvent(true, 0.015f));
        player.anim.Play("playerLumenMendGet", 0, CHARGE_START_NORMALIZED_TIME);
    }

    public override void AnimationTrigger(string triggerName)
    {
        base.AnimationTrigger(triggerName);
        if (triggerName == "StartCharge")
        {
            player.playerVfx.SetLumenMendCharging(true, CHARGE_VFX_START_NORMALIZED_TIME);
        }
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

        if (triggerCalled)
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
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.EnemyKill));
        player.playerVfx.SetLumenMendCharging(false);

        if (input.Player.Focus.IsPressed() && player.health.CanHeal() && HasEnoughLumenForFullCost())
        {
            triggerCalled = false;
            player.anim.Play("playerLumenMendGet", 0, 0f);
            BeginLumenDrain(MEND_GET_LOOP_DURATION);
            return;
        }

        stateMachine.ChangeState(player.lumenMendEndState);
    }

    public override void Exit()
    {
        base.Exit();
        player.playerVfx.SetLumenMendCharging(false);
        player.playerAudio?.SetLumenMendChargingLoop(false);
        EventBus.Publish(new CameraRumbleEvent(false, 0f));
    }
}
