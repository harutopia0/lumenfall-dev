using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages <see cref="CameraLockArea"/> overlap resolution, room transition blending, and viewport clamping.
/// </summary>
public class CameraAreaResolver : MonoBehaviour
{
    [Header("Room Transition Smoothing")]
    [Tooltip("Duration in seconds for smooth blending when transitioning between camera zones.")]
    [SerializeField] private float transitionDuration = 1.0f;

    [Tooltip("Animation curve defining the easing profile when blending between camera zones.")]
    [SerializeField] private AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private readonly List<CameraLockArea> activeAreas = new List<CameraLockArea>();
    private CameraLockArea currentArea;

    private bool isTransitioning;
    private float transitionTimer;
    private Vector2 transitionStartPos;

    /// <summary>
    /// Gets whether a room-to-room camera transition blend is currently active.
    /// </summary>
    public bool IsTransitioning => isTransitioning;

    /// <summary>
    /// Aborts any active room transition blend without modifying the resolved <see cref="CameraLockArea"/>.
    /// </summary>
    public void CancelTransition()
    {
        isTransitioning = false;
        transitionTimer = 0f;
    }

    /// <summary>
    /// Scans active <see cref="CameraLockArea"/> triggers at scene startup to lock onto zones containing <paramref name="target"/>.
    /// </summary>
    /// <param name="target">Tracked target transform used to determine initial enclosing areas.</param>
    public void InitializeAreasForTarget(Transform target)
    {
        if (target == null) return;

        CameraLockArea[] areas = FindObjectsByType<CameraLockArea>();
        foreach (var area in areas)
        {
            if (target.position.x >= area.MinX && target.position.x <= area.MaxX &&
                target.position.y >= area.MinY && target.position.y <= area.MaxY)
            {
                RegisterArea(area, target);
            }
        }
    }

    /// <summary>
    /// Registers an overlapping <see cref="CameraLockArea"/> candidate and updates the active zone.
    /// </summary>
    /// <param name="area">Zone trigger overlapping the target.</param>
    /// <param name="target">Tracked target transform for seam evaluation.</param>
    public void RegisterArea(CameraLockArea area, Transform target)
    {
        if (area == null) return;

        if (!activeAreas.Contains(area))
        {
            activeAreas.Add(area);
        }
        UpdateCurrentArea(target);
    }

    /// <summary>
    /// Removes a <see cref="CameraLockArea"/> candidate from active overlaps and re-evaluates the active zone.
    /// </summary>
    /// <param name="area">Zone trigger exited or disabled.</param>
    /// <param name="target">Tracked target transform for seam evaluation.</param>
    public void UnregisterArea(CameraLockArea area, Transform target)
    {
        if (activeAreas.Contains(area))
        {
            activeAreas.Remove(area);
        }
        UpdateCurrentArea(target);
    }

    /// <summary>
    /// Forces the active camera area to <paramref name="newArea"/> immediately and cancels any ongoing transition blend.
    /// </summary>
    /// <param name="newArea">Explicit zone to lock onto, or null to clear zone bounds.</param>
    public void ForceSetArea(CameraLockArea newArea)
    {
        activeAreas.Clear();
        if (newArea != null)
        {
            activeAreas.Add(newArea);
        }
        currentArea = newArea;
        CancelTransition();
    }

    /// <summary>
    /// Clears all tracked lock areas when unloading a room scene.
    /// </summary>
    public void ClearAllAreas()
    {
        activeAreas.Clear();
        currentArea = null;
        CancelTransition();
    }

    /// <summary>
    /// Re-evaluates which overlapping <see cref="CameraLockArea"/> owns <paramref name="target"/> when multiple zones overlap.
    /// </summary>
    /// <param name="target">Tracked target transform positioned across overlapping seams.</param>
    public void RefreshOverlapIfNeeded(Transform target)
    {
        if (activeAreas.Count > 1 && target != null)
        {
            UpdateCurrentArea(target);
        }
    }

    /// <summary>
    /// Clamps <paramref name="position"/> inside the active <see cref="CameraLockArea"/> viewport bounds, centering axes smaller than the view.
    /// </summary>
    /// <param name="position">Unclamped desired camera XY position.</param>
    /// <param name="cam">Active camera providing orthographic size or FOV and aspect ratio.</param>
    /// <param name="target">Tracked target transform used for perspective depth fallback.</param>
    /// <param name="cameraDistanceZ">Camera world Z coordinate.</param>
    /// <returns>Viewport-clamped XY position within current bounds.</returns>
    public Vector2 ClampToCurrentArea(Vector2 position, Camera cam, Transform target, float cameraDistanceZ)
    {
        if (currentArea == null || cam == null) return position;

        float halfHeight = cam.orthographic
            ? cam.orthographicSize
            : Mathf.Abs(cameraDistanceZ - (target != null ? target.position.z : 0f)) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float halfWidth = halfHeight * cam.aspect;

        float minX = currentArea.MinX + halfWidth;
        float maxX = currentArea.MaxX - halfWidth;
        float minY = currentArea.MinY + halfHeight;
        float maxY = currentArea.MaxY - halfHeight;

        float clampedX = (minX > maxX) ? (currentArea.MinX + currentArea.MaxX) * 0.5f : Mathf.Clamp(position.x, minX, maxX);
        float clampedY = (minY > maxY) ? (currentArea.MinY + currentArea.MaxY) * 0.5f : Mathf.Clamp(position.y, minY, maxY);

        return new Vector2(clampedX, clampedY);
    }

    /// <summary>
    /// Advances room-to-room curve interpolation while transitioning between camera lock zones.
    /// </summary>
    /// <param name="desiredCameraPos">Target clamped camera XY position for the new area.</param>
    /// <param name="targetRb">Optional target <see cref="Rigidbody2D"/> used to accelerate blends during fast traversal.</param>
    /// <param name="fallVelocityThreshold">Downward velocity threshold triggering faster vertical catch-up.</param>
    /// <param name="deltaTime">Frame delta time in seconds.</param>
    /// <param name="outX">Interpolated camera X position when transitioning.</param>
    /// <param name="outY">Interpolated camera Y position when transitioning.</param>
    /// <returns><c>true</c> while a transition is active; <c>false</c> when idle.</returns>
    public bool TryStepTransition(Vector2 desiredCameraPos, Rigidbody2D targetRb, float fallVelocityThreshold, float deltaTime, out float outX, out float outY)
    {
        if (!isTransitioning)
        {
            outX = 0f;
            outY = 0f;
            return false;
        }

        transitionTimer += deltaTime * ComputeTransitionSpeedMultiplier(targetRb, fallVelocityThreshold);
        float t = transitionDuration > 0f ? Mathf.Clamp01(transitionTimer / transitionDuration) : 1f;
        float curveT = EvaluateTransitionCurve(t);

        outX = Mathf.Lerp(transitionStartPos.x, desiredCameraPos.x, curveT);
        outY = Mathf.Lerp(transitionStartPos.y, desiredCameraPos.y, curveT);

        if (t >= 1f) isTransitioning = false;
        return true;
    }

    private static float ComputeTransitionSpeedMultiplier(Rigidbody2D targetRb, float fallVelocityThreshold)
    {
        if (targetRb == null) return 1f;

        float multiplier = 1f;
        float vy = targetRb.linearVelocity.y;
        float vx = Mathf.Abs(targetRb.linearVelocity.x);
        if (vy < fallVelocityThreshold) multiplier += Mathf.Abs(vy) * 0.08f;
        if (vx > 15f) multiplier += vx * 0.08f;
        return multiplier;
    }

    private float EvaluateTransitionCurve(float normalizedTime)
    {
        return (transitionCurve != null && transitionCurve.length > 0)
            ? transitionCurve.Evaluate(normalizedTime)
            : Mathf.SmoothStep(0f, 1f, normalizedTime);
    }

    private void ChangeArea(CameraLockArea newArea)
    {
        if (newArea == currentArea) return;

        if (newArea == null)
        {
            isTransitioning = false;
        }
        else if (currentArea != null)
        {
            isTransitioning = true;
            transitionTimer = 0f;
            transitionStartPos = transform.position;
        }

        currentArea = newArea;
    }

    private void UpdateCurrentArea(Transform target)
    {
        for (int i = activeAreas.Count - 1; i >= 0; i--)
        {
            if (activeAreas[i] == null) activeAreas.RemoveAt(i);
        }

        if (activeAreas.Count == 0) return;

        if (activeAreas.Count == 1)
        {
            ChangeArea(activeAreas[0]);
            return;
        }

        if (target != null)
        {
            ChangeArea(ResolveSeamArea(activeAreas[0], activeAreas[1], target.position));
        }
    }

    private static CameraLockArea ResolveSeamArea(CameraLockArea areaA, CameraLockArea areaB, Vector3 targetPos)
    {
        float overlapMinX = Mathf.Max(areaA.MinX, areaB.MinX);
        float overlapMaxX = Mathf.Min(areaA.MaxX, areaB.MaxX);
        float overlapMinY = Mathf.Max(areaA.MinY, areaB.MinY);
        float overlapMaxY = Mathf.Min(areaA.MaxY, areaB.MaxY);

        if (overlapMaxX - overlapMinX <= overlapMaxY - overlapMinY)
        {
            float seamX = (overlapMinX + overlapMaxX) * 0.5f;
            bool useMinX = targetPos.x < seamX;
            return (areaA.MinX < areaB.MinX) == useMinX ? areaA : areaB;
        }

        float seamY = (overlapMinY + overlapMaxY) * 0.5f;
        bool useMinY = targetPos.y < seamY;
        return (areaA.MinY < areaB.MinY) == useMinY ? areaA : areaB;
    }
}
