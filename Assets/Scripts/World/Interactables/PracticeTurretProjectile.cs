using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled training projectile fired by <see cref="PracticeTurret"/> (Trefoil Sanctum 18).
/// Passes harmlessly through the player during <c>Umbral Veil</c> shadow dashes;
/// otherwise applies either configured damage or a gentle non-lethal repel.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class PracticeTurretProjectile : MonoBehaviour, IPoolable
{
    [SerializeField] private float repelSpeed = 7f;
    [SerializeField] private float repelDuration = 0.12f;

    private PooledObject pooledObject;
    private Vector2 velocity;
    private float maxDistance = 30f;
    private float distanceTraveled;
    private float maxLifetime = 5f;
    private float elapsed;
    private int damage;
    private bool activeProjectile;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
    }

    /// <summary>
    /// Initializes velocity, travel distance cap, and training/hazard damage.
    /// </summary>
    public void Launch(Vector2 dir, float speed, float rangeLimit, int hitDamage = 0)
    {
        Vector2 normalized = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
        velocity = normalized * speed;
        maxDistance = Mathf.Max(0.5f, rangeLimit);
        damage = Mathf.Max(0, hitDamage);
        distanceTraveled = 0f;
        elapsed = 0f;
        activeProjectile = true;
    }

    private void Update()
    {
        if (!activeProjectile) return;

        float dt = Time.deltaTime;
        elapsed += dt;
        Vector3 step = (Vector3)(velocity * dt);
        transform.position += step;
        distanceTraveled += step.magnitude;

        if (elapsed >= maxLifetime || distanceTraveled >= maxDistance)
        {
            ReturnToPool();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!activeProjectile) return;

        Player p = other.GetComponent<Player>() ?? other.GetComponentInParent<Player>();
        if (p != null)
        {
            if (p.IsUmbralVeilDashing)
            {
                return;
            }

            if (damage > 0 && p.health != null && !p.health.IsInvincible)
            {
                p.health.TakeDamage(damage, transform);
            }
            else if (damage == 0)
            {
                float pushDir = p.transform.position.x < transform.position.x ? -1f : 1f;
                p.ReceiveKnockback(new Vector2(pushDir * repelSpeed, 1.5f), repelDuration);
            }

            ReturnToPool();
            return;
        }

        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer >= 0 && other.gameObject.layer == groundLayer && !other.isTrigger)
        {
            ReturnToPool();
        }
    }

    private void ReturnToPool()
    {
        if (!activeProjectile) return;
        activeProjectile = false;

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

    public void OnSpawnFromPool()
    {
        activeProjectile = false;
        distanceTraveled = 0f;
        elapsed = 0f;
        velocity = Vector2.zero;
    }

    public void OnReturnToPool()
    {
        activeProjectile = false;
        velocity = Vector2.zero;
    }
}
