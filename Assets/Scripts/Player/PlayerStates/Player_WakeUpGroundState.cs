using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Opening intro ground wake-up state: holds the player motionless on frame 0 of
/// <c>playerWakeUpGround</c> (sprite <c>053-wake-up-ground_27</c>) until any gameplay input arrives,
/// pauses on that lying pose for <see cref="Player.WakeUpGroundInputDelay"/> seconds, plays the
/// 19-frame 18 FPS stand-up sequence (frames 27-45), then stands in Idle with input locked until
/// <see cref="HudIntroFinishedEvent"/>.
/// </summary>
public class Player_WakeUpGroundState : PlayerState
{
    private const string WAKE_UP_STATE_NAME = "playerWakeUpGround";
    private const string IDLE_BOOL_NAME = "idle";
    private const float MOVEMENT_THRESHOLD_SQR = 0.01f;
    private const float TIMER_SAFETY_BUFFER = 0.05f;
    private const float HUD_WAIT_FALLBACK_TIMEOUT = 6.0f;

    private enum WakePhase
    {
        AwaitingInput,
        WakeDelay,
        WakingUp,
        WaitingForHud
    }

    private WakePhase phase;
    private bool isReplay;
    private bool canAcceptWakeInput;
    private bool isSubscribedToHudFinish;

    /// <summary>
    /// Gets whether dashing is permitted during opening wake-up; always <c>false</c>.
    /// </summary>
    public override bool CanGaleStepDuringState => false;

    /// <summary>
    /// Initializes a new opening wake-up state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter controlled by this state.</param>
    public Player_WakeUpGroundState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Configures whether completing wake-up should trigger a replayable HUD intro event.
    /// </summary>
    /// <param name="replay"><c>true</c> for debug <c>F6</c> replays; <c>false</c> for initial room entry.</param>
    public void Configure(bool replay)
    {
        isReplay = replay;
    }

    /// <summary>
    /// Allows gameplay input to wake the player after screen fade-in has completed.
    /// </summary>
    public void BeginAcceptingWakeInput()
    {
        if (stateMachine.currentState != this || phase != WakePhase.AwaitingInput) return;

        canAcceptWakeInput = true;
        input?.Enable();
    }

    /// <summary>
    /// Locks player motion, resets facing to default, and freezes <c>playerWakeUpGround</c> on frame 0.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        phase = WakePhase.AwaitingInput;
        canAcceptWakeInput = false;
        player.ResetFallTimer();
        player.ClearBufferedInputs();
        player.playerAudio?.StopAllLoops();
        player.FaceDefaultDirection();
        input?.Disable();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        if (anim != null)
        {
            anim.Play(WAKE_UP_STATE_NAME, 0, 0f);
            anim.Update(0f);
            anim.speed = 0f;
        }
    }

    /// <summary>
    /// Keeps horizontal velocity zeroed while lying down, standing up, and waiting for HUD reveal.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    /// <summary>
    /// Advances through wake-input wait, post-input lying delay, 19-frame stand-up playback, and HUD appear lock.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (phase == WakePhase.AwaitingInput)
        {
            if (canAcceptWakeInput && HasAnyGameplayWakeInput())
            {
                BeginWakeSequence();
            }
            return;
        }

        if (phase == WakePhase.WakeDelay)
        {
            if (stateTimer <= 0f)
            {
                StartWakeUpAnimation();
            }
            return;
        }

        if (phase == WakePhase.WakingUp)
        {
            if (triggerCalled || stateTimer <= 0f)
            {
                EnterWaitingForHudPhase();
            }
            return;
        }

        if (stateTimer <= 0f)
        {
            FinishOpeningIntroAndEnterIdle();
        }
    }

    /// <summary>
    /// Restores normal animator speed and cleans up HUD finish subscriptions on state exit.
    /// </summary>
    public override void Exit()
    {
        UnsubscribeHudFinish();
        if (anim != null)
        {
            anim.speed = 1f;
            anim.SetBool(IDLE_BOOL_NAME, false);
        }

        canAcceptWakeInput = false;
        phase = WakePhase.AwaitingInput;
        base.Exit();
    }

    /// <summary>
    /// Cleans up active EventBus subscriptions when the owning player is disabled mid-intro.
    /// </summary>
    public void CleanupOnDisable()
    {
        UnsubscribeHudFinish();
    }

    private void BeginWakeSequence()
    {
        canAcceptWakeInput = false;
        input?.Disable();
        player.ClearBufferedInputs();

        float delay = Mathf.Max(0f, player.WakeUpGroundInputDelay);
        if (delay > 0f)
        {
            phase = WakePhase.WakeDelay;
            stateTimer = delay;
            return;
        }

        StartWakeUpAnimation();
    }

    private void StartWakeUpAnimation()
    {
        phase = WakePhase.WakingUp;
        canAcceptWakeInput = false;
        triggerCalled = false;
        input?.Disable();
        stateTimer = player.WakeUpGroundDuration + TIMER_SAFETY_BUFFER;

        if (anim != null)
        {
            anim.speed = 1f;
            anim.Play(WAKE_UP_STATE_NAME, 0, 0f);
        }
    }

    private void EnterWaitingForHudPhase()
    {
        phase = WakePhase.WaitingForHud;
        input?.Disable();

        if (anim != null)
        {
            anim.speed = 1f;
            anim.SetBool(animBoolName, false);
            anim.SetBool(IDLE_BOOL_NAME, true);
        }

        if (!EventBus.HasSubscribers<IntroCompletedEvent>())
        {
            FinishOpeningIntroAndEnterIdle();
            return;
        }

        stateTimer = HUD_WAIT_FALLBACK_TIMEOUT;
        SubscribeHudFinish();
        EventBus.Publish(new IntroCompletedEvent(isReplay));
    }

    private void OnHudIntroFinished(HudIntroFinishedEvent _)
    {
        if (stateMachine.currentState != this || phase != WakePhase.WaitingForHud) return;
        FinishOpeningIntroAndEnterIdle();
    }

    private void FinishOpeningIntroAndEnterIdle()
    {
        UnsubscribeHudFinish();
        player.UnlockInputAfterOpeningIntro();
        stateMachine.ChangeState(player.idleState);
    }

    private void SubscribeHudFinish()
    {
        if (isSubscribedToHudFinish) return;
        isSubscribedToHudFinish = true;
        EventBus.Subscribe<HudIntroFinishedEvent>(OnHudIntroFinished);
    }

    private void UnsubscribeHudFinish()
    {
        if (!isSubscribedToHudFinish) return;
        isSubscribedToHudFinish = false;
        EventBus.Unsubscribe<HudIntroFinishedEvent>(OnHudIntroFinished);
    }

    private bool HasAnyGameplayWakeInput()
    {
        if (input == null) return false;
        if (input.Player.Movement.ReadValue<Vector2>().sqrMagnitude > MOVEMENT_THRESHOLD_SQR) return true;
        return WasAnyGameplayButtonPressed();
    }

    private bool WasAnyGameplayButtonPressed()
    {
        return input.Player.Jump.WasPressedThisFrame()
            || input.Player.Dash.WasPressedThisFrame()
            || input.Player.Attack.WasPressedThisFrame()
            || input.Player.SuperDash.WasPressedThisFrame()
            || input.Player.Focus.WasPressedThisFrame()
            || input.Player.Cast.WasPressedThisFrame();
    }
}
