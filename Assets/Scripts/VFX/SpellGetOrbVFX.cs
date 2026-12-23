using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled orb VFX matching export_alt <c>SpellGetOrb.cs</c> and <c>Ruins1_24</c>
/// (<c>Spell Get Orb New</c> / <c>Spell Get Orb Black</c>):
/// bursts outward with <c>Rigidbody2D</c> damping 1.5, hovers for <c>2.5..4.5s</c>,
/// enables <c>Trail</c> while accelerating into <c>(hero.x, hero.y - 0.5)</c>,
/// and triggers <c>Orb Get</c> burst on arrival.
/// </summary>
[RequireComponent(typeof(PooledObject))]
[RequireComponent(typeof(Rigidbody2D))]
public class SpellGetOrbVFX : MonoBehaviour, IPoolable
{
    [Header("Renderers & Children (export_alt SpellGetOrb)")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Rigidbody2D rb2d;
    [SerializeField] private GameObject trailObject;
    [SerializeField] private TrailRenderer trailRenderer;
    [SerializeField] private GameObject orbGetObject;
    [SerializeField] private ParticleSystem orbGetParticles;
    [SerializeField] private ParticleSystem ptIdle;
    [SerializeField] private ParticleSystem ptZoom;

    [Header("Mode Visuals")]
    [SerializeField] private Sprite lightOrbSprite;
    [SerializeField] private Sprite voidOrbSprite;
    [SerializeField] private Material lightSpriteMaterial;
    [SerializeField] private Material voidSpriteMaterial;
    [SerializeField] private Material lightTrailMaterial;
    [SerializeField] private Material voidTrailMaterial;

    [Header("Motion (export_alt SpellGetOrb)")]
    [SerializeField] private float accelStart = 0.5f;
    [SerializeField] private float accelMultiplier = 12f;

    private PooledObject pooledObject;
    private Transform targetTransform;
    private Vector3 zoomStartPosition;
    private Vector3 zoomTargetPosition;
    private float baseScale = 0.5f;
    private SoundCue arriveCue;
    private bool playArriveCue;
    private float idleTimer;
    private float idleDuration;
    private float lerpTimer;
    private float currentAccel;
    private float despawnDelayTimer;
    private int phase; // 0 = burst/hover, 1 = zoom to hero, 2 = arrival burst

    private static float lastArriveAudioTime = -10f;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
        if (rb2d == null) rb2d = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (trailRenderer == null && trailObject != null) trailRenderer = trailObject.GetComponent<TrailRenderer>();
        if (orbGetParticles == null && orbGetObject != null) orbGetParticles = orbGetObject.GetComponent<ParticleSystem>();
    }

    /// <summary>
    /// Launches the orb outward with export_alt <c>SpellGetOrb</c> velocity &amp; damping before zooming into target.
    /// </summary>
    public void Configure(
        Transform target,
        Color tintColor,
        float floatTime,
        bool isVoidUpgrade = false,
        SoundCue onArriveCue = default,
        bool allowAudio = true)
    {
        targetTransform = target;
        idleDuration = Mathf.Max(0.15f, floatTime);
        idleTimer = 0f;
        lerpTimer = 0f;
        currentAccel = accelStart;
        despawnDelayTimer = 0f;
        phase = 0;

        arriveCue = onArriveCue;
        playArriveCue = allowAudio;

        baseScale = Random.Range(0.3f, 0.7f);
        transform.localScale = new Vector3(baseScale, baseScale, 1f);
        transform.localEulerAngles = Vector3.zero;

        float speed = Random.Range(3f, 20f);
        float angleRad = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        Vector2 launchVel = new Vector2(Mathf.Cos(angleRad) * 1.25f, Mathf.Sin(angleRad)) * speed;

        if (rb2d != null)
        {
            rb2d.gravityScale = 0f;
            rb2d.linearDamping = 1.5f;
            rb2d.linearVelocity = launchVel;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            spriteRenderer.color = Color.white;
            if (isVoidUpgrade && voidOrbSprite != null)
            {
                spriteRenderer.sprite = voidOrbSprite;
                if (voidSpriteMaterial != null) spriteRenderer.sharedMaterial = voidSpriteMaterial;
            }
            else
            {
                if (lightOrbSprite != null) spriteRenderer.sprite = lightOrbSprite;
                if (lightSpriteMaterial != null) spriteRenderer.sharedMaterial = lightSpriteMaterial;
            }
        }

        if (trailObject != null) trailObject.SetActive(false);
        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = false;
            trailRenderer.startWidth = baseScale;
            if (isVoidUpgrade && voidTrailMaterial != null)
            {
                trailRenderer.sharedMaterial = voidTrailMaterial;
            }
            else if (lightTrailMaterial != null)
            {
                trailRenderer.sharedMaterial = lightTrailMaterial;
            }
        }

        if (orbGetObject != null) orbGetObject.SetActive(false);
        if (orbGetParticles != null)
        {
            orbGetParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // export_alt Ruins1_24 parity: Pt Idle and Pt Zoom remain inactive on Spell Get Orb New
        if (ptIdle != null) ptIdle.gameObject.SetActive(false);
        if (ptZoom != null) ptZoom.gameObject.SetActive(false);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (phase == 0)
        {
            idleTimer += dt;
            if (idleTimer >= idleDuration)
            {
                phase = 1;
                if (rb2d != null) rb2d.linearVelocity = Vector2.zero;
                zoomStartPosition = transform.position;
                zoomTargetPosition = targetTransform != null
                    ? new Vector3(targetTransform.position.x, targetTransform.position.y - 0.5f, targetTransform.position.z)
                    : zoomStartPosition;

                if (trailObject != null) trailObject.SetActive(true);
                if (trailRenderer != null)
                {
                    trailRenderer.Clear();
                    trailRenderer.emitting = true;
                    trailRenderer.startWidth = baseScale;
                }
            }
        }
        else if (phase == 1)
        {
            if (trailRenderer != null) trailRenderer.startWidth = baseScale;

            transform.position = Vector3.Lerp(zoomStartPosition, zoomTargetPosition, Mathf.Clamp01(lerpTimer));
            lerpTimer += dt * currentAccel;
            currentAccel += dt * accelMultiplier;

            if (lerpTimer >= 1f)
            {
                Collect();
            }
        }
        else if (phase == 2)
        {
            despawnDelayTimer -= dt;
            if (despawnDelayTimer <= 0f)
            {
                ReturnToPool();
            }
        }
    }

    private void Collect()
    {
        phase = 2;
        despawnDelayTimer = 0.30f;

        if (rb2d != null) rb2d.linearVelocity = Vector2.zero;
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        if (trailRenderer != null) trailRenderer.emitting = false;
        if (trailObject != null) trailObject.SetActive(false);

        if (orbGetObject != null) orbGetObject.SetActive(true);
        if (orbGetParticles != null)
        {
            orbGetParticles.Clear(true);
            orbGetParticles.Play(true);
        }

        if (playArriveCue && arriveCue.IsValid && AudioManager.HasInstance && Time.unscaledTime - lastArriveAudioTime >= 0.055f)
        {
            lastArriveAudioTime = Time.unscaledTime;
            AudioManager.Instance.PlayAtPosition(arriveCue, transform.position);
        }
    }

    private void ReturnToPool()
    {
        if (pooledObject == null) pooledObject = GetComponent<PooledObject>();
        if (pooledObject != null && PoolManager.HasInstance)
        {
            pooledObject.ReturnToPool();
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    public void OnSpawnFromPool()
    {
        phase = 0;
        idleTimer = 0f;
        lerpTimer = 0f;
        currentAccel = accelStart;
        if (rb2d != null) rb2d.linearVelocity = Vector2.zero;
        if (spriteRenderer != null) spriteRenderer.enabled = true;
        if (trailObject != null) trailObject.SetActive(false);
        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = false;
        }
        if (orbGetObject != null) orbGetObject.SetActive(false);
        if (ptIdle != null) ptIdle.gameObject.SetActive(false);
        if (ptZoom != null) ptZoom.gameObject.SetActive(false);
    }

    public void OnReturnToPool()
    {
        phase = 0;
        targetTransform = null;
        if (rb2d != null) rb2d.linearVelocity = Vector2.zero;
        transform.localEulerAngles = Vector3.zero;
        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = false;
        }
        if (trailObject != null) trailObject.SetActive(false);
        if (orbGetParticles != null) orbGetParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (orbGetObject != null) orbGetObject.SetActive(false);
    }
}
