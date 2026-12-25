using UnityEngine;
using Lumenfall.Core;

public class Player_DeadState : PlayerState
{
    private const float AshSpewStart = 0.20f;
    private const float AshSpewInterval = 0.12f;
    private const float ShatterTime = 1.35f;
    private const float RespawnRequestTime = 2.65f;

    private float elapsed;
    private float nextAshSpewTime;
    private bool rumbleStarted;
    private bool shattered;
    private bool respawnRequested;
    private SpriteRenderer bodyRenderer;

    public override bool CanGaleStepDuringState => false;

    public Player_DeadState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        elapsed = 0f;
        nextAshSpewTime = AshSpewStart;
        rumbleStarted = false;
        shattered = false;
        respawnRequested = false;

        // Disable player input and movement
        input.Disable();

        // Freeze player physics during Hero Death animation
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        bodyRenderer = player.anim != null ? player.anim.GetComponent<SpriteRenderer>() : player.GetComponentInChildren<SpriteRenderer>();
        if (bodyRenderer != null)
        {
            bodyRenderer.enabled = true;
        }

        EventBus.Publish(new HitStopRequestedEvent(0.20f, 0.0001f, 0.001f, 0.05f));
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Average));
        player.playerVfx?.PlayDeathCrackVfx(player.transform.position);
        player.playerVfx?.PlayDeathAshSpewPair(player.transform.position);
    }

    public override void Exit()
    {
        if (rumbleStarted)
        {
            rumbleStarted = false;
            EventBus.Publish(new CameraRumbleEvent(false, 0f));
        }

        if (bodyRenderer != null)
        {
            bodyRenderer.enabled = true;
        }

        base.Exit();
    }

    public override void Update()
    {
        base.Update();

        elapsed += Time.deltaTime;

        if (!shattered && elapsed >= AshSpewStart)
        {
            if (!rumbleStarted)
            {
                rumbleStarted = true;
                EventBus.Publish(new CameraRumbleEvent(true, 0.12f));
            }

            if (elapsed >= nextAshSpewTime)
            {
                nextAshSpewTime = elapsed + AshSpewInterval;
                player.playerVfx?.PlayDeathAshSpewPair(player.transform.position);
            }
        }

        if (!shattered && elapsed >= ShatterTime)
        {
            shattered = true;
            if (rumbleStarted)
            {
                rumbleStarted = false;
                EventBus.Publish(new CameraRumbleEvent(false, 0f));
            }

            EventBus.Publish(new CameraShakeEvent(CameraShakeCue.EnemyKill));
            if (bodyRenderer != null)
            {
                bodyRenderer.enabled = false;
            }
            player.playerVfx?.PlayDeathShatterBurst(player.transform.position, player.facingDir);
        }

        if (!respawnRequested && elapsed >= RespawnRequestTime)
        {
            respawnRequested = true;
            EventBus.Publish(new PlayerDeathRespawnRequestedEvent());
        }
    }
}
