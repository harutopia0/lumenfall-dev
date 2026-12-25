using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled physical death-head prop spawned when the player or a Lumen Double boss shatters.
/// Launches upward and backward with spin, bounces on terrain, and returns to the pool.
/// </summary>
[RequireComponent(typeof(PooledObject), typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class HeroDeathHeadVFX : MonoBehaviour, IPoolable
{
    [SerializeField] private float defaultLifetime = 8f;
    [SerializeField] private float gravityScale = 1.6f;
    [SerializeField] private Vector2 horizontalSpeedRange = new Vector2(3.5f, 6.0f);
    [SerializeField] private Vector2 upwardSpeedRange = new Vector2(11.5f, 13.8f);
    [SerializeField] private Vector2 angularSpeedRange = new Vector2(260f, 420f);

    private PooledObject pooledObject;
    private Rigidbody2D rb;
    private CircleCollider2D headCollider;
    private float despawnTimer;
    private bool launched;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
        rb = GetComponent<Rigidbody2D>();
        headCollider = GetComponent<CircleCollider2D>();

        int terrainMask = 0;
        int ground = LayerMask.NameToLayer("Ground");
        int groundNoSlide = LayerMask.NameToLayer("Ground_NoSlide");
        if (ground >= 0) terrainMask |= 1 << ground;
        if (groundNoSlide >= 0) terrainMask |= 1 << groundNoSlide;

        if (headCollider != null && terrainMask != 0)
        {
            headCollider.isTrigger = false;
            headCollider.layerOverridePriority = 1;
            headCollider.includeLayers = terrainMask;
            headCollider.excludeLayers = ~terrainMask;
        }
    }

    /// <summary>
    /// Launches the death head upward and away from <paramref name="facingDir"/> with spin.
    /// </summary>
    public void Launch(int facingDir, float lifetimeOverride = -1f)
    {
        float backDir = facingDir >= 0 ? -1f : 1f;
        float vx = backDir * Random.Range(horizontalSpeedRange.x, horizontalSpeedRange.y);
        float vy = Random.Range(upwardSpeedRange.x, upwardSpeedRange.y);
        float spin = -backDir * Random.Range(angularSpeedRange.x, angularSpeedRange.y);

        if (rb != null)
        {
            rb.simulated = true;
            rb.gravityScale = gravityScale;
            rb.linearVelocity = new Vector2(vx, vy);
            rb.angularVelocity = spin;
        }

        despawnTimer = lifetimeOverride > 0f ? lifetimeOverride : defaultLifetime;
        launched = true;
    }

    private void Update()
    {
        if (!launched) return;

        despawnTimer -= Time.deltaTime;
        if (despawnTimer <= 0f)
        {
            launched = false;
            if (pooledObject != null && PoolManager.HasInstance)
            {
                pooledObject.ReturnToPool();
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }

    /// <inheritdoc/>
    public void OnSpawnFromPool()
    {
        launched = false;
        despawnTimer = defaultLifetime;
        transform.rotation = Quaternion.identity;
        if (rb != null)
        {
            rb.simulated = true;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }

    /// <inheritdoc/>
    public void OnReturnToPool()
    {
        launched = false;
        despawnTimer = 0f;
        transform.rotation = Quaternion.identity;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }
}
