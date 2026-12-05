using UnityEngine;

/// <summary>
/// Loops subsequent Focus mask heals while the Focus button stays held, draining SOUL progressively per cycle.
/// </summary>
public class Player_FocusGetState : Player_FocusState
{
    // Start at frame 5 of 10: 5 / 10 = 0.5f (skips initial burst to start charging immediately)
    private const float CHARGE_START_NORMALIZED_TIME = 5f / 10f;

    // Start charge VFX anim at frame 8 (index 7) of 13 total frames: 7 / 13 = ~0.5385f
    private const float CHARGE_VFX_START_NORMALIZED_TIME = 7f / 13f;

    /// <summary>
    /// Initializes a new Focus continuous heal state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_FocusGetState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Starts Focus charge VFX and progressive SOUL drain for the remaining portion of the initial cycle.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        if (!ResumeTransferredSoulDrain())
        {
            BeginSoulDrain(FOCUS_GET_LOOP_DURATION * (1f - CHARGE_START_NORMALIZED_TIME));
        }

        player.playerVfx.SetFocusCharging(true, CHARGE_VFX_START_NORMALIZED_TIME);
        player.playerAudio?.SetFocusChargingLoop(true);
        player.anim.Play("playerFocusGet", 0, CHARGE_START_NORMALIZED_TIME);
    }

    /// <summary>
    /// Handles custom animation events such as re-activating the looping Focus charge aura.
    /// </summary>
    /// <param name="triggerName">Event trigger name emitted from the animation clip.</param>
    public override void AnimationTrigger(string triggerName)
    {
        base.AnimationTrigger(triggerName);
        if (triggerName == "StartCharge")
        {
            player.playerVfx.SetFocusCharging(true, CHARGE_VFX_START_NORMALIZED_TIME);
        }
    }

    /// <summary>
    /// Steps progressive SOUL drain, checks release/loss conditions, and loops or ends Focus when healing completes.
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
            HandleHealCompletion();
        }
    }

    private void HandleHealCompletion()
    {
        if (!CompleteSoulDrain())
        {
            stateMachine.ChangeState(player.focusEndState);
            return;
        }

        player.health.Heal(1);
        player.playerAudio?.PlayFocusHeal();
        player.playerVfx.PlayFocusBurstVfx(player.transform.position);
        player.playerVfx.SetFocusCharging(false);

        if (input.Player.Focus.IsPressed() && player.health.CanHeal() && HasEnoughSoulForFullCost())
        {
            triggerCalled = false;
            player.anim.Play("playerFocusGet", 0, 0f);
            BeginSoulDrain(FOCUS_GET_LOOP_DURATION);
            return;
        }

        stateMachine.ChangeState(player.focusEndState);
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
