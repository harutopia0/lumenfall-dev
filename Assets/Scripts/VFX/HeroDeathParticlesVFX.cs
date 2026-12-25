using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Coordinates the 4 pooled <c>export_alt</c> Hero Death particle emitters:
/// <c>Particle Wave</c>, <c>Shade Particles</c>, <c>Ash L</c>, and <c>Ash R</c>.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class HeroDeathParticlesVFX : MonoBehaviour, IPoolable
{
    [SerializeField] private ParticleSystem particleWave;
    [SerializeField] private ParticleSystem shadeParticles;
    [SerializeField] private ParticleSystem ashLeft;
    [SerializeField] private ParticleSystem ashRight;

    private PooledObject pooledObject;
    private float despawnTimer;
    private bool activeSequence;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
    }

    public void BeginDeathSequence(float totalLifetime = 3.5f)
    {
        StopAndClearAll();
        despawnTimer = totalLifetime;
        activeSequence = true;

        if (particleWave != null) particleWave.Play(true);
        if (shadeParticles != null) shadeParticles.Play(true);
    }

    public void StartAshSpew()
    {
        if (ashLeft != null) ashLeft.Play(true);
        if (ashRight != null) ashRight.Play(true);
    }

    public void StopAshSpew()
    {
        if (ashLeft != null && ashLeft.isPlaying)
        {
            ashLeft.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        if (ashRight != null && ashRight.isPlaying)
        {
            ashRight.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void Update()
    {
        if (!activeSequence) return;

        despawnTimer -= Time.deltaTime;
        if (despawnTimer <= 0f)
        {
            activeSequence = false;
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

    private void StopAndClearAll()
    {
        if (particleWave != null) particleWave.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (shadeParticles != null) shadeParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (ashLeft != null) ashLeft.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (ashRight != null) ashRight.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void OnSpawnFromPool()
    {
        activeSequence = false;
        despawnTimer = 3.5f;
        StopAndClearAll();
    }

    public void OnReturnToPool()
    {
        activeSequence = false;
        despawnTimer = 0f;
        StopAndClearAll();
    }
}
