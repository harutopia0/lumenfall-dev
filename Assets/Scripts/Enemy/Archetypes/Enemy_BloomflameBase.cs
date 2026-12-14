using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Abstract base for Trefoil Sanctum Bloomflame mini-bosses (Grimmkin Novice / Master / Nightmare).
/// Mirrors export_alt Flamebearer FSM: Follow, Teleport, Dash (Speed = 40), Shoot, plus Spiral &amp; Flame Pillar.
/// </summary>
public abstract class Enemy_BloomflameBase : Enemy
{
    [Header("Bloomflame Hover & Arena")]
    [SerializeField] private float hoverOffsetX = 9f;
    [SerializeField] private float hoverOffsetY = 3.2f;
    [SerializeField] private float followAcceleration = 26f;
    [SerializeField] private bool useArenaBounds = false;
    [SerializeField] private float arenaHalfWidth = 40f;
    [SerializeField] private float maxCeilingHeight = 12f;
    [SerializeField] private Transform leftBoundOverride;
    [SerializeField] private Transform rightBoundOverride;
    [SerializeField] private Transform floorBoundOverride;
    [SerializeField] private Transform ceilingBoundOverride;
    [SerializeField] protected float attackIntervalMin = 0.55f;
    [SerializeField] protected float attackIntervalMax = 0.85f;

    [Header("Teleport")]
    [SerializeField] private float teleportOutDuration = 0.3f;
    [SerializeField] private float teleportInDuration = 0.45f;

    [Header("Dash (export_alt Speed = 40/50/60)")]
    [SerializeField] protected float dashSpeed = 40f;
    [SerializeField] private float dashAnticDuration = 0.5f;
    [SerializeField] protected float dashDuration = 0.475f;
    [SerializeField] private float dashEndDuration = 0.75f;

    [Header("Fireball Shoot (export_alt Flameball Speed = 8+)")]
    [SerializeField] protected GameObject fireballPrefab;
    [SerializeField] private Transform flameSpawnPoint;
    [SerializeField] protected float fireballSpeed = 8f;
    [SerializeField] protected float fireballDamage = 1f;
    [SerializeField] private float shootAnticDuration = 0.5f;
    [SerializeField] private float shootRecoverDuration = 1.5f;

    [Header("Spiral & Flame Pillar (Dread)")]
    [SerializeField] protected GameObject flamePillarPrefab;
    [SerializeField] private float spiralAnticDuration = 0.75f;
    [SerializeField] private float spiralRecoverDuration = 2.0f;
    [SerializeField] private int spiralCount = 10;
    [SerializeField] private int pillarCount = 3;
    [SerializeField] private float pillarInterval = 0.75f;
    [SerializeField] private float pillarDamage = 2f;

    [Header("Bloomflame Audio Cues")]
    [SerializeField] private SoundCue dashPrepareCue;
    [SerializeField] private SoundCue dashCue;
    [SerializeField] private SoundCue shootCue;
    [SerializeField] private SoundCue teleportOutCue;
    [SerializeField] private SoundCue spiralPrepareCue;
    [SerializeField] private SoundCue spiralCastCue;

    [Header("Bloomflame Pooled VFX")]
    [SerializeField] private GameObject teleVfxPrefab;
    [SerializeField] private GameObject ballExplodeVfxPrefab;
    [SerializeField] private ParticleSystem deathEmberParticles;
    [SerializeField] private float deathScreamDuration = 1.5f;

    public Bloomflame_FollowState FollowState { get; private set; }
    public Bloomflame_TeleportState TeleportState { get; private set; }
    public Bloomflame_DashState DashState { get; private set; }
    public Bloomflame_ShootState ShootState { get; private set; }
    public Bloomflame_SpiralState SpiralState { get; private set; }
    public Bloomflame_PillarState PillarState { get; private set; }

    public Transform Target { get; private set; }
    public float HoverOffsetX => hoverOffsetX;
    public float HoverOffsetY => hoverOffsetY;
    public float FollowAcceleration => followAcceleration;
    public float AttackIntervalMin => attackIntervalMin;
    public float AttackIntervalMax => attackIntervalMax;
    public float TeleportOutDuration => teleportOutDuration;
    public float TeleportInDuration => teleportInDuration;
    public float DashSpeed => dashSpeed;
    public float DashAnticDuration => dashAnticDuration;
    public float DashDuration => dashDuration;
    public float DashEndDuration => dashEndDuration;
    public float ShootAnticDuration => shootAnticDuration;
    public float ShootRecoverDuration => shootRecoverDuration;
    public float SpiralAnticDuration => spiralAnticDuration;
    public float SpiralRecoverDuration => spiralRecoverDuration;
    public int PillarCount => pillarCount;
    public float PillarInterval => pillarInterval;
    public float DeathScreamDuration => deathScreamDuration;

    public EnemyArenaBounds ArenaBounds { get; private set; }
    public bool UseArenaBounds => useArenaBounds;
    protected virtual float DefaultHp => 50f;
    protected virtual bool SupportsSpiral => false;
    protected virtual bool SupportsPillar => false;
    protected virtual int SpiralProjectileCount => spiralCount;

    protected virtual void Reset()
    {
        moveSpeed = 11f;
        detectionRadius = 8f;
        loseAggroRadius = 40f;
        knockbackMultiplier = 0.4f;
        Enemy_Health hp = GetComponent<Enemy_Health>();
        if (hp != null) hp.InitializeDefaultHp(DefaultHp);
    }

    protected override void Awake()
    {
        base.Awake();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        FollowState = new Bloomflame_FollowState(this, stateMachine, "");
        TeleportState = new Bloomflame_TeleportState(this, stateMachine, "");
        DashState = new Bloomflame_DashState(this, stateMachine, "");
        ShootState = new Bloomflame_ShootState(this, stateMachine, "");
        SpiralState = new Bloomflame_SpiralState(this, stateMachine, "");
        PillarState = new Bloomflame_PillarState(this, stateMachine, "");
        deadState = new Bloomflame_DeathState(this, stateMachine, "dead");
    }

    protected override void Start()
    {
        base.Start();
        ArenaBounds = EnemyArenaBounds.Resolve(
            SpawnPosition,
            arenaHalfWidth,
            maxCeilingHeight,
            whatIsGround,
            horizontalMargin: 1.2f,
            verticalMargin: 1.0f,
            leftBoundOverride,
            rightBoundOverride,
            floorBoundOverride,
            ceilingBoundOverride);
        stateMachine.Initalize(FollowState);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (Health != null) Health.OnHit += OnDamaged;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (Health != null) Health.OnHit -= OnDamaged;
    }

    private void OnDamaged(Transform attacker)
    {
        if (Target == null)
        {
            Target = ResolveAggroTargetFromAttacker(attacker);
        }
    }

    public void SetTarget(Transform target) => Target = target;

    public float ClampArenaX(float x)
    {
        if (!useArenaBounds) return x;
        if (ArenaBounds.IsResolved) return ArenaBounds.ClampX(x);
        return Mathf.Clamp(x, SpawnPosition.x - arenaHalfWidth, SpawnPosition.x + arenaHalfWidth);
    }

    public Vector2 ClampHoverPosition(Vector2 desired)
    {
        return ClampFlyingPosition(desired, useArenaBounds ? ArenaBounds : default(EnemyArenaBounds), FlyingTerrainClearance);
    }

    public void SpawnTeleVfx()
    {
        if (teleVfxPrefab == null) return;
        if (PoolManager.HasInstance) PoolManager.Instance.Spawn(teleVfxPrefab, transform.position, Quaternion.identity);
        else Instantiate(teleVfxPrefab, transform.position, Quaternion.identity);
    }

    public void SetDeathEmbersActive(bool active)
    {
        if (deathEmberParticles == null) return;
        if (active)
        {
            deathEmberParticles.Clear();
            deathEmberParticles.Play();
        }
        else
        {
            deathEmberParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    protected override void HandlePlayerDeath()
    {
        base.HandlePlayerDeath();
        Target = null;
        EnemyAudio?.SetMovementLoop(false);
        if (Health == null || !Health.IsDead)
        {
            stateMachine.ChangeState(FollowState);
        }
    }

    public void SpawnBallExplodeVfx(Vector3 pos)
    {
        if (ballExplodeVfxPrefab == null) return;
        if (PoolManager.HasInstance) PoolManager.Instance.Spawn(ballExplodeVfxPrefab, pos, Quaternion.identity);
        else Instantiate(ballExplodeVfxPrefab, pos, Quaternion.identity);
    }

    public virtual void PickNextAttack()
    {
        int maxChoices = 2 + (SupportsSpiral ? 1 : 0) + (SupportsPillar ? 1 : 0);
        int roll = Random.Range(0, maxChoices);

        if (roll == 0)
        {
            stateMachine.ChangeState(DashState);
        }
        else if (roll == 1)
        {
            stateMachine.ChangeState(ShootState);
        }
        else if (roll == 2 && SupportsSpiral)
        {
            stateMachine.ChangeState(SpiralState);
        }
        else if (SupportsPillar)
        {
            stateMachine.ChangeState(PillarState);
        }
        else
        {
            stateMachine.ChangeState(ShootState);
        }
    }

    public void OnTeleportComplete()
    {
        stateMachine.ChangeState(FollowState);
    }

    /// <summary>Fires tier-specific fireball pattern (single / 3-way spread).</summary>
    public abstract void FireProjectilePattern(Vector2 aimDir);

    protected void SpawnFireball(Vector2 dir, float speed, float turnRate = 45f)
    {
        if (fireballPrefab == null) return;

        Vector3 basePos = flameSpawnPoint != null ? flameSpawnPoint.position : transform.position;
        Vector3 pos = basePos + (Vector3)(dir.normalized * 0.35f);
        GameObject go = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(fireballPrefab, pos, Quaternion.identity)
            : Instantiate(fireballPrefab, pos, Quaternion.identity);

        if (go.TryGetComponent(out EnemyHomingProjectile homing))
        {
            homing.InitializeHoming(dir.normalized * speed, Target, turnRate, 0.8f, fireballDamage, 3.5f);
        }
        else if (go.TryGetComponent(out EnemyProjectile proj))
        {
            proj.Initialize(dir.normalized * speed, fireballDamage, 0f, 3.5f);
        }
    }

    protected void SpawnSpiralFireball(Vector2 dir, float speed, float angularRateDeg = 85f)
    {
        if (fireballPrefab == null) return;

        Vector3 basePos = flameSpawnPoint != null ? flameSpawnPoint.position : transform.position;
        Vector3 pos = basePos + (Vector3)(dir.normalized * 0.35f);
        GameObject go = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(fireballPrefab, pos, Quaternion.identity)
            : Instantiate(fireballPrefab, pos, Quaternion.identity);

        if (go.TryGetComponent(out EnemyHomingProjectile homing))
        {
            homing.InitializeSpiral(dir.normalized * speed, angularRateDeg, fireballDamage, 2.5f);
        }
        else if (go.TryGetComponent(out EnemyProjectile proj))
        {
            proj.Initialize(dir.normalized * speed, fireballDamage, 0f, 2.5f);
        }
    }

    public void FireSpiralBurst()
    {
        int count = Mathf.Max(4, SpiralProjectileCount);
        float baseAngle = 0f;
        for (int i = 0; i < count; i++)
        {
            float rad = (baseAngle + i * (360f / count)) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            SpawnSpiralFireball(dir, 11f, angularRateDeg: 85f);
        }
        EnemyAudio?.PlayOneShotCue(spiralCastCue);
    }

    /// <summary>
    /// Probes straight down from the target's live X position (export_alt <c>Check Ground -> Spawn Pillar</c>, no artificial clamp).
    /// Returns <c>false</c> if no solid floor exists within 20u so the caller can cancel to <see cref="TeleportState"/>.
    /// </summary>
    public bool SpawnFlamePillarAtTarget()
    {
        if (flamePillarPrefab == null) return false;

        float targetX = Target != null ? Target.position.x : transform.position.x;
        float probeY = Target != null ? Target.position.y + 1.0f : transform.position.y + 1.0f;
        Vector2 probeOrigin = new Vector2(targetX, probeY);
        LayerMask terrainMask = TerrainLayerMask != 0 ? TerrainLayerMask : whatIsGround;
        RaycastHit2D floorHit = Physics2D.Raycast(probeOrigin, Vector2.down, 20f, terrainMask);
        if (floorHit.collider == null)
        {
            return false;
        }

        Vector3 spawnPos = new Vector3(floorHit.point.x, floorHit.point.y, 0f);
        GameObject go = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(flamePillarPrefab, spawnPos, Quaternion.identity)
            : Instantiate(flamePillarPrefab, spawnPos, Quaternion.identity);

        if (go.TryGetComponent(out EnemyFlamePillar pillar))
        {
            pillar.Initialize(pillarDamage);
        }
        return true;
    }

    public void PlayDashPrepareSfx() => EnemyAudio?.PlayOneShotCue(dashPrepareCue);
    public void PlayDashSfx() => EnemyAudio?.PlayOneShotCue(dashCue);
    public void PlayShootSfx() => EnemyAudio?.PlayOneShotCue(shootCue);
    public void PlayTeleportOutSfx() => EnemyAudio?.PlayOneShotCue(teleportOutCue);
    public void PlaySpiralPrepareSfx() => EnemyAudio?.PlayOneShotCue(spiralPrepareCue);
}
