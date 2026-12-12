using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled corpse shell chunk (e.g. Briar Beast skull and shell plates) launched on boss death.
/// Uses lightweight ballistic bounce against solid terrain and returns to <see cref="PoolManager"/>.
/// </summary>
[RequireComponent(typeof(PooledObject), typeof(SpriteRenderer))]
public class EnemyCorpseChunk : MonoBehaviour, IPoolable
{
    [SerializeField] private float gravityScale = 1.5f;
    [SerializeField] private float bounceRestitution = 0.42f;
    [SerializeField] private float lifetimeSeconds = 3.5f;
    [SerializeField] private float fadeDuration = 0.6f;
    [SerializeField] private LayerMask terrainMask;

    private PooledObject pooledObject;
    private SpriteRenderer spriteRenderer;
    private Vector2 velocity;
    private float angularSpeed;
    private float lifeTimer;
    private bool active;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (terrainMask == 0)
        {
            int g = LayerMask.NameToLayer("Ground");
            int gn = LayerMask.NameToLayer("Ground_NoSlide");
            if (g >= 0) terrainMask |= 1 << g;
            if (gn >= 0) terrainMask |= 1 << gn;
        }
    }

    /// <summary>Assigns the chunk sprite and launches it with ballistic spin.</summary>
    public void Launch(Sprite sprite, Vector2 initialVelocity, float spinDegPerSec)
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            if (sprite != null) spriteRenderer.sprite = sprite;
            Color c = spriteRenderer.color;
            c.a = 1f;
            spriteRenderer.color = c;
        }

        velocity = initialVelocity;
        angularSpeed = spinDegPerSec;
        lifeTimer = lifetimeSeconds;
        active = true;
    }

    private void Update()
    {
        if (!active) return;

        float dt = Time.deltaTime;
        lifeTimer -= dt;
        if (lifeTimer <= 0f)
        {
            ReturnChunk();
            return;
        }

        float grav = Enemy.ExportAltGravityScale * gravityScale * 9.81f;
        velocity.y -= grav * dt;

        Vector3 pos = transform.position;
        Vector2 step = velocity * dt;
        if (terrainMask != 0 && step.sqrMagnitude > 0.00001f)
        {
            RaycastHit2D hit = Physics2D.Raycast(pos, step.normalized, step.magnitude + 0.15f, terrainMask);
            if (hit.collider != null && Vector2.Dot(velocity, hit.normal) < 0f)
            {
                velocity = Vector2.Reflect(velocity, hit.normal) * bounceRestitution;
                angularSpeed *= 0.6f;
                if (velocity.sqrMagnitude < 1.2f && hit.normal.y > 0.5f)
                {
                    velocity = Vector2.zero;
                    angularSpeed = 0f;
                }
                step = Vector2.zero;
            }
        }

        transform.position = pos + (Vector3)step;
        transform.Rotate(0f, 0f, angularSpeed * dt);

        if (lifeTimer < fadeDuration && spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = Mathf.Clamp01(lifeTimer / fadeDuration);
            spriteRenderer.color = c;
        }
    }

    private void ReturnChunk()
    {
        active = false;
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
        active = false;
        velocity = Vector2.zero;
        angularSpeed = 0f;
        transform.rotation = Quaternion.identity;
        if (spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = 1f;
            spriteRenderer.color = c;
        }
    }

    public void OnReturnToPool()
    {
        active = false;
        velocity = Vector2.zero;
        angularSpeed = 0f;
    }
}
