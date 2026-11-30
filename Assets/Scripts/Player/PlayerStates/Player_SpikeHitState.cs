using UnityEngine;

/// <summary>
/// Pure FSM state handling spike hazard impact, quick screen fade, teleport to the nearest HazardRespawnMarker, and return to idle.
/// Driven cleanly via Phase + stateTimer in Update() / PhysicsUpdate() with full cleanup in Exit().
/// </summary>
public class Player_SpikeHitState : PlayerState
{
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

    public Player_SpikeHitState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public void SetRespawnPosition(Vector3 position)
    {
        respawnPosition = position;
    }

    public override void Enter()
    {
        base.Enter();

        input.Disable();
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        player.vfx?.PlayOnDamageVfx();
        CameraController.Instance?.AddTrauma(ImpactCameraTrauma);

        currentPhase = Phase.ImpactAnim;
        stateTimer = ImpactDuration;
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        rb.linearVelocity = Vector2.zero;
    }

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
                    SceneTransitionManager.Instance?.SetFadeAlpha(0f, true);
                }
                break;

            case Phase.FadeOut:
                float fadeOutProgress = 1f - Mathf.Clamp01(stateTimer / FadeDuration);
                SceneTransitionManager.Instance?.SetFadeAlpha(fadeOutProgress, true);

                if (stateTimer <= 0f)
                {
                    TeleportPlayerToSafePoint();
                    currentPhase = Phase.FadeIn;
                    stateTimer = FadeDuration;
                }
                break;

            case Phase.FadeIn:
                float fadeInAlpha = Mathf.Clamp01(stateTimer / FadeDuration);
                SceneTransitionManager.Instance?.SetFadeAlpha(fadeInAlpha, fadeInAlpha > 0f);

                if (stateTimer <= 0f)
                {
                    SceneTransitionManager.Instance?.SetFadeAlpha(0f, false);
                    player.health?.GrantHazardRespawnInvincibility();
                    stateMachine.ChangeState(player.idleState);
                }
                break;
        }
    }

    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
        rb.simulated = true;
        SceneTransitionManager.Instance?.SetFadeAlpha(0f, false);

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

        CameraController.Instance?.SnapToTarget();

        rb.simulated = true;
        rb.gravityScale = player.defaultGravityScale;
    }
}
