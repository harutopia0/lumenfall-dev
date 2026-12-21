using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Manages parallel Blade Art (Nail Art) charging, visual/audio charge cues, release move selection,
/// and shared damage/breakable hitbox evaluation matching export_alt HeroController & Knight_0.prefab.
/// </summary>
public class Player_BladeArts : MonoBehaviour
{
    public enum BladeArtType
    {
        None = 0,
        SunderSlash = 1,
        GaleRend = 2,
        TempestWhirl = 3
    }

    [Header("Charge Timings (export_alt HeroController)")]
    [SerializeField] private float defaultChargeTime = 1.35f;
    [SerializeField] private float graceChargeTime = 0.75f;
    [SerializeField] private float chargeEffectDelay = 0.50f;
    [SerializeField] private float dashReleaseGraceWindow = 0.10f;

    [Header("Sunder Slash (Great Slash)")]
    [SerializeField] private float sunderSlashMultiplier = 2.5f;
    [SerializeField] private float sunderSlashBurstSpeed = 25f;
    [SerializeField] private float sunderSlashBurstDuration = 0.075f;
    [SerializeField] private float sunderSlashDuration = 0.36f;
    [SerializeField] private Vector2 sunderSlashBoxSize = new Vector2(7.13f, 5.65f);
    [SerializeField] private Vector2 sunderSlashBoxOffset = new Vector2(1.4f, 0.14f);

    [Header("Gale Rend (Dash Slash)")]
    [SerializeField] private float galeRendMultiplier = 2.5f;
    [SerializeField] private float galeRendBurstSpeed = 20f;
    [SerializeField] private float galeRendBurstDuration = 0.10f;
    [SerializeField] private float galeRendDecelX = 0.75f;
    [SerializeField] private float galeRendDuration = 0.34f;
    [SerializeField] private Vector2 galeRendBoxSize = new Vector2(8.40f, 2.13f);
    [SerializeField] private Vector2 galeRendBoxOffset = new Vector2(2.69f, -0.24f);

    [Header("Tempest Whirl (Cyclone Slash)")]
    [SerializeField] private float tempestWhirlMultiplier = 1.25f;
    [SerializeField] private float tempestWhirlMoveSpeed = 6f;
    [SerializeField] private float tempestWhirlBaseDuration = 0.45f;
    [SerializeField] private float tempestWhirlMaxDuration = 1.20f;
    [SerializeField] private float tempestWhirlMashExtension = 0.30f;
    [SerializeField] private float tempestWhirlHitInterval = 0.15f;
    [SerializeField] private float tempestWhirlHoverMinVy = -4f;
    [SerializeField] private Vector2 tempestWhirlSideBoxSize = new Vector2(4.85f, 2.54f);
    [SerializeField] private Vector2 tempestWhirlSideBoxOffset = new Vector2(2.42f, -0.36f);

    [Header("Targeting")]
    [SerializeField] private LayerMask whatIsTarget = 1 << 8;
    [SerializeField] private LayerMask whatIsBreakable = 1 << 12;

    [Header("Child VFX Objects")]
    [SerializeField] private GameObject chargeVfxObject;
    [SerializeField] private GameObject readyVfxObject;
    [SerializeField] private GameObject sunderSlashVfxObject;
    [SerializeField] private GameObject galeRendVfxObject;
    [SerializeField] private GameObject tempestWhirlVfxObject;

    [Header("Audio")]
    [SerializeField] private AudioSource chargeLoopSource;
    [SerializeField] private SoundCue chargeInitiateCue;
    [SerializeField] private SoundCue chargeCompleteCue;
    [SerializeField] private SoundCue sunderSlashCue;
    [SerializeField] private SoundCue tempestShortCue;
    [SerializeField] private SoundCue tempestLongCue;

    private Player player;
    private Entity_Combat combat;
    private Entity_VFX entityVfx;
    private float chargeTimer;
    private float dashGraceTimer;
    private bool isCharging;
    private bool chargeVfxShown;
    private bool readyCuePlayed;

    private readonly Collider2D[] enemyBuffer = new Collider2D[16];
    private readonly Collider2D[] breakableBuffer = new Collider2D[8];

    public float ChargeTimer => chargeTimer;
    public float RequiredChargeTime => (player != null && player.abilities != null && player.abilities.HasBlademasterGrace)
        ? graceChargeTime
        : defaultChargeTime;
    public bool IsCharging => isCharging;
    public bool IsFullyCharged => isCharging && chargeTimer >= RequiredChargeTime;

    public float SunderSlashMultiplier => sunderSlashMultiplier;
    public float SunderSlashBurstSpeed => sunderSlashBurstSpeed;
    public float SunderSlashBurstDuration => sunderSlashBurstDuration;
    public float SunderSlashDuration => sunderSlashDuration;
    public Vector2 SunderSlashBoxSize => sunderSlashBoxSize;
    public Vector2 SunderSlashBoxOffset => sunderSlashBoxOffset;

    public float GaleRendMultiplier => galeRendMultiplier;
    public float GaleRendBurstSpeed => galeRendBurstSpeed;
    public float GaleRendBurstDuration => galeRendBurstDuration;
    public float GaleRendDecelX => galeRendDecelX;
    public float GaleRendDuration => galeRendDuration;
    public Vector2 GaleRendBoxSize => galeRendBoxSize;
    public Vector2 GaleRendBoxOffset => galeRendBoxOffset;

    public float TempestWhirlMultiplier => tempestWhirlMultiplier;
    public float TempestWhirlMoveSpeed => tempestWhirlMoveSpeed;
    public float TempestWhirlBaseDuration => tempestWhirlBaseDuration;
    public float TempestWhirlMaxDuration => tempestWhirlMaxDuration;
    public float TempestWhirlMashExtension => tempestWhirlMashExtension;
    public float TempestWhirlHitInterval => tempestWhirlHitInterval;
    public float TempestWhirlHoverMinVy => tempestWhirlHoverMinVy;
    public Vector2 TempestWhirlSideBoxSize => tempestWhirlSideBoxSize;
    public Vector2 TempestWhirlSideBoxOffset => tempestWhirlSideBoxOffset;

    private void Awake()
    {
        player = GetComponent<Player>();
        combat = GetComponent<Entity_Combat>();
        entityVfx = GetComponentInChildren<Entity_VFX>();
        DisableAllChildVfx();
    }

    private void OnDisable()
    {
        CancelCharge();
    }

    /// <summary>
    /// Updates Blade Art charge accumulation and release checks each frame from <see cref="Player"/>.
    /// </summary>
    public void TickCharge(float dt, bool attackHeld, bool isDashing)
    {
        if (player == null) return;

        if (isDashing)
        {
            dashGraceTimer = dashReleaseGraceWindow;
        }
        else if (dashGraceTimer > 0f)
        {
            dashGraceTimer = Mathf.Max(0f, dashGraceTimer - dt);
        }

        if (ShouldCancelForActiveState())
        {
            CancelCharge();
            return;
        }

        bool canCharge = !player.IsInputIgnored
            && (player.abilities == null || player.abilities.HasAnyBladeArt)
            && !IsExecutingBladeArt();

        if (attackHeld && canCharge)
        {
            // Begin accumulating after the initial normal slash completes (export_alt !cState.attacking)
            if (IsNormalSlashing())
            {
                return;
            }

            isCharging = true;
            chargeTimer += dt;
            UpdateChargeVisualsAndAudio();
            return;
        }

        if (isCharging)
        {
            if (!attackHeld && IsFullyCharged && CanReleaseNow())
            {
                BladeArtType art = ResolveArtToRelease(isDashing || dashGraceTimer > 0f, player.moveInput.y);
                CancelCharge();
                if (art != BladeArtType.None)
                {
                    ExecuteBladeArt(art);
                }
                return;
            }

            CancelCharge();
        }
    }

    /// <summary>
    /// Immediately cancels any active charge timer, VFX, and loop audio.
    /// </summary>
    public void CancelCharge()
    {
        isCharging = false;
        chargeTimer = 0f;
        chargeVfxShown = false;
        readyCuePlayed = false;

        if (chargeVfxObject != null && chargeVfxObject.activeSelf)
        {
            chargeVfxObject.SetActive(false);
        }

        if (readyVfxObject != null && readyVfxObject.activeSelf)
        {
            readyVfxObject.SetActive(false);
        }

        if (chargeLoopSource != null && chargeLoopSource.isPlaying)
        {
            chargeLoopSource.Stop();
        }
    }

    public void SetSunderSlashVfx(bool active)
    {
        if (sunderSlashVfxObject != null) sunderSlashVfxObject.SetActive(active);
    }

    public void SetGaleRendVfx(bool active)
    {
        if (galeRendVfxObject != null) galeRendVfxObject.SetActive(active);
    }

    public void SetTempestWhirlVfx(bool active)
    {
        if (tempestWhirlVfxObject != null) tempestWhirlVfxObject.SetActive(active);
    }

    public void PlaySunderSlashAudio() => PlayCue2D(sunderSlashCue);
    public void PlayTempestWhirlAudio(bool extended) => PlayCue2D(extended && tempestLongCue.IsValid ? tempestLongCue : tempestShortCue);

    /// <summary>
    /// Evaluates a Blade Art hitbox against enemies and breakable barriers/walls.
    /// </summary>
    public bool EvaluateHitbox(
        Vector2 worldCenter,
        Vector2 boxSize,
        float damageMultiplier,
        BreakAttackSource breakSource,
        Vector2 hitDirection,
        HashSet<IDamageable> hitEnemies,
        HashSet<IBreakable> hitBreakables)
    {
        float baseDamage = combat != null ? combat.damage : 5f;
        float finalDamage = baseDamage * damageMultiplier;
        bool hitAny = false;

        if (whatIsTarget != 0)
        {
            ContactFilter2D targetFilter = new ContactFilter2D
            {
                useTriggers = Physics2D.queriesHitTriggers,
                useLayerMask = true
            };
            targetFilter.SetLayerMask(whatIsTarget);

            int enemyCount = Physics2D.OverlapBox(worldCenter, boxSize, 0f, targetFilter, enemyBuffer);
            for (int i = 0; i < enemyCount; i++)
            {
                Collider2D col = enemyBuffer[i];
                if (col == null) continue;

                IDamageable damageable = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
                if (damageable == null || (damageable is Entity_Health h && h.IsDead)) continue;
                if (hitEnemies != null && !hitEnemies.Add(damageable)) continue;

                hitAny = true;
                damageable.TakeDamage(finalDamage, transform);

                if (damageable is Entity_Health targetHealth && targetHealth.IsDead)
                {
                    EventBus.Publish(new HitStopRequestedEvent(0.03f, 0f, 0.04f, 0.04f));
                    EventBus.Publish(new CameraShakeEvent(CameraShakeCue.EnemyKill));
                }

                Vector2 hitPoint = Vector2.Lerp(col.ClosestPoint(worldCenter), col.bounds.center, 0.5f);
                EventBus.Publish(new CombatHitEvent(gameObject, col, hitPoint, hitDirection, finalDamage));

                if (player != null && player.lumen != null)
                {
                    player.lumen.GainLumen(player.lumen.LumenPerHit);
                }
            }
        }

        if (whatIsBreakable != 0)
        {
            ContactFilter2D breakFilter = new ContactFilter2D
            {
                useTriggers = false,
                useLayerMask = true
            };
            breakFilter.SetLayerMask(whatIsBreakable);

            int breakCount = Physics2D.OverlapBox(worldCenter, boxSize, 0f, breakFilter, breakableBuffer);
            for (int i = 0; i < breakCount; i++)
            {
                Collider2D col = breakableBuffer[i];
                if (col == null) continue;

                IBreakable breakable = col.GetComponentInParent<IBreakable>();
                if (breakable == null || (hitBreakables != null && !hitBreakables.Add(breakable))) continue;

                BreakHitResult res = breakable.TryHit(new BreakHitInfo(
                    breakSource,
                    Player_Abilities.SpellTier.Base,
                    finalDamage,
                    col.ClosestPoint(worldCenter),
                    hitDirection,
                    gameObject));

                if (res == BreakHitResult.Damaged || res == BreakHitResult.Broken)
                {
                    hitAny = true;
                }
            }
        }

        return hitAny;
    }

    private void UpdateChargeVisualsAndAudio()
    {
        float required = RequiredChargeTime;
        if (chargeTimer > chargeEffectDelay && chargeTimer < required)
        {
            if (!chargeVfxShown)
            {
                chargeVfxShown = true;
                if (chargeVfxObject != null) chargeVfxObject.SetActive(true);
                PlayCue2D(chargeInitiateCue);
            }
        }
        else if (chargeTimer >= required)
        {
            if (chargeVfxObject != null && chargeVfxObject.activeSelf)
            {
                chargeVfxObject.SetActive(false);
            }

            if (!readyCuePlayed)
            {
                readyCuePlayed = true;
                if (readyVfxObject != null) readyVfxObject.SetActive(true);
                entityVfx?.PlayFlash(Color.white, 0.85f, 0.04f, 0.05f, 0.10f);
                EventBus.Publish(new CameraShakeEvent(CameraShakeCue.EnemyKill));
                PlayCue2D(chargeCompleteCue);
                if (chargeLoopSource != null && chargeLoopSource.clip != null && !chargeLoopSource.isPlaying)
                {
                    chargeLoopSource.Play();
                }
            }
        }
    }

    private BladeArtType ResolveArtToRelease(bool dashingOrRecent, float verticalInput)
    {
        bool hasSunder = player.abilities == null || player.abilities.HasSunderSlash;
        bool hasGale = player.abilities == null || player.abilities.HasGaleRend;
        bool hasTempest = player.abilities == null || player.abilities.HasTempestWhirl;

        if (dashingOrRecent)
        {
            if (hasGale) return BladeArtType.GaleRend;
            if (hasTempest) return BladeArtType.TempestWhirl;
            return BladeArtType.None;
        }

        if (Mathf.Abs(verticalInput) > 0.5f)
        {
            if (hasTempest) return BladeArtType.TempestWhirl;
            if (hasSunder) return BladeArtType.SunderSlash;
            return BladeArtType.None;
        }

        if (hasSunder) return BladeArtType.SunderSlash;
        if (hasTempest) return BladeArtType.TempestWhirl;
        return BladeArtType.None;
    }

    private void ExecuteBladeArt(BladeArtType art)
    {
        if (player.IsBriarClinging)
        {
            player.Flip();
        }

        switch (art)
        {
            case BladeArtType.SunderSlash:
                EventBus.Publish(new BladeArtReleasedEvent(BreakAttackSource.NailArtGreat, transform.position));
                player.EnterSunderSlash();
                break;
            case BladeArtType.GaleRend:
                EventBus.Publish(new BladeArtReleasedEvent(BreakAttackSource.NailArtDash, transform.position));
                player.EnterGaleRend();
                break;
            case BladeArtType.TempestWhirl:
                EventBus.Publish(new BladeArtReleasedEvent(BreakAttackSource.NailArtCyclone, transform.position));
                player.EnterTempestWhirl();
                break;
        }
    }

    private bool IsNormalSlashing()
    {
        return player.IsSlashing || player.IsBriarWallSlashing;
    }

    private bool IsExecutingBladeArt()
    {
        return player.IsUsingBladeArt;
    }

    private bool ShouldCancelForActiveState()
    {
        return player.IsHurt
            || player.IsDead
            || player.IsInSceneTransition
            || player.IsSittingOnBench
            || player.IsAstralSurging
            || player.IsStarfallPlunging
            || player.IsCastingOrMending;
    }

    private bool CanReleaseNow()
    {
        return !player.IsInputIgnored
            && !ShouldCancelForActiveState()
            && !IsNormalSlashing()
            && !IsExecutingBladeArt();
    }

    private void DisableAllChildVfx()
    {
        if (chargeVfxObject != null) chargeVfxObject.SetActive(false);
        if (readyVfxObject != null) readyVfxObject.SetActive(false);
        if (sunderSlashVfxObject != null) sunderSlashVfxObject.SetActive(false);
        if (galeRendVfxObject != null) galeRendVfxObject.SetActive(false);
        if (tempestWhirlVfxObject != null) tempestWhirlVfxObject.SetActive(false);
    }

    private static void PlayCue2D(SoundCue cue)
    {
        if (cue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(cue);
        }
    }
}
