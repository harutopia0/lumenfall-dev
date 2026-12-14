using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled Hollow Knight-style boss roar wave emitter (<c>Roar Wave Emitter</c>):
/// drives staggered concentric <c>roar_effect</c> rings, <c>lines</c> burst flicker,
/// and falling ceiling <c>RubbleFall</c> particles, then returns to <see cref="PoolManager"/>.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class RoarWaveEmitterVFX : MonoBehaviour, IPoolable
{
    [Header("Wave Visuals")]
    [SerializeField] private SpriteRenderer wave1;
    [SerializeField] private SpriteRenderer wave2;
    [SerializeField] private SpriteRenderer roarLines;
    [SerializeField] private ParticleSystem rubbleParticles;

    [Header("Timing & Scale")]
    [SerializeField] private float pulsePeriod = 0.45f;
    [SerializeField] private float startScale = 0.6f;
    [SerializeField] private float endScale = 10.5f;
    [SerializeField] private float startAlpha = 0.65f;

    private PooledObject pooledObject;
    private float activeDuration;
    private float elapsed;
    private bool isPlaying;
    private bool linesFlipPending;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
    }

    public void OnSpawnFromPool()
    {
        ResetVisuals();
        Play(1.0f);
    }

    public void OnReturnToPool()
    {
        isPlaying = false;
        ResetVisuals();
    }

    /// <summary>
    /// Starts the concentric roar rings, line burst, and falling rubble for <paramref name="duration"/> seconds.
    /// </summary>
    public void Play(float duration)
    {
        activeDuration = Mathf.Max(0.2f, duration);
        elapsed = 0f;
        isPlaying = true;
        linesFlipPending = false;

        if (rubbleParticles != null)
        {
            rubbleParticles.Clear();
            rubbleParticles.Play();
        }
    }

    private void Update()
    {
        if (!isPlaying) return;

        elapsed += Time.deltaTime;
        float period = Mathf.Max(0.15f, pulsePeriod);

        bool stillEmitting = elapsed <= activeDuration;
        if (!stillEmitting && rubbleParticles != null && rubbleParticles.isEmitting)
        {
            rubbleParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        UpdateWave(wave1, elapsed, period, stillEmitting);
        UpdateWave(wave2, elapsed - period * 0.5f, period, stillEmitting);
        UpdateLines(stillEmitting);

        if (elapsed >= activeDuration + period)
        {
            ReturnToPool();
        }
    }

    private void UpdateWave(SpriteRenderer sr, float t, float period, bool canStartNewCycle)
    {
        if (sr == null) return;
        if (t < 0f)
        {
            sr.enabled = false;
            return;
        }

        float cycle = Mathf.Floor(t / period);
        float cycleStart = cycle * period;
        if (!canStartNewCycle && cycleStart > activeDuration)
        {
            sr.enabled = false;
            return;
        }

        float u = Mathf.Clamp01((t - cycleStart) / period);
        sr.enabled = true;
        float scale = Mathf.Lerp(startScale, endScale, u);
        sr.transform.localScale = new Vector3(scale, scale, 1f);
        Color c = sr.color;
        c.a = Mathf.Lerp(startAlpha, 0f, u * u);
        sr.color = c;
    }

    private void UpdateLines(bool active)
    {
        if (roarLines == null) return;
        roarLines.enabled = active;
        if (!active) return;

        linesFlipPending = !linesFlipPending;
        if (linesFlipPending)
        {
            roarLines.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }
        float s = Random.Range(1.8f, 2.6f);
        roarLines.transform.localScale = new Vector3(s, s, 1f);
    }

    private void ResetVisuals()
    {
        if (wave1 != null)
        {
            wave1.enabled = false;
            wave1.transform.localScale = Vector3.one * startScale;
        }
        if (wave2 != null)
        {
            wave2.enabled = false;
            wave2.transform.localScale = Vector3.one * startScale;
        }
        if (roarLines != null)
        {
            roarLines.enabled = false;
            roarLines.transform.localRotation = Quaternion.identity;
        }
        if (rubbleParticles != null)
        {
            rubbleParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void ReturnToPool()
    {
        isPlaying = false;
        if (pooledObject == null) pooledObject = GetComponent<PooledObject>();

        if (pooledObject != null && PoolManager.HasInstance)
        {
            pooledObject.ReturnToPool();
        }
        else if (PoolManager.HasInstance)
        {
            PoolManager.Instance.Despawn(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
