using UnityEngine;
using Lumenfall.Core;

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
    /// Locks all movement abilities, spells, and Blade Arts so test scenes can verify full progression from zero.
    /// </summary>
    public void ResetAllAbilities()
    {
        hasGaleStep = false;
        hasUmbralVeil = false;
        hasBriarGrip = false;
        hasSeraphWings = false;
        hasAstralSurge = false;
        lumenBoltTier = SpellTier.Locked;
        starfallSlamTier = SpellTier.Locked;
        astralWailTier = SpellTier.Locked;
        hasSunderSlash = false;
        hasGaleRend = false;
        hasTempestWhirl = false;
        hasBlademasterGrace = false;
    }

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

    /// <summary>
    /// Returns whether <paramref name="id"/> is currently unlocked (Tier 2 satisfies Tier 1 checks).
    /// </summary>
    public bool HasAbility(AbilityId id)
    {
        switch (id)
        {
            case AbilityId.None: return true;
            case AbilityId.GaleStep: return hasGaleStep;
            case AbilityId.UmbralVeil: return hasUmbralVeil;
            case AbilityId.BriarGrip: return hasBriarGrip;
            case AbilityId.SeraphWings: return hasSeraphWings;
            case AbilityId.AstralSurge: return hasAstralSurge;
            case AbilityId.LumenBolt: return lumenBoltTier >= SpellTier.Base;
            case AbilityId.EclipseLance: return lumenBoltTier >= SpellTier.Upgraded;
            case AbilityId.StarfallSlam: return starfallSlamTier >= SpellTier.Base;
            case AbilityId.AbyssalCataclysm: return starfallSlamTier >= SpellTier.Upgraded;
            case AbilityId.AstralWail: return astralWailTier >= SpellTier.Base;
            case AbilityId.VoidTempest: return astralWailTier >= SpellTier.Upgraded;
            case AbilityId.SunderSlash: return hasSunderSlash;
            case AbilityId.GaleRend: return hasGaleRend;
            case AbilityId.TempestWhirl: return hasTempestWhirl;
            default: return false;
        }
    }

    /// <summary>
    /// Returns the built-in or catalog-configured prerequisite for <paramref name="id"/>.
    /// </summary>
    public static AbilityId GetDefaultPrerequisite(AbilityId id)
    {
        switch (id)
        {
            case AbilityId.UmbralVeil: return AbilityId.GaleStep;
            case AbilityId.EclipseLance: return AbilityId.LumenBolt;
            case AbilityId.AbyssalCataclysm: return AbilityId.StarfallSlam;
            case AbilityId.VoidTempest: return AbilityId.AstralWail;
            default: return AbilityId.None;
        }
    }

    /// <summary>
    /// Checks whether the player already satisfies the prerequisite to acquire <paramref name="id"/>.
    /// </summary>
    public bool MeetsPrerequisite(AbilityId id, AbilityCatalogSO catalog, out AbilityId missingPrereq)
    {
        AbilityId required = AbilityId.None;
        if (catalog != null && catalog.TryGetEntry(id, out AbilityDisplayData data))
        {
            required = data.prerequisiteAbility;
        }
        if (required == AbilityId.None)
        {
            required = GetDefaultPrerequisite(id);
        }

        if (required != AbilityId.None && !HasAbility(required))
        {
            missingPrereq = required;
            return false;
        }

        missingPrereq = AbilityId.None;
        return true;
    }

    /// <summary>
    /// Unlocks <paramref name="id"/> and publishes <see cref="AbilityUnlockedEvent"/>.
    /// </summary>
    public bool UnlockAbility(AbilityId id)
    {
        if (id == AbilityId.None) return false;

        bool isUpgrade = false;
        switch (id)
        {
            case AbilityId.GaleStep:
                hasGaleStep = true;
                break;
            case AbilityId.UmbralVeil:
                hasGaleStep = true;
                hasUmbralVeil = true;
                isUpgrade = true;
                break;
            case AbilityId.BriarGrip:
                hasBriarGrip = true;
                break;
            case AbilityId.SeraphWings:
                hasSeraphWings = true;
                break;
            case AbilityId.AstralSurge:
                hasAstralSurge = true;
                break;
            case AbilityId.LumenBolt:
                if (lumenBoltTier < SpellTier.Base) lumenBoltTier = SpellTier.Base;
                break;
            case AbilityId.EclipseLance:
                lumenBoltTier = SpellTier.Upgraded;
                isUpgrade = true;
                break;
            case AbilityId.StarfallSlam:
                if (starfallSlamTier < SpellTier.Base) starfallSlamTier = SpellTier.Base;
                break;
            case AbilityId.AbyssalCataclysm:
                starfallSlamTier = SpellTier.Upgraded;
                isUpgrade = true;
                break;
            case AbilityId.AstralWail:
                if (astralWailTier < SpellTier.Base) astralWailTier = SpellTier.Base;
                break;
            case AbilityId.VoidTempest:
                astralWailTier = SpellTier.Upgraded;
                isUpgrade = true;
                break;
            case AbilityId.SunderSlash:
                hasSunderSlash = true;
                break;
            case AbilityId.GaleRend:
                hasGaleRend = true;
                break;
            case AbilityId.TempestWhirl:
                hasTempestWhirl = true;
                break;
            default:
                return false;
        }

        EventBus.Publish(new AbilityUnlockedEvent(id, isUpgrade));
        return true;
    }
}
