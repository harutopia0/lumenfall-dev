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
        boss.FaceTarget();

        LumenDoubleProfileSO p = boss.Profile;
        if (spell == SpellKind.Fireball)
        {
            boss.SetAnimBoolSafe("fireballAntic", true);
        }
        else if (spell == SpellKind.Dive)
        {
            boss.SetAnimBoolSafe("diveAntic", true);
            if (boss.DiveChargeObj != null) boss.DiveChargeObj.SetActive(true);
            if (p != null) boss.PlayCue(p.diveAnticCue);
            if (rb != null) rb.linearVelocity = new Vector2(0f, 10f);
        }
        else
        {
            boss.SetAnimBoolSafe("wailAntic", true);
        }
    }

    public override void Exit()
    {
        boss.SetAnimBoolSafe("fireballAntic", false);
        boss.SetAnimBoolSafe("fireballCast", false);
        boss.SetAnimBoolSafe("diveAntic", false);
        boss.SetAnimBoolSafe("diveFall", false);
        boss.SetAnimBoolSafe("diveLand", false);
        boss.SetAnimBoolSafe("wailAntic", false);
        boss.SetAnimBoolSafe("wail", false);
        boss.SetAnimBoolSafe("wailEnd", false);
        if (boss.DiveChargeObj != null) boss.DiveChargeObj.SetActive(false);
        if (boss.DiveTrailObj != null) boss.DiveTrailObj.SetActive(false);
        boss.DiveShockwaveHitbox?.Deactivate();
        boss.WailHitbox?.Deactivate();
        base.Exit();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        if (spell == SpellKind.Dive && phase == Phase.Active)
        {
            rb.linearVelocity = new Vector2(0f, -32f);
        }
        else if (spell == SpellKind.Wail)
        {
            rb.linearVelocity = new Vector2(0f, 0f);
        }
    }

    public override void Update()
    {
        elapsed += Time.deltaTime;
        base.Update();
        LumenDoubleProfileSO p = boss.Profile;

        if (spell == SpellKind.Fireball)
        {
            if (phase == Phase.Antic && elapsed >= 0.22f)
            {
                phase = Phase.Active;
                elapsed = 0f;
                boss.SetAnimBoolSafe("fireballAntic", false);
                boss.SetAnimBoolSafe("fireballCast", true);
                if (p != null)
                {
                    boss.PlayCue(p.fireballCue);
                    if (p.fireballMuzzlePrefab != null)
                    {
                        boss.SpawnPooledVfx(p.fireballMuzzlePrefab, boss.FireballOrigin.position, true, -0.015f);
                    }
                    if (p.fireballProjectilePrefab != null)
                    {
                        GameObject boltObj = boss.SpawnPooledVfx(p.fireballProjectilePrefab, boss.FireballOrigin.position, false, -0.02f);
                        if (boltObj != null && boltObj.TryGetComponent(out LumenDouble_BoltProjectile bolt))
                        {
                            bolt.Launch(boss.facingDir, p.fireballDamage, 22f);
                        }
                    }
                }
            }
            else if (phase == Phase.Active && elapsed >= 0.25f)
            {
                stateMachine.ChangeState(boss.NeutralState);
            }
        }
        else if (spell == SpellKind.Dive)
        {
            if (phase == Phase.Antic && elapsed >= 0.28f)
            {
                phase = Phase.Active;
                elapsed = 0f;
                boss.SetAnimBoolSafe("diveAntic", false);
                boss.SetAnimBoolSafe("diveFall", true);
                if (boss.DiveChargeObj != null) boss.DiveChargeObj.SetActive(false);
                if (boss.DiveTrailObj != null) boss.DiveTrailObj.SetActive(true);
            }
            else if (phase == Phase.Active && (boss.groundDetected || elapsed >= 1.2f))
            {
                phase = Phase.Recover;
                elapsed = 0f;
                boss.SetAnimBoolSafe("diveFall", false);
                boss.SetAnimBoolSafe("diveLand", true);
                if (boss.DiveTrailObj != null) boss.DiveTrailObj.SetActive(false);
                if (rb != null) rb.linearVelocity = Vector2.zero;

                float dmg = p != null ? p.diveDamage : 1f;
                boss.DiveShockwaveHitbox?.Activate(dmg, 0.22f);
                if (p != null)
                {
                    boss.PlayCue(p.diveImpactCue);
                    if (p.diveShockwavePrefab != null)
                    {
                        boss.SpawnPooledVfx(p.diveShockwavePrefab, boss.transform.position, false, -0.02f);
                    }
                    if (p.diveTier == Player_Abilities.SpellTier.Upgraded && p.diveMegaWavePrefab != null)
                    {
                        boss.SpawnPooledVfx(p.diveMegaWavePrefab, boss.transform.position, false, -0.025f);
                    }
                }
            }
            else if (phase == Phase.Recover && elapsed >= 0.32f)
            {
                stateMachine.ChangeState(boss.NeutralState);
            }
        }
        else // Wail
        {
            if (phase == Phase.Antic && elapsed >= 0.24f)
            {
                phase = Phase.Active;
                elapsed = 0f;
                boss.SetAnimBoolSafe("wailAntic", false);
                boss.SetAnimBoolSafe("wail", true);
                float dmg = p != null ? p.wailDamage : 1f;
                boss.WailHitbox?.Activate(dmg, 0.34f);
                if (p != null)
                {
                    boss.PlayCue(p.wailCue);
                    if (p.wailBurstPrefab != null)
                    {
                        float wailY = p.wailTier == Player_Abilities.SpellTier.Upgraded ? 4.74f : 3.25f;
                        boss.SpawnPooledVfx(p.wailBurstPrefab, boss.transform.position + new Vector3(0f, wailY, 0f), false, -0.02f);
                    }
                }
            }
            else if (phase == Phase.Active && elapsed >= 0.38f)
            {
                phase = Phase.Recover;
                elapsed = 0f;
                boss.SetAnimBoolSafe("wail", false);
                boss.SetAnimBoolSafe("wailEnd", true);
            }
            else if (phase == Phase.Recover && elapsed >= 0.20f)
            {
                stateMachine.ChangeState(boss.NeutralState);
            }
        }
    }
}
