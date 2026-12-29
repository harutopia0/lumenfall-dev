using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Manages parallel Blade Art (Nail Art) charging, visual/audio charge cues, release move selection,
/// timed slash VFX lifecycles, dual flash bursts, and shared damage/breakable hitbox evaluation
/// matching export_alt HeroController & Knight_0.prefab.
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
    [SerializeField] private float sunderSlashKnockbackMult = 1.5f;
    [SerializeField] private float sunderSlashBurstSpeed = 0f;
    [SerializeField] private float sunderSlashBurstDuration = 0f;
    [SerializeField] private float sunderSlashHitboxDelay = 0.117f;
    [SerializeField] private float sunderSlashHitboxEnd = 0.300f;
    [SerializeField] private float sunderSlashDuration = 0.40f;
    [SerializeField] private float sunderSlashVfxDuration = 0.40f;
    [SerializeField] private float sunderSlashShakeDelay = 0.15f;
    [SerializeField] private Vector2 sunderSlashBoxSize = new Vector2(7.13f, 5.65f);
    [SerializeField] private Vector2 sunderSlashBoxOffset = new Vector2(1.4f, 0.53f);

    [Header("Gale Rend (Dash Slash)")]
    [SerializeField] private float galeRendMultiplier = 2.5f;
    [SerializeField] private float galeRendKnockbackMult = 1.5f;
    [SerializeField] private float galeRendBurstSpeed = 20f;
    [SerializeField] private float galeRendBurstDuration = 0f;
    [SerializeField] private float galeRendDecelX = 0.75f;
    [SerializeField] private float galeRendHitboxEnd = 0.150f;
    [SerializeField] private float galeRendDuration = 0.25f;
    [SerializeField] private float galeRendVfxDuration = 0.35f;
    [SerializeField] private float galeRendShakeDelay = 0.15f;
    [SerializeField] private Vector2 galeRendBoxSize = new Vector2(8.42f, 2.13f);
    [SerializeField] private Vector2 galeRendBoxOffset = new Vector2(3.19f, 0.36f);

    [Header("Tempest Whirl (Cyclone Slash)")]
    [SerializeField] private float tempestWhirlMultiplier = 1.25f;
    [SerializeField] private float tempestWhirlKnockbackMult = 1.0f;
    [SerializeField] private float tempestWhirlMoveSpeed = 6f;
    [SerializeField] private float tempestWhirlStartDuration = 0.10f;
    [SerializeField] private float tempestWhirlEndDuration = 0.10f;
    [SerializeField] private float tempestWhirlVfxEndDuration = 0.05f;
    [SerializeField] private float tempestWhirlExtendWindow = 0.25f;
    [SerializeField] private float tempestWhirlBaseDuration = 0.45f;
    [SerializeField] private float tempestWhirlMaxDuration = 1.20f;
    [SerializeField] private float tempestWhirlMashExtension = 0.30f;
    [SerializeField] private float tempestWhirlHitCooldown = 0.20f;
    [SerializeField] private float tempestWhirlHoverMinVy = -4f;
    [SerializeField] private Vector2 tempestWhirlSideBoxSize = new Vector2(4.84f, 2.55f);
    [SerializeField] private Vector2 tempestWhirlSideBoxOffset = new Vector2(2.44f, 0.03f);

    [Header("Flash Timings")]
    [SerializeField] private float sharpFlashDuration = 0.1333f;
    [SerializeField] private float chargeCompleteFlashDuration = 1.0f;
    [SerializeField] private float chargeCompleteFlashPeakAlpha = 0.312f;

    [Header("Targeting")]
    [SerializeField] private LayerMask whatIsTarget = 1 << 8;
    [SerializeField] private LayerMask whatIsBreakable = 1 << 12;
    [SerializeField] private LayerMask whatIsSpikeOrTink = 1 << 9;
    [SerializeField] private float spikeTinkRepeatDelay = 0.25f;

    [Header("Child VFX Objects")]
    [SerializeField] private GameObject chargeVfxObject;
    [SerializeField] private GameObject readyVfxObject;
    [SerializeField] private GameObject sunderSlashVfxObject;
    [SerializeField] private GameObject galeRendVfxObject;
    [SerializeField] private GameObject tempestWhirlVfxObject;
    [SerializeField] private SpriteRenderer flashVfxRenderer;
    [SerializeField] private SpriteRenderer chargeCompleteFlashRenderer;

    [Header("Audio")]
    [SerializeField] private AudioSource chargeLoopSource;
    [SerializeField] private AudioSource tempestAudioSource;
    [SerializeField] private float tempestAudioFadeDuration = 0.15f;
    [SerializeField] private SoundCue chargeInitiateCue;
    [SerializeField] private SoundCue chargeCompleteCue;
    [SerializeField] private SoundCue sunderSlashCue;
    [SerializeField] private SoundCue tempestShortCue;
    [SerializeField] private SoundCue tempestLongCue;

    private struct TimedVfxState
    {
        public GameObject Go;
        public Animator Anim;
        public float RemainingTimer;
    }

    private static readonly int EndingHash = Animator.StringToHash("ending");

    private Player player;
    private Entity_Combat combat;
    private float chargeTimer;
    private float dashGraceTimer;
    private bool isCharging;
    private bool chargeVfxShown;
    private bool readyCuePlayed;
    private bool pendingGaleRendAfterDash;

    private TimedVfxState sunderVfxState;
    private TimedVfxState galeVfxState;
    private Animator readyVfxAnim;
    private Animator tempestVfxAnim;
    private Animator sharpFlashAnim;
    private float tempestVfxEndTimer;
    private float sharpFlashTimer;
    private float chargeCompleteFlashTimer;
    private float tempestAudioFadeTimer;
    private float tempestAudioBaseVolume = 0.95f;
    private Color chargeCompleteBaseColor = new Color(1f, 1f, 1f, 0.312f);

    private readonly Collider2D[] enemyBuffer = new Collider2D[16];
    private readonly Collider2D[] breakableBuffer = new Collider2D[8];
    private readonly Collider2D[] spikeTinkBuffer = new Collider2D[8];
    private float nextSpikeTinkTime;

    public float ChargeTimer => chargeTimer;
    public float RequiredChargeTime => (player != null && player.abilities != null && player.abilities.HasBlademasterGrace)
        ? graceChargeTime
        : defaultChargeTime;
    public bool IsCharging => isCharging;
    public bool IsFullyCharged => isCharging && chargeTimer >= RequiredChargeTime;
    public bool IsGaleRendPending => pendingGaleRendAfterDash;

    public float SunderSlashMultiplier => sunderSlashMultiplier;
    public float SunderSlashKnockbackMult => sunderSlashKnockbackMult;
    public float SunderSlashBurstSpeed => sunderSlashBurstSpeed;
    public float SunderSlashBurstDuration => sunderSlashBurstDuration;
    public float SunderSlashHitboxDelay => sunderSlashHitboxDelay;
    public float SunderSlashHitboxEnd => sunderSlashHitboxEnd;
    public float SunderSlashDuration => sunderSlashDuration;
    public float SunderSlashShakeDelay => sunderSlashShakeDelay;
    public Vector2 SunderSlashBoxSize => sunderSlashBoxSize;
    public Vector2 SunderSlashBoxOffset => sunderSlashBoxOffset;

    public float GaleRendMultiplier => galeRendMultiplier;
    public float GaleRendKnockbackMult => galeRendKnockbackMult;
    public float GaleRendBurstSpeed => galeRendBurstSpeed;
    public float GaleRendBurstDuration => galeRendBurstDuration;
    public float GaleRendDecelX => galeRendDecelX;
    public float GaleRendHitboxEnd => galeRendHitboxEnd;
    public float GaleRendDuration => galeRendDuration;
    public float GaleRendShakeDelay => galeRendShakeDelay;
    public Vector2 GaleRendBoxSize => galeRendBoxSize;
    public Vector2 GaleRendBoxOffset => galeRendBoxOffset;

    public float TempestWhirlMultiplier => tempestWhirlMultiplier;
    public float TempestWhirlKnockbackMult => tempestWhirlKnockbackMult;
    public float TempestWhirlMoveSpeed => tempestWhirlMoveSpeed;
    public float TempestWhirlStartDuration => tempestWhirlStartDuration;
    public float TempestWhirlEndDuration => tempestWhirlEndDuration;
    public float TempestWhirlVfxEndDuration => tempestWhirlVfxEndDuration;
    public float TempestWhirlExtendWindow => tempestWhirlExtendWindow;
    public float TempestWhirlBaseDuration => tempestWhirlBaseDuration;
    public float TempestWhirlMaxDuration => tempestWhirlMaxDuration;
    public float TempestWhirlMashExtension => tempestWhirlMashExtension;
    public float TempestWhirlHitCooldown => tempestWhirlHitCooldown;
    public float TempestWhirlHoverMinVy => tempestWhirlHoverMinVy;
    public Vector2 TempestWhirlSideBoxSize => tempestWhirlSideBoxSize;
    public Vector2 TempestWhirlSideBoxOffset => tempestWhirlSideBoxOffset;

    private void Awake()
    {
        player = GetComponent<Player>();
        combat = GetComponent<Entity_Combat>();
        if (whatIsSpikeOrTink == 0)
        {
            int spikeLayer = LayerMask.NameToLayer("Spikes");
            if (spikeLayer >= 0) whatIsSpikeOrTink = 1 << spikeLayer;
        }

        InitTimedVfx(ref sunderVfxState, sunderSlashVfxObject);
        InitTimedVfx(ref galeVfxState, galeRendVfxObject);
        if (readyVfxObject != null) readyVfxAnim = readyVfxObject.GetComponent<Animator>();
        if (tempestWhirlVfxObject != null) tempestVfxAnim = tempestWhirlVfxObject.GetComponent<Animator>();
        if (flashVfxRenderer != null) sharpFlashAnim = flashVfxRenderer.GetComponent<Animator>();
        if (chargeCompleteFlashRenderer != null) chargeCompleteBaseColor = chargeCompleteFlashRenderer.color;
        if (tempestAudioSource != null) tempestAudioBaseVolume = tempestAudioSource.volume;

        DisableAllChildVfx();
    }

    private void OnDisable()
    {
        ClearPendingGaleRend();
        CancelCharge();
        CancelAllActiveBladeArtVfx();
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        TickTimedVfx(ref sunderVfxState, dt);
        TickTimedVfx(ref galeVfxState, dt);

        if (tempestVfxEndTimer > 0f)
        {
            tempestVfxEndTimer -= dt;
            if (tempestVfxEndTimer <= 0f)
            {
                if (tempestWhirlVfxObject != null) tempestWhirlVfxObject.SetActive(false);
            }
        }

        if (sharpFlashTimer > 0f && flashVfxRenderer != null)
        {
            sharpFlashTimer -= dt;
            if (sharpFlashTimer <= 0f)
            {
                flashVfxRenderer.gameObject.SetActive(false);
            }
        }

        if (chargeCompleteFlashTimer > 0f && chargeCompleteFlashRenderer != null)
        {
            chargeCompleteFlashTimer -= dt;
            float dur = Mathf.Max(0.01f, chargeCompleteFlashDuration);
            float t = Mathf.Clamp01(1f - chargeCompleteFlashTimer / dur);
            Color c = chargeCompleteBaseColor;
            c.a = Mathf.Lerp(chargeCompleteFlashPeakAlpha, 0f, t);
            chargeCompleteFlashRenderer.color = c;

            if (chargeCompleteFlashTimer <= 0f)
            {
                chargeCompleteFlashRenderer.gameObject.SetActive(false);
            }
        }

        if (tempestAudioFadeTimer > 0f && tempestAudioSource != null)
        {
            tempestAudioFadeTimer -= dt;
            float fadeDur = Mathf.Max(0.01f, tempestAudioFadeDuration);
            float t = Mathf.Clamp01(tempestAudioFadeTimer / fadeDur);
            tempestAudioSource.volume = tempestAudioBaseVolume * t;
            if (tempestAudioFadeTimer <= 0f)
            {
                tempestAudioSource.Stop();
                tempestAudioSource.volume = tempestAudioBaseVolume;
            }
        }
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
            ClearPendingGaleRend();
            CancelCharge();
            CancelAllActiveBladeArtVfx();
            return;
        }

        bool canCharge = !player.IsInputIgnored
            && (player.abilities == null || player.abilities.HasAnyBladeArt)
            && !IsExecutingBladeArt();

        if (attackHeld && canCharge)
        {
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
                bool hasGale = player.abilities == null || player.abilities.HasGaleRend;
                if (isDashing)
                {
                    CancelCharge();
                    if (hasGale)
                    {
                        // export_alt Dash Slash Ready: wait for DASH END instead of cancelling active dash mid-flight.
                        pendingGaleRendAfterDash = true;
                    }
                    return;
                }

                BladeArtType art = ResolveArtToRelease(dashGraceTimer > 0f, player.moveInput.y);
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
    /// Consumes a queued Gale Rend (Dash Slash Ready) immediately when Gale Step finishes.
    /// </summary>
    public bool TryConsumePendingGaleRend()
    {
        if (!pendingGaleRendAfterDash) return false;
        pendingGaleRendAfterDash = false;

        if (!CanReleaseNow()) return false;
        ExecuteBladeArt(BladeArtType.GaleRend);
        return true;
    }

    public void ClearPendingGaleRend()
    {
        pendingGaleRendAfterDash = false;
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

    public void PlaySunderSlashVfx(int facingDir)
    {
        PlayTimedVfx(ref sunderVfxState, sunderSlashVfxDuration);
    }

    public void PlayGaleRendVfx(int facingDir)
    {
        PlayTimedVfx(ref galeVfxState, galeRendVfxDuration);
    }

    public void StartTempestWhirlVfx()
    {
        tempestVfxEndTimer = 0f;
        if (tempestWhirlVfxObject == null) return;
        tempestWhirlVfxObject.SetActive(true);
        if (tempestVfxAnim != null)
        {
            tempestVfxAnim.SetBool(EndingHash, false);
            tempestVfxAnim.Play(0, 0, 0f);
        }
    }

    public void EndTempestWhirlVfx()
    {
        if (tempestWhirlVfxObject == null || !tempestWhirlVfxObject.activeSelf) return;
        if (tempestVfxAnim != null)
        {
            tempestVfxAnim.SetBool(EndingHash, true);
        }
        tempestVfxEndTimer = Mathf.Max(0.02f, tempestWhirlVfxEndDuration);
    }

    /// <summary>
    /// Plays the export_alt SD Sharp Flash (4-frame Screen-blend burst at 30 FPS) on Blade Art release.
    /// </summary>
    public void PlaySharpFlash()
    {
        if (flashVfxRenderer == null) return;
        sharpFlashTimer = Mathf.Max(0.02f, sharpFlashDuration);
        flashVfxRenderer.gameObject.SetActive(true);
        if (sharpFlashAnim != null)
        {
            sharpFlashAnim.Rebind();
            sharpFlashAnim.Play(0, 0, 0f);
        }
    }

    /// <summary>
    /// Plays the export_alt White Flash NA (HUD_white_light fading alpha 0.312 -> 0 over 1.0s) on charge complete.
    /// </summary>
    public void PlayChargeCompleteFlash()
    {
        if (chargeCompleteFlashRenderer == null) return;
        chargeCompleteFlashTimer = Mathf.Max(0.05f, chargeCompleteFlashDuration);
        Color c = chargeCompleteBaseColor;
        c.a = chargeCompleteFlashPeakAlpha;
        chargeCompleteFlashRenderer.color = c;
        chargeCompleteFlashRenderer.gameObject.SetActive(true);
    }

    public void PlayFlashBurst(float scale = 2.6f, float duration = 0.12f) => PlaySharpFlash();

    public void SetSunderSlashVfx(bool active)
    {
        if (active) PlaySunderSlashVfx(player != null ? player.facingDir : 1);
        else ResetTimedVfx(ref sunderVfxState);
    }

    public void SetGaleRendVfx(bool active)
    {
        if (active) PlayGaleRendVfx(player != null ? player.facingDir : 1);
        else ResetTimedVfx(ref galeVfxState);
    }

    public void SetTempestWhirlVfx(bool active)
    {
        if (active) StartTempestWhirlVfx();
        else
        {
            tempestVfxEndTimer = 0f;
            if (tempestWhirlVfxObject != null) tempestWhirlVfxObject.SetActive(false);
        }
    }

    public void CancelAllActiveBladeArtVfx()
    {
        ResetTimedVfx(ref sunderVfxState);
        ResetTimedVfx(ref galeVfxState);
        tempestVfxEndTimer = 0f;
        if (tempestWhirlVfxObject != null) tempestWhirlVfxObject.SetActive(false);
        sharpFlashTimer = 0f;
        if (flashVfxRenderer != null) flashVfxRenderer.gameObject.SetActive(false);
        chargeCompleteFlashTimer = 0f;
        if (chargeCompleteFlashRenderer != null) chargeCompleteFlashRenderer.gameObject.SetActive(false);
        StopTempestWhirlAudioImmediate();
    }

    public void PlaySunderSlashAudio() => PlayCue2D(sunderSlashCue);
    public void PlayTempestWhirlAudio(bool extended) => PlayCue2D(extended && tempestLongCue.IsValid ? tempestLongCue : tempestShortCue);

    /// <summary>
    /// Starts the dedicated Cyclone Slash audio clip from the beginning (export_alt Play Audio).
    /// </summary>
    public void StartTempestWhirlAudio()
    {
        tempestAudioFadeTimer = 0f;
        if (tempestAudioSource != null && tempestAudioSource.clip != null)
        {
            tempestAudioSource.volume = tempestAudioBaseVolume;
            tempestAudioSource.Stop();
            tempestAudioSource.Play();
            return;
        }

        PlayTempestWhirlAudio(extended: true);
    }

    /// <summary>
    /// Fades out the active Cyclone Slash audio smoothly over <see cref="tempestAudioFadeDuration"/> (export_alt Cyclone End).
    /// </summary>
    public void FadeOutTempestWhirlAudio()
    {
        if (tempestAudioSource != null && tempestAudioSource.isPlaying)
        {
            tempestAudioFadeTimer = Mathf.Max(0.02f, tempestAudioFadeDuration);
        }
    }

    /// <summary>
    /// Immediately stops Cyclone Slash audio on cancel/hurt/disable (export_alt Cancel All).
    /// </summary>
    public void StopTempestWhirlAudioImmediate()
    {
        tempestAudioFadeTimer = 0f;
        if (tempestAudioSource != null)
        {
            if (tempestAudioSource.isPlaying) tempestAudioSource.Stop();
            tempestAudioSource.volume = tempestAudioBaseVolume;
        }
    }

    /// <summary>
    /// Evaluates a Blade Art hitbox against enemies and breakable barriers/walls using exact
    /// export_alt rounded integer damage (<c>Mathf.RoundToInt</c>) and knockback scaling.
    /// </summary>
    public bool EvaluateHitbox(
        Vector2 worldCenter,
        Vector2 boxSize,
        float damageMultiplier,
        BreakAttackSource breakSource,
        Vector2 hitDirection,
        HashSet<IDamageable> hitEnemies,
        HashSet<IBreakable> hitBreakables,
        float knockbackMultiplier = 1f)
    {
        float baseDamage = combat != null ? combat.damage : 5f;
        float finalDamage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * damageMultiplier));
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
                if (damageable == null) continue;

                if (damageable is Enemy_Health enemyHealth)
                {
                    if (enemyHealth.IsDead || enemyHealth.IsInvulnerable || enemyHealth.IsEvadingHit) continue;
                    if (hitEnemies != null && !hitEnemies.Add(damageable)) continue;
                    if (!enemyHealth.TakeDamageWithKnockback(finalDamage, transform, ignoreEvasion: false, knockbackMagnitude: knockbackMultiplier)) continue;
                }
                else
                {
                    if (damageable is Entity_Health h && h.IsDead) continue;
                    if (hitEnemies != null && !hitEnemies.Add(damageable)) continue;
                    damageable.TakeDamage(finalDamage, transform);
                }

                hitAny = true;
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
                useTriggers = true,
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

        TryHandleSpikeTink(worldCenter, boxSize, hitDirection);
        return hitAny;
    }

    private bool TryHandleSpikeTink(Vector2 worldCenter, Vector2 boxSize, Vector2 hitDirection)
    {
        if (whatIsSpikeOrTink == 0 || Time.time < nextSpikeTinkTime) return false;

        ContactFilter2D spikeFilter = new ContactFilter2D
        {
            useTriggers = true,
            useLayerMask = true
        };
        spikeFilter.SetLayerMask(whatIsSpikeOrTink);

        int spikeCount = Physics2D.OverlapBox(worldCenter, boxSize, 0f, spikeFilter, spikeTinkBuffer);
        if (spikeCount <= 0) return false;

        Collider2D hitCol = spikeTinkBuffer[0];
        if (hitCol == null) return false;

        nextSpikeTinkTime = Time.time + Mathf.Max(0.05f, spikeTinkRepeatDelay);
        Vector2 hitPoint = hitCol.ClosestPoint(worldCenter);
        Vector2 dir = hitDirection.sqrMagnitude > 0.001f
            ? hitDirection.normalized
            : new Vector2(player != null ? player.facingDir : 1, 0f);

        EventBus.Publish(new TerrainThunkEvent(gameObject, hitPoint, dir, isSpikeOrBlock: true));
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Small));
        return true;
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
                if (readyVfxObject != null)
                {
                    readyVfxObject.SetActive(true);
                    if (readyVfxAnim != null)
                    {
                        readyVfxAnim.Play(0, 0, 0f);
                    }
                }
                PlayChargeCompleteFlash();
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
            return hasGale ? BladeArtType.GaleRend : BladeArtType.None;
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

    private static void InitTimedVfx(ref TimedVfxState state, GameObject go)
    {
        state.Go = go;
        if (go == null) return;
        state.Anim = go.GetComponent<Animator>();
    }

    private static void PlayTimedVfx(ref TimedVfxState state, float duration)
    {
        if (state.Go == null) return;
        state.RemainingTimer = duration;
        state.Go.SetActive(true);
        if (state.Anim != null)
        {
            state.Anim.Rebind();
            state.Anim.Play(0, 0, 0f);
        }
    }

    private static void TickTimedVfx(ref TimedVfxState state, float dt)
    {
        if (state.Go == null || state.RemainingTimer <= 0f) return;

        state.RemainingTimer -= dt;
        if (state.RemainingTimer <= 0f)
        {
            ResetTimedVfx(ref state);
        }
    }

    private static void ResetTimedVfx(ref TimedVfxState state)
    {
        state.RemainingTimer = 0f;
        if (state.Go != null)
        {
            state.Go.SetActive(false);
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
        if (flashVfxRenderer != null) flashVfxRenderer.gameObject.SetActive(false);
        if (chargeCompleteFlashRenderer != null) chargeCompleteFlashRenderer.gameObject.SetActive(false);
    }

    private static void PlayCue2D(SoundCue cue)
    {
        if (cue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(cue);
        }
    }
}
