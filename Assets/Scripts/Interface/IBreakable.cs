using UnityEngine;

/// <summary>
/// Attack sources capable of interacting with breakable walls, floors, ceilings, and props.
/// </summary>
public enum BreakAttackSource
{
    Nail = 0,
    LumenBolt = 1,
    AstralWail = 2,
    StarfallPlunge = 3,
    StarfallShockwave = 4,
    NailArtGreat = 5,
    NailArtDash = 6,
    NailArtCyclone = 7
}

/// <summary>
/// Ability or attack requirement needed to damage or shatter a breakable surface.
/// </summary>
public enum BreakRequirement
{
    AnyNailOrSpell = 0,
    NailOnly = 1,
    SpellOnly = 2,
    StarfallT1OrHigher = 3,
    StarfallT2Only = 4,
    AstralWailT1OrHigher = 5,
    AstralWailT2Only = 6,
    LumenBoltT1OrHigher = 7,
    LumenBoltT2Only = 8,
    NailArtAny = 9,
    NailArtGreat = 10,
    NailArtDash = 11,
    NailArtCyclone = 12
}

/// <summary>
/// Allowed incoming strike directions for directional or one-way breakable walls.
/// </summary>
[System.Flags]
public enum BreakAllowedDirection
{
    None = 0,
    FromLeft = 1 << 0,
    FromRight = 1 << 1,
    FromBelow = 1 << 2,
    FromAbove = 1 << 3,
    Any = FromLeft | FromRight | FromBelow | FromAbove
}

/// <summary>
/// Outcome of an attempted strike against an <see cref="IBreakable"/> target.
/// </summary>
public enum BreakHitResult
{
    Ignored = 0,
    Rejected = 1,
    Damaged = 2,
    Broken = 3,
    BrokenDecorative = 4
}

/// <summary>
/// Immutable hit payload passed to <see cref="IBreakable.TryHit"/>.
/// </summary>
public readonly struct BreakHitInfo
{
    public readonly BreakAttackSource Source;
    public readonly Player_Abilities.SpellTier SpellTier;
    public readonly float Damage;
    public readonly Vector2 HitPoint;
    public readonly Vector2 HitDirection;
    public readonly GameObject Attacker;

    public BreakHitInfo(
        BreakAttackSource source,
        Player_Abilities.SpellTier spellTier,
        float damage,
        Vector2 hitPoint,
        Vector2 hitDirection,
        GameObject attacker = null)
    {
        Source = source;
        SpellTier = spellTier;
        Damage = damage;
        HitPoint = hitPoint;
        HitDirection = hitDirection;
        Attacker = attacker;
    }
}

/// <summary>
/// Shared matching helpers for <see cref="BreakRequirement"/> and <see cref="BreakAllowedDirection"/>.
/// </summary>
public static class BreakRequirementUtility
{
    public static bool IsSpellSource(BreakAttackSource source)
    {
        return source == BreakAttackSource.LumenBolt
            || source == BreakAttackSource.AstralWail
            || source == BreakAttackSource.StarfallPlunge
            || source == BreakAttackSource.StarfallShockwave;
    }

    public static bool IsNailSource(BreakAttackSource source)
    {
        return source == BreakAttackSource.Nail
            || source == BreakAttackSource.NailArtGreat
            || source == BreakAttackSource.NailArtDash
            || source == BreakAttackSource.NailArtCyclone;
    }

    public static bool Matches(
        BreakRequirement requirement,
        BreakAttackSource source,
        Player_Abilities.SpellTier tier)
    {
        switch (requirement)
        {
            case BreakRequirement.AnyNailOrSpell:
                return true;

            case BreakRequirement.NailOnly:
                return IsNailSource(source);

            case BreakRequirement.SpellOnly:
                return IsSpellSource(source) && tier != Player_Abilities.SpellTier.Locked;

            case BreakRequirement.StarfallT1OrHigher:
                return (source == BreakAttackSource.StarfallPlunge || source == BreakAttackSource.StarfallShockwave)
                    && tier >= Player_Abilities.SpellTier.Base;

            case BreakRequirement.StarfallT2Only:
                return (source == BreakAttackSource.StarfallPlunge || source == BreakAttackSource.StarfallShockwave)
                    && tier >= Player_Abilities.SpellTier.Upgraded;

            case BreakRequirement.AstralWailT1OrHigher:
                return source == BreakAttackSource.AstralWail
                    && tier >= Player_Abilities.SpellTier.Base;

            case BreakRequirement.AstralWailT2Only:
                return source == BreakAttackSource.AstralWail
                    && tier >= Player_Abilities.SpellTier.Upgraded;

            case BreakRequirement.LumenBoltT1OrHigher:
                return source == BreakAttackSource.LumenBolt
                    && tier >= Player_Abilities.SpellTier.Base;

            case BreakRequirement.LumenBoltT2Only:
                return source == BreakAttackSource.LumenBolt
                    && tier >= Player_Abilities.SpellTier.Upgraded;

            case BreakRequirement.NailArtAny:
                return source == BreakAttackSource.NailArtGreat
                    || source == BreakAttackSource.NailArtDash
                    || source == BreakAttackSource.NailArtCyclone;

            case BreakRequirement.NailArtGreat:
                return source == BreakAttackSource.NailArtGreat;

            case BreakRequirement.NailArtDash:
                return source == BreakAttackSource.NailArtDash;

            case BreakRequirement.NailArtCyclone:
                return source == BreakAttackSource.NailArtCyclone;

            default:
                return false;
        }
    }

    public static bool MatchesDirection(BreakAllowedDirection allowed, Vector2 hitDirection)
    {
        if (allowed == BreakAllowedDirection.None) return false;
        if (allowed == BreakAllowedDirection.Any) return true;
        if (hitDirection.sqrMagnitude < 0.0001f) return true;

        BreakAllowedDirection incoming;
        if (Mathf.Abs(hitDirection.x) >= Mathf.Abs(hitDirection.y))
        {
            incoming = hitDirection.x >= 0f ? BreakAllowedDirection.FromLeft : BreakAllowedDirection.FromRight;
        }
        else
        {
            incoming = hitDirection.y >= 0f ? BreakAllowedDirection.FromBelow : BreakAllowedDirection.FromAbove;
        }

        return (allowed & incoming) != 0;
    }
}

/// <summary>
/// Contract for breakable walls, floors, ceilings, and props.
/// </summary>
public interface IBreakable
{
    bool IsBroken { get; }
    BreakHitResult TryHit(in BreakHitInfo hit);
    void Break(Vector2 hitPoint, Vector2 hitDirection);
}
