using UnityEngine;
using Lumenfall.Core;

public class Player_DeadState : PlayerState
{
    private const float BlowTime = 0.70f;
    private const float ShatterTime = 1.80f;
    private const float RespawnRequestTime = 2.85f;

    private float elapsed;
    private bool blowStarted;
    private bool rumbleStarted;
    private bool shattered;
    private bool respawnRequested;
    private SpriteRenderer bodyRenderer;
    private HeroDeathParticlesVFX activeDeathParticles;

    public override bool CanGaleStepDuringState => false;

    public Player_DeadState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        elapsed = 0f;
        blowStarted = false;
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
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.EnemyKill));
        player.playerVfx?.PlayDeathCrackVfx(player.transform.position);
        player.playerVfx?.PlayDeathInitialGhostBurst(player.transform.position);
        activeDeathParticles = player.playerVfx?.SpawnDeathParticles(player.transform.position);
    }

    public override void Exit()
    {
        activeDeathParticles?.StopAshSpew();
        activeDeathParticles = null;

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

        if (!blowStarted && elapsed >= BlowTime)
        {
            blowStarted = true;
            rumbleStarted = true;
            EventBus.Publish(new CameraRumbleEvent(true, 0.14f));
            activeDeathParticles?.StartAshSpew();
        }

        if (!shattered && elapsed >= ShatterTime)
        {
            shattered = true;
            activeDeathParticles?.StopAshSpew();
            if (rumbleStarted)
            {
                rumbleStarted = false;
                EventBus.Publish(new CameraRumbleEvent(false, 0f));
            }

            if (bodyRenderer != null)
            {
                bodyRenderer.enabled = false;
            }
            player.playerVfx?.SpawnDeathHead(player.transform.position, player.facingDir);
        }

        if (!respawnRequested && elapsed >= RespawnRequestTime)
        {
            respawnRequested = true;
            EventBus.Publish(new PlayerDeathRespawnRequestedEvent());
        }
    }
}
