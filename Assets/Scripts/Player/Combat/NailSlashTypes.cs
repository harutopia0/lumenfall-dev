using System;
using UnityEngine;

/// <summary>
/// Five standard Hollow Knight-style nail slash variants.
/// </summary>
public enum NailSlashType
{
    Slash = 0,
    SlashAlt = 1,
    UpSlash = 2,
    DownSlash = 3,
    WallSlash = 4
}

/// <summary>
/// Recoil response applied to the attacker when a nail slash connects.
/// </summary>
public enum SlashRecoilMode
{
    None = 0,
    Horizontal = 1,
    Pogo = 2,
    RecoilDown = 3
}

/// <summary>
/// Data-driven configuration profile for a single nail slash variant.
/// </summary>
[Serializable]
public struct NailSlashProfile
{
    public NailSlashType type;
    public Entity_Combat.AttackDirection attackDirection;
    public string vfxStateName;
    public float vfxScaleMultiplier;
    public bool mirrorHorizontal;
    public bool flipsBodySpriteX;
    public SlashRecoilMode recoilMode;
    public bool togglesAltCombo;
    public bool isAltAnim;
    public int slashDirY;
}

/// <summary>
/// Immutable per-swing strike payload passed from <see cref="Player_NailSlashController"/>
/// to <see cref="Entity_Combat"/> so entity combat stays decoupled from player-specific rules.
/// </summary>
public readonly struct SlashStrikeSpec
{
    public readonly Vector2 WorldCenter;
    public readonly Vector2 BoxSize;
    public readonly Vector2 Direction;
    public readonly Entity_Combat.AttackDirection AttackDirection;
    public readonly SlashRecoilMode RecoilMode;
    public readonly bool SuppressTerrainRecoil;

    public SlashStrikeSpec(
        Vector2 worldCenter,
        Vector2 boxSize,
        Vector2 direction,
        Entity_Combat.AttackDirection attackDirection,
        SlashRecoilMode recoilMode,
        bool suppressTerrainRecoil)
    {
        WorldCenter = worldCenter;
        BoxSize = boxSize;
        Direction = direction;
        AttackDirection = attackDirection;
        RecoilMode = recoilMode;
        SuppressTerrainRecoil = suppressTerrainRecoil;
    }
}
