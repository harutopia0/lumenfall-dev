using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled physical rock pebble spawned during Hard Land impacts, bouncing off ground geometry
/// and shrinking away after settling (matching Hollow Knight's Particle Rock Small Shrinker).
/// </summary>
[RequireComponent(typeof(PooledObject), typeof(Rigidbody2D), typeof(SpriteRenderer))]
public class HardLandRockDebris : MonoBehaviour, IPoolable
{
    [Header("Visuals")]
    [SerializeField] private Sprite[] rockSprites;
    [SerializeField] private float scaleMin = 0.85f;
    [SerializeField] private float scaleMax = 1.35f;
    [SerializeField] private float blackChance = 0.33333334f;

    [Header("Physics & Bounce")]
    [SerializeField] private float bounceFactor = 0.5f;
    [SerializeField] private float bounceSpeedThreshold = 1f;
    [SerializeField] private float spinSpeedMin = 180f;
    [SerializeField] private float spinSpeedMax = 540f;

    [Header("Lifetime")]
    [SerializeField] private float waitDuration = 8f;
    [SerializeField] private float shrinkDuration = 1f;

    private PooledObject pooledObject;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Vector3 initialScale = Vector3.one;
    private Vector2 lastVelocity;
    private float elapsed;
    private bool isActiveDebris;

    private void Awake()
    {
        CacheComponents();
    }

    /// <summary>
    /// Initializes random pebble sprite, tint, scale, rotation, and launch velocity.
    /// </summary>
    /// <param name="initialVelocity">World-space launch velocity in units per second.</param>
    public void Launch(Vector2 initialVelocity)
    {
        CacheComponents();

        if (rockSprites != null && rockSprites.Length > 0 && spriteRenderer != null)
        {
            spriteRenderer.sprite = rockSprites[Random.Range(0, rockSprites.Length)];
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Random.value < blackChance ? Color.black : Color.white;
        }

        float uniformScale = Random.Range(scaleMin, scaleMax);
        initialScale = new Vector3(uniformScale, uniformScale, 1f);
        transform.localScale = initialScale;
        transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        elapsed = 0f;
        isActiveDebris = true;
        lastVelocity = initialVelocity;

        if (rb != null)
        {
            rb.linearVelocity = initialVelocity;
            float spinDir = Random.value < 0.5f ? -1f : 1f;
            rb.angularVelocity = Random.Range(spinSpeedMin, spinSpeedMax) * spinDir;
        }
    }

    private void FixedUpdate()
    {
        if (!isActiveDebris || rb == null) return;
        lastVelocity = rb.linearVelocity;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isActiveDebris || rb == null || collision.contactCount <= 0) return;
        if (lastVelocity.sqrMagnitude <= bounceSpeedThreshold * bounceSpeedThreshold) return;

        Vector2 normal = collision.GetContact(0).normal;
        Vector2 reflected = Vector2.Reflect(lastVelocity, normal) * bounceFactor;
        rb.linearVelocity = reflected;
        lastVelocity = reflected;
    }

    private void Update()
    {
        if (!isActiveDebris) return;

        elapsed += Time.deltaTime;
        if (elapsed < waitDuration) return;

        float shrinkElapsed = elapsed - waitDuration;
        if (shrinkDuration <= 0f || shrinkElapsed >= shrinkDuration)
        {
            ReturnToPoolOrDestroy();
            return;
        }

        float t = Mathf.Clamp01(shrinkElapsed / shrinkDuration);
        transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, t);
    }

    /// <summary>
    /// Resets lifecycle timers when retrieved from the object pool.
    /// </summary>
    public void OnSpawnFromPool()
    {
        CacheComponents();
        elapsed = 0f;
        isActiveDebris = true;
    }

    /// <summary>
    /// Clears physics velocities and restores scale when returned to the object pool.
    /// </summary>
    public void OnReturnToPool()
    {
        isActiveDebris = false;
        elapsed = 0f;
        lastVelocity = Vector2.zero;
        transform.localScale = Vector3.one;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }

    private void CacheComponents()
    {
        if (pooledObject == null) pooledObject = GetComponent<PooledObject>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void ReturnToPoolOrDestroy()
    {
        isActiveDebris = false;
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
