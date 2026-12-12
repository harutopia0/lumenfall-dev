using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled projectile fired by ranged enemies and bosses.
/// </summary>
[RequireComponent(typeof(PooledObject), typeof(Rigidbody2D), typeof(Collider2D))]
public class EnemyProjectile : MonoBehaviour, IPoolable
{
    private const float ImpactVfxZOffset = -0.02f;

    [Header("Collision & Impact")]
    [Tooltip("Ground and obstacle layers that destroy the projectile on impact.")]
    [SerializeField] private LayerMask whatIsGround;

    [Tooltip("Player layer damaged on projectile contact.")]
    [SerializeField] private LayerMask whatIsPlayer;

    [Tooltip("Optional pooled VFX spawned upon hitting ground, player, or timing out.")]
    [SerializeField] private GameObject impactVfxPrefab;

    [Tooltip("Orients the projectile transform along its flight velocity vector.")]
    [SerializeField] private bool alignRotationToVelocity = true;

    [Header("Audio")]
    [SerializeField] private SoundCue impactSoundCue;

    protected Rigidbody2D rb;
    private PooledObject pooledObject;
    private TrailRenderer[] trails;
    private ParticleSystem[] particles;
    protected float damage = 1f;
    protected float activeGravityScale;
    protected float lifetimeTimer;
    protected bool isReleased;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        pooledObject = GetComponent<PooledObject>();
        trails = GetComponentsInChildren<TrailRenderer>(true);
        particles = GetComponentsInChildren<ParticleSystem>(true);

        if (whatIsPlayer == 0)
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) whatIsPlayer = 1 << playerLayer;
        }
    }

    /// <summary>
    /// Configures velocity, damage, gravity curve, and lifetime immediately after spawning.
    /// </summary>
    /// <param name="velocity">Initial world velocity vector.</param>
    /// <param name="projectileDamage">Health masks deducted if the projectile hits the player.</param>
    /// <param name="gravityScale">Optional gravity scale for arcing projectiles (0 for straight flight).</param>
    /// <param name="lifetime">Maximum flight duration in seconds before auto-despawning.</param>
    public void Initialize(Vector2 velocity, float projectileDamage = 1f, float gravityScale = 0f, float lifetime = 3f)
    {
        damage = projectileDamage;
        activeGravityScale = gravityScale;
        lifetimeTimer = lifetime;
        isReleased = false;

        if (rb != null)
        {
            rb.gravityScale = gravityScale;
            rb.linearVelocity = velocity;
        }

        AlignRotation(velocity);
        ResetVisualEffects(playParticles: true);
    }

    protected virtual void FixedUpdate()
    {
        if (isReleased || rb == null) return;

        if (rb.bodyType == RigidbodyType2D.Kinematic && !Mathf.Approximately(activeGravityScale, 0f))
        {
            rb.linearVelocity += Physics2D.gravity * (activeGravityScale * Time.fixedDeltaTime);
        }
    }

    protected virtual void Update()
    {
        if (isReleased) return;

        if (alignRotationToVelocity && rb != null && rb.linearVelocity.sqrMagnitude > 0.01f)
        {
            AlignRotation(rb.linearVelocity);
        }

        lifetimeTimer -= Time.deltaTime;
        if (lifetimeTimer <= 0f)
        {
            ReleaseProjectile();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        HandleCollision(collision);
    }

    private void HandleCollision(Collider2D collision)
    {
        if (isReleased) return;

        int layerBit = 1 << collision.gameObject.layer;
        if ((layerBit & whatIsGround) != 0)
        {
            ReleaseProjectile();
            return;
        }

        if ((layerBit & whatIsPlayer) == 0) return;

        IDamageable damageable = collision.GetComponent<IDamageable>();
        if (damageable != null && !(damageable is Entity_Health entityHealth && entityHealth.IsDead))
        {
            damageable.TakeDamage(damage, transform);
            ReleaseProjectile();
        }
    }

    private void AlignRotation(Vector2 velocity)
    {
        if (alignRotationToVelocity && velocity.sqrMagnitude > 0.001f)
        {
            float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
        else
        {
            transform.rotation = Quaternion.identity;
        }
    }

    private void ResetVisualEffects(bool playParticles)
    {
        if (trails != null)
        {
            foreach (TrailRenderer trail in trails)
            {
                if (trail != null) trail.Clear();
            }
        }

        if (particles == null) return;
        foreach (ParticleSystem ps in particles)
        {
            if (ps == null) continue;
            if (playParticles)
            {
                ps.Clear(true);
                ps.Play(true);
            }
            else
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }

    protected void ReleaseProjectile()
    {
        if (isReleased) return;
        isReleased = true;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        ResetVisualEffects(playParticles: false);
        SpawnImpactVfx();
        if (impactSoundCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(impactSoundCue, transform.position);
        }

        if (pooledObject == null) pooledObject = GetComponent<PooledObject>();
        if (pooledObject != null && PoolManager.HasInstance)
        {
            pooledObject.ReturnToPool();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void SpawnImpactVfx()
    {
        if (impactVfxPrefab == null) return;

        Vector3 spawnPos = new Vector3(transform.position.x, transform.position.y, ImpactVfxZOffset);
        if (PoolManager.HasInstance)
        {
            PoolManager.Instance.Spawn(impactVfxPrefab, spawnPos, Quaternion.identity);
        }
        else
        {
            Instantiate(impactVfxPrefab, spawnPos, Quaternion.identity);
        }
    }

    /// <summary>
    /// Resets transient flight flags and trail emitters when spawned from <see cref="PoolManager"/>.
    /// </summary>
    public void OnSpawnFromPool()
    {
        isReleased = false;
        ResetVisualEffects(playParticles: true);
    }

    /// <summary>
    /// Stops projectile velocity and particle emissions cleanly when returned to <see cref="PoolManager"/>.
    /// </summary>
    public void OnReturnToPool()
    {
        isReleased = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        ResetVisualEffects(playParticles: false);
    }
}
