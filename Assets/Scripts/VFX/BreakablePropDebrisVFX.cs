using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled 2D debris shard flung from a <see cref="BreakableProp"/> on shatter.
/// Fades out smoothly and returns to <see cref="PoolManager"/>.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class BreakablePropDebrisVFX : MonoBehaviour, IPoolable
{
    [SerializeField] private float gravity = 28f;
    [SerializeField] private float lifetime = 0.65f;
    [SerializeField] private float fadeDuration = 0.25f;

    private PooledObject pooledObject;
    private SpriteRenderer spriteRenderer;
    private Vector2 velocity;
    private float angularSpeed;
    private float elapsed;
    private Color baseColor = Color.white;
    private bool active;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            baseColor = spriteRenderer.color;
        }
    }

    public void OnSpawnFromPool()
    {
        elapsed = 0f;
        active = false;
        transform.rotation = Quaternion.identity;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = baseColor;
        }
    }

    public void OnReturnToPool()
    {
        active = false;
        velocity = Vector2.zero;
    }

    public void Launch(Vector2 initialVelocity, float spinDegPerSec, Sprite overrideSprite = null)
    {
        velocity = initialVelocity;
        angularSpeed = spinDegPerSec;
        elapsed = 0f;
        active = true;

        if (spriteRenderer != null)
        {
            if (overrideSprite != null)
            {
                spriteRenderer.sprite = overrideSprite;
            }
            spriteRenderer.color = baseColor;
        }
    }

    private void Update()
    {
        if (!active) return;

        float dt = Time.deltaTime;
        elapsed += dt;
        velocity.y -= gravity * dt;

        Vector3 pos = transform.position;
        pos.x += velocity.x * dt;
        pos.y += velocity.y * dt;
        transform.position = pos;
        transform.Rotate(0f, 0f, angularSpeed * dt);

        float fadeStart = Mathf.Max(0f, lifetime - fadeDuration);
        if (elapsed >= fadeStart && spriteRenderer != null)
        {
            float t = fadeDuration > 0f ? Mathf.Clamp01((elapsed - fadeStart) / fadeDuration) : 1f;
            Color c = baseColor;
            c.a = Mathf.Lerp(baseColor.a, 0f, t);
            spriteRenderer.color = c;
        }

        if (elapsed >= lifetime)
        {
            active = false;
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
}
