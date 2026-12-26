using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled skull chip fragment spawned when <see cref="HeroDeathHeadVFX"/> strikes terrain (<c>export_alt</c> <c>skull_chip1/2</c>).
/// </summary>
[RequireComponent(typeof(PooledObject), typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class HeroDeathChipVFX : MonoBehaviour, IPoolable
{
    private PooledObject pooledObject;
    private Rigidbody2D rb;
    private CircleCollider2D chipCollider;
    private float despawnTimer;
    private bool launched;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
        rb = GetComponent<Rigidbody2D>();
        chipCollider = GetComponent<CircleCollider2D>();

        int terrainMask = 0;
        int ground = LayerMask.NameToLayer("Ground");
        int groundNoSlide = LayerMask.NameToLayer("Ground_NoSlide");
        if (ground >= 0) terrainMask |= 1 << ground;
        if (groundNoSlide >= 0) terrainMask |= 1 << groundNoSlide;

        if (chipCollider != null && terrainMask != 0)
        {
            chipCollider.isTrigger = false;
            chipCollider.layerOverridePriority = 1;
            chipCollider.includeLayers = terrainMask;
            chipCollider.excludeLayers = ~terrainMask;
        }
    }

    public void Launch(float angleDeg, float speed, float lifetime = 2.5f)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        if (rb != null)
        {
            rb.simulated = true;
            rb.gravityScale = 1.0f;
            rb.linearVelocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * speed;
            rb.angularVelocity = Random.Range(-540f, 540f);
        }

        despawnTimer = lifetime;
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

    public void OnSpawnFromPool()
    {
        launched = false;
        despawnTimer = 2.5f;
        transform.rotation = Quaternion.identity;
        if (rb != null)
        {
            rb.simulated = true;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }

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
