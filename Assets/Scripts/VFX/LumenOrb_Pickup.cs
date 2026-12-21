using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled Lumen orb spawned by <see cref="LumenTotem"/> that bursts outward at 10..20 u/s,
/// decelerates, and homes smoothly into the player to grant Lumen.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class LumenOrb_Pickup : MonoBehaviour, IPoolable
{
    [SerializeField] private float flingDragDuration = 0.25f;
    [SerializeField] private float homingAccel = 45f;
    [SerializeField] private float maxHomingSpeed = 28f;
    [SerializeField] private float collectDistance = 0.6f;
    [SerializeField] private float maxLifetime = 3.5f;

    private PooledObject pooledObject;
    private Transform targetTransform;
    private Player_Lumen targetLumen;
    private Vector2 velocity;
    private int lumenAmount;
    private float elapsed;
    private bool activeOrb;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
    }

    /// <summary>
    /// Launches this orb outward and homes into <paramref name="targetPlayer"/>.
    /// </summary>
    public void Launch(Vector2 initialVelocity, int amount, Player targetPlayer)
    {
        velocity = initialVelocity;
        lumenAmount = Mathf.Max(0, amount);
        targetTransform = targetPlayer != null ? targetPlayer.transform : null;
        targetLumen = targetPlayer != null ? targetPlayer.lumen : null;
        elapsed = 0f;
        activeOrb = true;
    }

    private void Update()
    {
        if (!activeOrb) return;

        float dt = Time.deltaTime;
        elapsed += dt;
        if (elapsed >= maxLifetime)
        {
            GrantAndDespawn();
            return;
        }

        if (targetTransform == null)
        {
            Player found = FindAnyObjectByType<Player>(FindObjectsInactive.Exclude);
            if (found != null)
            {
                targetTransform = found.transform;
                targetLumen = found.lumen;
            }
        }

        if (elapsed < flingDragDuration)
        {
            velocity = Vector2.Lerp(velocity, Vector2.zero, dt * 6f);
            transform.position += (Vector3)(velocity * dt);
            return;
        }

        if (targetTransform != null)
        {
            Vector2 toTarget = (Vector2)targetTransform.position - (Vector2)transform.position;
            float dist = toTarget.magnitude;
            if (dist <= collectDistance)
            {
                GrantAndDespawn();
                return;
            }

            Vector2 dir = toTarget / Mathf.Max(0.0001f, dist);
            velocity += dir * (homingAccel * dt);
            if (velocity.magnitude > maxHomingSpeed)
            {
                velocity = velocity.normalized * maxHomingSpeed;
            }
            transform.position += (Vector3)(velocity * dt);
        }
    }

    private void GrantAndDespawn()
    {
        if (!activeOrb) return;
        activeOrb = false;

        if (lumenAmount > 0 && targetLumen != null)
        {
            targetLumen.GainLumen(lumenAmount);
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

    public void OnSpawnFromPool()
    {
        elapsed = 0f;
        activeOrb = false;
        velocity = Vector2.zero;
    }

    public void OnReturnToPool()
    {
        activeOrb = false;
        elapsed = 0f;
        velocity = Vector2.zero;
        targetTransform = null;
        targetLumen = null;
        lumenAmount = 0;
    }
}
