using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Shared pooled luminous stream emitted from a defeated boss/encounter position
/// that arcs outward and converges smoothly into a reward Skill Orb (<see cref="AbilityPickup"/>).
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class BossRewardLightStreamVFX : MonoBehaviour, IPoolable
{
    private SpriteRenderer sr;
    private TrailRenderer trail;
    private Vector3 p0;
    private Vector3 p1;
    private Vector3 p2;
    private float duration = 0.75f;
    private float elapsed;
    private bool isPlaying;
    private Vector3 baseScale = Vector3.one;
    private float lockedZ;

    private void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        trail = GetComponentInChildren<TrailRenderer>();
        baseScale = transform.localScale;
    }

    public void Launch(Vector3 startPos, Vector3 controlOffset, Vector3 targetPos, float travelDuration, Color tint)
    {
        lockedZ = Mathf.Min(startPos.z, targetPos.z) - 0.03f;
        p0 = new Vector3(startPos.x, startPos.y, lockedZ);
        p1 = new Vector3(startPos.x + controlOffset.x, startPos.y + controlOffset.y, lockedZ);
        p2 = new Vector3(targetPos.x, targetPos.y, lockedZ);
        duration = Mathf.Max(0.15f, travelDuration);
        elapsed = 0f;
        isPlaying = true;
        transform.position = p0;
        transform.localScale = baseScale;

        if (sr != null)
        {
            sr.color = tint;
            sr.enabled = true;
        }
        if (trail != null)
        {
            trail.Clear();
            trail.emitting = true;
        }
    }

    public void OnSpawnFromPool()
    {
        elapsed = 0f;
        isPlaying = false;
        transform.localScale = baseScale;
        if (trail != null)
        {
            trail.Clear();
            trail.emitting = false;
        }
    }

    public void OnReturnToPool()
    {
        isPlaying = false;
        if (trail != null)
        {
            trail.Clear();
            trail.emitting = false;
        }
    }

    private void Update()
    {
        if (!isPlaying) return;

        elapsed += Time.deltaTime;
        float u = Mathf.Clamp01(elapsed / duration);
        // Smooth ease-in-out quadratic Bezier interpolation
        float t = u < 0.5f ? 2f * u * u : 1f - Mathf.Pow(-2f * u + 2f, 2f) * 0.5f;
        float oneMinus = 1f - t;
        Vector3 pos = (oneMinus * oneMinus * p0) + (2f * oneMinus * t * p1) + (t * t * p2);
        pos.z = lockedZ;
        transform.position = pos;
        transform.localScale = baseScale * Mathf.Lerp(1.0f, 0.25f, u);

        if (u >= 1f)
        {
            isPlaying = false;
            if (PoolManager.HasInstance)
            {
                PoolManager.Instance.Despawn(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
