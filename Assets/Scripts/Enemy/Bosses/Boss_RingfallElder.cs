using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Trefoil Sanctum boss (<c>Ringfall Elder</c>, Elder Hu archetype: HP = 200, Gravity = 0, Box = 1.45 x 1.61).
/// Floats between 7 arena anchor points, warps away when approached, and summons Wave &amp; Mega falling rings.
/// </summary>
public class Boss_RingfallElder : Enemy
{
    [Header("Arena & Anchor Points")]
    [SerializeField] private float arenaHalfWidth = 30f;
    [SerializeField] private float hoverHeightOffset = 6.3f;
    [SerializeField] private float warpHeightOffset = 7.9f;
    [SerializeField] private float ringCeilingHeightOffset = 9f;
    [SerializeField] private int anchorCount = 7;
    [SerializeField] private int ringSlotCount = 17;
    [SerializeField] private Transform leftBoundOverride;
    [SerializeField] private Transform rightBoundOverride;
    [SerializeField] private Transform floorBoundOverride;
    [SerializeField] private Transform ceilingBoundOverride;

    [Header("Movement & Warp")]
    [SerializeField] private float warpEvadeDistance = 4.5f;
    [SerializeField] private float warpCooldown = 2.0f;
    [SerializeField] private float warpOutDuration = 0.25f;
    [SerializeField] private float warpInDuration = 0.2f;

    [Header("Ring Attacks (export_alt Mega Pause = 0.3)")]
    [SerializeField] private GameObject fallingRingPrefab;
    [SerializeField] private float ringDamage = 1f;
    [SerializeField] private float attackIntervalMin = 1.1f;
    [SerializeField] private float attackIntervalMax = 1.9f;
    [SerializeField] private float attackAnticDuration = 0.4f;
    [SerializeField] private float attackRecoverDuration = 0.7f;
    [SerializeField] private int megaSteps = 9;
    [SerializeField] private float megaPause = 0.3f;

    [Header("Audio Cues")]
    [SerializeField] private SoundCue[] attackVoiceCues;
    [SerializeField] private SoundCue warpCue;

    [Header("Boss Pooled VFX")]
    [SerializeField] private GameObject warpVfxPrefab;
    [SerializeField] private ParticleSystem deathBlowParticles;

    public RingfallElder_HoverState HoverState { get; private set; }
    public RingfallElder_WarpState WarpState { get; private set; }
    public RingfallElder_WaveAttackState WaveAttackState { get; private set; }
    public RingfallElder_MegaAttackState MegaAttackState { get; private set; }

    public EnemyArenaBounds ArenaBounds { get; private set; }
    public Vector2[] AnchorPoints { get; private set; }
    public float[] RingSlotXs { get; private set; }
    public Transform Target { get; private set; }
    public float WarpEvadeDistance => warpEvadeDistance;
    public float WarpOutDuration => warpOutDuration;
    public float WarpInDuration => warpInDuration;
    public float AttackIntervalMin => attackIntervalMin;
    public float AttackIntervalMax => attackIntervalMax;
    public float AttackAnticDuration => attackAnticDuration;
    public float AttackRecoverDuration => attackRecoverDuration;
    public int MegaSteps => megaSteps;
    public float MegaPause => megaPause;

    private static readonly int[][] Phase1Formations =
    {
        new[] { 0,1,1,0,1,0,1,0,1,0,1,0,1,0,1,0,1 }, // 1 1
        new[] { 1,0,1,0,0,0,1,0,1,0,0,0,1,0,1,0,1 }, // 1 2
        new[] { 1,0,1,0,1,0,0,0,1,0,1,0,0,0,1,0,0 }, // 1 3
        new[] { 0,1,0,1,0,1,0,1,0,1,0,1,1,0,0,1,0 }, // 1 4
        new[] { 0,1,0,0,1,1,0,1,0,0,1,0,1,0,1,0,1 }, // 1 5
        new[] { 0,1,0,0,1,1,1,0,0,1,0,0,1,0,1,0,1 }, // 1 6
    };

    private static readonly int[][] Phase2Formations =
    {
        new[] { 1,1,1,1,0,1,0,1,1,1,0,1,0,1,1,1,1 }, // 2 1
        new[] { 1,0,1,0,1,0,1,1,1,0,1,0,1,1,0,0,1 }, // 2 2
        new[] { 1,0,1,0,1,0,1,1,1,0,1,0,1,1,0,0,1 }, // 2 3
        new[] { 1,1,1,1,0,0,1,1,0,1,1,0,0,1,0,1,1 }, // 2 4
        new[] { 0,1,0,0,1,1,0,1,0,1,1,0,1,0,0,1,0 }, // 2 5
        new[] { 0,1,0,0,1,1,0,1,0,1,1,0,1,0,0,1,0 }, // 2 6
    };

    private float nextWarpAllowedTime;
    private float roarLockTimer;
    private int attacksSinceMega;
    private bool doneFirstMega;

    public bool IsRoarLocked => roarLockTimer > 0f;

    public Vector2 LeftEndpoint => AnchorPoints != null && AnchorPoints.Length > 0 ? AnchorPoints[0] : (Vector2)transform.position;
    public Vector2 RightEndpoint => AnchorPoints != null && AnchorPoints.Length > 0 ? AnchorPoints[AnchorPoints.Length - 1] : (Vector2)transform.position;
    public bool IsPhase2 => Health != null && Health.CurrentHp <= Health.MaxHp * 0.5f;
    public bool SweepingLeft { get; set; }

    private void Reset()
    {
        moveSpeed = 8f;
        detectionRadius = 24f;
        loseAggroRadius = 40f;
        knockbackMultiplier = 0.15f;
        Enemy_Health hp = GetComponent<Enemy_Health>();
        if (hp != null) hp.InitializeDefaultHp(200f);
    }

    protected override void Awake()
    {
        base.Awake();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        HoverState = new RingfallElder_HoverState(this, stateMachine, "idle");
        WarpState = new RingfallElder_WarpState(this, stateMachine, "");
        WaveAttackState = new RingfallElder_WaveAttackState(this, stateMachine, "");
        MegaAttackState = new RingfallElder_MegaAttackState(this, stateMachine, "");
        deadState = new RingfallElder_DeathState(this, stateMachine, "dead");
    }

    protected override void Start()
    {
        base.Start();
        ResolveArenaAndSlots();
        float midX = ArenaBounds.IsResolved ? (ArenaBounds.MinX + ArenaBounds.MaxX) * 0.5f : transform.position.x;
        SweepingLeft = transform.position.x >= midX;
        stateMachine.Initalize(HoverState);
    }

    /// <summary>Re-resolves real arena bounds, 7 hover anchors, and 17 ring slots (call after ArenaGates lock).</summary>
    public void RefreshArenaBounds() => ResolveArenaAndSlots();

    private void ResolveArenaAndSlots()
    {
        ArenaBounds = EnemyArenaBounds.Resolve(
            transform.position,
            Mathf.Max(30f, arenaHalfWidth),
            ringCeilingHeightOffset + 2f,
            TerrainLayerMask,
            horizontalMargin: 1.2f,
            verticalMargin: 0.8f,
            leftBoundOverride,
            rightBoundOverride,
            floorBoundOverride,
            ceilingBoundOverride);

        int anchors = Mathf.Max(1, anchorCount);
        AnchorPoints = new Vector2[anchors];
        float anchorY = Mathf.Min(ArenaBounds.FloorY + hoverHeightOffset, ArenaBounds.CeilingY - 1.2f);
        for (int i = 0; i < anchors; i++)
        {
            float t = anchors > 1 ? (float)i / (anchors - 1) : 0.5f;
            float x = Mathf.Lerp(ArenaBounds.MinX, ArenaBounds.MaxX, t);
            AnchorPoints[i] = ClampFlyingPosition(new Vector2(x, anchorY), ArenaBounds, FlyingTerrainClearance);
        }

        int slots = Mathf.Max(5, ringSlotCount);
        RingSlotXs = new float[slots];
        for (int i = 0; i < slots; i++)
        {
            float t = slots > 1 ? (float)i / (slots - 1) : 0.5f;
            RingSlotXs[i] = Mathf.Lerp(ArenaBounds.MinX, ArenaBounds.MaxX, t);
        }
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
        EnemyAudio?.SetMovementLoop(false);
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (stateMachine != null && stateMachine.currentState != deadState)
        {
            stateMachine.ChangeState(HoverState);
        }
    }

    private void OnDamaged(Transform attacker)
    {
        if (Target == null)
        {
            Target = ResolveAggroTargetFromAttacker(attacker);
        }

        // export_alt Movement :: TOOK DAMAGE -> Warp Check (50% chance to instant-warp opposite Hero)
        if (!IsRoarLocked && CurrentState == HoverState && CanWarp() && Random.value < 0.5f)
        {
            ExecuteInstantWarpAwayFromTarget();
        }
    }

    public void ExecuteInstantWarpAwayFromTarget()
    {
        if (AnchorPoints == null || AnchorPoints.Length == 0) ResolveArenaAndSlots();
        float midX = ArenaBounds.IsResolved ? (ArenaBounds.MinX + ArenaBounds.MaxX) * 0.5f : transform.position.x;
        float halfSpan = ArenaBounds.IsResolved ? Mathf.Max(4f, (ArenaBounds.MaxX - ArenaBounds.MinX) * 0.5f) : 14f;
        float heroCancelOffset = halfSpan * 0.35f;

        // export_alt Set Warp -> Choose L / Choose R: compare Self X vs arena center, cancel if Hero is on dest side
        bool goLeft = transform.position.x >= midX;
        if (Target != null)
        {
            if (goLeft && Target.position.x < midX - heroCancelOffset) return;
            if (!goLeft && Target.position.x > midX + heroCancelOffset) return;
        }

        MarkWarpUsed();
        SpawnWarpVfx();
        Vector2 dest = goLeft ? LeftEndpoint : RightEndpoint;
        float warpY = ArenaBounds.IsResolved
            ? Mathf.Min(ArenaBounds.FloorY + warpHeightOffset, ArenaBounds.CeilingY - 1.2f)
            : dest.y;
        dest = ClampFlyingPosition(new Vector2(dest.x, warpY), ArenaBounds, FlyingTerrainClearance);
        SweepingLeft = !goLeft;
        transform.position = new Vector3(dest.x, dest.y, transform.position.z);
        if (rb != null)
        {
            rb.position = dest;
            rb.linearVelocity = Vector2.zero;
        }
        Physics2D.SyncTransforms();
        SpawnWarpVfx();
        PlayWarpSfx();
        EventBus.Publish(new CameraShakeEvent(0.2f));
    }

    public void SetTarget(Transform target)
    {
        bool hadTarget = Target != null;
        Target = target;
        if (!hadTarget && target != null) RefreshArenaBounds();
    }
    public bool CanWarp() => Time.time >= nextWarpAllowedTime;
    public void MarkWarpUsed() => nextWarpAllowedTime = Time.time + warpCooldown;

    public Vector2 PickRandomAnchorPoint()
    {
        if (AnchorPoints == null || AnchorPoints.Length == 0) ResolveArenaAndSlots();
        return AnchorPoints[Random.Range(0, AnchorPoints.Length)];
    }

    public Vector2 PickOppositeAnchorPoint()
    {
        if (AnchorPoints == null || AnchorPoints.Length == 0) ResolveArenaAndSlots();
        float midX = ArenaBounds.IsResolved ? (ArenaBounds.MinX + ArenaBounds.MaxX) * 0.5f : transform.position.x;
        bool goLeft = transform.position.x >= midX;
        return goLeft ? LeftEndpoint : RightEndpoint;
    }

    public Vector2 PickMegaReappearAnchorPoint()
    {
        if (AnchorPoints == null || AnchorPoints.Length == 0) ResolveArenaAndSlots();
        float midX = ArenaBounds.IsResolved ? (ArenaBounds.MinX + ArenaBounds.MaxX) * 0.5f : transform.position.x;
        float halfSpan = ArenaBounds.IsResolved ? Mathf.Max(4f, (ArenaBounds.MaxX - ArenaBounds.MinX) * 0.5f) : 14f;
        float heroCancelOffset = halfSpan * 0.35f;

        bool goLeft;
        if (Target != null && Target.position.x < midX - heroCancelOffset)
            goLeft = false;
        else if (Target != null && Target.position.x > midX + heroCancelOffset)
            goLeft = true;
        else
            goLeft = Random.value < 0.5f;

        SweepingLeft = !goLeft;
        Vector2 baseDest = goLeft ? LeftEndpoint : RightEndpoint;
        float warpY = ArenaBounds.IsResolved
            ? Mathf.Min(ArenaBounds.FloorY + warpHeightOffset, ArenaBounds.CeilingY - 1.2f)
            : baseDest.y;
        return ClampFlyingPosition(new Vector2(baseDest.x, warpY), ArenaBounds, FlyingTerrainClearance);
    }

    public void PickNextAttack()
    {
        if (IsPhase2 && !doneFirstMega)
        {
            doneFirstMega = true;
            attacksSinceMega = 0;
            stateMachine.ChangeState(MegaAttackState);
            return;
        }

        attacksSinceMega++;
        if (IsPhase2 && (attacksSinceMega >= 3 || Random.value < 0.25f))
        {
            attacksSinceMega = 0;
            stateMachine.ChangeState(MegaAttackState);
        }
        else
        {
            stateMachine.ChangeState(WaveAttackState);
        }
    }

    private float GetRingSpawnY()
    {
        if (!ArenaBounds.IsResolved) ResolveArenaAndSlots();
        return Mathf.Min(ArenaBounds.FloorY + ringCeilingHeightOffset, ArenaBounds.CeilingY - 0.6f);
    }

    /// <summary>
    /// Spawns one of the 12 exact export_alt 17-ring formations centered on the Hero's X position,
    /// skipping rings outside arena bounds (Check Pos parity) and dropping all rings simultaneously at 60 u/s.
    /// </summary>
    public void SpawnExactFormationWave()
    {
        if (fallingRingPrefab == null) return;
        if (!ArenaBounds.IsResolved) ResolveArenaAndSlots();

        int[][] pool = IsPhase2 ? Phase2Formations : Phase1Formations;
        int[] pattern = pool[Random.Range(0, pool.Length)];
        float centerX = Target != null ? Target.position.x : (ArenaBounds.MinX + ArenaBounds.MaxX) * 0.5f;
        float spawnY = GetRingSpawnY();

        for (int i = 0; i < pattern.Length; i++)
        {
            if (pattern[i] == 0) continue;
            float x = centerX + (i - 8) * 2.45f;
            if (x < ArenaBounds.MinX + 0.3f || x > ArenaBounds.MaxX - 0.3f) continue;
            SpawnRingAt(new Vector3(x, spawnY, 0f), anticTime: 0.55f, speed: 60f);
        }
    }

    /// <summary>
    /// Legacy step helper retained for compatibility; forwards to <see cref="SpawnExactFormationWave"/> on step 0.
    /// </summary>
    public void SpawnWavePatternStep(int pattern, int stepIndex, int safeGapSlot)
    {
        if (stepIndex == 0) SpawnExactFormationWave();
    }

    public void SpawnMegaRingPair(int stepIndex)
    {
        if (fallingRingPrefab == null) return;
        if (RingSlotXs == null || RingSlotXs.Length == 0) ResolveArenaAndSlots();

        int n = RingSlotXs.Length;
        float spawnY = GetRingSpawnY();
        int leftIdx = Mathf.Clamp(stepIndex, 0, n - 1);
        int rightIdx = Mathf.Clamp(n - 1 - stepIndex, 0, n - 1);

        if (leftIdx == rightIdx)
        {
            // Final center step leaves slight center gap or drops single center ring
            SpawnRingAt(new Vector3(RingSlotXs[leftIdx], spawnY, 0f));
        }
        else
        {
            SpawnRingAt(new Vector3(RingSlotXs[leftIdx], spawnY, 0f));
            SpawnRingAt(new Vector3(RingSlotXs[rightIdx], spawnY, 0f));
        }
    }

    private void SpawnRingAt(Vector3 pos, float anticTime = 0.55f, float speed = 60f)
    {
        GameObject go = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(fallingRingPrefab, pos, Quaternion.identity)
            : Instantiate(fallingRingPrefab, pos, Quaternion.identity);

        if (go.TryGetComponent(out EnemyFallingRing ring))
        {
            ring.Initialize(ringDamage, anticTime, speed);
        }
    }

    public void PlayAttackSfx()
    {
        if (attackVoiceCues != null && attackVoiceCues.Length > 0)
        {
            SoundCue picked = attackVoiceCues[Random.Range(0, attackVoiceCues.Length)];
            EnemyAudio?.PlayOneShotCue(picked);
        }
    }

    public void PlayWarpSfx() => EnemyAudio?.PlayOneShotCue(warpCue);

    public void SpawnWarpVfx()
    {
        if (warpVfxPrefab == null) return;
        if (PoolManager.HasInstance) PoolManager.Instance.Spawn(warpVfxPrefab, transform.position, Quaternion.identity);
        else Instantiate(warpVfxPrefab, transform.position, Quaternion.identity);
    }

    public void SetDeathBlowParticlesActive(bool active)
    {
        if (deathBlowParticles == null) return;
        if (active)
        {
            deathBlowParticles.Clear();
            deathBlowParticles.Play();
        }
        else
        {
            deathBlowParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    protected override void HandlePlayerDeath()
    {
        base.HandlePlayerDeath();
        Target = null;
        EnemyAudio?.SetMovementLoop(false);
        if (Health == null || !Health.IsDead)
        {
            stateMachine.ChangeState(HoverState);
        }
    }
}
