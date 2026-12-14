using UnityEngine;

/// <summary>
/// Abstract base for four-way perimeter surface crawlers (Tiktik archetype: Clingmite, Ashmite, Vault Beetle).
/// Crawls continuously around floors, walls, and ceilings without gravity and resists hit knockback.
/// </summary>
public abstract class Enemy_SurfaceCrawler : Enemy
{
    [Header("Surface Crawl Settings")]
    [Tooltip("Crawl direction around surfaces (true = local +X clockwise loop, false = counter-clockwise).")]
    [SerializeField] private bool crawlClockwise = true;

    [Tooltip("Forward ray length used to detect perpendicular walls (inner 90-degree corners).")]
    [SerializeField] private float wallRayDistance = 0.65f;

    [Tooltip("Downward ray length used to detect missing floor ahead (outer 90-degree corners).")]
    [SerializeField] private float groundRayDistance = 0.75f;

    [Tooltip("Forward offset along surface direction before casting the downward corner check.")]
    [SerializeField] private float forwardFootOffset = 0.4f;

    [Tooltip("Small translation nudge applied when wrapping around outer 90-degree corners.")]
    [SerializeField] private float cornerWrapStep = 0.25f;

    [Tooltip("Cooldown between consecutive 90-degree corner rotations.")]
    [SerializeField] private float cornerTurnCooldown = 0.09f;

    [Tooltip("Inward velocity holding the crawler tightly against its active surface.")]
    [SerializeField] private float surfaceAdhesionSpeed = 1.5f;

    [Tooltip("Duration in seconds for smooth 90-degree corner rotation (export_alt Climber spinTime = 0.25).")]
    [SerializeField] private float spinTime = 0.25f;

    [Tooltip("Minimum travel distance required between consecutive corner turns (export_alt minTurnDistance = 0.25).")]
    [SerializeField] private float minTurnDistance = 0.25f;

    [Tooltip("Duration in seconds of hit stun freeze (export_alt Climber DoStun).")]
    [SerializeField] private float stunDuration = 0.35f;

    /// <summary>Continuous four-way terrain crawling state.</summary>
    public Enemy_SurfaceCrawlState SurfaceCrawlState { get; private set; }

    /// <summary>Hit-stun freeze state matching export_alt Climber.Stun.</summary>
    public Enemy_SurfaceStunState StunState { get; private set; }

    protected virtual float DefaultHp => 8f;

    protected virtual void Reset()
    {
        defaultFacing = FacingDirection.Right;
        moveSpeed = 2f;
        knockbackMultiplier = 0f;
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

        HandleFlip(crawlClockwise ? 1f : -1f);

        SurfaceCrawlState = new Enemy_SurfaceCrawlState(
            this,
            stateMachine,
            "move",
            whatIsGround,
            crawlClockwise,
            wallRayDistance,
            groundRayDistance,
            forwardFootOffset,
            cornerWrapStep,
            cornerTurnCooldown,
            surfaceAdhesionSpeed,
            spinTime,
            minTurnDistance);
        StunState = new Enemy_SurfaceStunState(this, stateMachine, "stun", stunDuration);
        deadState = new Enemy_DeadState(this, stateMachine, "dead");
    }

    protected override void Start()
    {
        base.Start();
        stateMachine.Initalize(SurfaceCrawlState);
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

    private void OnDamaged(Transform _)
    {
        if (CurrentState == SurfaceCrawlState && !SurfaceCrawlState.IsTurning)
        {
            stateMachine.ChangeState(StunState);
        }
    }
}
