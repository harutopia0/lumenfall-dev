using UnityEngine;

public class LumenDouble_SpellCastState : EnemyState
{
    public enum SpellKind
    {
        Fireball,
        Dive,
        Wail
    }

    private enum Phase { Antic, Active, Recover }

    private readonly Boss_LumenDouble boss;
    private SpellKind spell = SpellKind.Fireball;
    private Phase phase;
    private float elapsed;
    private bool spawnedMegaWave;

    public LumenDouble_SpellCastState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public void Prepare(SpellKind kind)
    {
        spell = kind;
    }

    public override void Enter()
    {
        phase = Phase.Antic;
        elapsed = 0f;
        spawnedMegaWave = false;
        boss.FaceTarget();

        LumenDoubleProfileSO p = boss.Profile;
        if (spell == SpellKind.Fireball)
        {
            boss.SetExclusiveAnimBool("fireballAntic");
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }
        else if (spell == SpellKind.Dive)
        {
            boss.SetExclusiveAnimBool("diveAntic");
            if (boss.DiveChargeObj != null) boss.DiveChargeObj.SetActive(true);
            if (p != null) boss.PlayCue(p.diveAnticCue);
            if (rb != null) rb.linearVelocity = new Vector2(0f, 10f);
        }
        else
        {
            boss.SetExclusiveAnimBool("wailAntic");
        }
    }

    public override void Exit()
    {
        boss.ClearAllAnimBools();
        if (boss.DiveChargeObj != null) boss.DiveChargeObj.SetActive(false);
        if (boss.DiveTrailObj != null) boss.DiveTrailObj.SetActive(false);
        boss.DiveShockwaveHitbox?.Deactivate();
        boss.DiveMegaWaveHitbox?.Deactivate();
        boss.WailHitbox?.Deactivate();
        base.Exit();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        if (spell == SpellKind.Fireball)
        {
            rb.linearVelocity = phase == Phase.Active
                ? new Vector2(-boss.facingDir * 2f, 0f)
                : Vector2.zero;
        }
        else if (spell == SpellKind.Dive && phase == Phase.Active)
        {
            rb.linearVelocity = new Vector2(0f, -50f);
        }
        else if (spell == SpellKind.Wail)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    public override void Update()
    {
        elapsed += Time.deltaTime;
        base.Update();
        LumenDoubleProfileSO p = boss.Profile;

        if (spell == SpellKind.Fireball)
        {
            if (phase == Phase.Antic && elapsed >= 0.10f)
            {
                phase = Phase.Active;
                elapsed = 0f;
                boss.SetExclusiveAnimBool("fireballCast");
                if (p != null)
                {
                    bool upgraded = p.fireballTier == Player_Abilities.SpellTier.Upgraded;
                    boss.PlayCue(p.fireballCue);
                    if (p.fireballMuzzlePrefab != null)
                    {
                        Vector3 muzzleOff = upgraded
                            ? new Vector3(1.31f, -0.03f, -0.001f)
                            : new Vector3(1.13f, 0f, -0.001f);
                        boss.SpawnFacingScaledVfx(p.fireballMuzzlePrefab, muzzleOff);
                    }
                    if (p.fireballProjectilePrefab != null)
                    {
                        Vector3 spawnOff = upgraded
                            ? new Vector3(1.31f, -0.15f, -0.0005f)
                            : new Vector3(1.13f, -0.15f, -0.0005f);
                        Vector3 boltPos = boss.transform.position + new Vector3(spawnOff.x * boss.facingDir, spawnOff.y, spawnOff.z);
                        GameObject boltObj = boss.SpawnWorldVfx(p.fireballProjectilePrefab, boltPos);
                        if (boltObj != null && boltObj.TryGetComponent(out LumenDouble_BoltProjectile bolt))
                        {
                            bolt.Launch(boss.facingDir, p.fireballDamage, 22f);
                        }
                    }
                }
            }
            else if (phase == Phase.Active && elapsed >= 0.30f)
            {
                if (boss.TryConsumeQueuedFollowUp()) return;
                stateMachine.ChangeState(boss.NeutralState);
            }
        }
        else if (spell == SpellKind.Dive)
        {
            if (phase == Phase.Antic && elapsed >= 0.25f)
            {
                phase = Phase.Active;
                elapsed = 0f;
                boss.SetExclusiveAnimBool("diveFall");
                if (boss.DiveChargeObj != null) boss.DiveChargeObj.SetActive(false);
                if (boss.DiveTrailObj != null) boss.DiveTrailObj.SetActive(true);
            }
            else if (phase == Phase.Active && (boss.groundDetected || elapsed >= 1.2f))
            {
                phase = Phase.Recover;
                elapsed = 0f;
                boss.SetExclusiveAnimBool("diveLand");
                if (boss.DiveTrailObj != null) boss.DiveTrailObj.SetActive(false);
                if (rb != null) rb.linearVelocity = Vector2.zero;

                float dmg = p != null ? p.diveDamage : 1f;
                boss.DiveShockwaveHitbox?.Activate(dmg, 0.22f);
                if (p != null)
                {
                    boss.PlayCue(p.diveImpactCue);
                    if (p.diveShockwavePrefab != null)
                    {
                        Vector3 shockPos = boss.GetFeetPosition() + new Vector3(0f, 0f, -0.0014f);
                        boss.SpawnWorldVfx(p.diveShockwavePrefab, shockPos);
                    }
                }
            }
            else if (phase == Phase.Recover)
            {
                if (!spawnedMegaWave && elapsed >= 0.16f)
                {
                    spawnedMegaWave = true;
                    if (p != null && p.diveTier == Player_Abilities.SpellTier.Upgraded)
                    {
                        boss.DiveMegaWaveHitbox?.Activate(p.diveDamage, 0.20f);
                        if (p.diveMegaWavePrefab != null)
                        {
                            Vector3 megaPos = boss.GetFeetPosition() + new Vector3(0f, 0f, -0.0014f);
                            boss.SpawnWorldVfx(p.diveMegaWavePrefab, megaPos);
                        }
                    }
                }
                if (elapsed >= 0.70f)
                {
                    stateMachine.ChangeState(boss.NeutralState);
                }
            }
        }
        else // Wail
        {
            if (phase == Phase.Antic && elapsed >= 0.10f)
            {
                phase = Phase.Active;
                elapsed = 0f;
                boss.SetExclusiveAnimBool("wail");
                float dmg = p != null ? p.wailDamage : 1f;
                boss.WailHitbox?.Activate(dmg, 0.30f);
                if (p != null)
                {
                    boss.PlayCue(p.wailCue);
                    if (p.wailBurstPrefab != null)
                    {
                        float wailY = p.wailTier == Player_Abilities.SpellTier.Upgraded ? 4.74f : 3.25f;
                        boss.SpawnFacingScaledVfx(p.wailBurstPrefab, new Vector3(0f, wailY, 0.001f));
                    }
                }
            }
            else if (phase == Phase.Active && elapsed >= 0.30f)
            {
                phase = Phase.Recover;
                elapsed = 0f;
                boss.SetExclusiveAnimBool("wailEnd");
            }
            else if (phase == Phase.Recover && elapsed >= 0.20f)
            {
                stateMachine.ChangeState(boss.NeutralState);
            }
        }
    }
}
