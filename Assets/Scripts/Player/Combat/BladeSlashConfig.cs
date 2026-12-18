using UnityEngine;

/// <summary>
/// ScriptableObject holding Hollow Knight (<c>export_alt</c>) nail timing constants
/// and per-variant <see cref="NailSlashProfile"/> definitions.
/// </summary>
[CreateAssetMenu(fileName = "PlayerBladeSlashConfig", menuName = "Lumenfall/Combat/Blade Slash Config")]
public class BladeSlashConfig : ScriptableObject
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

    [Tooltip("Input buffer window in seconds to queue the next nail slash before cooldown ends (ATTACK_QUEUE_STEPS = 5 FixedUpdate steps = 0.10s).")]
    public float attackBufferTime = 0.10f;

    [Header("Slash Profiles")]
    [SerializeField] private BladeSlashProfile[] profiles =
    {
        CreateDefaultProfile(BladeSlashType.Slash),
        CreateDefaultProfile(BladeSlashType.SlashAlt),
        CreateDefaultProfile(BladeSlashType.UpSlash),
        CreateDefaultProfile(BladeSlashType.DownSlash),
        CreateDefaultProfile(BladeSlashType.WallSlash)
    };

    /// <summary>
    /// Resolves the configured <see cref="BladeSlashProfile"/> for <paramref name="type"/>,
    /// falling back to <see cref="CreateDefaultProfile"/> if missing.
    /// </summary>
    public BladeSlashProfile GetProfile(BladeSlashType type)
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
    public static BladeSlashProfile CreateDefaultProfile(BladeSlashType type)
    {
        switch (type)
        {
            case BladeSlashType.SlashAlt:
                return new BladeSlashProfile
                {
                    type = BladeSlashType.SlashAlt,
                    attackDirection = Entity_Combat.AttackDirection.Side,
                    vfxStateName = "slashEffectAlt",
                    vfxScaleMultiplier = 1f,
                    mirrorHorizontal = false,
                    recoilMode = BladeSlashRecoilMode.Horizontal,
                    togglesAltCombo = true,
                    isAltAnim = true,
                    slashDirY = 0
                };
            case BladeSlashType.UpSlash:
                return new BladeSlashProfile
                {
                    type = BladeSlashType.UpSlash,
                    attackDirection = Entity_Combat.AttackDirection.Up,
                    vfxStateName = "upSlashEffect",
                    vfxScaleMultiplier = 1f,
                    mirrorHorizontal = false,
                    recoilMode = BladeSlashRecoilMode.RecoilDown,
                    togglesAltCombo = false,
                    isAltAnim = false,
                    slashDirY = 1
                };
            case BladeSlashType.DownSlash:
                return new BladeSlashProfile
                {
                    type = BladeSlashType.DownSlash,
                    attackDirection = Entity_Combat.AttackDirection.Down,
                    vfxStateName = "downSlashEffect",
                    vfxScaleMultiplier = 1f,
                    mirrorHorizontal = false,
                    recoilMode = BladeSlashRecoilMode.Pogo,
                    togglesAltCombo = false,
                    isAltAnim = false,
                    slashDirY = -1
                };
            case BladeSlashType.WallSlash:
                return new BladeSlashProfile
                {
                    type = BladeSlashType.WallSlash,
                    attackDirection = Entity_Combat.AttackDirection.Side,
                    vfxStateName = "slashEffect",
                    vfxScaleMultiplier = 1f,
                    mirrorHorizontal = true,
                    recoilMode = BladeSlashRecoilMode.None,
                    togglesAltCombo = false,
                    isAltAnim = false,
                    slashDirY = 0
                };
            case BladeSlashType.Slash:
            default:
                return new BladeSlashProfile
                {
                    type = BladeSlashType.Slash,
                    attackDirection = Entity_Combat.AttackDirection.Side,
                    vfxStateName = "slashEffect",
                    vfxScaleMultiplier = 1f,
                    mirrorHorizontal = false,
                    recoilMode = BladeSlashRecoilMode.Horizontal,
                    togglesAltCombo = true,
                    isAltAnim = false,
                    slashDirY = 0
                };
        }
    }
}
