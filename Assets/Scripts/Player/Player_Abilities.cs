using UnityEngine;

/// <summary>
/// Tracks unlocked movement abilities and offensive spell upgrade tiers for the player.
/// Defaults to base (Tier 1) abilities on <c>Player.prefab</c> while supporting runtime or debug upgrades to Tier 2.
/// </summary>
public class Player_Abilities : MonoBehaviour
{
    /// <summary>
    /// Progression tier for directional offensive spells.
    /// </summary>
    public enum SpellTier
    {
        Locked = 0,
        Base = 1,
        Upgraded = 2
    }

    [Header("Movement Abilities")]
    [SerializeField] private bool hasGaleStep = true;
    [SerializeField] private bool hasUmbralVeil = false;
    [SerializeField] private bool hasBriarGrip = true;
    [SerializeField] private bool hasSeraphWings = true;
    [SerializeField] private bool hasAstralSurge = true;

    [Header("Spell Tiers")]
    [SerializeField] private SpellTier lumenBoltTier = SpellTier.Base;
    [SerializeField] private SpellTier starfallSlamTier = SpellTier.Base;
    [SerializeField] private SpellTier astralWailTier = SpellTier.Base;

    [Header("Blade Arts (Nail Arts)")]
    [SerializeField] private bool hasSunderSlash = true;
    [SerializeField] private bool hasGaleRend = true;
    [SerializeField] private bool hasTempestWhirl = true;
    [SerializeField] private bool hasBlademasterGrace = false;

    /// <summary>Gets whether Gale Step (horizontal dash) is unlocked.</summary>
    public bool HasGaleStep => hasGaleStep;

    /// <summary>Gets whether Umbral Veil (shadow dash upgrade) is unlocked.</summary>
    public bool HasUmbralVeil => hasUmbralVeil;

    /// <summary>Gets whether Briar Grip (wall cling and leap) is unlocked.</summary>
    public bool HasBriarGrip => hasBriarGrip;

    /// <summary>Gets whether Seraph Wings (mid-air double jump) is unlocked.</summary>
    public bool HasSeraphWings => hasSeraphWings;

    /// <summary>Gets whether Astral Surge (charged horizontal flight) is unlocked.</summary>
    public bool HasAstralSurge => hasAstralSurge;

    /// <summary>Gets the unlocked tier for the horizontal spell (Lumen Bolt / Eclipse Lance).</summary>
    public SpellTier LumenBoltTier => lumenBoltTier;

    /// <summary>Gets the unlocked tier for the downward spell (Starfall Slam / Abyssal Cataclysm).</summary>
    public SpellTier StarfallSlamTier => starfallSlamTier;

    /// <summary>Gets the unlocked tier for the upward spell (Astral Wail / Void Tempest).</summary>
    public SpellTier AstralWailTier => astralWailTier;

    /// <summary>Gets whether Sunder Slash (Great Slash) is unlocked.</summary>
    public bool HasSunderSlash => hasSunderSlash;

    /// <summary>Gets whether Gale Rend (Dash Slash) is unlocked.</summary>
    public bool HasGaleRend => hasGaleRend;

    /// <summary>Gets whether Tempest Whirl (Cyclone Slash) is unlocked.</summary>
    public bool HasTempestWhirl => hasTempestWhirl;

    /// <summary>Gets whether Blademaster's Grace (faster Blade Art charge) is unlocked.</summary>
    public bool HasBlademasterGrace => hasBlademasterGrace;

    /// <summary>Gets whether at least one Blade Art is unlocked.</summary>
    public bool HasAnyBladeArt => hasSunderSlash || hasGaleRend || hasTempestWhirl;

    /// <summary>Gets whether all 4 major upgrades (Umbral Veil + Tier 2 spells) are currently active.</summary>
    public bool AreAllUpgradesUnlocked =>
        hasUmbralVeil
        && lumenBoltTier == SpellTier.Upgraded
        && starfallSlamTier == SpellTier.Upgraded
        && astralWailTier == SpellTier.Upgraded;

    /// <summary>Sets Gale Step unlock state.</summary>
    public void SetGaleStepUnlocked(bool unlocked) => hasGaleStep = unlocked;

    /// <summary>Sets Umbral Veil unlock state.</summary>
    public void SetUmbralVeilUnlocked(bool unlocked) => hasUmbralVeil = unlocked;

    /// <summary>Sets Briar Grip unlock state.</summary>
    public void SetBriarGripUnlocked(bool unlocked) => hasBriarGrip = unlocked;

    /// <summary>Sets Seraph Wings unlock state.</summary>
    public void SetSeraphWingsUnlocked(bool unlocked) => hasSeraphWings = unlocked;

    /// <summary>Sets Astral Surge unlock state.</summary>
    public void SetAstralSurgeUnlocked(bool unlocked) => hasAstralSurge = unlocked;

    /// <summary>Sets the horizontal spell tier (Locked, Base, or Upgraded).</summary>
    public void SetLumenBoltTier(SpellTier tier) => lumenBoltTier = tier;

    /// <summary>Sets the downward spell tier (Locked, Base, or Upgraded).</summary>
    public void SetStarfallSlamTier(SpellTier tier) => starfallSlamTier = tier;

    /// <summary>Sets the upward spell tier (Locked, Base, or Upgraded).</summary>
    public void SetAstralWailTier(SpellTier tier) => astralWailTier = tier;

    /// <summary>Sets Sunder Slash unlock state.</summary>
    public void SetSunderSlashUnlocked(bool unlocked) => hasSunderSlash = unlocked;

    /// <summary>Sets Gale Rend unlock state.</summary>
    public void SetGaleRendUnlocked(bool unlocked) => hasGaleRend = unlocked;

    /// <summary>Sets Tempest Whirl unlock state.</summary>
    public void SetTempestWhirlUnlocked(bool unlocked) => hasTempestWhirl = unlocked;

    /// <summary>Sets Blademaster's Grace unlock state.</summary>
    public void SetBlademasterGraceUnlocked(bool unlocked) => hasBlademasterGrace = unlocked;

    /// <summary>
    /// Enables or disables all 4 upgraded skills simultaneously (Umbral Veil + all 3 Tier 2 spells).
    /// </summary>
    public void SetAllUpgradesUnlocked(bool unlocked)
    {
        if (unlocked)
        {
            hasGaleStep = true;
            hasUmbralVeil = true;
            lumenBoltTier = SpellTier.Upgraded;
            starfallSlamTier = SpellTier.Upgraded;
            astralWailTier = SpellTier.Upgraded;
        }
        else
        {
            hasUmbralVeil = false;
            if (lumenBoltTier == SpellTier.Upgraded) lumenBoltTier = SpellTier.Base;
            if (starfallSlamTier == SpellTier.Upgraded) starfallSlamTier = SpellTier.Base;
            if (astralWailTier == SpellTier.Upgraded) astralWailTier = SpellTier.Base;
        }
    }

    /// <summary>
    /// Toggles all 4 upgraded skills between Base (Tier 1) and Upgraded (Tier 2) for debug playtesting.
    /// </summary>
    public void ToggleAllUpgrades()
    {
        bool next = !AreAllUpgradesUnlocked;
        SetAllUpgradesUnlocked(next);
        Debug.Log($"[Player_Abilities] All ability upgrades {(next ? "ENABLED (Tier 2)" : "DISABLED (Tier 1)")}.");
    }
}
