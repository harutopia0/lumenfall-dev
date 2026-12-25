using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Ribhaven mini-boss (<c>Marrow Duelist</c>, Soul Warrior / Mage Knight archetype).
/// Mirrors export_alt Mage Knight FSM: Idle/Run, DashSlash, CastOrb, SideTele, UpTeleStomp, and Evade/Televade.
/// </summary>
public class Enemy_MarrowDuelist : Enemy
{
    private enum AttackChoice
    {
        DashSlash,
        CastOrb,
        SideTele,
        UpTeleStomp
    }

    [Header("Marrow Duelist Arena Bounds")]
    [SerializeField] private bool useArenaBounds = false;
    [SerializeField] private float arenaHalfWidth = 40f;
    [SerializeField] private Transform leftBoundOverride;
    [SerializeField] private Transform rightBoundOverride;
    [SerializeField] private Transform floorBoundOverride;
    [SerializeField] private Transform ceilingBoundOverride;

    [Header("Decision & Spacing (export_alt Mage Knight)")]
    [SerializeField] private float preferredMinDistance = 6.5f;
    [SerializeField] private float preferredMaxDistance = 9.5f;
    [SerializeField] private float decisionIntervalMin = 0.5f;
    [SerializeField] private float decisionIntervalMax = 1.0f;
    [SerializeField] private float evadeTriggerDistance = 3.0f;
    [SerializeField] private float evadeCooldown = 1.6f;

    [Header("Dash Slash (Dash Speed = 40)")]
    [SerializeField] private float dashSpeed = 40f;
    [SerializeField] private float slashAnticDuration = 0.55f;
    [SerializeField] private float dashDuration = 0.263f;
    [SerializeField] private float slashDuration = 0.33f;
    [SerializeField] private float slashRecoverDuration = 0.25f;
    [SerializeField] private float meleeDamage = 1f;
    [SerializeField] private EnemyMeleeHitbox meleeHitbox;
    [SerializeField] private EnemyMeleeHitbox stompHitbox;

    [Header("Soul Orb Cast (Fire Speed = 11.5)")]
    [SerializeField] private GameObject soulOrbPrefab;
    [SerializeField] private Transform castOrigin;
    [SerializeField] private float fireSpeed = 11.5f;
    [SerializeField] private float orbTurnRateDeg = 135f;
    [SerializeField] private float orbHomingDuration = 2.25f;
    [SerializeField] private float orbDamage = 1f;
    [SerializeField] private float castAnticDuration = 0.55f;
    [SerializeField] private float castCooldownDuration = 0.25f;

    [Header("Teleport & Up-Stomp")]
    [SerializeField] private float sideTeleOffset = 6f;
    [SerializeField] private float upStompHeight = 8f;
    [SerializeField] private float teleportAnticDuration = 0.3f;
    [SerializeField] private float teleportOutDuration = 0.05f;
    [SerializeField] private float teleportInDuration = 0.25f;
    [SerializeField] private float stompAnticDuration = 0.44f;
    [SerializeField] private float stompPlungeSpeed = 50f;
    [SerializeField] private float stompLandDuration = 0.45f;

    [Header("Evade (Evade Speed = 25)")]
    [SerializeField] private float evadeSpeed = 25f;
    [SerializeField] private float evadeAnticDuration = 0.08f;
    [SerializeField] private float evadeDuration = 0.45f;
    [SerializeField] private float evadeRecoverDuration = 0.25f;

    [Header("Boss Audio Cues")]
    [SerializeField] private SoundCue dashCue;
    [SerializeField] private SoundCue swordCue;
    [SerializeField] private SoundCue downslashCue;
    [SerializeField] private SoundCue magicPrepareCue;
    [SerializeField] private SoundCue projectileShootCue;
    [SerializeField] private SoundCue teleportCue;

    [Header("Boss Pooled VFX")]
    [SerializeField] private GameObject teleVfxPrefab;
    [SerializeField] private ParticleSystem corpseSteamParticles;

    public MarrowDuelist_IdleMoveState IdleMoveState { get; private set; }
    public MarrowDuelist_DashSlashState DashSlashState { get; private set; }
    public MarrowDuelist_CastOrbState CastOrbState { get; private set; }
    public MarrowDuelist_TeleportState TeleportState { get; private set; }
    public MarrowDuelist_EvadeState EvadeState { get; private set; }

    public EnemyArenaBounds ArenaBounds { get; private set; }
    public bool UseArenaBounds => useArenaBounds;
    public Transform Target { get; private set; }
    public float PreferredMinDistance => preferredMinDistance;
    public float PreferredMaxDistance => preferredMaxDistance;
    public float DecisionIntervalMin => decisionIntervalMin;
    public float DecisionIntervalMax => decisionIntervalMax;
    public float EvadeTriggerDistance => evadeTriggerDistance;
    public float DashSpeed => dashSpeed;
    public float SlashAnticDuration => slashAnticDuration;
    public float DashDuration => dashDuration;
    public float SlashDuration => slashDuration;
    public float SlashRecoverDuration => slashRecoverDuration;
    public float CastAnticDuration => castAnticDuration;
    public float CastCooldownDuration => castCooldownDuration;
    public float SideTeleOffset => sideTeleOffset;
    public float UpStompHeight => upStompHeight;
    public float TeleportAnticDuration => teleportAnticDuration;
    public float TeleportOutDuration => teleportOutDuration;
    public float TeleportInDuration => teleportInDuration;
    public float StompAnticDuration => stompAnticDuration;
    public float StompPlungeSpeed => stompPlungeSpeed;
    public float StompLandDuration => stompLandDuration;
    public float EvadeSpeed => evadeSpeed;
    public float EvadeAnticDuration => evadeAnticDuration;
    public float EvadeDuration => evadeDuration;
    public float EvadeRecoverDuration => evadeRecoverDuration;

    private float nextEvadeAllowedTime;
    private float roarLockTimer;
    private AttackChoice lastAttack = AttackChoice.DashSlash;
    private int repeatCount;

    public bool IsRoarLocked => roarLockTimer > 0f;

    private void Reset()
    {
        moveSpeed = 4f;
        detectionRadius = 11f;
        loseAggroRadius = 28f;
        knockbackMultiplier = 0.25f;
        Enemy_Health hp = GetComponent<Enemy_Health>();
        if (hp != null) hp.InitializeDefaultHp(180f);
    }

    protected override void Awake()
    {
        base.Awake();
        if (rb != null)
        {
            rb.gravityScale = 1f * ExportAltGravityScale;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
        if (meleeHitbox == null) meleeHitbox = GetComponentInChildren<EnemyMeleeHitbox>(true);

        IdleMoveState = new MarrowDuelist_IdleMoveState(this, stateMachine, "");
        DashSlashState = new MarrowDuelist_DashSlashState(this, stateMachine, "");
        CastOrbState = new MarrowDuelist_CastOrbState(this, stateMachine, "cast");
        TeleportState = new MarrowDuelist_TeleportState(this, stateMachine, "");
        EvadeState = new MarrowDuelist_EvadeState(this, stateMachine, "");
        deadState = new MarrowDuelist_DeathState(this, stateMachine, "dead");
    }

    protected override void Start()
    {
        base.Start();
        RefreshArenaBounds();
        stateMachine.Initalize(IdleMoveState);
    }

    /// <summary>Re-resolves real room wall/ceiling/floor bounds (call after ArenaGates lock).</summary>
    public void RefreshArenaBounds()
    {
        ArenaBounds = EnemyArenaBounds.Resolve(
            transform.position,
            Mathf.Max(40f, arenaHalfWidth),
            12f,
            TerrainLayerMask,
            horizontalMargin: 1.3f,
            verticalMargin: 1.0f,
            leftBoundOverride,
            rightBoundOverride,
            floorBoundOverride,
            ceilingBoundOverride);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        EventBus.Subscribe<BossRoarEvent>(HandleBossRoar);
        if (Health != null) Health.OnHit += OnDamaged;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        EventBus.Unsubscribe<BossRoarEvent>(HandleBossRoar);
        if (Health != null) Health.OnHit -= OnDamaged;
    }

    public void TickRoarLock(float dt)
    {
        if (roarLockTimer > 0f)
        {
            roarLockTimer = Mathf.Max(0f, roarLockTimer - dt);
        }
    }

    private void HandleBossRoar(BossRoarEvent evt)
    {
        if (!evt.LockPlayer) return;
        if (Health != null && Health.IsDead) return;
        roarLockTimer = Mathf.Max(roarLockTimer, evt.Duration);
        DeactivateMeleeHitbox();
        DeactivateStompHitbox();
        EnemyAudio?.SetMovementLoop(false);
        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        if (stateMachine != null && stateMachine.currentState != deadState)
        {
            stateMachine.ChangeState(IdleMoveState);
        }
    }

    private void OnDamaged(Transform attacker)
    {
        if (Target == null)
        {
            Target = ResolveAggroTargetFromAttacker(attacker);
        }
    }

    public void SetTarget(Transform target)
    {
        bool hadTarget = Target != null;
        Target = target;
        if (!hadTarget && target != null) RefreshArenaBounds();
    }
    public bool CanEvade() => Time.time >= nextEvadeAllowedTime;
    public void MarkEvadeUsed() => nextEvadeAllowedTime = Time.time + evadeCooldown;

    public float ClampArenaX(float x)
    {
        if (!useArenaBounds) return x;
        if (ArenaBounds.IsResolved) return ArenaBounds.ClampX(x);
        return Mathf.Clamp(x, SpawnPosition.x - arenaHalfWidth, SpawnPosition.x + arenaHalfWidth);
    }

    public bool HitsArenaEdgeOrWall(int dir, float probeDistance = 1.3f)
    {
        LayerMask mask = TerrainLayerMask;
        if (mask != 0 && BodyCollider != null && BodyCollider.enabled)
        {
            Bounds b = BodyCollider.bounds;
            Vector2 center = new Vector2(b.center.x, b.center.y + 0.15f);
            Vector2 size = new Vector2(b.size.x * 0.85f, b.size.y * 0.7f);
            if (Physics2D.BoxCast(center, size, 0f, new Vector2(dir, 0f), Mathf.Max(0.35f, probeDistance * 0.45f), mask).collider != null)
            {
                return true;
            }
        }
        else if (HasWallAhead(probeDistance))
        {
            return true;
        }

        if (!useArenaBounds || !ArenaBounds.IsResolved) return false;
        return (dir > 0 && transform.position.x >= ArenaBounds.MaxX) || (dir < 0 && transform.position.x <= ArenaBounds.MinX);
    }

    public void PickNextAttack()
    {
        // export_alt Mage Knight range-weighted decision (Dash Range / Stomp Range / No Shoot Range)
        AttackChoice choice;
        if (Target != null)
        {
            float absDx = Mathf.Abs(Target.position.x - transform.position.x);
            float absDy = Mathf.Abs(Target.position.y - transform.position.y);
            if (absDx < 3.5f)
            {
                // Point-blank (No Shoot Range): DashSlash, UpTeleStomp, or SideTele
                int r = Random.Range(0, 3);
                choice = r == 0 ? AttackChoice.DashSlash : (r == 1 ? AttackChoice.UpTeleStomp : AttackChoice.SideTele);
            }
            else if (absDx <= 11.5f && absDy <= 2.6f && Random.value < 0.45f)
            {
                choice = AttackChoice.DashSlash;
            }
            else
            {
                choice = (AttackChoice)Random.Range(0, 4);
            }
        }
        else
        {
            choice = (AttackChoice)Random.Range(0, 4);
        }

        if (choice == lastAttack && repeatCount >= 2)
        {
            choice = (AttackChoice)(((int)choice + 1) % 4);
        }

        if (choice == lastAttack) repeatCount++;
        else
        {
            lastAttack = choice;
            repeatCount = 1;
        }

        switch (choice)
        {
            case AttackChoice.DashSlash:
                stateMachine.ChangeState(DashSlashState);
                break;
            case AttackChoice.CastOrb:
                stateMachine.ChangeState(CastOrbState);
                break;
            case AttackChoice.SideTele:
                TeleportState.Configure(upStomp: false);
                stateMachine.ChangeState(TeleportState);
                break;
            case AttackChoice.UpTeleStomp:
                TeleportState.Configure(upStomp: true);
                stateMachine.ChangeState(TeleportState);
                break;
        }
    }

    public void FireSoulOrb()
    {
        if (soulOrbPrefab == null) return;

        Vector3 spawnPos = castOrigin != null ? castOrigin.position : transform.position + new Vector3(facingDir * 1.1f, 0.2f, 0f);
        Vector2 dir = Target != null
            ? ((Vector2)Target.position - (Vector2)spawnPos).normalized
            : new Vector2(facingDir, 0f);

        GameObject go = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(soulOrbPrefab, spawnPos, Quaternion.identity)
            : Instantiate(soulOrbPrefab, spawnPos, Quaternion.identity);

        if (go.TryGetComponent(out EnemyHomingProjectile homing))
        {
            homing.InitializeHoming(dir * fireSpeed, Target, orbTurnRateDeg, orbHomingDuration, orbDamage, 3.5f);
        }
        else if (go.TryGetComponent(out EnemyProjectile proj))
        {
            proj.Initialize(dir * fireSpeed, orbDamage, 0f, 3.5f);
        }

        EnemyAudio?.PlayOneShotCue(projectileShootCue);
    }

    public void ActivateMeleeHitbox() => meleeHitbox?.Activate(meleeDamage);
    public void DeactivateMeleeHitbox() => meleeHitbox?.Deactivate();
    public void ActivateStompHitbox() => (stompHitbox != null ? stompHitbox : meleeHitbox)?.Activate(meleeDamage);
    public void DeactivateStompHitbox() => (stompHitbox != null ? stompHitbox : meleeHitbox)?.Deactivate();
    public void PlayDashSfx() => EnemyAudio?.PlayOneShotCue(dashCue);
    public void PlaySwordSfx() => EnemyAudio?.PlayOneShotCue(swordCue);
    public void PlayDownslashSfx() => EnemyAudio?.PlayOneShotCue(downslashCue);
    public void PlayMagicPrepareSfx() => EnemyAudio?.PlayOneShotCue(magicPrepareCue);
    public void PlayTeleportSfx() => EnemyAudio?.PlayOneShotCue(teleportCue);

    public void SpawnTeleVfx()
    {
        if (teleVfxPrefab == null) return;
        if (PoolManager.HasInstance) PoolManager.Instance.Spawn(teleVfxPrefab, transform.position, Quaternion.identity);
        else Instantiate(teleVfxPrefab, transform.position, Quaternion.identity);
    }

    public void SetCorpseSteamActive(bool active)
    {
        if (corpseSteamParticles == null) return;
        if (active)
        {
            if (!corpseSteamParticles.isPlaying)
            {
                corpseSteamParticles.Clear();
                corpseSteamParticles.Play();
            }
        }
        else
        {
            corpseSteamParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    protected override void HandlePlayerDeath()
    {
        base.HandlePlayerDeath();
        Target = null;
        EnemyAudio?.SetMovementLoop(false);
        if (Health == null || !Health.IsDead)
        {
            stateMachine.ChangeState(IdleMoveState);
        }
    }
}
