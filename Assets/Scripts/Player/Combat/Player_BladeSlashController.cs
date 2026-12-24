using UnityEngine;

/// <summary>
/// Orchestrates player nail slash variant selection, <c>Slash</c>/<c>SlashAlt</c> combo alternation,
/// cooldown &amp; recovery gating, and strike/VFX/audio dispatch from <see cref="NailSlashConfig"/>.
/// </summary>
[RequireComponent(typeof(Entity_Combat))]
public class Player_BladeSlashController : MonoBehaviour
{
    [SerializeField] private BladeSlashConfig config;

    private Player player;
    private Entity_Combat combat;
    private Player_VFX playerVfx;
    private Player_Audio playerAudio;
    private float lastSlashTime = -10f;
    private float attackBufferTimer;

    public BladeSlashConfig Config => config;
    public float AttackCooldown => config != null ? config.attackCooldown : 0.41f;
    public float AttackDuration => config != null ? config.attackDuration : 0.35f;
    public float AttackRecoveryTime => config != null ? config.attackRecoveryTime : 0.10f;
    public float AltAttackResetTime => config != null ? config.altAttackResetTime : 0.50f;
    public float AttackBufferTime => config != null ? config.attackBufferTime : 0.10f;

    public bool NextSlashIsAlt { get; private set; }
    public float LastAltAttackTime { get; private set; } = -10f;
    public BladeSlashProfile ActiveProfile { get; private set; }
    public bool HasBufferedAttack => attackBufferTimer > 0f;

    private void Awake()
    {
        EnsureReferences();
    }

    /// <summary>Returns <c>true</c> when the slash cooldown has elapsed.</summary>
    public bool CanSlash()
    {
        EnsureReferences();
        float referenceTime = player != null ? Mathf.Max(player.lastAttackTime, lastSlashTime) : lastSlashTime;
        return Time.time >= referenceTime + AttackCooldown;
    }

    /// <summary>Queues an attack input buffer for <see cref="AttackBufferTime"/> seconds (export_alt attackQueuing parity).</summary>
    public void QueueAttackBuffer()
    {
        attackBufferTimer = AttackBufferTime;
    }

    /// <summary>Advances the active attack input buffer timer by <paramref name="deltaTime"/>.</summary>
    public void TickAttackBuffer(float deltaTime)
    {
        if (attackBufferTimer > 0f)
        {
            attackBufferTimer = Mathf.Max(0f, attackBufferTimer - deltaTime);
        }
    }

    /// <summary>Clears any queued attack input buffer.</summary>
    public void ClearAttackBuffer()
    {
        attackBufferTimer = 0f;
    }

    /// <summary>Consumes a buffered attack input and returns <c>true</c> if buffered and cooldown has elapsed.</summary>
    public bool TryConsumeBufferedAttack()
    {
        if (attackBufferTimer > 0f && CanSlash())
        {
            attackBufferTimer = 0f;
            return true;
        }

        return false;
    }

    /// <summary>Returns <c>true</c> once the initial lock window (<c>ATTACK_RECOVERY_TIME = 0.1s</c>) has passed.</summary>
    public bool CanCancelRecovery(float elapsed)
    {
        return elapsed >= AttackRecoveryTime;
    }

    /// <summary>
    /// Resolves which of the 5 <see cref="NailSlashType"/> variants should execute from current input and movement state.
    /// </summary>
    public BladeSlashType ResolveSlashType(Vector2 moveInput, bool isGrounded, bool isWallSliding)
    {
        if (isWallSliding)
        {
            return BladeSlashType.WallSlash;
        }

        if (moveInput.y > 0.5f)
        {
            return BladeSlashType.UpSlash;
        }

        if (moveInput.y < -0.5f && !isGrounded)
        {
            return BladeSlashType.DownSlash;
        }

        return ConsumeHorizontalSlashAlt() ? BladeSlashType.SlashAlt : BladeSlashType.Slash;
    }

    /// <summary>
    /// Evaluates and toggles the alternating horizontal slash state, resetting after <see cref="AltAttackResetTime"/>.
    /// </summary>
    public bool ConsumeHorizontalSlashAlt()
    {
        if (Time.time - LastAltAttackTime > AltAttackResetTime)
        {
            NextSlashIsAlt = false;
        }

        bool useAlt = NextSlashIsAlt;
        NextSlashIsAlt = !NextSlashIsAlt;
        LastAltAttackTime = Time.time;
        return useAlt;
    }

    /// <summary>
    /// Refreshes the combo reset timer without toggling <see cref="NextSlashIsAlt"/> (used by Up/Down/Wall slashes).
    /// </summary>
    public void RefreshAltAttackTimer()
    {
        if (Time.time - LastAltAttackTime > AltAttackResetTime)
        {
            NextSlashIsAlt = false;
        }

        LastAltAttackTime = Time.time;
    }

    /// <summary>
    /// Resolves the <see cref="NailSlashProfile"/> for <paramref name="type"/>.
    /// </summary>
    public BladeSlashProfile GetProfile(BladeSlashType type)
    {
        return config != null ? config.GetProfile(type) : BladeSlashConfig.CreateDefaultProfile(type);
    }

    /// <summary>
    /// Builds an immutable <see cref="BladeSlashStrikeSpec"/> for <paramref name="profile"/> from current transform &amp; facing.
    /// </summary>
    public BladeSlashStrikeSpec BuildStrikeSpec(in BladeSlashProfile profile)
    {
        EnsureReferences();

        Vector2 boxSize = combat != null ? combat.GetBoxSizeForDirection(profile.attackDirection) : new Vector2(3f, 2f);

        int facing = player != null ? player.facingDir : 1;
        Vector2 direction;
        switch (profile.attackDirection)
        {
            case Entity_Combat.AttackDirection.Up:
                direction = Vector2.up;
                break;
            case Entity_Combat.AttackDirection.Down:
                direction = Vector2.down;
                break;
            case Entity_Combat.AttackDirection.Side:
            default:
                direction = new Vector2(profile.mirrorHorizontal ? -facing : facing, 0f);
                break;
        }

        return new BladeSlashStrikeSpec(
            boxSize,
            direction,
            profile.attackDirection,
            profile.recoilMode,
            mirrorHorizontal: profile.mirrorHorizontal,
            suppressTerrainRecoil: profile.mirrorHorizontal);
    }

    /// <summary>
    /// Starts a blade slash of <paramref name="type"/>, arming <see cref="Entity_Combat"/> and triggering VFX/audio.
    /// </summary>
    public BladeSlashProfile StartSlash(BladeSlashType type)
    {
        EnsureReferences();

        BladeSlashProfile profile = GetProfile(type);
        ActiveProfile = profile;
        ClearAttackBuffer();

        lastSlashTime = Time.time;
        if (player != null)
        {
            player.lastAttackTime = lastSlashTime;
        }

        if (!profile.togglesAltCombo)
        {
            RefreshAltAttackTimer();
        }

        if (combat != null)
        {
            combat.ArmSlashWindow(BuildStrikeSpec(profile));
            playerVfx?.PlaySlashVfx(profile, combat.GetCurrentCheckTransform(profile.attackDirection));
        }

        playerAudio?.PlaySlashSwing();
        return profile;
    }

    /// <summary>
    /// Cancels any active slash hitbox window and stops the slash VFX immediately.
    /// </summary>
    public void StopSlash()
    {
        EnsureReferences();
        combat?.CancelSlashWindow();
        playerVfx?.StopSlashVfx();
    }

    /// <summary>
    /// Resets slash cooldown immediately so the player can chain-parry fast boss combos
    /// (<c>export_alt</c> <c>HeroController.NailParryRecover()</c>).
    /// </summary>
    public void ResetSlashCooldownForParry()
    {
        EnsureReferences();
        lastSlashTime = -10f;
        if (player != null)
        {
            player.lastAttackTime = -10f;
        }
        StopSlash();
    }

    private void EnsureReferences()
    {
        if (player == null) player = GetComponent<Player>();
        if (combat == null) combat = GetComponent<Entity_Combat>();
        if (playerVfx == null) playerVfx = GetComponent<Player_VFX>();
        if (playerAudio == null) playerAudio = GetComponent<Player_Audio>();
    }
}
