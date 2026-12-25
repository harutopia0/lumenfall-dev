using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled Lumen orb matching <c>export_alt</c> <c>SoulOrb.cs</c>:
/// flings outward with Rigidbody2D drag until velocity drops below 2.5 u/s,
/// then accelerates smoothly into the player with velocity-aligned stretch,
/// burst particles, collect SFX, and player soul-get flash.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class LumenOrb_Pickup : MonoBehaviour, IPoolable
{
    [Header("Fling & Homing (export_alt SoulOrb)")]
    [SerializeField] private float zoomStartSpeedThreshold = 2.5f;
    [SerializeField] private float maxFlingTime = 0.65f;
    [SerializeField] private float accelerationPerTick = 0.07f;
    [SerializeField] private float maxHomingSpeed = 30f;
    [SerializeField] private float collectDistance = 0.8f;
    [SerializeField] private float collectDelay = 0.4f;
    [SerializeField] private float maxLifetime = 4.0f;

    [Header("Stretch & Visuals")]
    [SerializeField] private float stretchFactor = 2f;
    [SerializeField] private float stretchMinY = 0.65f;
    [SerializeField] private float stretchMaxX = 2f;
    [SerializeField] private float baseVisualScale = 0.55f;
    [SerializeField] private float scaleModifierMin = 0.9f;
    [SerializeField] private float scaleModifierMax = 1.3f;
    [SerializeField] private SpriteRenderer orbSprite;
    [SerializeField] private ParticleSystem getParticles;
    [SerializeField] private SoundCue collectSoundCue;

    private PooledObject pooledObject;
    private Rigidbody2D rb;
    private Player cachedPlayer;
    private Transform targetTransform;
    private Player_Lumen targetLumen;
    private Vector2 fallbackVelocity;
    private int lumenAmount;
    private float elapsed;
    private float zoomSpeed;
    private float zoomAccel;
    private float scaleModifier = 1f;
    private float collectTimer;
    private bool activeOrb;
    private bool zooming;
    private bool collected;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
        rb = GetComponent<Rigidbody2D>();
        if (orbSprite == null) orbSprite = GetComponentInChildren<SpriteRenderer>();
    }

    /// <summary>
    /// Launches this orb outward and homes into <paramref name="targetPlayer"/>.
    /// </summary>
    public void Launch(Vector2 initialVelocity, int amount, Player targetPlayer)
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (orbSprite == null) orbSprite = GetComponentInChildren<SpriteRenderer>();

        lumenAmount = Mathf.Max(0, amount);
        cachedPlayer = targetPlayer;
        targetTransform = targetPlayer != null ? targetPlayer.transform : null;
        targetLumen = targetPlayer != null ? targetPlayer.lumen : null;

        elapsed = 0f;
        zoomSpeed = 0f;
        zoomAccel = 0f;
        collectTimer = 0f;
        zooming = false;
        collected = false;
        activeOrb = true;
        scaleModifier = Random.Range(scaleModifierMin, scaleModifierMax);

        if (orbSprite != null)
        {
            orbSprite.enabled = true;
        }
        if (getParticles != null)
        {
            getParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.linearDamping = 2f;
            rb.simulated = true;
            rb.linearVelocity = initialVelocity;
        }
        else
        {
            fallbackVelocity = initialVelocity;
        }

        ApplyOrientationAndSquash(initialVelocity);
    }

    /// <summary>
    /// Overrides the orb sprite tint for themed dissolve bursts (reset automatically on pool return).
    /// </summary>
    public void SetVisualTint(Color tint)
    {
        if (orbSprite == null) orbSprite = GetComponentInChildren<SpriteRenderer>();
        if (orbSprite != null)
        {
            tint.a = 1f;
            orbSprite.color = tint;
        }
    }

    private void Update()
    {
        if (!activeOrb) return;

        float dt = Time.deltaTime;
        if (collected)
        {
            collectTimer += dt;
            if (collectTimer >= collectDelay)
            {
                ReturnToPoolNow();
            }
            return;
        }

        elapsed += dt;
        if (elapsed >= maxLifetime)
        {
            CollectOrb();
            return;
        }

        if (targetTransform == null)
        {
            Player found = FindAnyObjectByType<Player>(FindObjectsInactive.Exclude);
            if (found != null)
            {
                cachedPlayer = found;
                targetTransform = found.transform;
                targetLumen = found.lumen;
            }
        }

        Vector2 vel = rb != null ? rb.linearVelocity : fallbackVelocity;

        if (!zooming)
        {
            if (rb == null)
            {
                fallbackVelocity *= Mathf.Exp(-2f * dt);
                transform.position += (Vector3)(fallbackVelocity * dt);
                vel = fallbackVelocity;
            }

            if (vel.magnitude < zoomStartSpeedThreshold || elapsed >= maxFlingTime)
            {
                zooming = true;
                zoomSpeed = 0f;
                zoomAccel = 0f;
            }
        }

        if (zooming && targetTransform != null)
        {
            float dtScale = dt * 60f;
            zoomSpeed = Mathf.Clamp(zoomSpeed + zoomAccel * dtScale, 0f, maxHomingSpeed);
            zoomAccel += accelerationPerTick * dtScale;

            Vector2 toTarget = (Vector2)targetTransform.position - (Vector2)transform.position;
            float dist = toTarget.magnitude;
            if (dist < collectDistance)
            {
                CollectOrb();
                return;
            }

            Vector2 dir = toTarget / Mathf.Max(0.0001f, dist);
            vel = dir * zoomSpeed;
            if (rb != null)
            {
                rb.linearVelocity = vel;
            }
            else
            {
                fallbackVelocity = vel;
                transform.position += (Vector3)(vel * dt);
            }
        }

        ApplyOrientationAndSquash(vel);
    }

    private void ApplyOrientationAndSquash(Vector2 vel)
    {
        float speed = vel.magnitude;
        if (vel.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg;
            transform.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        float sy = Mathf.Max(stretchMinY, 1f - speed * stretchFactor * 0.01f);
        float sx = Mathf.Min(stretchMaxX, 1f + speed * stretchFactor * 0.01f);
        float s = baseVisualScale * scaleModifier;
        transform.localScale = new Vector3(sx * s, sy * s, 1f);
    }

    private void CollectOrb()
    {
        if (collected) return;
        collected = true;
        collectTimer = 0f;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }
        fallbackVelocity = Vector2.zero;

        if (orbSprite != null)
        {
            orbSprite.enabled = false;
        }

        if (lumenAmount > 0 && targetLumen != null)
        {
            targetLumen.GainLumen(lumenAmount);
        }

        if (cachedPlayer != null && cachedPlayer.isActiveAndEnabled && cachedPlayer.vfx != null)
        {
            cachedPlayer.vfx.PlaySoulGetFlash();
        }

        if (collectSoundCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(collectSoundCue, transform.position);
        }

        if (getParticles != null && Application.isPlaying)
        {
            getParticles.Play();
        }

        if (getParticles == null || collectDelay <= 0f || !Application.isPlaying)
        {
            ReturnToPoolNow();
        }
    }

    private void ReturnToPoolNow()
    {
        activeOrb = false;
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
        zoomSpeed = 0f;
        zoomAccel = 0f;
        collectTimer = 0f;
        activeOrb = false;
        zooming = false;
        collected = false;
        fallbackVelocity = Vector2.zero;
        transform.localEulerAngles = Vector3.zero;
        transform.localScale = new Vector3(baseVisualScale, baseVisualScale, 1f);
        if (orbSprite == null) orbSprite = GetComponent<SpriteRenderer>();
        if (orbSprite != null)
        {
            orbSprite.enabled = true;
            orbSprite.color = Color.white;
        }
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = true;
        }
    }

    public void OnReturnToPool()
    {
        activeOrb = false;
        zooming = false;
        collected = false;
        elapsed = 0f;
        zoomSpeed = 0f;
        zoomAccel = 0f;
        collectTimer = 0f;
        fallbackVelocity = Vector2.zero;
        cachedPlayer = null;
        targetTransform = null;
        targetLumen = null;
        lumenAmount = 0;
        if (orbSprite != null) orbSprite.color = Color.white;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }
        if (getParticles != null)
        {
            getParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
