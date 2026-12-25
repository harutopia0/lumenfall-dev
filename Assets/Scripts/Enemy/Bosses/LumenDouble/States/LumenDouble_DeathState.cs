using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// <c>export_alt</c> <c>Hero Death.prefab</c> sequence for <see cref="Boss_LumenDouble"/>:
/// Initiate/Start (18 frames @ 10 FPS = 1.80s, DeathCrack pair, 16x GhostDark, ParticleWave + ShadeParticles)
/// -> Blow (0.70s: CameraRumble + Ash L/R)
/// -> FacingCheck/Head (1.80s: stop Ash + rumble, hide body, launch CorpseHead) -> FinishDeathDissolve.
/// </summary>
public class LumenDouble_DeathState : Enemy_DeadState
{
    private readonly Boss_LumenDouble boss;
    private float elapsed;
    private bool blowStarted;
    private bool rumbleStarted;
    private bool shattered;
    private bool dissolved;
    private HeroDeathParticlesVFX activeDeathParticles;

    public LumenDouble_DeathState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        stateMachine.SwitchOffStateMachine();
        boss.DeactivateAllHitboxes();
        boss.DeactivateAllChildVfx();
        boss.SetChallengeStandby(true);
        boss.SetBodyVisible(true);
        boss.SetExclusiveAnimBool("death");

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
        }

        float dur = boss.DeathAnimDuration;
        if (dur >= 0.4f)
        {
            EventBus.Publish(new HitStopRequestedEvent(0.20f, 0.05f));
            EventBus.Publish(new CameraShakeEvent(CameraShakeCue.EnemyKill));
        }

        boss.SpawnDeathCrackPair();
        boss.SpawnDarkVoidBlobBurst(16, 20f, 35f, horizontalAshSpew: false);
        activeDeathParticles = boss.SpawnDeathParticles(Mathf.Max(2.5f, dur + 1.5f));
        boss.EnemyAudio?.PlayDeath();
        boss.PlayCue(boss.DeathTailCue);

        elapsed = 0f;
        blowStarted = false;
        rumbleStarted = false;
        shattered = false;
        dissolved = false;
    }

    public override void PhysicsUpdate()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    public override void Update()
    {
        if (dissolved) return;

        elapsed += Time.deltaTime;
        float dur = Mathf.Max(0.01f, boss.DeathAnimDuration);
        float blowTime = dur * (0.70f / 1.80f);
        float shatterTime = dur * 0.98f;

        if (!blowStarted && elapsed >= blowTime)
        {
            blowStarted = true;
            rumbleStarted = true;
            boss.IsDeathRumbleActive = true;
            EventBus.Publish(new CameraRumbleEvent(true, 0.14f));
            activeDeathParticles?.StartAshSpew();
        }

        if (!shattered && elapsed >= shatterTime)
        {
            shattered = true;
            activeDeathParticles?.StopAshSpew();
            if (rumbleStarted)
            {
                rumbleStarted = false;
                boss.IsDeathRumbleActive = false;
                EventBus.Publish(new CameraRumbleEvent(false, 0f));
            }

            boss.SetBodyVisible(false);
            boss.SpawnDeathHead();
        }

        if (elapsed >= dur)
        {
            dissolved = true;
            activeDeathParticles?.StopAshSpew();
            activeDeathParticles = null;
            if (rumbleStarted)
            {
                rumbleStarted = false;
                boss.IsDeathRumbleActive = false;
                EventBus.Publish(new CameraRumbleEvent(false, 0f));
            }
            boss.FinishDeathDissolve();
        }
    }
}
