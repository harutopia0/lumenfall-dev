using UnityEngine;

/// <summary>
/// Trefoil Sanctum optional mini-boss Tier 3 (<c>Bloomflame Dread</c>, Grimmkin Nightmare).
/// HP = 100, Damage = 2; Dash 60 u/s, 5 straight fireballs (16 + 10 u/s), 5-way curving spiral, and 3 flame pillars.
/// </summary>
public class Enemy_BloomflameDread : Enemy_BloomflameBase
{
    protected override float DefaultHp => 100f;
    protected override bool SupportsSpiral => true;
    protected override bool SupportsPillar => true;
    protected override int SpiralProjectileCount => 5;

    protected override void Reset()
    {
        base.Reset();
        dashSpeed = 60f;
        dashDuration = 0.39f;
        fireballSpeed = 16f;
        fireballDamage = 2f;
        attackIntervalMin = 0.55f;
        attackIntervalMax = 0.85f;
    }

    public override void FireProjectilePattern(Vector2 aimDir)
    {
        Vector2 dir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : new Vector2(facingDir, 0f);
        SpawnFireball(dir, 16f, turnRate: 0f);
        SpawnFireball(Quaternion.Euler(0f, 0f, 45f) * dir, 16f, turnRate: 0f);
        SpawnFireball(Quaternion.Euler(0f, 0f, -45f) * dir, 16f, turnRate: 0f);
        SpawnFireball(Quaternion.Euler(0f, 0f, 22.5f) * dir, 10f, turnRate: 0f);
        SpawnFireball(Quaternion.Euler(0f, 0f, -22.5f) * dir, 10f, turnRate: 0f);
        PlayShootSfx();
    }
}
