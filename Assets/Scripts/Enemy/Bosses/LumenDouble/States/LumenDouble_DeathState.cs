using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// <c>export_alt</c> <c>Knight_0.prefab -&gt; Hero Death</c> sequence for <see cref="Boss_LumenDouble"/>:
/// Initiate/Start (ParticleWave + ShadeParticles + DeathCrack + HitCrack)
/// -&gt; Blow (CameraRumble + Steel Soul <c>perma_death_looping_effects</c> repeating shockwave/spark/ring + black particle burst)
/// -&gt; Shatter (stop looping effects, hide body) -&gt; FinishDeathDissolve.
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
            EventBus.Publish(new HitStopRequestedEvent(0.35f, 0f, 0.01f, 0.10f));
            EventBus.Publish(new CameraShakeEvent(CameraShakeCue.EnemyKill));
        }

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
        float blowTime = dur * (0.50f / 1.80f);
        float shatterTime = dur * 0.98f;

        if (!blowStarted && elapsed >= blowTime)
        {
            blowStarted = true;
            rumbleStarted = true;
            boss.IsDeathRumbleActive = true;
            EventBus.Publish(new CameraRumbleEvent(true, 0.14f));
            activeDeathParticles?.StartPermaDeathLoopingEffects();
        }

        if (!shattered && elapsed >= shatterTime)
        {
            shattered = true;
            activeDeathParticles?.StopPermaDeathLoopingEffects();
            if (rumbleStarted)
            {
                rumbleStarted = false;
                boss.IsDeathRumbleActive = false;
                EventBus.Publish(new CameraRumbleEvent(false, 0f));
            }

            boss.SetBodyVisible(false);
        }

        if (elapsed >= dur)
        {
            dissolved = true;
            activeDeathParticles?.StopPermaDeathLoopingEffects();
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
