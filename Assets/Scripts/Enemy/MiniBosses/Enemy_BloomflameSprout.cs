using UnityEngine;

/// <summary>
/// Trefoil Sanctum mini-boss Tier 1 (<c>Bloomflame Sprout</c>, Grimmkin Novice).
/// HP = 50, Damage = 1; Dash 40 u/s and 3 straight aimed fireballs (0, +45, -45 deg at 8 u/s).
/// </summary>
public class Enemy_BloomflameSprout : Enemy_BloomflameBase
{
    protected override float DefaultHp => 50f;

    public override void FireProjectilePattern(Vector2 aimDir)
    {
        Vector2 dir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : new Vector2(facingDir, 0f);
        SpawnFireball(dir, 8f, turnRate: 0f);
        SpawnFireball(Quaternion.Euler(0f, 0f, 45f) * dir, 8f, turnRate: 0f);
        SpawnFireball(Quaternion.Euler(0f, 0f, -45f) * dir, 8f, turnRate: 0f);
        PlayShootSfx();
    }
}
