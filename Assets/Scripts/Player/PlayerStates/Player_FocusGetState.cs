using UnityEngine;

public class Player_FocusGetState : PlayerState
{
    // Start at frame 5 of 10: 5 / 10 = 0.5f (skips initial burst to start charging immediately)
    private const float CHARGE_START_NORMALIZED_TIME = 5f / 10f;

    // Start charge VFX anim at frame 8 (index 7) of 13 total frames: 7 / 13 = ~0.5385f
    private const float CHARGE_VFX_START_NORMALIZED_TIME = 7f / 13f;

    public override bool CanDashDuringState => false;

    public Player_FocusGetState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        player.SetVelocity(0f, 0f);

        player.playerVfx.SetFocusCharging(true, CHARGE_VFX_START_NORMALIZED_TIME);
        player.anim.Play("playerFocusGet", 0, CHARGE_START_NORMALIZED_TIME);
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        player.SetVelocity(0f, 0f);
    }

    public override void AnimationTrigger(string triggerName)
    {
        base.AnimationTrigger(triggerName);
        if (triggerName == "StartCharge")
        {
            player.playerVfx.SetFocusCharging(true, CHARGE_VFX_START_NORMALIZED_TIME);
        }
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (input.Player.Focus.WasReleasedThisFrame())
        {
            stateMachine.ChangeState(player.focusEndState);
            return;
        }

        if (triggerCalled)
        {
            if (player.soul != null && !player.soul.ConsumeSoul(Player_Soul.FocusSoulCost))
            {
                player.playerVfx.SetFocusCharging(false);
                stateMachine.ChangeState(player.focusEndState);
                return;
            }

            player.health.Heal(1);
            player.playerVfx.PlayFocusBurstVfx(player.transform.position);
            player.playerVfx.SetFocusCharging(false);

            bool hasEnoughSoul = player.soul == null || player.soul.HasEnoughSoul(Player_Soul.FocusSoulCost);
            if (input.Player.Focus.IsPressed() && player.health.CanHeal() && hasEnoughSoul)
            {
                triggerCalled = false;
                player.anim.Play("playerFocusGet", 0, 0f);
            }
            else
            {
                stateMachine.ChangeState(player.focusEndState);
            }
        }
    }

    public override void Exit()
    {
        base.Exit();
        player.playerVfx.SetFocusCharging(false);
    }
}
