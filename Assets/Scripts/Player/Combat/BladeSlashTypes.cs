using System;
using UnityEngine;

/// <summary>
/// Five standard Glimmer Blade slash variants.
/// </summary>
public enum BladeSlashType
{
    Slash = 0,
    SlashAlt = 1,
    UpSlash = 2,
    DownSlash = 3,
    WallSlash = 4
}

/// <summary>
/// Recoil response applied to the attacker when a Glimmer Blade slash connects.
/// </summary>
public enum BladeSlashRecoilMode
{
    None = 0,
    Horizontal = 1,
    Pogo = 2,
    RecoilDown = 3
}

/// <summary>
/// Data-driven configuration profile for a single Glimmer Blade slash variant.
/// </summary>
[Serializable]
public struct BladeSlashProfile
{
    public BladeSlashType type;
    public Entity_Combat.AttackDirection attackDirection;
    public string vfxStateName;
    public float vfxScaleMultiplier;
    public bool mirrorHorizontal;
    public BladeSlashRecoilMode recoilMode;
    public bool togglesAltCombo;
    public bool isAltAnim;
    public int slashDirY;
}

/// <summary>
/// Immutable per-swing strike payload passed from <see cref="Player_BladeSlashController"/>
/// to <see cref="Entity_Combat"/> so entity combat stays decoupled from player-specific rules.
/// </summary>
public readonly struct BladeSlashStrikeSpec
{
    public readonly Vector2 BoxSize;
    public readonly Vector2 Direction;
    public readonly Entity_Combat.AttackDirection AttackDirection;
    public readonly BladeSlashRecoilMode RecoilMode;
    public readonly bool MirrorHorizontal;
    public readonly bool SuppressTerrainRecoil;

    public BladeSlashStrikeSpec(
        Vector2 boxSize,
        Vector2 direction,
        Entity_Combat.AttackDirection attackDirection,
        BladeSlashRecoilMode recoilMode,
        bool mirrorHorizontal,
        bool suppressTerrainRecoil)
    {
        BoxSize = boxSize;
        Direction = direction;
        AttackDirection = attackDirection;
        RecoilMode = recoilMode;
        MirrorHorizontal = mirrorHorizontal;
        SuppressTerrainRecoil = suppressTerrainRecoil;
    }
}
