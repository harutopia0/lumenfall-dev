using UnityEngine;

/// <summary>
/// Trefoil Sanctum mini-boss Tier 2 (<c>Bloomflame Warden</c>, Grimmkin Master).
/// HP = 80, Damage = 1; Dash 50 u/s, 5 straight fireballs (14 + 8 u/s), and 4-way curving spiral.
/// </summary>
public class Enemy_BloomflameWarden : Enemy_BloomflameBase
{
    protected override float DefaultHp => 80f;
    protected override bool SupportsSpiral => true;
    protected override int SpiralProjectileCount => 4;

    protected override void Reset()
    {
        base.Reset();
        dashSpeed = 50f;
        dashDuration = 0.425f;
        fireballSpeed = 14f;
        attackIntervalMin = 0.55f;
        attackIntervalMax = 0.85f;
    }

    public override void FireProjectilePattern(Vector2 aimDir)
    {
        Vector2 dir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : new Vector2(facingDir, 0f);
        SpawnFireball(dir, 14f, turnRate: 0f);
        SpawnFireball(Quaternion.Euler(0f, 0f, 45f) * dir, 14f, turnRate: 0f);
        SpawnFireball(Quaternion.Euler(0f, 0f, -45f) * dir, 14f, turnRate: 0f);
        SpawnFireball(Quaternion.Euler(0f, 0f, 22.5f) * dir, 8f, turnRate: 0f);
        SpawnFireball(Quaternion.Euler(0f, 0f, -22.5f) * dir, 8f, turnRate: 0f);
        PlayShootSfx();
    }
}
