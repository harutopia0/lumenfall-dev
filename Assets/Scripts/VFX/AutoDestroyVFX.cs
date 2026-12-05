using UnityEngine;
using UnityEngine.Rendering.Universal;
using Lumenfall.Core;

[RequireComponent(typeof(PooledObject))]
public class AutoDestroyVFX : MonoBehaviour, IPoolable
{
    [Tooltip("Optional auto-despawn duration in seconds for particle-only VFX (0 waits for Animation Event).")]
    [SerializeField] private float autoDespawnAfterSeconds = 0f;

    [Header("Optional Light2D Flash")]
    [SerializeField] private Light2D flashLight;
    [Tooltip("Duration in seconds for flashLight to fade out on spawn (0 disables flash fade).")]
    [SerializeField] private float lightFlashDuration = 0f;

    private PooledObject pooledObject;
    private Animator[] animators;
    private ParticleSystem[] particles;
    private float lifeTimer;
    private float lightPeakIntensity;
    private float lightElapsed;
    private bool lightInitialized;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
        animators = GetComponentsInChildren<Animator>(true);
        particles = GetComponentsInChildren<ParticleSystem>(true);

        if (lightFlashDuration > 0f && flashLight == null)
        {
            flashLight = GetComponentInChildren<Light2D>(true);
        }

        if (flashLight != null)
        {
            lightPeakIntensity = flashLight.intensity;
        }
    }

    private void Start()
    {
        if (autoDespawnAfterSeconds > 0f && lifeTimer <= 0f)
        {
            lifeTimer = autoDespawnAfterSeconds;
        }

        if (lightFlashDuration > 0f && !lightInitialized)
        {
            ResetFlashLight(true);
        }
    }

    private void Update()
    {
        UpdateFlashLight();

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
        ResetFlashLight(true);

        if (animators != null)
        {
            foreach (Animator a in animators)
            {
                AnimatorResetUtility.TryRebindAndEvaluate(a);
            }
        }

        if (particles != null)
        {
            foreach (ParticleSystem ps in particles)
            {
                AnimatorResetUtility.TryResetAndPlay(ps);
            }
        }
    }

    /// <summary>
    /// Clears running particle emitters cleanly upon returning to pool.
    /// </summary>
    public void OnReturnToPool()
    {
        lifeTimer = 0f;
        ResetFlashLight(false);

        if (particles != null)
        {
            foreach (ParticleSystem ps in particles)
            {
                if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }

    private void ResetFlashLight(bool active)
    {
        if (flashLight == null || lightFlashDuration <= 0f) return;

        lightInitialized = true;
        if (active)
        {
            lightElapsed = 0f;
            flashLight.intensity = lightPeakIntensity;
            flashLight.enabled = lightPeakIntensity > 0f;
        }
        else
        {
            lightElapsed = lightFlashDuration;
            flashLight.intensity = 0f;
            flashLight.enabled = false;
        }
    }

    private void UpdateFlashLight()
    {
        if (flashLight == null || lightFlashDuration <= 0f || !flashLight.enabled) return;

        lightElapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(lightElapsed / lightFlashDuration);
        float falloff = Mathf.Pow(1f - progress, 1.3f);
        flashLight.intensity = lightPeakIntensity * falloff;

        if (progress >= 1f)
        {
            flashLight.intensity = 0f;
            flashLight.enabled = false;
        }
    }
}
