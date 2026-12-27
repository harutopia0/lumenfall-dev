using System.Collections;
using UnityEngine;

/// <summary>
/// Horizontal sprite orientation directions expressed as horizontal scale signs.
/// </summary>
public enum FacingDirection
{
    Left = -1,
    Right = 1
}

/// <summary>
/// Base MonoBehaviour for physics-driven entities providing collision sensors, facing/flipping, knockback, and FSM hooks.
/// </summary>
public class Entity : MonoBehaviour, IKnockbackable
{
    /// <summary>Gets the shared damage-flash VFX component.</summary>
    public Entity_VFX vfx { get; private set; }

    /// <summary>Gets the entity animator component in children.</summary>
    public Animator anim { get; private set; }

    /// <summary>Gets the entity physics rigidbody.</summary>
    public Rigidbody2D rb { get; private set; }

    protected StateMachine stateMachine;

    /// <summary>Gets the active FSM state currently executing on this entity.</summary>
    public EntityState CurrentState => stateMachine?.currentState;

    [Header("Facing Direction")]
    [SerializeField] protected FacingDirection defaultFacing = FacingDirection.Left;

    /// <summary>Gets the current world facing direction.</summary>
    public FacingDirection facingDirection { get; private set; } = FacingDirection.Left;

    /// <summary>Gets +1 when facing right or -1 when facing left.</summary>
    public int facingDir => (int)facingDirection;

    [Header("Collision detection")]
    [SerializeField] protected LayerMask whatIsGround;

    [Tooltip("Optional layer mask for wall detection; falls back to whatIsGround when unassigned (0).")]
    [SerializeField] protected LayerMask whatIsWall;

    private LayerMask WallLayerMask => whatIsWall != 0 ? whatIsWall : whatIsGround;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckDistance = 1.3f;
    [SerializeField] private Vector2 groundBoxSize = new Vector2(0.7f, 0.1f);

    [Header("Ceiling Check")]
    [SerializeField] private Transform ceilingCheck;
    [SerializeField] private float ceilingCheckDistance = 0.85f;
    [SerializeField] private Vector2 ceilingBoxSize = new Vector2(0.7f, 0.1f);

    [Header("Wall Check")]
    [SerializeField] private Transform primaryWallCheck;
    [SerializeField] private Transform secondaryWallCheck;
    [SerializeField] private float wallCheckDistance = 0.45f;

    /// <summary>Gets whether ceiling geometry is detected above the entity.</summary>
    public bool ceilingDetected { get; private set; }

    /// <summary>Gets whether ground geometry is detected below the entity.</summary>
    public bool groundDetected { get; private set; }

    /// <summary>Gets whether wall geometry is detected along the current facing direction.</summary>
    public bool wallDetected { get; private set; }

    private bool isKnocked;
    private Coroutine knockbackCo;
    private readonly RaycastHit2D[] sensorCastBuffer = new RaycastHit2D[4];

    /// <summary>Gets whether a temporary knockback velocity override is currently active.</summary>
    public bool IsKnocked => isKnocked;

    /// <summary>
    /// Synchronizes facing direction in the Inspector when properties change.
    /// </summary>
    protected virtual void OnValidate()
    {
        facingDirection = defaultFacing;
    }

    /// <summary>
    /// Caches core entity components and instantiates the entity <see cref="StateMachine"/>.
    /// </summary>
    protected virtual void Awake()
    {
        facingDirection = defaultFacing;

        vfx = GetComponent<Entity_VFX>();
        anim = GetComponentInChildren<Animator>();
        rb = GetComponent<Rigidbody2D>();

        stateMachine = new StateMachine();
    }

    /// <summary>
    /// Unity Start lifecycle hook overridden by derived entity controllers to initialize default states.
    /// </summary>
    protected virtual void Start()
    {
        
    }

    /// <summary>
    /// Refreshes physics sensors and advances the active state's physics update step.
    /// </summary>
    protected virtual void FixedUpdate()
    {
        HandleCollisionDetection();
        stateMachine.PhysicsUpdateActiveState();
    }

    /// <summary>
    /// Advances the active state's per-frame input and transition update step.
    /// </summary>
    protected virtual void Update()
    {
        stateMachine.UpdateActiveState();
    }

    /// <summary>
    /// Handles entity death transition cleanly in derived entity classes.
    /// </summary>
    public virtual void EntityDeath()
    {
        
    }

    /// <summary>
    /// Applies a temporary knockback velocity overriding regular movement for <paramref name="duration"/> seconds.
    /// </summary>
    /// <param name="knockback">Impulse velocity vector applied immediately.</param>
    /// <param name="duration">Lockout duration in seconds.</param>
    public void ReceiveKnockback(Vector2 knockback, float duration)
    {
        if (knockbackCo != null)
        {
            StopCoroutine(knockbackCo);
        }

        knockbackCo = StartCoroutine(KnockbackCo(knockback, duration));
    }

    private IEnumerator KnockbackCo(Vector2 knockback, float duration)
    {
        isKnocked = true;
        rb.linearVelocity = knockback;

        yield return new WaitForSeconds(duration);

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        isKnocked = false;
    }

    /// <summary>
    /// Cancels any active knockback coroutine and restores immediate velocity control.
    /// </summary>
    protected void ResetKnockback()
    {
        if (knockbackCo != null)
        {
            StopCoroutine(knockbackCo);
            knockbackCo = null;
        }

        isKnocked = false;
    }

    /// <summary>
    /// Sets rigidbody linear velocity when not stunned by knockback and updates facing orientation.
    /// </summary>
    /// <param name="xVelocity">Desired horizontal velocity.</param>
    /// <param name="yVelocity">Desired vertical velocity.</param>
    public void SetVelocity(float xVelocity, float yVelocity)
    {
        if(isKnocked) return;

        rb.linearVelocity = new Vector2(xVelocity, yVelocity);
        HandleFlip(xVelocity);
    }

    /// <summary>
    /// Flips facing direction whenever horizontal velocity points opposite to the current facing.
    /// </summary>
    /// <param name="xVelocity">Signed horizontal velocity or directional value.</param>
    public void HandleFlip(float xVelocity)
    {
        if ((xVelocity > 0 && facingDirection == FacingDirection.Left) || 
            (xVelocity < 0 && facingDirection == FacingDirection.Right))
        {
            Flip();
        }
    }

    /// <summary>
    /// Reverses facing direction, updates transform local X scale, and refreshes wall detection immediately.
    /// </summary>
    public void Flip()
    {
        facingDirection = (facingDirection == FacingDirection.Right) 
            ? FacingDirection.Left 
            : FacingDirection.Right;

        float scaleX = (facingDirection == defaultFacing) ? 1f : -1f;
        transform.localScale = new Vector3(scaleX * Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
        RefreshWallDetection();
    }

    /// <summary>
    /// Re-evaluates wall detection immediately for the current facing direction to prevent stale <see cref="FixedUpdate"/> state after mid-frame flips.
    /// </summary>
    public void RefreshWallDetection()
    {
        Vector2 wallOrigin = GetSensorOrigin(primaryWallCheck);
        LayerMask wallMask = WallLayerMask;
        ContactFilter2D filter = CreateSolidSensorFilter(wallMask);
        Vector2 castDir = Vector2.right * facingDir;

        if (secondaryWallCheck != null)
        {
            Vector2 secondaryWallOrigin = GetSensorOrigin(secondaryWallCheck);
            wallDetected = Physics2D.Raycast(wallOrigin, castDir, filter, sensorCastBuffer, wallCheckDistance) > 0
                    && Physics2D.Raycast(secondaryWallOrigin, castDir, filter, sensorCastBuffer, wallCheckDistance) > 0;
        }
        else
        {
            wallDetected = Physics2D.Raycast(wallOrigin, castDir, filter, sensorCastBuffer, wallCheckDistance) > 0;
        }
    }

    private void HandleCollisionDetection()
    {
        Vector2 ceilingOrigin = GetSensorOrigin(ceilingCheck);
        ContactFilter2D ceilingFilter = CreateSolidSensorFilter(whatIsGround);
        ceilingDetected = Physics2D.BoxCast(ceilingOrigin, ceilingBoxSize, 0f, Vector2.up, ceilingFilter, sensorCastBuffer, ceilingCheckDistance) > 0;

        RaycastHit2D groundHit = CastGround(groundCheckDistance);
        groundDetected = groundHit.collider != null;

        RefreshWallDetection();
    }

    private Vector2 GetSensorOrigin(Transform sensor)
    {
        Vector2 originBase = rb != null ? rb.position : (Vector2)transform.position;
        return sensor != null
            ? originBase + (Vector2)(sensor.position - transform.position)
            : originBase;
    }

    protected virtual RaycastHit2D CastGround(float distance)
    {
        ContactFilter2D filter = CreateSolidSensorFilter(whatIsGround);
        int hitCount = Physics2D.BoxCast(GetSensorOrigin(groundCheck), groundBoxSize, 0f, Vector2.down, filter, sensorCastBuffer, distance);
        return hitCount > 0 ? sensorCastBuffer[0] : default;
    }

    protected static ContactFilter2D CreateSolidSensorFilter(LayerMask layerMask)
    {
        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = false,
            useLayerMask = true
        };
        filter.SetLayerMask(layerMask);
        return filter;
    }

    /// <summary>
    /// Casts downward from the ground sensor to resolve the exact world Y coordinate of the ground surface beneath this entity.
    /// </summary>
    /// <param name="surfaceY">World Y coordinate of the struck ground surface when detected.</param>
    /// <param name="extraDistance">Additional cast distance beyond <see cref="groundCheckDistance"/> to catch high-speed descents.</param>
    /// <returns><c>true</c> if non-overlapping ground geometry was hit; otherwise <c>false</c>.</returns>
    public bool TryGetGroundSurfaceY(out float surfaceY, float extraDistance = 0.5f)
    {
        RaycastHit2D hit = CastGround(groundCheckDistance + Mathf.Max(0f, extraDistance));

        if (hit.collider != null && hit.distance > 0f)
        {
            surfaceY = hit.point.y;
            return true;
        }

        surfaceY = rb != null ? rb.position.y : transform.position.y;
        return false;
    }

    /// <summary>
    /// Draws scene-view gizmos for ceiling, ground, and wall sensor rays.
    /// </summary>
    protected virtual void OnDrawGizmos()
    {
        Vector3 ceilingPos = ceilingCheck != null ? ceilingCheck.position : transform.position;
        Gizmos.color = Color.crimson;
        Gizmos.DrawLine(ceilingPos, ceilingPos + new Vector3(0, ceilingCheckDistance));
        Gizmos.DrawWireCube(ceilingPos + new Vector3(0, ceilingCheckDistance), ceilingBoxSize);

        Vector3 groundPos = groundCheck != null ? groundCheck.position : transform.position;
        Gizmos.color = Color.greenYellow;
        Gizmos.DrawLine(groundPos, groundPos + new Vector3(0, -groundCheckDistance));
        Gizmos.DrawWireCube(groundPos + new Vector3(0, -groundCheckDistance), groundBoxSize);

        Gizmos.color = Color.lightCoral;
        Vector3 primaryWallPos = primaryWallCheck != null ? primaryWallCheck.position : transform.position;
        Gizmos.DrawLine(primaryWallPos, primaryWallPos + new Vector3(wallCheckDistance * facingDir, 0));

        if (secondaryWallCheck != null)
        {
            Gizmos.DrawLine(secondaryWallCheck.position, secondaryWallCheck.position + new Vector3(wallCheckDistance * facingDir, 0));
        }
    }

}
