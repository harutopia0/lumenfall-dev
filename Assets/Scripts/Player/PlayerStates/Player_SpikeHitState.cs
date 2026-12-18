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
    public override bool CanGaleStepDuringState => false;

    private enum Phase
    {
        ImpactAnim,
        FadeOut
    }

    private Vector3 respawnPosition;
    private Phase currentPhase;
    private bool handedOffToRespawn;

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

        handedOffToRespawn = false;
        input.Disable();
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        player.vfx?.PlayOnDamageVfx();
        player.playerVfx.PlaySpikeDeathVfx(player.transform.position);
        player.playerAudio?.PlaySpikeHit();
        EventBus.Publish(new CameraShakeEvent(player.HazardImpactCameraTrauma));

        currentPhase = Phase.ImpactAnim;
        stateTimer = player.HazardImpactDuration;
    }

    /// <summary>
    /// Keeps rigidbody velocity zeroed throughout the spike hit sequence.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        if (rb != null && rb.simulated)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    /// <summary>
    /// Advances impact -> fade-out -> safe teleport -> <see cref="Player_HazardRespawnState"/> cleanly across frames.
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
                    stateTimer = player.HazardFadeDuration;
                    EventBus.Publish(new ScreenFadeSetEvent(0f, true));
                }
                break;

            case Phase.FadeOut:
                StepFadeOut();
                break;
        }
    }

    private void StepFadeOut()
    {
        float fadeOutProgress = player.HazardFadeDuration > 0f
            ? 1f - Mathf.Clamp01(stateTimer / player.HazardFadeDuration)
            : 1f;
        EventBus.Publish(new ScreenFadeSetEvent(fadeOutProgress, true));

        if (stateTimer <= 0f)
        {
            TeleportPlayerToSafePoint();
            handedOffToRespawn = true;
            stateMachine.ChangeState(player.hazardRespawnState);
        }
    }

    /// <summary>
    /// Restores gravity scale, physics simulation, overlay alpha, and player input when exiting abnormally
    /// without handing off to <see cref="Player_HazardRespawnState"/>.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        if (handedOffToRespawn) return;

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
        if (rb != null)
        {
            rb.simulated = true;
            rb.linearVelocity = Vector2.zero;
        }

        Physics2D.SyncTransforms();

        EventBus.Publish(new CameraSnapRequestedEvent());

        if (rb != null)
        {
            rb.simulated = false;
            rb.gravityScale = 0f;
        }
    }
}
