using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled physical death-head prop matching <c>export_alt</c> <c>Corpse Head.prefab</c>.
/// Launches upward with spin, swaps to <c>020-death-head-cracked</c> and spawns 3 skull chips on first terrain hit.
/// </summary>
[RequireComponent(typeof(PooledObject), typeof(Rigidbody2D), typeof(PolygonCollider2D))]
public class HeroDeathHeadVFX : MonoBehaviour, IPoolable
{
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite crackedSprite;
    [SerializeField] private GameObject chip1Prefab;
    [SerializeField] private GameObject chip2Prefab;
    [SerializeField] private float defaultLifetime = 8f;
    [SerializeField] private float gravityScale = 1.5f;
    [SerializeField] private float launchSpeed = 15f;
    [SerializeField] private float baseLinearDamping = 0.12f;
    [SerializeField] private float baseAngularDamping = 0.5f;
    [SerializeField] private float postImpactLinearDamping = 1.6f;
    [SerializeField] private float postImpactAngularDamping = 3.2f;
    [SerializeField] private float settleSpeedThreshold = 0.35f;

    private PooledObject pooledObject;
    private Rigidbody2D rb;
    private Collider2D headCollider;
    private SpriteRenderer sr;
    private float despawnTimer;
    private float settleTimer;
    private bool launched;
    private bool hasChipped;
    private bool hasSettled;

    public bool HasChipped => hasChipped;
    public bool HasSettled => hasSettled;
    public Sprite CurrentSprite => sr != null ? sr.sprite : null;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
        rb = GetComponent<Rigidbody2D>();
        headCollider = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();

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
    /// Launches the death head matching <c>export_alt</c> <c>Head Left</c> / <c>Head Right</c>.
    /// </summary>
    public void Launch(int facingDir, float lifetimeOverride = -1f)
    {
        hasChipped = false;
        hasSettled = false;
        settleTimer = 0f;
        if (sr != null && normalSprite != null)
        {
            sr.sprite = normalSprite;
        }

        bool facingRight = facingDir >= 0;
        float initialZ = facingRight ? -15f : 20f;
        float angleDeg = facingRight ? 100f : 80f;
        float torque = facingRight ? 20f : -20f;

        transform.rotation = Quaternion.Euler(0f, 0f, initialZ);

        float rad = angleDeg * Mathf.Deg2Rad;
        if (rb != null)
        {
            rb.simulated = true;
            rb.gravityScale = gravityScale;
            rb.linearDamping = baseLinearDamping;
            rb.angularDamping = baseAngularDamping;
            rb.linearVelocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * launchSpeed;
            rb.angularVelocity = torque * 18f;
        }

        despawnTimer = lifetimeOverride > 0f ? lifetimeOverride : defaultLifetime;
        launched = true;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!launched || hasChipped) return;
        hasChipped = true;

        if (rb != null)
        {
            rb.linearDamping = postImpactLinearDamping;
            rb.angularDamping = postImpactAngularDamping;
        }

        if (sr != null && crackedSprite != null)
        {
            sr.sprite = crackedSprite;
        }

        SpawnChip(chip1Prefab, 1);
        SpawnChip(chip2Prefab, 2);
    }

    private void FixedUpdate()
    {
        if (!launched || !hasChipped || hasSettled || rb == null) return;

        if (rb.linearVelocity.sqrMagnitude <= settleSpeedThreshold * settleSpeedThreshold
            && Mathf.Abs(rb.angularVelocity) <= 25f)
        {
            settleTimer += Time.fixedDeltaTime;
            if (settleTimer >= 0.15f)
            {
                hasSettled = true;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
        }
        else
        {
            settleTimer = 0f;
        }
    }

    private void SpawnChip(GameObject prefab, int count)
    {
        if (prefab == null || count <= 0) return;
        Vector3 pos = new Vector3(transform.position.x, transform.position.y, transform.position.z - 0.002f);
        for (int i = 0; i < count; i++)
        {
            GameObject obj = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(prefab, pos, Quaternion.identity)
                : Instantiate(prefab, pos, Quaternion.identity);
            if (obj != null)
            {
                obj.GetComponent<HeroDeathChipVFX>()?.Launch(Random.Range(20f, 160f), Random.Range(10f, 20f));
            }
        }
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
        hasChipped = false;
        hasSettled = false;
        settleTimer = 0f;
        despawnTimer = defaultLifetime;
        transform.rotation = Quaternion.identity;
        if (sr != null && normalSprite != null)
        {
            sr.sprite = normalSprite;
        }
        if (rb != null)
        {
            rb.simulated = true;
            rb.linearDamping = baseLinearDamping;
            rb.angularDamping = baseAngularDamping;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }

    /// <inheritdoc/>
    public void OnReturnToPool()
    {
        launched = false;
        hasChipped = false;
        hasSettled = false;
        settleTimer = 0f;
        despawnTimer = 0f;
        transform.rotation = Quaternion.identity;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }
}
