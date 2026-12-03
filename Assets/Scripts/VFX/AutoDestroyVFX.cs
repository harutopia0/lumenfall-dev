using UnityEngine;
using Lumenfall.Core;

[RequireComponent(typeof(PooledObject))]
public class AutoDestroyVFX : MonoBehaviour, IPoolable
{
    [Tooltip("Optional auto-despawn duration in seconds for particle-only VFX (0 waits for Animation Event).")]
    [SerializeField] private float autoDespawnAfterSeconds = 0f;

    private PooledObject pooledObject;
    private Animator anim;
    private ParticleSystem[] particles;
    private float lifeTimer;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
        anim = GetComponent<Animator>();
        particles = GetComponentsInChildren<ParticleSystem>(true);
    }

    private void Start()
    {
        if (autoDespawnAfterSeconds > 0f && lifeTimer <= 0f)
        {
            lifeTimer = autoDespawnAfterSeconds;
        }
    }

    private void Update()
    {
        if (autoDespawnAfterSeconds <= 0f || lifeTimer <= 0f) return;

        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            DestroySelf();
        }
    }

    /// <summary>
    /// Returns this VFX object to the active object pool or destroys it.
    /// </summary>
    public void DestroySelf()
    {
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

    /// <summary>
    /// Resets auto-despawn timer, animator state, and child particle emitters upon pool spawn.
    /// </summary>
    public void OnSpawnFromPool()
    {
        lifeTimer = autoDespawnAfterSeconds;

        if (anim != null)
        {
            anim.Rebind();
            anim.Update(0f);
        }

        if (particles != null)
        {
            foreach (ParticleSystem ps in particles)
            {
                if (ps == null) continue;
                ps.Clear(true);
                ps.Play(true);
            }
        }
    }

    /// <summary>
    /// Clears running particle emitters cleanly upon returning to pool.
    /// </summary>
    public void OnReturnToPool()
    {
        lifeTimer = 0f;

        if (particles != null)
        {
            foreach (ParticleSystem ps in particles)
            {
                if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
