using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled projectile fired by ranged Hollow Knight enemies such as <see cref="Enemy_AspidHunter"/>.
/// </summary>
[RequireComponent(typeof(PooledObject), typeof(Rigidbody2D), typeof(Collider2D))]
public class EnemyProjectile : MonoBehaviour, IPoolable
{
    [Header("Collision & Impact")]
    [Tooltip("Ground and obstacle layers that destroy the projectile on impact.")]
    [SerializeField] private LayerMask whatIsGround;

    [Tooltip("Player layer damaged on projectile contact.")]
    [SerializeField] private LayerMask whatIsPlayer;

    [Tooltip("Optional pooled VFX spawned upon hitting ground, player, or timing out.")]
    [SerializeField] private GameObject impactVfxPrefab;

    [Tooltip("Orients the projectile transform along its flight velocity vector.")]
    [SerializeField] private bool alignRotationToVelocity = true;

    private Rigidbody2D rb;
    private PooledObject pooledObject;
    private float damage = 1f;
    private float lifetimeTimer;
    private bool isReleased;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        pooledObject = GetComponent<PooledObject>();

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
        lifetimeTimer = lifetime;
        isReleased = false;

        if (rb != null)
        {
            rb.gravityScale = gravityScale;
            rb.linearVelocity = velocity;
        }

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

    private void Update()
    {
        if (isReleased) return;

        if (alignRotationToVelocity && rb != null && rb.linearVelocity.sqrMagnitude > 0.01f)
        {
            float angle = Mathf.Atan2(rb.linearVelocity.y, rb.linearVelocity.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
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

        if ((layerBit & whatIsPlayer) != 0)
        {
            Player_Health playerHealth = collision.GetComponent<Player_Health>();
            if (playerHealth != null && !playerHealth.IsDead)
            {
                playerHealth.TakeDamage(damage, transform);
                ReleaseProjectile();
            }
        }
    }

    private void ReleaseProjectile()
    {
        if (isReleased) return;
        isReleased = true;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        if (impactVfxPrefab != null)
        {
            if (PoolManager.HasInstance)
            {
                PoolManager.Instance.Spawn(impactVfxPrefab, transform.position, Quaternion.identity);
            }
            else
            {
                Instantiate(impactVfxPrefab, transform.position, Quaternion.identity);
            }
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

    /// <summary>
    /// Resets transient flight flags when spawned from <see cref="PoolManager"/>.
    /// </summary>
    public void OnSpawnFromPool()
    {
        isReleased = false;
    }

    /// <summary>
    /// Stops projectile velocity cleanly when returned to <see cref="PoolManager"/>.
    /// </summary>
    public void OnReturnToPool()
    {
        isReleased = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }
}
