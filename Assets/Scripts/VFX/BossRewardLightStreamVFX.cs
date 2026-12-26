using System;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Shared pooled luminous stream emitted from a defeated boss/encounter position
/// that arcs outward and converges smoothly into a reward Skill Orb (<see cref="AbilityPickup"/>),
/// a floating Death Mask, or a moving <see cref="Player"/>.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class BossRewardLightStreamVFX : MonoBehaviour, IPoolable
{
    private SpriteRenderer sr;
    private TrailRenderer trail;
    private Vector3 p0;
    private Vector3 p1;
    private Vector3 p2;
    private Transform dynamicTarget;
    private Vector3 dynamicTargetOffset;
    private Action onArrivedCallback;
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
        LaunchInternal(startPos, controlOffset, targetPos, null, Vector3.zero, travelDuration, Color.white, tint, tint, null);
    }

    public void LaunchToTransform(Vector3 startPos, Vector3 controlOffset, Transform target, Vector3 targetOffset, float travelDuration, Color tint, Action onArrived = null)
    {
        Vector3 initialTarget = target != null ? target.position + targetOffset : startPos;
        LaunchInternal(startPos, controlOffset, initialTarget, target, targetOffset, travelDuration, Color.white, tint, tint, onArrived);
    }

    public void LaunchWithPalette(Vector3 startPos, Vector3 controlOffset, Vector3 targetPos, float travelDuration, Color coreColor, Color primaryColor, Color accentColor)
    {
        LaunchInternal(startPos, controlOffset, targetPos, null, Vector3.zero, travelDuration, coreColor, primaryColor, accentColor, null);
    }

    public void LaunchToTransformWithPalette(Vector3 startPos, Vector3 controlOffset, Transform target, Vector3 targetOffset, float travelDuration, Color coreColor, Color primaryColor, Color accentColor, Action onArrived = null)
    {
        Vector3 initialTarget = target != null ? target.position + targetOffset : startPos;
        LaunchInternal(startPos, controlOffset, initialTarget, target, targetOffset, travelDuration, coreColor, primaryColor, accentColor, onArrived);
    }

    private void LaunchInternal(
        Vector3 startPos,
        Vector3 controlOffset,
        Vector3 targetPos,
        Transform target,
        Vector3 targetOffset,
        float travelDuration,
        Color coreColor,
        Color primaryColor,
        Color accentColor,
        Action onArrived)
    {
        dynamicTarget = target;
        dynamicTargetOffset = targetOffset;
        onArrivedCallback = onArrived;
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
            sr.color = Color.Lerp(coreColor, primaryColor, 0.25f);
            sr.enabled = true;
        }
        if (trail != null)
        {
            ApplyTrailGradient(coreColor, primaryColor, accentColor);
            trail.Clear();
            trail.emitting = true;
        }
    }

    private void ApplyTrailGradient(Color coreColor, Color primaryColor, Color accentColor)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(coreColor, 0f),
                new GradientColorKey(primaryColor, 0.4f),
                new GradientColorKey(accentColor, 1f),
            },
            new[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.78f, 0.45f),
                new GradientAlphaKey(0f, 1f),
            });
        trail.colorGradient = g;
    }

    public void OnSpawnFromPool()
    {
        elapsed = 0f;
        isPlaying = false;
        dynamicTarget = null;
        dynamicTargetOffset = Vector3.zero;
        onArrivedCallback = null;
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
        dynamicTarget = null;
        onArrivedCallback = null;
        if (trail != null)
        {
            trail.Clear();
            trail.emitting = false;
        }
    }

    private void Update()
    {
        if (!isPlaying) return;

        if (dynamicTarget != null)
        {
            Vector3 tp = dynamicTarget.position + dynamicTargetOffset;
            p2 = new Vector3(tp.x, tp.y, lockedZ);
        }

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
            Action cb = onArrivedCallback;
            onArrivedCallback = null;
            dynamicTarget = null;
            cb?.Invoke();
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
