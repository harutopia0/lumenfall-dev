using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled horizontal bolt projectile fired by <see cref="Boss_LumenDouble"/> (Fireball T1 / Void T2).
/// </summary>
[RequireComponent(typeof(PooledObject), typeof(Collider2D), typeof(Rigidbody2D))]
public class LumenDouble_BoltProjectile : MonoBehaviour, IPoolable
{
    [SerializeField] private float speed = 22f;
    [SerializeField] private float damage = 1f;
    [SerializeField] private float maxLifetime = 2.5f;
    [SerializeField] private LayerMask whatIsTerrain;
    [SerializeField] private LayerMask whatIsPlayer;

    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer sr;
    private Vector3 initialLocalScale = Vector3.one;
    private float lifetimeTimer;
    private int moveDir = 1;
    private bool hasImpacted;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        sr = GetComponentInChildren<SpriteRenderer>();
        initialLocalScale = transform.localScale;

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
        if (col != null) col.isTrigger = true;

        if (whatIsTerrain == 0)
        {
            int g = LayerMask.NameToLayer("Ground");
            int gn = LayerMask.NameToLayer("Ground_NoSlide");
            if (g >= 0) whatIsTerrain |= 1 << g;
            if (gn >= 0) whatIsTerrain |= 1 << gn;
        }
        if (whatIsPlayer == 0)
        {
            int p = LayerMask.NameToLayer("Player");
            if (p >= 0) whatIsPlayer = 1 << p;
        }
    }

    public void Launch(int direction, float boltDamage, float boltSpeed = 22f)
    {
        moveDir = direction >= 0 ? 1 : -1;
        damage = Mathf.Max(1f, boltDamage);
        speed = boltSpeed > 0f ? boltSpeed : 22f;
        lifetimeTimer = maxLifetime;
        hasImpacted = false;

        // 002-ball & 012-ball-lv2 face RIGHT (+X) natively, matching LumenBolt_Projectile.Initialize
        if (sr != null) sr.flipX = false;
        transform.localScale = new Vector3(moveDir * Mathf.Abs(initialLocalScale.x), initialLocalScale.y, initialLocalScale.z);
        if (rb != null) rb.linearVelocity = new Vector2(moveDir * speed, 0f);
    }

    public void OnSpawnFromPool()
    {
        lifetimeTimer = maxLifetime;
        hasImpacted = false;
        transform.localScale = initialLocalScale;
        if (sr != null) sr.flipX = false;
        if (col != null) col.enabled = true;
    }

    public void OnReturnToPool()
    {
        hasImpacted = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    private void FixedUpdate()
    {
        if (hasImpacted) return;
        float r = col is CircleCollider2D cc ? cc.radius : 0.55f;
        Collider2D hit = Physics2D.OverlapCircle(transform.position, r, whatIsPlayer);
        if (hit != null)
        {
            HandleOverlap(hit);
        }
    }

    private void Update()
    {
        if (hasImpacted) return;
        lifetimeTimer -= Time.deltaTime;
        if (lifetimeTimer <= 0f)
        {
            DespawnSelf();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleOverlap(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandleOverlap(other);
    }

    private void HandleOverlap(Collider2D other)
    {
        if (hasImpacted || other == null) return;

        int layerBit = 1 << other.gameObject.layer;
        if ((whatIsPlayer & layerBit) != 0)
        {
            IDamageable dmg = other.GetComponent<IDamageable>() ?? other.GetComponentInParent<IDamageable>();
            if (dmg != null && !(dmg is Entity_Health h && h.IsDead))
            {
                dmg.TakeDamage(damage, transform);
            }
            DespawnSelf();
            return;
        }

        if (!other.isTrigger && (whatIsTerrain & layerBit) != 0)
        {
            DespawnSelf();
        }
    }

    private void DespawnSelf()
    {
        hasImpacted = true;
        if (PoolManager.HasInstance)
        {
            PoolManager.Instance.Despawn(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}
