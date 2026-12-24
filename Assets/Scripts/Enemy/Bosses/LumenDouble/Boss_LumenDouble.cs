using System;
using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Mirror Boss (<c>Boss_LumenDouble</c>) shared across all 5 encounters (3 Echo Shrines, Guardian, Finale).
/// Behavior, stats, skill locks, and per-skin VFX/audio are driven by <see cref="LumenDoubleProfileSO"/>.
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
    [SerializeField] private EnemyMeleeHitbox wailHitbox;
    [SerializeField] private EnemyMeleeHitbox superDashHitbox;

    [Header("Child Visuals & Origins")]
    [SerializeField] private Transform fireballOrigin;
    [SerializeField] private Animator slashVfxAnim;
    [SerializeField] private Animator wingsVfxAnim;
    [SerializeField] private GameObject focusChargeObj;
    [SerializeField] private GameObject diveChargeObj;
    [SerializeField] private GameObject diveTrailObj;
    [SerializeField] private GameObject superDashChargeObj;
    [SerializeField] private GameObject superDashTrailObj;
    [SerializeField] private GameObject nailArtChargeObj;

    public event Action OnEncounterDefeated;

    public Transform EncounterOrigin => transform;
    public LumenDoubleProfileSO Profile => profile;
    public EnemyArenaBounds ArenaBounds { get; private set; }
    public bool UseArenaBounds => useArenaBounds;
    public Transform Target { get; private set; }

    public LumenDouble_ChallengeIdleState ChallengeIdleState { get; private set; }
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
    public Transform FireballOrigin => fireballOrigin != null ? fireballOrigin : transform;

    public int FocusHealsUsed { get; set; }
    public float ShadowDashReadyTime { get; set; }
    public bool EncounterStarted { get; private set; }

    private bool encounterFinished;

    protected override void Awake()
    {
        base.Awake();

        if (rb != null)
        {
            rb.gravityScale = 1f * ExportAltGravityScale;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        if (profile != null)
        {
            moveSpeed = profile.runSpeed;
            if (Health != null) Health.InitializeDefaultHp(profile.maxHp);
            if (ContactDamage != null) ContactDamage.SetContactDamage(profile.contactDamage);
        }

        ConfigureHitboxParryFlags();
        DeactivateAllHitboxes();
        DeactivateAllChildVfx();

        ChallengeIdleState = new LumenDouble_ChallengeIdleState(this, stateMachine, "idle");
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
        if (Health != null) Health.OnHit += HandleBossHit;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        OnDefeated -= HandleBossDefeated;
        if (Health != null) Health.OnHit -= HandleBossHit;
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
            if (ContactDamage != null) ContactDamage.SetContactDamage(profile.contactDamage);
        }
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
        if (stateMachine != null)
        {
            stateMachine.ChangeState(NeutralState);
        }
    }

    public void ResetEncounter()
    {
        encounterFinished = false;
        FocusHealsUsed = 0;
        ShadowDashReadyTime = 0f;
        DeactivateAllHitboxes();
        DeactivateAllChildVfx();
        gameObject.SetActive(true);
        transform.position = SpawnPosition;
        if (rb != null) rb.linearVelocity = Vector2.zero;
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
        if (ContactDamage != null) ContactDamage.enabled = !standby;
    }

    public void SetShadowDashInvulnerable(bool active)
    {
        if (Health != null) Health.IsInvulnerable = active;
        if (ContactDamage != null) ContactDamage.enabled = !active;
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
            Vector3 s = obj.transform.localScale;
            s.x = Mathf.Abs(s.x) * (facingDir >= 0 ? 1f : -1f);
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

    public void FaceTarget()
    {
        Transform t = ResolveTarget();
        if (t == null) return;
        float dx = t.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.08f)
        {
            FaceDirection(dx >= 0f ? 1 : -1);
        }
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
        if (stateMachine != null && stateMachine.currentState == FocusState)
        {
            FocusState.InterruptByDamage();
        }
    }

    private void HandleBossDefeated(Enemy _)
    {
        if (encounterFinished) return;
        encounterFinished = true;
        EncounterStarted = false;
        DeactivateAllHitboxes();
        DeactivateAllChildVfx();
        echoInteractable?.MarkCompleted();
        OnEncounterDefeated?.Invoke();
    }
}
