using UnityEngine;

/// <summary>
/// Four-way perimeter wall crawler (<c>Bọ bám / Tiktik</c>) that crawls continuously around
/// floors, walls, and ceilings without gravity and resists hit knockback.
/// </summary>
public class Enemy_Tiktik : Enemy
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

    /// <summary>Continuous four-way terrain crawling state.</summary>
    public Enemy_SurfaceCrawlState SurfaceCrawlState { get; private set; }

    private void Reset()
    {
        moveSpeed = 2.2f;
        knockbackMultiplier = 0f;
        Enemy_Health hp = GetComponent<Enemy_Health>();
        if (hp != null) hp.InitializeDefaultHp(8f);
    }

    /// <summary>
    /// Initializes surface crawl and death states while configuring zero-gravity physics.
    /// </summary>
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
            cornerWrapStep);
        deadState = new Enemy_DeadState(this, stateMachine, "dead");
    }

    /// <summary>
    /// Enters four-way surface crawling on startup.
    /// </summary>
    protected override void Start()
    {
        base.Start();
        stateMachine.Initalize(SurfaceCrawlState);
    }
}
