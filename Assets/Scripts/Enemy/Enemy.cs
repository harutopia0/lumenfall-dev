using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Base 2D enemy controller providing shared ground/ledge/player sensors,
/// non-blocking hit knockback impulses, safe animator parameter helpers, and corpse/death configuration.
/// </summary>
[RequireComponent(typeof(Enemy_Health), typeof(Enemy_ContactDamage))]
public abstract class Enemy : Entity
{
    /// <summary>Terminal death and corpse settlement state.</summary>
    public Enemy_DeadState deadState { get; protected set; }

    /// <summary>Gets the sibling enemy health component.</summary>
    public Enemy_Health Health { get; private set; }

    /// <summary>Gets the sibling enemy contact-damage component.</summary>
    public Enemy_ContactDamage ContactDamage { get; private set; }

    /// <summary>Gets the primary physics collider attached to this enemy.</summary>
    public Collider2D BodyCollider { get; private set; }

    /// <summary>Gets the optional 3D enemy audio coordinator component.</summary>
    public Enemy_Audio EnemyAudio { get; private set; }

    /// <summary>Gets the player layer mask targeted by enemy detection and attacks.</summary>
    public LayerMask WhatIsPlayer => whatIsPlayer;

    /// <summary>Gets the configured patrol movement speed.</summary>
    public float MoveSpeed => moveSpeed;

    /// <summary>Gets how long the enemy pauses after turning at a wall or ledge.</summary>
    public float TurnPauseDuration => turnPauseDuration;

    /// <summary>Gets minimum cooldown between consecutive patrol flips.</summary>
    public float TurnCooldown => turnCooldown;

    /// <summary>Gets the aggro detection radius in world units.</summary>
    public float DetectionRadius => detectionRadius;

    /// <summary>Gets the leash distance beyond which aggroed enemies disengage.</summary>
    public float LoseAggroRadius => loseAggroRadius;

    /// <summary>Gets whether the dead enemy corpse should remain on the floor.</summary>
    public bool KeepCorpse => keepCorpse;

    /// <summary>Gets optional pooled death VFX prefab spawned upon lethal hit.</summary>
    public GameObject DeathVfxPrefab => deathVfxPrefab;

    /// <summary>Gets gravity scale applied while a dead enemy drops to the ground.</summary>
    public float DeathGravityScale => deathGravityScale;

    /// <summary>Gets initial death knockback velocity applied when entering <see cref="deadState"/>.</summary>
    public Vector2 DeathLaunchVelocity => deathLaunchVelocity;

    /// <summary>Gets maximum seconds before a falling corpse settles in place.</summary>
    public float CorpseSettleDelay => corpseSettleDelay;

    /// <summary>Gets the world position where this enemy spawned.</summary>
    public Vector3 SpawnPosition { get; private set; }

    /// <summary>Gets the last transform that damaged this enemy.</summary>
    public Transform LastDamageDealer { get; private set; }

    [Header("Patrol & Movement")]
    [Tooltip("Base patrol movement speed in units per second.")]
    [SerializeField] protected float moveSpeed = 2.5f;
    [Tooltip("Optional pause duration after reaching a wall or ledge before turning around.")]
    [SerializeField] protected float turnPauseDuration = 0f;
    [Tooltip("Minimum cooldown in seconds between consecutive patrol flips.")]
    [SerializeField] protected float turnCooldown = 0.15f;

    [Header("Ledge Sensing")]
    [Tooltip("Optional front foot check transform used to detect ledges before walking off.")]
    [SerializeField] private Transform ledgeCheck;
    [Tooltip("Downward raycast length from ledgeCheck (or collider front edge) into ground.")]
    [SerializeField] private float ledgeCheckDistance = 0.6f;

    [Header("Player Detection")]
    [Tooltip("Layer mask identifying the player.")]
    [SerializeField] private LayerMask whatIsPlayer;
    [Tooltip("Optional origin for player aggro and line-of-sight checks.")]
    [SerializeField] private Transform playerCheckOrigin;
    [Tooltip("Circular aggro detection radius in world units.")]
    [SerializeField] protected float detectionRadius = 8f;
    [Tooltip("Distance past which an aggroed enemy stops chasing.")]
    [SerializeField] protected float loseAggroRadius = 12f;
    [Tooltip("Requires unobstructed line of sight across ground layers to detect the player.")]
    [SerializeField] private bool requireLineOfSight = true;

    [Header("Hit Knockback")]
    [Tooltip("Knockback scale applied when hit (0 = immune, e.g., wall crawlers).")]
    [SerializeField] protected float knockbackMultiplier = 1f;
    [Tooltip("Base impulse speed imparted on non-lethal hits.")]
    [SerializeField] private float hitKnockbackSpeed = 7f;
    [Tooltip("Duration in seconds over which hit knockback overrides/pushes movement.")]
    [SerializeField] private float hitKnockbackDuration = 0.12f;
    [Tooltip("Decay rate applied to active hit knockback velocity.")]
    [SerializeField] private float hitKnockbackDecay = 35f;
    [Tooltip("Fraction of AI movement velocity preserved while hit knockback impulse is active.")]
    [SerializeField] private float knockbackMoveFactor = 0.25f;

    [Header("Death & Corpse")]
    [Tooltip("Keeps the defeated enemy sprite resting on the ground instead of destroying immediately.")]
    [SerializeField] private bool keepCorpse = true;
    [Tooltip("Gravity scale applied to dead bodies while falling to rest on ground.")]
    [SerializeField] private float deathGravityScale = 3.5f;
    [Tooltip("Initial launch speed on death (X flips away from attacker, Y pops upward).")]
    [SerializeField] private Vector2 deathLaunchVelocity = new Vector2(3.5f, 5.5f);
    [Tooltip("Maximum time waiting for a corpse to settle onto ground before freezing physics.")]
    [SerializeField] private float corpseSettleDelay = 1.5f;
    [Tooltip("Optional pooled VFX prefab spawned on death.")]
    [SerializeField] private GameObject deathVfxPrefab;
    [Tooltip("Overrides BodyCollider offset and size upon entering deadState to match lying corpse poses.")]
    [SerializeField] private bool overrideCorpseCollider = false;
    [Tooltip("Collider local offset applied in deadState when overrideCorpseCollider is enabled.")]
    [SerializeField] private Vector2 corpseColliderOffset;
    [Tooltip("Collider local size applied in deadState when overrideCorpseCollider is enabled.")]
    [SerializeField] private Vector2 corpseColliderSize = new Vector2(1.4f, 1.44f);

    private static readonly ContactPoint2D[] groundContactBuffer = new ContactPoint2D[16];
    private readonly HashSet<int> animParameterHashes = new HashSet<int>();
    private Vector2 hitImpulseVelocity;
    private float hitImpulseTimer;

    /// <summary>
    /// Caches core enemy components, animator parameters, and spawn origin.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();

        Health = GetComponent<Enemy_Health>();
        ContactDamage = GetComponent<Enemy_ContactDamage>();
        BodyCollider = GetComponent<Collider2D>();
        EnemyAudio = GetComponent<Enemy_Audio>();
        SpawnPosition = transform.position;

        if (whatIsPlayer == 0)
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) whatIsPlayer = 1 << playerLayer;
        }

        CacheAnimatorParameters();
    }

    /// <summary>
    /// Decays active hit knockback impulses alongside base physics updates.
    /// </summary>
    protected override void FixedUpdate()
    {
        if (hitImpulseTimer > 0f)
        {
            hitImpulseTimer -= Time.fixedDeltaTime;
            hitImpulseVelocity = Vector2.MoveTowards(hitImpulseVelocity, Vector2.zero, hitKnockbackDecay * Time.fixedDeltaTime);
        }
        else
        {
            hitImpulseVelocity = Vector2.zero;
        }

        base.FixedUpdate();
    }

    /// <summary>
    /// Sets movement velocity blended with any active hit recoil impulse without stalling FSM updates.
    /// </summary>
    /// <param name="xVelocity">Desired horizontal movement speed.</param>
    /// <param name="yVelocity">Desired vertical movement speed.</param>
    /// <param name="allowFlip">Whether <paramref name="xVelocity"/> should flip facing orientation when not recoiling.</param>
    public void SetMovementVelocity(float xVelocity, float yVelocity, bool allowFlip = true)
    {
        if (rb == null) return;

        if (hitImpulseTimer > 0f && knockbackMultiplier > 0f)
        {
            rb.linearVelocity = new Vector2(xVelocity * knockbackMoveFactor + hitImpulseVelocity.x, yVelocity + hitImpulseVelocity.y);
            return;
        }

        rb.linearVelocity = new Vector2(xVelocity, yVelocity);
        if (allowFlip) HandleFlip(xVelocity);
    }

    /// <summary>
    /// Applies a short directional recoil impulse when hit by the player or a spell.
    /// </summary>
    /// <param name="damageDealer">Source transform causing the hit.</param>
    /// <param name="applyVerticalKnockback">If true, imparts 2D pushback suitable for airborne enemies.</param>
    public virtual void ApplyHitKnockback(Transform damageDealer, bool applyVerticalKnockback = false)
    {
        LastDamageDealer = damageDealer;
        if (knockbackMultiplier <= 0f || hitKnockbackSpeed <= 0f) return;

        Vector2 dir = ResolvePushDirection(damageDealer, applyVerticalKnockback);
        hitImpulseVelocity = dir * (hitKnockbackSpeed * knockbackMultiplier);
        hitImpulseTimer = hitKnockbackDuration;
    }

    /// <summary>
    /// Records the lethal hit source before transitioning to <see cref="deadState"/>.
    /// </summary>
    /// <param name="damageDealer">Source transform delivering the killing blow.</param>
    public void NotifyDeathHit(Transform damageDealer)
    {
        LastDamageDealer = damageDealer;
    }

    /// <summary>
    /// Transitions this enemy into <see cref="deadState"/> upon death.
    /// </summary>
    public override void EntityDeath()
    {
        base.EntityDeath();
        if (ContactDamage != null) ContactDamage.enabled = false;
        if (deadState != null) stateMachine.ChangeState(deadState);
    }

    /// <summary>
    /// Applies the configured dead-corpse collider offset and size so corpses rest flush on ground.
    /// </summary>
    public void ApplyCorpseColliderOverride()
    {
        if (!overrideCorpseCollider || BodyCollider == null) return;

        if (BodyCollider is BoxCollider2D box)
        {
            box.offset = corpseColliderOffset;
            box.size = corpseColliderSize;
        }
        else if (BodyCollider is CapsuleCollider2D capsule)
        {
            capsule.offset = corpseColliderOffset;
            capsule.size = corpseColliderSize;
        }
        else if (BodyCollider is CircleCollider2D circle)
        {
            circle.offset = corpseColliderOffset;
            circle.radius = Mathf.Max(corpseColliderSize.x, corpseColliderSize.y) * 0.5f;
        }
    }

    /// <summary>
    /// Checks whether <see cref="BodyCollider"/> is physically touching an upward-facing ground contact.
    /// </summary>
    /// <param name="minNormalY">Minimum surface normal Y component treated as walkable floor.</param>
    /// <returns><c>true</c> if a non-trigger ground contact with upward normal exists; otherwise <c>false</c>.</returns>
    public bool HasGroundFloorContact(float minNormalY = 0.5f)
    {
        if (BodyCollider == null) return false;

        ContactFilter2D filter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = whatIsGround,
            useTriggers = false
        };

        int count = BodyCollider.GetContacts(filter, groundContactBuffer);
        for (int i = 0; i < count; i++)
        {
            if (groundContactBuffer[i].normal.y >= minNormalY)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Checks whether solid ground exists immediately ahead of the enemy's front foot.
    /// </summary>
    /// <returns><c>true</c> if ground supports stepping forward; otherwise <c>false</c>.</returns>
    public bool HasGroundAhead()
    {
        Vector2 origin = ledgeCheck != null ? (Vector2)ledgeCheck.position : ComputeFallbackLedgeOrigin();
        return Physics2D.Raycast(origin, Vector2.down, ledgeCheckDistance, whatIsGround).collider != null;
    }

    /// <summary>
    /// Raycasts downward from the enemy body center against ground layers to measure floor clearance.
    /// </summary>
    /// <param name="maxDistance">Maximum probe distance downward in world units.</param>
    /// <returns>Distance in world units to solid ground, or <paramref name="maxDistance"/> if unobstructed.</returns>
    public float ProbeFloorClearance(float maxDistance)
    {
        if (maxDistance <= 0f) return 0f;

        Vector2 origin = BodyCollider != null ? (Vector2)BodyCollider.bounds.center : (Vector2)transform.position;
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, maxDistance, whatIsGround);
        return hit.collider != null ? hit.distance : maxDistance;
    }

    /// <summary>
    /// Searches within <paramref name="radiusOverride"/> (or <see cref="detectionRadius"/>) for an unobstructed player collider.
    /// </summary>
    /// <param name="target">Resolved player transform when detected.</param>
    /// <param name="radiusOverride">Optional custom search radius in units.</param>
    /// <returns><c>true</c> if a valid player target is detected; otherwise <c>false</c>.</returns>
    public bool TryDetectPlayer(out Transform target, float radiusOverride = -1f)
    {
        target = null;
        if (whatIsPlayer == 0) return false;

        float radius = radiusOverride > 0f ? radiusOverride : detectionRadius;
        Vector2 origin = playerCheckOrigin != null ? (Vector2)playerCheckOrigin.position : (Vector2)transform.position;
        Collider2D hit = Physics2D.OverlapCircle(origin, radius, whatIsPlayer);
        if (hit == null) return false;

        if (requireLineOfSight && !HasLineOfSight(origin, hit.bounds.center)) return false;

        target = hit.transform;
        return true;
    }

    /// <summary>
    /// Checks whether <paramref name="origin"/> has an unobstructed sight line to <paramref name="point"/>.
    /// </summary>
    /// <param name="origin">Sight ray start position.</param>
    /// <param name="point">Target world position.</param>
    /// <returns><c>true</c> if no ground obstacle intersects the segment.</returns>
    public bool HasLineOfSight(Vector2 origin, Vector2 point)
    {
        return Physics2D.Linecast(origin, point, whatIsGround).collider == null;
    }

    /// <summary>
    /// Safely toggles an Animator boolean parameter if it exists on the active controller.
    /// </summary>
    /// <param name="paramName">Animator parameter name.</param>
    /// <param name="value">Desired boolean value.</param>
    public void SetAnimBoolSafe(string paramName, bool value)
    {
        if (anim == null || string.IsNullOrEmpty(paramName)) return;
        int hash = Animator.StringToHash(paramName);
        if (animParameterHashes.Contains(hash)) anim.SetBool(hash, value);
    }

    /// <summary>
    /// Safely updates an Animator float parameter if it exists on the active controller.
    /// </summary>
    /// <param name="paramName">Animator parameter name.</param>
    /// <param name="value">Desired float value.</param>
    public void SetAnimFloatSafe(string paramName, float value)
    {
        if (anim == null || string.IsNullOrEmpty(paramName)) return;
        int hash = Animator.StringToHash(paramName);
        if (animParameterHashes.Contains(hash)) anim.SetFloat(hash, value);
    }

    /// <summary>
    /// Handles resetting enemy aggro when the player dies. Override in pursuing enemies.
    /// </summary>
    protected virtual void HandlePlayerDeath()
    {
    }

    /// <summary>
    /// Resolves the player target after receiving a hit from either a melee slash or a ranged spell.
    /// </summary>
    /// <param name="attacker">Transform passed from <see cref="Enemy_Health.OnHit"/>.</param>
    /// <returns>Player transform if found directly or within <see cref="loseAggroRadius"/>; otherwise <c>null</c>.</returns>
    protected Transform ResolveAggroTargetFromAttacker(Transform attacker)
    {
        if (attacker != null && attacker.GetComponent<Player>() != null) return attacker;
        return TryDetectPlayer(out Transform nearby, loseAggroRadius) ? nearby : null;
    }

    /// <summary>
    /// Draws detection range, ledge raycast, and base entity sensors in the Scene view.
    /// </summary>
    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();

        Vector3 origin = playerCheckOrigin != null ? playerCheckOrigin.position : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(origin, detectionRadius);

        Vector2 ledgeStart = ledgeCheck != null ? (Vector2)ledgeCheck.position : ComputeFallbackLedgeOrigin();
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(ledgeStart, ledgeStart + Vector2.down * ledgeCheckDistance);
    }

    private void OnEnable()
    {
        EventBus.Subscribe<PlayerDeathEvent>(OnPlayerDeath);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<PlayerDeathEvent>(OnPlayerDeath);
    }

    private void OnPlayerDeath(PlayerDeathEvent _)
    {
        HandlePlayerDeath();
    }

    private void CacheAnimatorParameters()
    {
        animParameterHashes.Clear();
        if (anim == null) return;

        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            animParameterHashes.Add(param.nameHash);
        }
    }

    private Vector2 ComputeFallbackLedgeOrigin()
    {
        if (BodyCollider != null)
        {
            Bounds bounds = BodyCollider.bounds;
            return new Vector2(bounds.center.x + (bounds.extents.x + 0.1f) * facingDir, bounds.min.y + 0.05f);
        }

        return (Vector2)transform.position + new Vector2(0.5f * facingDir, -0.5f);
    }

    private Vector2 ResolvePushDirection(Transform damageDealer, bool allowVertical)
    {
        if (damageDealer == null)
        {
            return new Vector2(-facingDir, 0f);
        }

        Vector2 delta = (Vector2)(transform.position - damageDealer.position);
        if (allowVertical && delta.sqrMagnitude > 0.0001f)
        {
            return delta.normalized;
        }

        float signX = delta.x >= 0f ? 1f : -1f;
        return new Vector2(signX, 0f);
    }
}
