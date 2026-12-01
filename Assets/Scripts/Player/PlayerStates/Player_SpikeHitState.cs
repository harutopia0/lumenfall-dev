using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pure FSM state handling spike hazard impact, quick screen fade via <see cref="EventBus"/>, teleport to respawn marker, and return to idle.
/// Driven via internal phase and <c>stateTimer</c> with full physics and input restoration in <see cref="Exit"/>.
/// </summary>
public class Player_SpikeHitState : PlayerState
{
    /// <summary>
    /// Gets whether dashing is permitted during hazard respawn; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    private enum Phase
    {
        ImpactAnim,
        FadeOut,
        FadeIn
    }

    private const float ImpactDuration = 0.38f;
    private const float FadeDuration = 0.18f;
    private const float ImpactCameraTrauma = 0.45f;

    private Vector3 respawnPosition;
    private Phase currentPhase;

    /// <summary>
    /// Initializes a new spike hazard respawn state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_SpikeHitState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Assigns the target world coordinate to teleport to once the screen fades out.
    /// </summary>
    /// <param name="position">Safe ground respawn world position.</param>
    public void SetRespawnPosition(Vector3 position)
    {
        respawnPosition = position;
    }

    /// <summary>
    /// Disables input and physics simulation, plays hit-flash/shake feedback, and starts the impact phase timer.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        input.Disable();
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        player.vfx?.PlayOnDamageVfx();
        EventBus.Publish(new CameraShakeEvent(ImpactCameraTrauma));

        currentPhase = Phase.ImpactAnim;
        stateTimer = ImpactDuration;
    }

    /// <summary>
    /// Keeps rigidbody velocity zeroed throughout the spike hit sequence.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        rb.linearVelocity = Vector2.zero;
    }

    /// <summary>
    /// Advances impact -> fade-out -> respawn teleport -> fade-in phases cleanly across frames.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        switch (currentPhase)
        {
            case Phase.ImpactAnim:
                if (stateTimer <= 0f)
                {
                    currentPhase = Phase.FadeOut;
                    stateTimer = FadeDuration;
                    EventBus.Publish(new ScreenFadeSetEvent(0f, true));
                }
                break;

            case Phase.FadeOut:
                StepFadeOut();
                break;

            case Phase.FadeIn:
                StepFadeIn();
                break;
        }
    }

    private void StepFadeOut()
    {
        float fadeOutProgress = 1f - Mathf.Clamp01(stateTimer / FadeDuration);
        EventBus.Publish(new ScreenFadeSetEvent(fadeOutProgress, true));

        if (stateTimer <= 0f)
        {
            TeleportPlayerToSafePoint();
            currentPhase = Phase.FadeIn;
            stateTimer = FadeDuration;
        }
    }

    private void StepFadeIn()
    {
        float fadeInAlpha = Mathf.Clamp01(stateTimer / FadeDuration);
        EventBus.Publish(new ScreenFadeSetEvent(fadeInAlpha, fadeInAlpha > 0f));

        if (stateTimer <= 0f)
        {
            EventBus.Publish(new ScreenFadeSetEvent(0f, false));
            player.health?.GrantHazardRespawnInvincibility();
            stateMachine.ChangeState(player.idleState);
        }
    }

    /// <summary>
    /// Restores gravity scale, physics simulation, overlay alpha, and player input if still alive.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
        rb.simulated = true;
        EventBus.Publish(new ScreenFadeSetEvent(0f, false));

        if (player.health == null || !player.health.IsDead)
        {
            input.Enable();
        }
    }

    private void TeleportPlayerToSafePoint()
    {
        player.transform.position = respawnPosition;
        rb.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();

        EventBus.Publish(new CameraSnapRequestedEvent());

        rb.simulated = true;
        rb.gravityScale = player.defaultGravityScale;
    }
}
