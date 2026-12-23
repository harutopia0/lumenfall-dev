using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Lumenfall.Core;

/// <summary>
/// Pooled horizontal spell projectile used by both Lumen Bolt (Lv1) and Eclipse Lance (Lv2).
/// Supports wall-stopping (Lv1) or wall-piercing + smooth shrink-out (Lv2), hitting each target once per cast.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class LumenBolt_Projectile : MonoBehaviour, IPoolable
{
    [Header("Movement")]
    [SerializeField] private float speed = 40f;
    [SerializeField] private float lifetime = 0.45f;
    [SerializeField] private bool pierceWalls = false;
    [SerializeField] private bool shrinkOnExpire = false;
    [SerializeField] private float shrinkDuration = 0.12f;
    [SerializeField] private Vector2 shrinkTargetScale = new Vector2(0.75f, 0.25f);

    [Header("Damage & Collision")]
    [SerializeField] private float damage = 15f;
    [SerializeField] private Player_Abilities.SpellTier spellTier = Player_Abilities.SpellTier.Base;
    [SerializeField] private LayerMask whatIsGround;
    [SerializeField] private LayerMask whatIsTarget;
    [SerializeField] private LayerMask whatIsBreakable = 1 << 12;

    [Header("Impact VFX Prefabs")]
    [SerializeField] private GameObject hitImpactPrefab;
    [SerializeField] private GameObject wallImpactPrefab;
    [SerializeField] private GameObject expireImpactPrefab;

    [Header("Audio Cues")]
    [SerializeField] private SoundCue hitSoundCue;
    [SerializeField] private SoundCue wallImpactSoundCue;

    private Rigidbody2D rb;
    private Collider2D projCollider;
    private PooledObject pooledObject;
    private Vector3 initialLocalScale = Vector3.one;
    private int direction = 1;
    private float lifetimeTimer;
    private float shrinkTimer;
    private bool isShrinking;
    private bool isDestroyed;

    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
    private readonly HashSet<IBreakable> hitBreakables = new HashSet<IBreakable>();

    public float Speed => speed;
    public float Lifetime => lifetime;
    public float Damage => damage;
    public bool PierceWalls => pierceWalls;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        projCollider = GetComponent<Collider2D>();
        pooledObject = GetComponent<PooledObject>();
        initialLocalScale = transform.localScale;
    }

    public void Initialize(int shootDirection)
    {
        direction = shootDirection != 0 ? (int)Mathf.Sign(shootDirection) : 1;
        transform.localScale = new Vector3(
            direction * Mathf.Abs(initialLocalScale.x),
            initialLocalScale.y,
            initialLocalScale.z);

        if (projCollider != null)
        {
            projCollider.enabled = true;
        }

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(direction * speed, 0f);
        }

        lifetimeTimer = lifetime;
        shrinkTimer = 0f;
        isShrinking = false;
        isDestroyed = false;
        hitTargets.Clear();
        hitBreakables.Clear();
    }

    private void Update()
    {
        if (isDestroyed) return;

        if (isShrinking)
        {
            shrinkTimer -= Time.deltaTime;
            float progress = shrinkDuration > 0f ? Mathf.Clamp01(1f - (shrinkTimer / shrinkDuration)) : 1f;
            float sx = Mathf.Lerp(1f, shrinkTargetScale.x, progress);
            float sy = Mathf.Lerp(1f, shrinkTargetScale.y, progress);
            transform.localScale = new Vector3(
                direction * Mathf.Abs(initialLocalScale.x) * sx,
                initialLocalScale.y * sy,
                initialLocalScale.z);

            if (shrinkTimer <= 0f)
            {
                ReturnToPoolImmediate();
            }
            return;
        }

        lifetimeTimer -= Time.deltaTime;
        if (lifetimeTimer <= 0f)
        {
            if (shrinkOnExpire)
            {
                BeginShrinkExpire();
            }
            else
            {
                Despawn(expireImpactPrefab);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision) => HandleCollision(collision);
    private void OnTriggerStay2D(Collider2D collision) => HandleCollision(collision);

    private void HandleCollision(Collider2D collision)
    {
        if (isDestroyed || isShrinking) return;

        if (whatIsBreakable != 0 && ((1 << collision.gameObject.layer) & whatIsBreakable) != 0)
        {
            IBreakable breakable = collision.GetComponentInParent<IBreakable>();
            if (breakable != null && hitBreakables.Add(breakable))
            {
                breakable.TryHit(new BreakHitInfo(
                    BreakAttackSource.LumenBolt,
                    spellTier,
                    damage,
                    collision.ClosestPoint(transform.position),
                    new Vector2(direction, 0f),
                    gameObject));
            }
        }

        if (!pierceWalls && ((1 << collision.gameObject.layer) & whatIsGround) != 0)
        {
            if (wallImpactSoundCue.IsValid && AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayAtPosition(wallImpactSoundCue, transform.position);
            }
            Despawn(wallImpactPrefab);
            return;
        }

        if (((1 << collision.gameObject.layer) & whatIsTarget) != 0)
        {
            IDamageable damageable = collision.GetComponent<IDamageable>();
            if (damageable == null || (damageable is Entity_Health health && health.IsDead)) return;
            if (!hitTargets.Add(damageable)) return;

            if (damageable is Enemy_Health enemyHealth)
            {
                enemyHealth.TakeDamage(damage, transform, ignoreEvasion: true);
            }
            else
            {
                damageable.TakeDamage(damage, transform);
            }

            if (hitSoundCue.IsValid && AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayAtPosition(hitSoundCue, collision.bounds.center);
            }

            if (hitImpactPrefab != null)
            {
                SpawnImpactVfx(hitImpactPrefab, collision.bounds.center);
            }
        }
    }

    private void BeginShrinkExpire()
    {
        isShrinking = true;
        shrinkTimer = Mathf.Max(0.01f, shrinkDuration);
        if (projCollider != null)
        {
            projCollider.enabled = false;
        }
    }

    private void Despawn(GameObject vfxPrefab)
    {
        if (isDestroyed) return;
        isDestroyed = true;

        if (vfxPrefab != null)
        {
            SpawnImpactVfx(vfxPrefab, transform.position);
        }

        ReturnToPoolImmediate();
    }

    private void ReturnToPoolImmediate()
    {
        isDestroyed = true;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        if (pooledObject == null)
        {
            pooledObject = GetComponent<PooledObject>();
        }

        if (pooledObject != null && PoolManager.HasInstance)
        {
            pooledObject.ReturnToPool();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private static void SpawnImpactVfx(GameObject prefab, Vector3 position)
    {
        if (prefab == null) return;
        if (PoolManager.HasInstance)
        {
            PoolManager.Instance.Spawn(prefab, position, Quaternion.identity);
        }
        else
        {
            Instantiate(prefab, position, Quaternion.identity);
        }
    }

    public void OnSpawnFromPool()
    {
        isDestroyed = false;
        isShrinking = false;
        shrinkTimer = 0f;
        transform.localScale = initialLocalScale;
        if (projCollider != null)
        {
            projCollider.enabled = true;
        }
        hitTargets.Clear();
        hitBreakables.Clear();
    }

    public void OnReturnToPool()
    {
        isShrinking = false;
        transform.localScale = initialLocalScale;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
        if (projCollider != null)
        {
            projCollider.enabled = true;
        }
        hitTargets.Clear();
        hitBreakables.Clear();
    }
}
