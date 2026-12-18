using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Post-teleport hazard recovery state playing the full kneel-to-stand <c>055-hazard-respawn</c> animation
/// while fading the screen back in and keeping player input locked until standing completes.
/// </summary>
public class Player_HazardRespawnState : PlayerState
{
    private float fadeTimer;

    /// <summary>
    /// Gets whether dashing is permitted while rising from a hazard respawn; always <c>false</c>.
    /// </summary>
    public override bool CanGaleStepDuringState => false;

    /// <summary>
    /// Initializes a new hazard respawn recovery state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_HazardRespawnState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Keeps input and physics locked at the safe respawn marker while starting screen fade-in and stand-up playback.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        player.ResetFallTimer();
        input?.Disable();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        fadeTimer = player.HazardFadeDuration;
        stateTimer = player.HazardRespawnDuration;
    }

    /// <summary>
    /// Keeps rigidbody velocity zeroed throughout the stand-up recovery animation.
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
    /// Advances screen fade-in simultaneously with the 20-frame stand-up animation, then grants i-frames and enters Idle.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (fadeTimer > 0f)
        {
            fadeTimer = Mathf.Max(0f, fadeTimer - Time.deltaTime);
            float fadeAlpha = player.HazardFadeDuration > 0f
                ? Mathf.Clamp01(fadeTimer / player.HazardFadeDuration)
                : 0f;
            EventBus.Publish(new ScreenFadeSetEvent(fadeAlpha, fadeAlpha > 0f));
            return;
        }

        if (!triggerCalled && stateTimer > 0f) return;

        EventBus.Publish(new ScreenFadeSetEvent(0f, false));
        player.health?.GrantHazardRespawnInvincibility();
        stateMachine.ChangeState(player.idleState);
    }

    /// <summary>
    /// Restores default gravity, physics simulation, screen fade clear, and player input if still alive.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        if (rb != null)
        {
            rb.gravityScale = player.defaultGravityScale;
            rb.simulated = true;
        }

        EventBus.Publish(new ScreenFadeSetEvent(0f, false));

        if (player.health == null || !player.health.IsDead)
        {
            input?.Enable();
        }
    }
}
