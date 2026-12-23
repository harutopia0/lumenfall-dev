using System;
using UnityEngine;

/// <summary>
/// Canonical identifiers for all player movement abilities, offensive spells, and Blade Arts in Lumenfall.
/// </summary>
public enum AbilityId
{
    None = 0,
    GaleStep = 1,
    UmbralVeil = 2,
    BriarGrip = 3,
    SeraphWings = 4,
    AstralSurge = 5,
    LumenBolt = 6,
    StarfallSlam = 7,
    AstralWail = 8,
    EclipseLance = 9,
    AbyssalCataclysm = 10,
    VoidTempest = 11,
    SunderSlash = 12,
    GaleRend = 13,
    TempestWhirl = 14
}

/// <summary>
/// Selects which modded player animation + VFX sequence plays when acquiring an ability.
/// </summary>
public enum AbilityAcquireStyle
{
    NormalItem = 0,
    MagicalSpell = 1,
    SeraphWings = 2,
    CrystalSurge = 3,
    VoidScream = 4,
    ShadowCloak = 5
}

/// <summary>
/// Display, animation, VFX, and prerequisite metadata for a single unlockable ability.
/// </summary>
[Serializable]
public struct AbilityDisplayData
{
    public AbilityId id;
    public string displayName;
    public string categoryLabel;
    [TextArea(2, 4)]
    public string description;
    public string controlHint;
    public string pressLabel;
    public string keycapLabel;
    public string actionLine;
    public Sprite icon;
    public AbilityAcquireStyle acquireStyle;
    public Color orbTintColor;
    public Color flashColor;
    public AbilityId prerequisiteAbility;
}
