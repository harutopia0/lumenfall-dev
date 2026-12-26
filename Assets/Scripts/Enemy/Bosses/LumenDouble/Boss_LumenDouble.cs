using System;
using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Mirror Boss (<c>Boss_LumenDouble</c>) shared across all 5 encounters (3 Echo Shrines, Guardian, Finale).
/// Uses 1:1 <see cref="Player"/> visual hierarchy (<c>Animator</c> child at scale 1.25, negative-X forward facing),
/// zero contact damage, Player-matched hurt feedback, smart AI pacing, and clean dissolve death.
/// </summary>
public class Boss_LumenDouble : Enemy, IArenaBossEncounter
{
    [Header("Profile & Arena")]
    [SerializeField] private LumenDoubleProfileSO profile;
    [SerializeField] private bool useArenaBounds = true;
    [SerializeField] private float arenaHalfWidth = 18f;
    [SerializeField] private Transform leftBoundOverride;
    [SerializeField] private Transform rightBoundOverride;
    [SerializeField] private Transform floorBoundOverride;
    [SerializeField] private Transform ceilingBoundOverride;
    [SerializeField] private EchoChallengeInteractable echoInteractable;

    [Header("Parryable Melee & Blade Art Hitboxes (canBeParried = true)")]
    [SerializeField] private EnemyMeleeHitbox sideSlashHitbox;
    [SerializeField] private EnemyMeleeHitbox upSlashHitbox;
    [SerializeField] private EnemyMeleeHitbox downSlashHitbox;
    [SerializeField] private EnemyMeleeHitbox dashSlashHitbox;
    [SerializeField] private EnemyMeleeHitbox greatSlashHitbox;
    [SerializeField] private EnemyMeleeHitbox cycloneSlashHitbox;

    [Header("Non-Parryable Spell & SuperDash Hitboxes (canBeParried = false)")]
    [SerializeField] private EnemyMeleeHitbox diveShockwaveHitbox;
    [SerializeField] private EnemyMeleeHitbox diveMegaWaveHitbox;
    [SerializeField] private EnemyMeleeHitbox wailHitbox;
    [SerializeField] private EnemyMeleeHitbox superDashHitbox;

    [Header("Child Visuals & Origins (Player.prefab Parity)")]
    [SerializeField] private Transform fireballOrigin;
    [SerializeField] private Animator slashVfxAnim;
    [SerializeField] private Animator wingsVfxAnim;
    [SerializeField] private GameObject focusChargeObj;
    [SerializeField] private GameObject diveChargeObj;
    [SerializeField] private GameObject diveTrailObj;
    [SerializeField] private GameObject superDashChargeObj;
    [SerializeField] private GameObject superDashTrailObj;
    [SerializeField] private GameObject nailArtChargeObj;
    [SerializeField] private GameObject bladeArtReadyObj;
    [SerializeField] private GameObject bladeArtFlashObj;
    [SerializeField] private GameObject galeRendVfxObj;
    [SerializeField] private GameObject sunderSlashVfxObj;
    [SerializeField] private GameObject tempestWhirlVfxObj;
    [SerializeField] private ParticleSystem umbralVeilParticles;

    [Header("Hurt & Death VFX (Pooled)")]
    [SerializeField] private GameObject hurtCrackVfxPrefab;
    [SerializeField] private GameObject hurtGhostDarkVfxPrefab;
    [SerializeField] private GameObject deathCrackVfxPrefab;
    [SerializeField] private GameObject deathHeadPrefab;
    [SerializeField] private GameObject deathParticlesPrefab;
    [SerializeField] private SoundCue deathTailCue;
    [SerializeField] private float deathAnimDuration = 1.80f;

    [Header("Gizmos")]
    [SerializeField] private bool showGizmos = true;

#if UNITY_EDITOR
    private static GUIStyle cachedBossGizmoLabelStyle;
#endif

    public enum LumenDoubleComboFollowUp
    {
        None,
        SideSlash,
        UpSlash,
        GaleRend,
        Dive,
        DashClose,
        Fireball
    }

    public event Action OnEncounterDefeated;

    public Transform EncounterOrigin => transform;
    public LumenDoubleProfileSO Profile => profile;
    public Sprite DeathMaskSprite => profile != null ? profile.deathMaskSprite : null;
    public EnemyArenaBounds ArenaBounds { get; private set; }
    public bool UseArenaBounds => useArenaBounds;
    public Transform Target { get; private set; }

    public LumenDouble_ChallengeIdleState ChallengeIdleState { get; private set; }
    public LumenDouble_IntroRoarState IntroRoarState { get; private set; }
    public LumenDouble_NeutralState NeutralState { get; private set; }
    public LumenDouble_SlashState SlashState { get; private set; }
    public LumenDouble_DashState DashState { get; private set; }
    public LumenDouble_BladeArtState BladeArtState { get; private set; }
    public LumenDouble_SpellCastState SpellCastState { get; private set; }
    public LumenDouble_SuperDashState SuperDashState { get; private set; }
    public LumenDouble_FocusState FocusState { get; private set; }
    public LumenDouble_DeathState DeathState { get; private set; }

    public EnemyMeleeHitbox SideSlashHitbox => sideSlashHitbox;
    public EnemyMeleeHitbox UpSlashHitbox => upSlashHitbox;
    public EnemyMeleeHitbox DownSlashHitbox => downSlashHitbox;
    public EnemyMeleeHitbox DashSlashHitbox => dashSlashHitbox;
    public EnemyMeleeHitbox GreatSlashHitbox => greatSlashHitbox;
    public EnemyMeleeHitbox CycloneSlashHitbox => cycloneSlashHitbox;
    public EnemyMeleeHitbox DiveShockwaveHitbox => diveShockwaveHitbox;
    public EnemyMeleeHitbox DiveMegaWaveHitbox => diveMegaWaveHitbox;
    public EnemyMeleeHitbox WailHitbox => wailHitbox;
    public EnemyMeleeHitbox SuperDashHitbox => superDashHitbox;

    public Animator SlashVfxAnim => slashVfxAnim;
    public Animator WingsVfxAnim => wingsVfxAnim;
    public GameObject FocusChargeObj => focusChargeObj;
    public GameObject DiveChargeObj => diveChargeObj;
    public GameObject DiveTrailObj => diveTrailObj;
    public GameObject SuperDashChargeObj => superDashChargeObj;
    public GameObject SuperDashTrailObj => superDashTrailObj;
    public GameObject NailArtChargeObj => nailArtChargeObj;
    public GameObject BladeArtReadyObj => bladeArtReadyObj;
    public GameObject BladeArtFlashObj => bladeArtFlashObj;
    public GameObject GaleRendVfxObj => galeRendVfxObj;
    public GameObject SunderSlashVfxObj => sunderSlashVfxObj;
    public GameObject TempestWhirlVfxObj => tempestWhirlVfxObj;
    public ParticleSystem UmbralVeilParticles => umbralVeilParticles;
    public Transform FireballOrigin => fireballOrigin != null ? fireballOrigin : transform;

    public Vector3 GetFeetPosition() => transform.position + new Vector3(0f, -1.245f, 0f);

    public GameObject HurtGhostDarkVfxPrefab => hurtGhostDarkVfxPrefab;
    public GameObject DeathCrackVfxPrefab => deathCrackVfxPrefab;
    public GameObject DeathHeadPrefab => deathHeadPrefab;
    public GameObject DeathParticlesPrefab => deathParticlesPrefab;
    public SoundCue DeathTailCue => deathTailCue;
    public float DeathAnimDuration => deathAnimDuration;

    public int FocusHealsUsed { get; set; }
    public float ShadowDashReadyTime { get; set; }
    public float NextDashAllowedTime { get; set; }
    public bool EncounterStarted { get; private set; }
    public bool IsPhase2 { get; private set; }
    public bool HasTriggeredPhase2 { get; private set; }
    public LumenDoubleComboFollowUp QueuedFollowUp { get; set; }
    public bool IsDeathRumbleActive { get; set; }

    private bool encounterFinished;
    private SpriteRenderer bodySpriteRenderer;

    protected override void Awake()
    {
        base.Awake();
        bodySpriteRenderer = anim != null ? anim.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();

        if (rb != null)
        {
            rb.gravityScale = 1f * ExportAltGravityScale;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        if (profile != null)
        {
            moveSpeed = profile.runSpeed;
            if (Health != null) Health.InitializeDefaultHp(profile.maxHp);
        }

        // Zero contact damage on Lumen Double at all times (user design decision)
        if (ContactDamage != null)
        {
            ContactDamage.SetContactDamage(0f);
            ContactDamage.enabled = false;
        }

        ConfigureHitboxParryFlags();
        DeactivateAllHitboxes();
        DeactivateAllChildVfx();

        ChallengeIdleState = new LumenDouble_ChallengeIdleState(this, stateMachine, "idle");
        IntroRoarState = new LumenDouble_IntroRoarState(this, stateMachine, "nailArtCharge");
        NeutralState = new LumenDouble_NeutralState(this, stateMachine, "idle");
        SlashState = new LumenDouble_SlashState(this, stateMachine, "slashSide");
        DashState = new LumenDouble_DashState(this, stateMachine, "dash");
        BladeArtState = new LumenDouble_BladeArtState(this, stateMachine, "nailArtCharge");
        SpellCastState = new LumenDouble_SpellCastState(this, stateMachine, "fireballAntic");
        SuperDashState = new LumenDouble_SuperDashState(this, stateMachine, "superDashCharge");
        FocusState = new LumenDouble_FocusState(this, stateMachine, "focus");
        DeathState = new LumenDouble_DeathState(this, stateMachine, "death");
        deadState = DeathState;

        RefreshArenaBounds();
    }

    protected override void Start()
    {
        base.Start();
        ResolveTarget();
        PrewarmHurtAndDeathPools();

        if (ShouldWaitInStandby())
        {
            EncounterStarted = false;
            SetChallengeStandby(true);
            stateMachine.Initalize(ChallengeIdleState);
        }
        else
        {
            EncounterStarted = true;
            SetChallengeStandby(false);
            stateMachine.Initalize(NeutralState);
        }
    }

    private void PrewarmHurtAndDeathPools()
    {
        if (!PoolManager.HasInstance) return;
        if (hurtCrackVfxPrefab != null) PoolManager.Instance.Prewarm(hurtCrackVfxPrefab, 2);
        if (hurtGhostDarkVfxPrefab != null) PoolManager.Instance.Prewarm(hurtGhostDarkVfxPrefab, 16);
        if (deathHeadPrefab != null) PoolManager.Instance.Prewarm(deathHeadPrefab, 1);
        if (deathParticlesPrefab != null) PoolManager.Instance.Prewarm(deathParticlesPrefab, 1);
    }

    private bool ShouldWaitInStandby()
    {
        if (profile != null && profile.isEchoChallenge) return true;
        ArenaEncounterController[] arenas = FindObjectsByType<ArenaEncounterController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < arenas.Length; i++)
        {
            if (arenas[i] != null && arenas[i].ManagesBoss(this)) return true;
        }
        return false;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        OnDefeated += HandleBossDefeated;
        EventBus.Subscribe<BossRoarEvent>(HandleBossRoar);
        if (Health != null) Health.OnHit += HandleBossHit;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        OnDefeated -= HandleBossDefeated;
        EventBus.Unsubscribe<BossRoarEvent>(HandleBossRoar);
        if (Health != null) Health.OnHit -= HandleBossHit;
        if (IsDeathRumbleActive)
        {
            IsDeathRumbleActive = false;
            EventBus.Publish(new CameraRumbleEvent(false, 0f));
        }
        DeactivateAllHitboxes();
        DeactivateAllChildVfx();
    }

    public void ApplyProfile(LumenDoubleProfileSO newProfile)
    {
        profile = newProfile;
        if (profile != null)
        {
            moveSpeed = profile.runSpeed;
            if (Health != null) Health.InitializeDefaultHp(profile.maxHp);
        }
    }

    public void SetDeathDurationForTest(float deathDuration)
    {
        deathAnimDuration = Mathf.Max(0.01f, deathDuration);
    }

    public void RefreshArenaBounds()
    {
        ArenaBounds = EnemyArenaBounds.Resolve(
            transform.position,
            arenaHalfWidth,
            16f,
            TerrainLayerMask,
            leftOverride: leftBoundOverride,
            rightOverride: rightBoundOverride,
            floorOverride: floorBoundOverride,
            ceilingOverride: ceilingBoundOverride);
    }

    public Transform ResolveTarget()
    {
        if (Target != null && Target.gameObject.activeInHierarchy) return Target;
        Player p = FindAnyObjectByType<Player>(FindObjectsInactive.Exclude);
        if (p != null) Target = p.transform;
        return Target;
    }

    public void BeginEncounter()
    {
        if (encounterFinished) return;
        RefreshArenaBounds();
        ResolveTarget();
        EncounterStarted = true;
        SetChallengeStandby(false);
        SetBodyVisible(true);
        if (stateMachine != null)
        {
            stateMachine.ChangeState(NeutralState);
        }
    }

    public void ResetEncounter()
    {
        encounterFinished = false;
        IsPhase2 = false;
        HasTriggeredPhase2 = false;
        QueuedFollowUp = LumenDoubleComboFollowUp.None;
        FocusHealsUsed = 0;
        ShadowDashReadyTime = 0f;
        NextDashAllowedTime = 0f;
        DeactivateAllHitboxes();
        DeactivateAllChildVfx();
        gameObject.SetActive(true);
        SetBodyVisible(true);
        transform.position = SpawnPosition;
        if (rb != null)
        {
            rb.gravityScale = 1f * ExportAltGravityScale;
            rb.linearVelocity = Vector2.zero;
        }
        if (Health != null) Health.ResetFullHealth();

        if (ShouldWaitInStandby())
        {
            EncounterStarted = false;
            SetChallengeStandby(true);
            echoInteractable?.SetChallengeStandby();
            stateMachine?.ResetAndInitialize(ChallengeIdleState);
        }
        else
        {
            EncounterStarted = true;
            SetChallengeStandby(false);
            stateMachine?.ResetAndInitialize(NeutralState);
        }
    }

    public void SetChallengeStandby(bool standby)
    {
        if (Health != null) Health.IsInvulnerable = standby;
        if (ContactDamage != null) ContactDamage.enabled = false;
    }

    public void SetShadowDashInvulnerable(bool active)
    {
        if (Health != null) Health.IsInvulnerable = active;
        if (ContactDamage != null) ContactDamage.enabled = false;
    }

    public new void SetBodyVisible(bool visible)
    {
        if (bodySpriteRenderer != null) bodySpriteRenderer.enabled = visible;
    }

    public void NotifyEncounterDefeated()
    {
        if (encounterFinished) return;
        encounterFinished = true;
        EncounterStarted = false;
        DeactivateAllHitboxes();
        DeactivateAllChildVfx();
        echoInteractable?.MarkCompleted();
        OnEncounterDefeated?.Invoke();
    }

    public void FinishDeathDissolve()
    {
        SetAnimBoolSafe("death", false);
        SetBodyVisible(false);
        DeactivateAllHitboxes();
        DeactivateAllChildVfx();
        gameObject.SetActive(false);
    }

    public void ConfigureHitboxParryFlags()
    {
        if (sideSlashHitbox != null) sideSlashHitbox.SetCanBeParried(true);
        if (upSlashHitbox != null) upSlashHitbox.SetCanBeParried(true);
        if (downSlashHitbox != null) downSlashHitbox.SetCanBeParried(true);
        if (dashSlashHitbox != null) dashSlashHitbox.SetCanBeParried(true);
        if (greatSlashHitbox != null) greatSlashHitbox.SetCanBeParried(true);
        if (cycloneSlashHitbox != null) cycloneSlashHitbox.SetCanBeParried(true);

        if (diveShockwaveHitbox != null) diveShockwaveHitbox.SetCanBeParried(false);
        if (diveMegaWaveHitbox != null) diveMegaWaveHitbox.SetCanBeParried(false);
        if (wailHitbox != null) wailHitbox.SetCanBeParried(false);
        if (superDashHitbox != null) superDashHitbox.SetCanBeParried(false);
    }

    public void DeactivateAllHitboxes()
    {
        sideSlashHitbox?.Deactivate();
        upSlashHitbox?.Deactivate();
        downSlashHitbox?.Deactivate();
        dashSlashHitbox?.Deactivate();
        greatSlashHitbox?.Deactivate();
        cycloneSlashHitbox?.Deactivate();
        diveShockwaveHitbox?.Deactivate();
        diveMegaWaveHitbox?.Deactivate();
        wailHitbox?.Deactivate();
        superDashHitbox?.Deactivate();
    }

    public void DeactivateAllChildVfx()
    {
        if (slashVfxAnim != null) slashVfxAnim.gameObject.SetActive(false);
        if (wingsVfxAnim != null) wingsVfxAnim.gameObject.SetActive(false);
        if (focusChargeObj != null) focusChargeObj.SetActive(false);
        if (diveChargeObj != null) diveChargeObj.SetActive(false);
        if (diveTrailObj != null) diveTrailObj.SetActive(false);
        if (superDashChargeObj != null) superDashChargeObj.SetActive(false);
        if (superDashTrailObj != null) superDashTrailObj.SetActive(false);
        if (nailArtChargeObj != null) nailArtChargeObj.SetActive(false);
        if (bladeArtReadyObj != null) bladeArtReadyObj.SetActive(false);
        if (bladeArtFlashObj != null) bladeArtFlashObj.SetActive(false);
        if (galeRendVfxObj != null) galeRendVfxObj.SetActive(false);
        if (sunderSlashVfxObj != null) sunderSlashVfxObj.SetActive(false);
        if (tempestWhirlVfxObj != null) tempestWhirlVfxObj.SetActive(false);
        SetUmbralVeilParticles(false);
    }

    public void SetUmbralVeilParticles(bool active)
    {
        if (umbralVeilParticles == null) return;
        if (active)
        {
            umbralVeilParticles.gameObject.SetActive(true);
            umbralVeilParticles.Clear(true);
            umbralVeilParticles.Play(true);
        }
        else if (umbralVeilParticles.isPlaying)
        {
            umbralVeilParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    /// <summary>
    /// Spawns directional VFX matching <c>Player_VFX.SpawnDirectionalVfx</c>:
    /// position offset scaled by <c>facingDir</c>, Y-rotation 0 (Left) or 180 (Right), preserving prefab localScale.
    /// </summary>
    public GameObject SpawnDirectionalVfx(GameObject prefab, Vector3 offset)
    {
        if (prefab == null) return null;
        Vector3 pos = transform.position + new Vector3(offset.x * facingDir, offset.y, offset.z);
        Quaternion rot = Quaternion.Euler(0f, facingDir == -1 ? 0f : 180f, 0f);
        return PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(prefab, pos, rot)
            : Instantiate(prefab, pos, rot);
    }

    /// <summary>
    /// Spawns facing-scaled VFX matching <c>Player_VFX.PlayLumenBoltMuzzleVfx</c> &amp; <c>PlayAstralWailVfx</c>:
    /// position offset scaled by <c>facingDir</c>, Quaternion.identity, and <c>localScale.x = facingDir * Abs(prefabScale.x)</c>.
    /// </summary>
    public GameObject SpawnFacingScaledVfx(GameObject prefab, Vector3 offset)
    {
        if (prefab == null) return null;
        Vector3 pos = transform.position + new Vector3(offset.x * facingDir, offset.y, offset.z);
        GameObject obj = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(prefab, pos, Quaternion.identity)
            : Instantiate(prefab, pos, Quaternion.identity);
        if (obj != null)
        {
            Vector3 ps = prefab.transform.localScale;
            obj.transform.localScale = new Vector3(facingDir * Mathf.Abs(ps.x), ps.y, ps.z);
        }
        return obj;
    }

    /// <summary>Spawns world-aligned VFX preserving prefab's exact localScale (e.g. DiveShockwave, DeathCrack).</summary>
    public GameObject SpawnWorldVfx(GameObject prefab, Vector3 worldPos)
    {
        if (prefab == null) return null;
        return PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(prefab, worldPos, Quaternion.identity)
            : Instantiate(prefab, worldPos, Quaternion.identity);
    }

    public GameObject SpawnPooledVfx(GameObject prefab, Vector3 worldPos, bool flipWithFacing = true, float zOffset = -0.01f)
    {
        if (prefab == null) return null;
        Vector3 pos = new Vector3(worldPos.x, worldPos.y, transform.position.z + zOffset);
        GameObject obj = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(prefab, pos, Quaternion.identity)
            : Instantiate(prefab, pos, Quaternion.identity);

        if (obj != null && flipWithFacing)
        {
            // Player/Knight directional sprites face LEFT (-1) natively
            Vector3 s = obj.transform.localScale;
            s.x = Mathf.Abs(s.x) * (facingDir < 0 ? 1f : -1f);
            obj.transform.localScale = s;
        }
        return obj;
    }

    public void PlayCue(SoundCue cue)
    {
        if (cue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(cue, transform.position);
        }
    }

    public void FaceTarget(float deadzone = 0.08f)
    {
        Transform t = ResolveTarget();
        if (t == null) return;
        float dx = t.position.x - transform.position.x;
        if (Mathf.Abs(dx) > deadzone)
        {
            FaceDirection(dx >= 0f ? 1 : -1);
        }
    }

    public bool TryTriggerPhase2Transition()
    {
        if (profile == null || !profile.enablePhase2 || HasTriggeredPhase2) return false;
        if (Health == null || Health.IsDead) return false;
        float ratio = Health.CurrentHp / Mathf.Max(1f, Health.MaxHp);
        if (ratio > profile.phase2HpThresholdRatio) return false;

        HasTriggeredPhase2 = true;
        IsPhase2 = true;
        QueuedFollowUp = LumenDoubleComboFollowUp.None;
        IntroRoarState.Prepare(0.65f, phaseShift: true);
        stateMachine.ChangeState(IntroRoarState);
        return true;
    }

    public bool TryConsumeQueuedFollowUp()
    {
        LumenDoubleComboFollowUp next = QueuedFollowUp;
        QueuedFollowUp = LumenDoubleComboFollowUp.None;
        if (next == LumenDoubleComboFollowUp.None || stateMachine == null) return false;
        if (Health != null && Health.IsDead) return false;

        switch (next)
        {
            case LumenDoubleComboFollowUp.SideSlash:
                SlashState.Prepare(LumenDouble_SlashState.SlashVariant.Side);
                stateMachine.ChangeState(SlashState);
                return true;
            case LumenDoubleComboFollowUp.UpSlash:
                SlashState.Prepare(LumenDouble_SlashState.SlashVariant.Up);
                stateMachine.ChangeState(SlashState);
                return true;
            case LumenDoubleComboFollowUp.GaleRend:
                if (CanUseBladeArt(LumenDoubleBladeArt.DashSlash))
                {
                    BladeArtState.Prepare(LumenDoubleBladeArt.DashSlash);
                    stateMachine.ChangeState(BladeArtState);
                    return true;
                }
                SlashState.Prepare(LumenDouble_SlashState.SlashVariant.Side);
                stateMachine.ChangeState(SlashState);
                return true;
            case LumenDoubleComboFollowUp.Dive:
                if (profile != null && profile.allowDive)
                {
                    SpellCastState.Prepare(LumenDouble_SpellCastState.SpellKind.Dive);
                    stateMachine.ChangeState(SpellCastState);
                    return true;
                }
                return false;
            case LumenDoubleComboFollowUp.DashClose:
                NextDashAllowedTime = Time.time + (profile != null ? profile.dashCooldown : 2.6f);
                DashState.Prepare(dashAway: false, LumenDoubleComboFollowUp.SideSlash);
                stateMachine.ChangeState(DashState);
                return true;
            case LumenDoubleComboFollowUp.Fireball:
                if (profile != null && profile.allowFireball)
                {
                    SpellCastState.Prepare(LumenDouble_SpellCastState.SpellKind.Fireball);
                    stateMachine.ChangeState(SpellCastState);
                    return true;
                }
                return false;
            default:
                return false;
        }
    }

    public void SpawnDarkVoidBlobBurst(int count, float minSpeed, float maxSpeed, bool horizontalAshSpew = false)
    {
        if (hurtGhostDarkVfxPrefab == null || count <= 0) return;
        Vector3 pos = new Vector3(transform.position.x, transform.position.y, transform.position.z - 0.01f);
        for (int i = 0; i < count; i++)
        {
            float deg = horizontalAshSpew
                ? ((i % 2 == 0) ? UnityEngine.Random.Range(145f, 215f) : UnityEngine.Random.Range(-35f, 35f))
                : UnityEngine.Random.Range(0f, 360f);
            float rad = deg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            float speed = UnityEngine.Random.Range(minSpeed, maxSpeed);
            GameObject ghostObj = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(hurtGhostDarkVfxPrefab, pos, Quaternion.identity)
                : Instantiate(hurtGhostDarkVfxPrefab, pos, Quaternion.identity);
            if (ghostObj != null)
            {
                ghostObj.GetComponent<FlungGhostVFX>()?.Launch(dir, speed, Color.black, i % 2);
            }
        }
    }

    public void SpawnDeathCrackPair()
    {
        if (deathCrackVfxPrefab == null) return;
        GameObject primary = SpawnPooledVfx(deathCrackVfxPrefab, transform.position, false, -0.01f);
        if (primary != null) primary.transform.localScale = new Vector3(2.5f, 2.5f, 1f);

        Vector3 pos = new Vector3(transform.position.x, transform.position.y, transform.position.z - 0.01f);
        Quaternion rot = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
        GameObject secondary = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(deathCrackVfxPrefab, pos, rot)
            : Instantiate(deathCrackVfxPrefab, pos, rot);
        if (secondary != null)
        {
            float flipX = UnityEngine.Random.value < 0.5f ? -3.0f : 3.0f;
            secondary.transform.localScale = new Vector3(flipX, 3.0f, 1f);
        }
    }

    public HeroDeathParticlesVFX SpawnDeathParticles(float lifetime = 3.5f)
    {
        if (deathParticlesPrefab == null) return null;
        Vector3 pos = new Vector3(transform.position.x, transform.position.y, transform.position.z - 0.01f);
        GameObject obj = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(deathParticlesPrefab, pos, Quaternion.identity)
            : Instantiate(deathParticlesPrefab, pos, Quaternion.identity);
        if (obj == null) return null;
        HeroDeathParticlesVFX particles = obj.GetComponent<HeroDeathParticlesVFX>();
        particles?.BeginDeathSequence(lifetime);
        return particles;
    }

    public GameObject SpawnDeathHead()
    {
        if (deathHeadPrefab == null) return null;
        Vector3 pos = transform.position + new Vector3(facingDir < 0 ? -0.2f : 0.2f, -0.02f, -0.01f);
        GameObject obj = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(deathHeadPrefab, pos, Quaternion.identity)
            : Instantiate(deathHeadPrefab, pos, Quaternion.identity);
        if (obj != null)
        {
            obj.GetComponent<HeroDeathHeadVFX>()?.Launch(facingDir);
        }
        return obj;
    }

    private void HandleBossRoar(BossRoarEvent evt)
    {
        if (!evt.LockPlayer || !EncounterStarted) return;
        if (Health != null && Health.IsDead) return;
        if (stateMachine == null || stateMachine.currentState == DeathState) return;

        QueuedFollowUp = LumenDoubleComboFollowUp.None;
        IntroRoarState.Prepare(Mathf.Max(0.05f, evt.Duration), phaseShift: false);
        stateMachine.ChangeState(IntroRoarState);
    }

    public void FaceDirection(int dir)
    {
        int targetDir = dir >= 0 ? 1 : -1;
        if (facingDir != targetDir)
        {
            Flip();
        }
    }

    public bool CanUseBladeArt(LumenDoubleBladeArt art)
    {
        if (profile == null) return false;
        switch (art)
        {
            case LumenDoubleBladeArt.DashSlash: return profile.allowDashSlash;
            case LumenDoubleBladeArt.CycloneSlash: return profile.allowCycloneSlash;
            case LumenDoubleBladeArt.GreatSlash: return profile.allowGreatSlash;
            default: return false;
        }
    }

    public LumenDoubleBladeArt PickAllowedBladeArt()
    {
        if (profile == null) return LumenDoubleBladeArt.None;
        List<LumenDoubleBladeArt> list = new List<LumenDoubleBladeArt>(3);
        if (profile.allowDashSlash) list.Add(LumenDoubleBladeArt.DashSlash);
        if (profile.allowCycloneSlash) list.Add(LumenDoubleBladeArt.CycloneSlash);
        if (profile.allowGreatSlash) list.Add(LumenDoubleBladeArt.GreatSlash);
        if (list.Count == 0) return LumenDoubleBladeArt.None;
        return list[UnityEngine.Random.Range(0, list.Count)];
    }

    private void HandleBossHit(Transform attacker)
    {
        SpawnHurtFeedback(attacker);
        if (stateMachine != null && stateMachine.currentState == FocusState)
        {
            FocusState.InterruptByDamage();
        }
    }

    private void SpawnHurtFeedback(Transform attacker)
    {
        if (hurtCrackVfxPrefab != null)
        {
            Vector3 pos = transform.position + new Vector3(0f, -0.35f, -0.01f);
            Quaternion rot = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-15f, 15f));
            GameObject crack = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(hurtCrackVfxPrefab, pos, rot)
                : Instantiate(hurtCrackVfxPrefab, pos, rot);
        }

        if (hurtGhostDarkVfxPrefab != null)
        {
            float baseDeg = (attacker != null && attacker.position.x > transform.position.x) ? 180f : 0f;
            for (int i = 0; i < 6; i++)
            {
                float rad = (baseDeg + UnityEngine.Random.Range(-42f, 42f)) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                float speed = UnityEngine.Random.Range(18f, 32f);
                Vector3 pos = new Vector3(transform.position.x, transform.position.y, transform.position.z - 0.01f);
                GameObject ghostObj = PoolManager.HasInstance
                    ? PoolManager.Instance.Spawn(hurtGhostDarkVfxPrefab, pos, Quaternion.identity)
                    : Instantiate(hurtGhostDarkVfxPrefab, pos, Quaternion.identity);
                if (ghostObj != null)
                {
                    ghostObj.GetComponent<FlungGhostVFX>()?.Launch(dir, speed, Color.black, i % 2);
                }
            }
        }
    }

    private void HandleBossDefeated(Enemy _)
    {
        NotifyEncounterDefeated();
    }

    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();
        if (!showGizmos) return;
        DrawBossGizmos(selected: false);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;
        DrawBossGizmos(selected: true);
    }

    private void DrawBossGizmos(bool selected)
    {
        Color baseColor = new Color(1f, 0.35f, 0.55f, 1f);
        Color wireColor = new Color(baseColor.r, baseColor.g, baseColor.b, selected ? 1f : 0.9f);
        Color fillColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0.16f);

        Collider2D col = GetComponent<Collider2D>();
        Vector3 center = TriggerGizmoDrawer.DrawTriggerGizmo(transform, col, wireColor, fillColor, selected, null, wireColor);

#if UNITY_EDITOR
        if (UnityEditor.SceneView.currentDrawingSceneView != null)
        {
            if (cachedBossGizmoLabelStyle == null)
            {
                cachedBossGizmoLabelStyle = new GUIStyle
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }

            cachedBossGizmoLabelStyle.normal.textColor = wireColor;
            string prefix = (profile != null && profile.isEchoChallenge) ? "[ECHO]" : "[BOSS]";
            string title = (profile != null && !string.IsNullOrEmpty(profile.displayName)) ? profile.displayName : gameObject.name;
            string hpLine = profile != null ? $"\n(HP {profile.maxHp:0})" : string.Empty;

            string labelText = $"{prefix} {title}{hpLine}";
            float halfHeight = col != null ? col.bounds.extents.y : 1.0f;
            Vector3 labelPos = center + Vector3.up * (halfHeight + 0.75f);
            UnityEditor.Handles.Label(labelPos, labelText, cachedBossGizmoLabelStyle);
        }
#endif
    }
}
