using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled enemy projectile with optional bounded-turn homing toward a target transform
/// (used by Marrow Duelist Soul Orbs and Bloomflame Fireballs).
/// </summary>
[RequireComponent(typeof(PooledObject), typeof(Rigidbody2D), typeof(Collider2D))]
public class EnemyHomingProjectile : EnemyProjectile
{
    [Header("Homing Settings")]
    [SerializeField] private float defaultTurnRateDegPerSec = 110f;
    [SerializeField] private float defaultHomingDuration = 1.8f;

    private Transform homingTarget;
    private float turnRateDegPerSec;
    private float homingTimer;
    private float flightSpeed;
    private float spiralAngularRateDegPerSec;

    /// <summary>
    /// Initializes projectile velocity, homing target, angular turn rate, and lifetime.
    /// </summary>
    public void InitializeHoming(
        Vector2 velocity,
        Transform target,
        float turnRateDeg = -1f,
        float homingDuration = -1f,
        float projectileDamage = 1f,
        float lifetime = 3.5f)
    {
        Initialize(velocity, projectileDamage, gravityScale: 0f, lifetime: lifetime);
        homingTarget = target;
        flightSpeed = velocity.magnitude;
        turnRateDegPerSec = turnRateDeg >= 0f ? turnRateDeg : defaultTurnRateDegPerSec;
        homingTimer = homingDuration >= 0f ? homingDuration : defaultHomingDuration;
        spiralAngularRateDegPerSec = 0f;
    }

    /// <summary>
    /// Initializes an outward-curving pinwheel spiral projectile (export_alt <c>Flameball Shot :: Spiral</c>).
    /// </summary>
    public void InitializeSpiral(
        Vector2 velocity,
        float angularRateDeg = 85f,
        float projectileDamage = 1f,
        float lifetime = 2.5f)
    {
        Initialize(velocity, projectileDamage, gravityScale: 0f, lifetime: lifetime);
        homingTarget = null;
        homingTimer = 0f;
        flightSpeed = velocity.magnitude;
        spiralAngularRateDegPerSec = angularRateDeg;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (isReleased || rb == null || flightSpeed <= 0.01f)
        {
            return;
        }

        if (Mathf.Abs(spiralAngularRateDegPerSec) > 0.01f)
        {
            Vector2 spiralVel = Quaternion.Euler(0f, 0f, spiralAngularRateDegPerSec * Time.fixedDeltaTime) * rb.linearVelocity;
            rb.linearVelocity = spiralVel.normalized * flightSpeed;
            return;
        }

        if (homingTarget == null || homingTimer <= 0f)
        {
            return;
        }

        homingTimer -= Time.fixedDeltaTime;
        Vector2 currentDir = rb.linearVelocity.sqrMagnitude > 0.001f
            ? rb.linearVelocity.normalized
            : (Vector2)transform.right;
        Vector2 toTarget = ((Vector2)homingTarget.position - (Vector2)transform.position);
        if (toTarget.sqrMagnitude <= 0.001f) return;

        float maxRadians = turnRateDegPerSec * Mathf.Deg2Rad * Time.fixedDeltaTime;
        Vector3 rotated = Vector3.RotateTowards(currentDir, toTarget.normalized, maxRadians, 0f);
        rb.linearVelocity = new Vector2(rotated.x, rotated.y).normalized * flightSpeed;
    }
}
