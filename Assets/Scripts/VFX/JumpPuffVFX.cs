using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Tilts the ground jump puff by horizontal velocity and hides it once the player stops ascending after a brief grace window.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class JumpPuffVFX : MonoBehaviour, IPoolable
{
    private const float FallCheckDelay = 0.1f;

    private Rigidbody2D playerRb;
    private AutoDestroyVFX autoDestroy;
    private PooledObject pooledObject;
    private float graceTimer;
    private bool trackingFall;

    private void Awake()
    {
        autoDestroy = GetComponent<AutoDestroyVFX>();
        pooledObject = GetComponent<PooledObject>();
    }

    /// <summary>
    /// Orients the jump puff based on horizontal velocity and begins apex-cutoff tracking.
    /// </summary>
    public void Init(Rigidbody2D rb)
    {
        playerRb = rb;
        graceTimer = FallCheckDelay;
        trackingFall = rb != null;

        float vx = rb != null ? rb.linearVelocity.x : 0f;
        float z = vx * -3f + 2.6f;
        transform.rotation = Quaternion.Euler(0f, 0f, z);
    }

    private void Update()
    {
        if (!trackingFall) return;

        if (graceTimer > 0f)
        {
            graceTimer -= Time.deltaTime;
            return;
        }

        if (playerRb == null || playerRb.linearVelocity.y <= 0f)
        {
            trackingFall = false;
            if (autoDestroy != null)
            {
                autoDestroy.DestroySelf();
            }
            else if (pooledObject != null)
            {
                pooledObject.ReturnToPool();
            }
        }
    }

    /// <inheritdoc/>
    public void OnSpawnFromPool()
    {
        graceTimer = FallCheckDelay;
        trackingFall = false;
        playerRb = null;
    }

    /// <inheritdoc/>
    public void OnReturnToPool()
    {
        trackingFall = false;
        playerRb = null;
    }
}

