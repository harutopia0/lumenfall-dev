using UnityEngine;

/// <summary>
/// ScriptableObject holding Hollow Knight (<c>export_alt</c>) nail timing constants
/// and per-variant <see cref="NailSlashProfile"/> definitions.
/// </summary>
[CreateAssetMenu(fileName = "PlayerNailSlashConfig", menuName = "Lumenfall/Combat/Nail Slash Config")]
public class NailSlashConfig : ScriptableObject
{
    [Header("Timing Constants (export_alt Parity)")]
    [Tooltip("Minimum cooldown interval in seconds between nail slashes (ATTACK_COOLDOWN_TIME).")]
    public float attackCooldown = 0.41f;

    [Tooltip("Total duration of a nail slash animation clip (ATTACK_DURATION).")]
    public float attackDuration = 0.35f;

    [Tooltip("Initial lock window in seconds before jump/dash/spell cancel is allowed (ATTACK_RECOVERY_TIME).")]
    public float attackRecoveryTime = 0.10f;

    [Tooltip("Window in seconds before horizontal SlashAlt alternates back to Slash (ALT_ATTACK_RESET).")]
    public float altAttackResetTime = 0.50f;

    [Header("Slash Profiles")]
    [SerializeField] private NailSlashProfile[] profiles =
    {
        CreateDefaultProfile(NailSlashType.Slash),
        CreateDefaultProfile(NailSlashType.SlashAlt),
        CreateDefaultProfile(NailSlashType.UpSlash),
        CreateDefaultProfile(NailSlashType.DownSlash),
        CreateDefaultProfile(NailSlashType.WallSlash)
    };

    /// <summary>
    /// Resolves the configured <see cref="NailSlashProfile"/> for <paramref name="type"/>,
    /// falling back to <see cref="CreateDefaultProfile"/> if missing.
    /// </summary>
    public NailSlashProfile GetProfile(NailSlashType type)
    {
        if (profiles != null)
        {
            for (int i = 0; i < profiles.Length; i++)
            {
                if (profiles[i].type == type)
                {
                    return profiles[i];
                }
            }
        }

        return CreateDefaultProfile(type);
    }

    /// <summary>
    /// Returns the built-in <c>export_alt</c> default profile for <paramref name="type"/>.
    /// </summary>
    public static NailSlashProfile CreateDefaultProfile(NailSlashType type)
    {
        switch (type)
        {
            case NailSlashType.SlashAlt:
                return new NailSlashProfile
                {
                    type = NailSlashType.SlashAlt,
                    attackDirection = Entity_Combat.AttackDirection.Side,
                    vfxStateName = "slashEffectAlt",
                    vfxScaleMultiplier = 1f,
                    mirrorHorizontal = false,
                    flipsBodySpriteX = false,
                    recoilMode = SlashRecoilMode.Horizontal,
                    togglesAltCombo = true,
                    isAltAnim = true,
                    slashDirY = 0
                };
            case NailSlashType.UpSlash:
                return new NailSlashProfile
                {
                    type = NailSlashType.UpSlash,
                    attackDirection = Entity_Combat.AttackDirection.Up,
                    vfxStateName = "upSlashEffect",
                    vfxScaleMultiplier = 1f,
                    mirrorHorizontal = false,
                    flipsBodySpriteX = false,
                    recoilMode = SlashRecoilMode.RecoilDown,
                    togglesAltCombo = false,
                    isAltAnim = false,
                    slashDirY = 1
                };
            case NailSlashType.DownSlash:
                return new NailSlashProfile
                {
                    type = NailSlashType.DownSlash,
                    attackDirection = Entity_Combat.AttackDirection.Down,
                    vfxStateName = "downSlashEffect",
                    vfxScaleMultiplier = 1f,
                    mirrorHorizontal = false,
                    flipsBodySpriteX = false,
                    recoilMode = SlashRecoilMode.Pogo,
                    togglesAltCombo = false,
                    isAltAnim = false,
                    slashDirY = -1
                };
            case NailSlashType.WallSlash:
                return new NailSlashProfile
                {
                    type = NailSlashType.WallSlash,
                    attackDirection = Entity_Combat.AttackDirection.Side,
                    vfxStateName = "slashEffect",
                    vfxScaleMultiplier = 1f,
                    mirrorHorizontal = true,
                    flipsBodySpriteX = true,
                    recoilMode = SlashRecoilMode.None,
                    togglesAltCombo = false,
                    isAltAnim = false,
                    slashDirY = 0
                };
            case NailSlashType.Slash:
            default:
                return new NailSlashProfile
                {
                    type = NailSlashType.Slash,
                    attackDirection = Entity_Combat.AttackDirection.Side,
                    vfxStateName = "slashEffect",
                    vfxScaleMultiplier = 1f,
                    mirrorHorizontal = false,
                    flipsBodySpriteX = false,
                    recoilMode = SlashRecoilMode.Horizontal,
                    togglesAltCombo = true,
                    isAltAnim = false,
                    slashDirY = 0
                };
        }
    }
}
