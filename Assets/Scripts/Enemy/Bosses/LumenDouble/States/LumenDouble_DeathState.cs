using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// 4-phase <c>export_alt</c> Hero Death sequence for <see cref="Boss_LumenDouble"/>:
/// freeze + DeathCrack + audio -> CameraRumble + horizontal Ash Spew -> Shatter burst + hide body + bouncing DeathHead -> dissolve.
/// </summary>
public class LumenDouble_DeathState : Enemy_DeadState
{
    private readonly Boss_LumenDouble boss;
    private float elapsed;
    private float nextAshSpewTime;
    private bool rumbleStarted;
    private bool shattered;
    private bool dissolved;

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
            EventBus.Publish(new CameraShakeEvent(0.45f));
        }

        if (boss.DeathCrackVfxPrefab != null)
        {
            boss.SpawnPooledVfx(boss.DeathCrackVfxPrefab, boss.transform.position, false, -0.01f);
        }
        boss.SpawnDarkVoidBlobBurst(4, 14f, 24f, horizontalAshSpew: true);
        boss.EnemyAudio?.PlayDeath();
        boss.PlayCue(boss.DeathTailCue);

        elapsed = 0f;
        nextAshSpewTime = dur * 0.14f;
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
        float ashStart = dur * 0.14f;
        float shatterTime = dur * 0.90f;
        float ashInterval = Mathf.Min(0.12f, Mathf.Max(0.02f, dur * 0.12f));

        if (!shattered && elapsed >= ashStart)
        {
            if (!rumbleStarted)
            {
                rumbleStarted = true;
                boss.IsDeathRumbleActive = true;
                EventBus.Publish(new CameraRumbleEvent(true, 0.12f));
            }

            if (elapsed >= nextAshSpewTime)
            {
                nextAshSpewTime = elapsed + ashInterval;
                boss.SpawnDarkVoidBlobBurst(2, 12f, 22f, horizontalAshSpew: true);
            }
        }

        if (!shattered && elapsed >= shatterTime)
        {
            shattered = true;
            if (rumbleStarted)
            {
                rumbleStarted = false;
                boss.IsDeathRumbleActive = false;
                EventBus.Publish(new CameraRumbleEvent(false, 0f));
            }

            EventBus.Publish(new CameraShakeEvent(0.55f));
            if (boss.DeathCrackVfxPrefab != null)
            {
                boss.SpawnPooledVfx(boss.DeathCrackVfxPrefab, boss.transform.position, false, -0.01f);
            }
            boss.SpawnDarkVoidBlobBurst(14, 14f, 28f, horizontalAshSpew: false);
            boss.SetBodyVisible(false);
            boss.SpawnDeathHead();
        }

        if (elapsed >= dur)
        {
            dissolved = true;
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
