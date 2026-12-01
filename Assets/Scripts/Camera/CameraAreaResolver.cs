using System.Collections.Generic;
using UnityEngine;

// Manages CameraLockArea overlap resolution, room transitions, and viewport clamping.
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

    public bool IsTransitioning => isTransitioning;

    // Aborts any active room transition blend without changing the current lock area.
    public void CancelTransition()
    {
        isTransitioning = false;
        transitionTimer = 0f;
    }

    // Scans active CameraLockArea triggers at scene startup to lock onto the area containing target.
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

    // Registers an overlapping CameraLockArea and updates the resolved active zone.
    public void RegisterArea(CameraLockArea area, Transform target)
    {
        if (area == null) return;

        if (!activeAreas.Contains(area))
        {
            activeAreas.Add(area);
        }
        UpdateCurrentArea(target);
    }

    // Removes a CameraLockArea from active overlaps and re-evaluates the active zone.
    public void UnregisterArea(CameraLockArea area, Transform target)
    {
        if (activeAreas.Contains(area))
        {
            activeAreas.Remove(area);
        }
        UpdateCurrentArea(target);
    }

    // Forces the active camera area to newArea immediately and cancels pending transitions.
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

    // Re-evaluates which overlapping CameraLockArea owns the player when standing inside multiple areas.
    public void RefreshOverlapIfNeeded(Transform target)
    {
        if (activeAreas.Count > 1 && target != null)
        {
            UpdateCurrentArea(target);
        }
    }

    // Clamps position to stay inside the current CameraLockArea viewport bounds (centered if smaller than view).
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

    // Advances room-to-room curve interpolation while transitioning; returns false when idle.
    public bool TryStepTransition(
        Vector2 desiredCameraPos,
        Rigidbody2D targetRb,
        float fallVelocityThreshold,
        float deltaTime,
        out float outX,
        out float outY)
    {
        if (!isTransitioning)
        {
            outX = 0f;
            outY = 0f;
            return false;
        }

        float transitionSpeedMult = 1f;
        if (targetRb != null)
        {
            float vy = targetRb.linearVelocity.y;
            float vx = Mathf.Abs(targetRb.linearVelocity.x);
            if (vy < fallVelocityThreshold)
            {
                transitionSpeedMult += Mathf.Abs(vy) * 0.08f;
            }
            if (vx > 15f)
            {
                transitionSpeedMult += vx * 0.08f;
            }
        }

        transitionTimer += deltaTime * transitionSpeedMult;
        float t = transitionDuration > 0f ? Mathf.Clamp01(transitionTimer / transitionDuration) : 1f;
        float curveT = (transitionCurve != null && transitionCurve.length > 0)
            ? transitionCurve.Evaluate(t)
            : Mathf.SmoothStep(0f, 1f, t);

        outX = Mathf.Lerp(transitionStartPos.x, desiredCameraPos.x, curveT);
        outY = Mathf.Lerp(transitionStartPos.y, desiredCameraPos.y, curveT);

        if (t >= 1f)
        {
            isTransitioning = false;
        }

        return true;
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
