using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled light-orb VFX ported from export_alt <c>SpellGetOrb</c>.
/// Bursts outward around the pickup/player, floats briefly, then accelerates with a glowing trail
/// directly into the player's center and returns to <see cref="PoolManager"/>.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class SpellGetOrbVFX : MonoBehaviour, IPoolable
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private TrailRenderer trailRenderer;
    [SerializeField] private ParticleSystem burstParticles;
    [SerializeField] private float accelStart = 0.8f;
    [SerializeField] private float accelMultiplier = 12f;
    [SerializeField] private float floatDrag = 3.6f;

    private PooledObject pooledObject;
    private Transform targetTransform;
    private Vector3 zoomStartPosition;
    private Vector2 velocity;
    private SoundCue arriveCue;
    private bool playArriveCue;
    private float floatTimer;
    private float floatDuration;
    private float lerpTimer;
    private float currentAccel;
    private float despawnDelayTimer;
    private int phase; // 0 = burst/float, 1 = zoom to player, 2 = arrived burst wait

    private static float lastArriveAudioTime = -10f;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (trailRenderer == null) trailRenderer = GetComponentInChildren<TrailRenderer>(true);
        if (burstParticles == null) burstParticles = GetComponentInChildren<ParticleSystem>(true);
    }

    /// <summary>
    /// Launches this orb outward and targets <paramref name="target"/> after <paramref name="floatTime"/> seconds.
    /// </summary>
    public void Configure(
        Transform target,
        Color tintColor,
        float floatTime,
        SoundCue onArriveCue = default,
        bool allowAudio = true)
    {
        targetTransform = target;
        floatDuration = Mathf.Max(0.12f, floatTime);
        floatTimer = 0f;
        lerpTimer = 0f;
        currentAccel = accelStart;
        despawnDelayTimer = 0f;
        phase = 0;

        arriveCue = onArriveCue;
        playArriveCue = allowAudio;

        float scale = Random.Range(0.28f, 0.62f);
        transform.localScale = new Vector3(scale, scale, 1f);

        float speed = Random.Range(4f, 14f);
        float angleRad = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        velocity = new Vector2(Mathf.Cos(angleRad) * 1.25f, Mathf.Sin(angleRad)) * speed;

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            spriteRenderer.color = tintColor;
        }

        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = false;
            trailRenderer.startColor = tintColor;
            Color endCol = tintColor;
            endCol.a = 0f;
            trailRenderer.endColor = endCol;
            trailRenderer.startWidth = scale * 0.65f;
        }

        if (burstParticles != null)
        {
            var main = burstParticles.main;
            main.startColor = tintColor;
            burstParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (phase == 0)
        {
            floatTimer += dt;
            velocity = Vector2.Lerp(velocity, Vector2.zero, dt * floatDrag);
            transform.position += (Vector3)(velocity * dt);

            if (floatTimer >= floatDuration)
            {
                phase = 1;
                zoomStartPosition = transform.position;
                if (trailRenderer != null)
                {
                    trailRenderer.Clear();
                    trailRenderer.emitting = true;
                }
            }
        }
        else if (phase == 1)
        {
            Vector3 targetPos = targetTransform != null
                ? targetTransform.position + new Vector3(0f, 0.1f, 0f)
                : zoomStartPosition;

            lerpTimer += dt * currentAccel;
            currentAccel += dt * accelMultiplier;
            transform.position = Vector3.Lerp(zoomStartPosition, targetPos, Mathf.Clamp01(lerpTimer));

            if (lerpTimer >= 1f)
            {
                OnArrived();
            }
        }
        else if (phase == 2)
        {
            despawnDelayTimer -= dt;
            if (despawnDelayTimer <= 0f)
            {
                ReturnToPoolOrDestroy();
            }
        }
    }

    private void OnArrived()
    {
        phase = 2;
        despawnDelayTimer = 0.18f;

        if (spriteRenderer != null) spriteRenderer.enabled = false;
        if (trailRenderer != null) trailRenderer.emitting = false;

        if (burstParticles != null)
        {
            burstParticles.Play();
        }

        if (playArriveCue && arriveCue.IsValid && AudioManager.HasInstance && Time.unscaledTime - lastArriveAudioTime >= 0.07f)
        {
            lastArriveAudioTime = Time.unscaledTime;
            AudioManager.Instance.PlayAtPosition(arriveCue, transform.position);
        }
    }

    private void ReturnToPoolOrDestroy()
    {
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
        phase = 0;
        floatTimer = 0f;
        lerpTimer = 0f;
        currentAccel = accelStart;
        velocity = Vector2.zero;
        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = false;
        }
    }

    public void OnReturnToPool()
    {
        phase = 0;
        targetTransform = null;
        velocity = Vector2.zero;
        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = false;
        }
        if (burstParticles != null)
        {
            burstParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
