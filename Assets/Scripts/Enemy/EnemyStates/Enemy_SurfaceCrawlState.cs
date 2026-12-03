using UnityEngine;

/// <summary>
/// Four-way perimeter crawling state for <see cref="Enemy_Tiktik"/> that hugs floors, walls, and ceilings
/// around both inner and outer 90-degree terrain corners.
/// </summary>
public class Enemy_SurfaceCrawlState : EnemyState
{
    private readonly float wallRayDistance;
    private readonly float groundRayDistance;
    private readonly float forwardFootOffset;
    private readonly float cornerWrapStep;
    private readonly float turnCooldown;
    private readonly float surfaceAdhesionSpeed;
    private readonly LayerMask surfaceLayer;
    private readonly int crawlSign;

    private float turnCooldownTimer;

    /// <summary>
    /// Initializes a 4-surface crawl state.
    /// </summary>
    /// <param name="enemy">Owning enemy controller.</param>
    /// <param name="stateMachine">Parent state machine.</param>
    /// <param name="animBoolName">Animator bool active while crawling.</param>
    /// <param name="surfaceLayer">Ground/wall layer mask followed by the crawler.</param>
    /// <param name="crawlClockwise">+1 to crawl along local right, -1 to crawl opposite.</param>
    /// <param name="wallRayDistance">Forward ray length for inner corner detection.</param>
    /// <param name="groundRayDistance">Downward ray length for outer corner detection.</param>
    /// <param name="forwardFootOffset">Forward offset from center for ledge/corner detection.</param>
    /// <param name="cornerWrapStep">Small translation step when wrapping around outer corners.</param>
    /// <param name="turnCooldown">Cooldown between consecutive 90-degree corner rotations.</param>
    /// <param name="surfaceAdhesionSpeed">Inward speed pressing the crawler against its active surface.</param>
    public Enemy_SurfaceCrawlState(
        Enemy enemy,
        StateMachine stateMachine,
        string animBoolName,
        LayerMask surfaceLayer,
        bool crawlClockwise = true,
        float wallRayDistance = 0.65f,
        float groundRayDistance = 0.75f,
        float forwardFootOffset = 0.4f,
        float cornerWrapStep = 0.25f,
        float turnCooldown = 0.09f,
        float surfaceAdhesionSpeed = 1.5f) : base(enemy, stateMachine, animBoolName)
    {
        this.surfaceLayer = surfaceLayer;
        this.crawlSign = crawlClockwise ? 1 : -1;
        this.wallRayDistance = wallRayDistance;
        this.groundRayDistance = groundRayDistance;
        this.forwardFootOffset = forwardFootOffset;
        this.cornerWrapStep = cornerWrapStep;
        this.turnCooldown = turnCooldown;
        this.surfaceAdhesionSpeed = surfaceAdhesionSpeed;
    }

    /// <summary>
    /// Disables gravity and initializes surface crawl alignment.
    /// </summary>
    public override void Enter()
    {
        base.Enter();
        turnCooldownTimer = 0f;

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
    }

    /// <summary>
    /// Checks inner/outer corners and updates surface-hugging velocity in fixed time.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        if (turnCooldownTimer > 0f)
        {
            turnCooldownTimer -= Time.fixedDeltaTime;
        }

        Vector2 forward = ((Vector2)enemy.transform.right * crawlSign).normalized;
        Vector2 down = (-(Vector2)enemy.transform.up).normalized;

        if (turnCooldownTimer <= 0f && TryHandleCorners(forward, down))
        {
            return;
        }

        rb.linearVelocity = forward * enemy.MoveSpeed + down * surfaceAdhesionSpeed;
    }

    private bool TryHandleCorners(Vector2 forward, Vector2 down)
    {
        Vector2 origin = enemy.transform.position;

        RaycastHit2D wallHit = Physics2D.Raycast(origin, forward, wallRayDistance, surfaceLayer);
        if (wallHit.collider != null)
        {
            RotateAroundZ(90f * crawlSign);
            turnCooldownTimer = turnCooldown;
            return true;
        }

        Vector2 ledgeOrigin = origin + forward * forwardFootOffset;
        RaycastHit2D floorHit = Physics2D.Raycast(ledgeOrigin, down, groundRayDistance, surfaceLayer);
        if (floorHit.collider == null)
        {
            enemy.transform.position = origin + forward * cornerWrapStep + down * cornerWrapStep;
            RotateAroundZ(-90f * crawlSign);
            turnCooldownTimer = turnCooldown;
            return true;
        }

        return false;
    }

    private void RotateAroundZ(float deltaAngle)
    {
        Vector3 euler = enemy.transform.eulerAngles;
        float snapped = Mathf.Round((euler.z + deltaAngle) / 90f) * 90f;
        enemy.transform.rotation = Quaternion.Euler(0f, 0f, snapped);
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }
}
