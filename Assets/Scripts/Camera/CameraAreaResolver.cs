using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages Hollow Knight-style <see cref="CameraLockArea"/> priority stack resolution
/// and viewport bound computation.
/// </summary>
public class CameraAreaResolver : MonoBehaviour
{
    private readonly List<CameraLockArea> lockZoneList = new List<CameraLockArea>();
    private CameraLockArea currentArea;

    /// <summary>Gets the currently active highest-priority <see cref="CameraLockArea"/>.</summary>
    public CameraLockArea CurrentArea => currentArea;

    /// <summary>Gets whether a <see cref="CameraLockArea"/> is currently active.</summary>
    public bool HasActiveArea => currentArea != null;

    /// <summary>
    /// Scans active <see cref="CameraLockArea"/> triggers at scene startup to lock onto zones containing <paramref name="target"/>,
    /// registering base zones first and <see cref="CameraLockArea.MaxPriority"/> zones second.
    /// </summary>
    public void InitializeAreasForTarget(Transform target)
    {
        if (target == null) return;

        CameraLockArea[] areas = FindObjectsByType<CameraLockArea>();
        List<CameraLockArea> tier1Areas = null;
        List<CameraLockArea> tier2Areas = null;

        foreach (CameraLockArea area in areas)
        {
            if (area == null || !area.isActiveAndEnabled) continue;
            if (target.position.x >= area.MinX && target.position.x <= area.MaxX &&
                target.position.y >= area.MinY && target.position.y <= area.MaxY)
            {
                int tier = GetAreaPriority(area);
                if (tier == 2)
                {
                    tier2Areas ??= new List<CameraLockArea>();
                    tier2Areas.Add(area);
                }
                else if (tier == 1)
                {
                    tier1Areas ??= new List<CameraLockArea>();
                    tier1Areas.Add(area);
                }
                else
                {
                    LockToArea(area);
                }
            }
        }

        if (tier1Areas != null)
        {
            foreach (CameraLockArea area in tier1Areas)
            {
                LockToArea(area);
            }
        }

        if (tier2Areas != null)
        {
            foreach (CameraLockArea area in tier2Areas)
            {
                LockToArea(area);
            }
        }
    }

    /// <summary>
    /// Clears tracked zones and registers all active <see cref="CameraLockArea"/> triggers in
    /// <paramref name="scene"/> containing <paramref name="position"/>, registering base zones first
    /// and <see cref="CameraLockArea.MaxPriority"/> zones second. Falls back to the first active zone
    /// in <paramref name="scene"/> if none contain <paramref name="position"/>.
    /// </summary>
    public void InitializeAreasForPosition(Scene scene, Vector2 position)
    {
        ClearAllAreas();
        if (!scene.IsValid() || !scene.isLoaded) return;

        CameraLockArea fallbackArea = null;
        List<CameraLockArea> tier1Areas = null;
        List<CameraLockArea> tier2Areas = null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            CameraLockArea[] areas = root.GetComponentsInChildren<CameraLockArea>(true);
            foreach (CameraLockArea area in areas)
            {
                if (area == null || !area.gameObject.activeInHierarchy || !area.enabled) continue;
                if (fallbackArea == null) fallbackArea = area;

                if (position.x >= area.MinX && position.x <= area.MaxX &&
                    position.y >= area.MinY && position.y <= area.MaxY)
                {
                    int tier = GetAreaPriority(area);
                    if (tier == 2)
                    {
                        tier2Areas ??= new List<CameraLockArea>();
                        tier2Areas.Add(area);
                    }
                    else if (tier == 1)
                    {
                        tier1Areas ??= new List<CameraLockArea>();
                        tier1Areas.Add(area);
                    }
                    else
                    {
                        LockToArea(area);
                    }
                }
            }
        }

        if (tier1Areas != null)
        {
            foreach (CameraLockArea area in tier1Areas)
            {
                LockToArea(area);
            }
        }

        if (tier2Areas != null)
        {
            foreach (CameraLockArea area in tier2Areas)
            {
                LockToArea(area);
            }
        }

        if (currentArea == null && fallbackArea != null)
        {
            LockToArea(fallbackArea);
        }
    }

    /// <summary>
    /// Registers an overlapping <see cref="CameraLockArea"/> on the stack and promotes it if it has priority
    /// or no <see cref="CameraLockArea.MaxPriority"/> zone is currently active.
    /// </summary>
    /// <returns><c>true</c> if <see cref="CurrentArea"/> changed.</returns>
    public bool LockToArea(CameraLockArea area)
    {
        PruneInactiveAreas();
        if (area == null || !area.isActiveAndEnabled || lockZoneList.Contains(area))
        {
            return false;
        }

        lockZoneList.Add(area);
        if (currentArea == null || GetAreaPriority(area) >= GetAreaPriority(currentArea))
        {
            currentArea = area;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Removes <paramref name="area"/> from the stack and restores the underlying zone if <paramref name="area"/> was active.
    /// </summary>
    /// <returns><c>true</c> if <see cref="CurrentArea"/> changed.</returns>
    public bool ReleaseLock(CameraLockArea area, out CameraLockArea nextArea)
    {
        lockZoneList.Remove(area);
        PruneInactiveAreas();

        if (area != currentArea)
        {
            nextArea = currentArea;
            return false;
        }

        if (lockZoneList.Count > 0)
        {
            nextArea = ResolveTopPriorityArea();
            currentArea = nextArea;
            return true;
        }

        currentArea = null;
        nextArea = null;
        return true;
    }

    /// <summary>
    /// Forces the active camera area to <paramref name="newArea"/> immediately (used only on room entry/respawn).
    /// </summary>
    public void ForceSetArea(CameraLockArea newArea)
    {
        lockZoneList.Clear();
        if (newArea != null && newArea.isActiveAndEnabled)
        {
            lockZoneList.Add(newArea);
            currentArea = newArea;
        }
        else
        {
            currentArea = null;
        }
    }

    /// <summary>
    /// Clears all tracked lock areas when unloading a room scene.
    /// </summary>
    public void ClearAllAreas()
    {
        lockZoneList.Clear();
        currentArea = null;
    }

    /// <summary>
    /// Computes viewport-clamped world bounds for <paramref name="area"/> given camera projection and distance.
    /// </summary>
    public bool TryGetLockBounds(
        CameraLockArea area,
        Camera cam,
        Transform target,
        float cameraDistanceZ,
        out float xMin,
        out float xMax,
        out float yMin,
        out float yMax)
    {
        if (area == null || cam == null)
        {
            xMin = xMax = yMin = yMax = 0f;
            return false;
        }

        ComputeHalfViewport(cam, target, cameraDistanceZ, out float halfWidth, out float halfHeight);

        if (area.UseExplicitCameraBounds)
        {
            CameraLockArea outerBase = FindOuterBaseRoomArea(area);
            float fbXMin, fbXMax, fbYMin, fbYMax;
            if (outerBase != null)
            {
                ComputeBoxLockBounds(outerBase, halfWidth, halfHeight, out fbXMin, out fbXMax, out fbYMin, out fbYMax);
            }
            else
            {
                ComputeBoxLockBounds(area, halfWidth, halfHeight, out fbXMin, out fbXMax, out fbYMin, out fbYMax);
            }

            xMin = area.CameraXMin >= 0f ? area.CameraXMin : fbXMin;
            xMax = area.CameraXMax >= 0f ? area.CameraXMax : fbXMax;
            if (xMin > xMax)
            {
                float centerX = (xMin + xMax) * 0.5f;
                xMin = centerX;
                xMax = centerX;
            }

            if (area.LockYToCenter && area.CameraYMin < 0f && area.CameraYMax < 0f)
            {
                float centerY = (area.MinY + area.MaxY) * 0.5f;
                yMin = centerY;
                yMax = centerY;
            }
            else
            {
                yMin = area.CameraYMin >= 0f ? area.CameraYMin : fbYMin;
                yMax = area.CameraYMax >= 0f ? area.CameraYMax : fbYMax;
                if (yMin > yMax)
                {
                    float centerY = (yMin + yMax) * 0.5f;
                    yMin = centerY;
                    yMax = centerY;
                }
            }

            return true;
        }

        ComputeBoxLockBounds(area, halfWidth, halfHeight, out xMin, out xMax, out yMin, out yMax);
        return true;
    }

    /// <summary>
    /// Returns bounds of the outermost base room zone in the stack (or <see cref="CurrentArea"/> if none)
    /// so smooth transitions into inner sub-zones or boss zones stay clamped inside the outer room without snapping.
    /// </summary>
    public bool TryGetOuterSafetyBounds(
        Camera cam,
        Transform target,
        float cameraDistanceZ,
        out float xMin,
        out float xMax,
        out float yMin,
        out float yMax)
    {
        CameraLockArea safetyArea = FindOuterBaseRoomArea(exclude: null);
        if (safetyArea == null)
        {
            safetyArea = currentArea;
        }

        return TryGetLockBounds(safetyArea, cam, target, cameraDistanceZ, out xMin, out xMax, out yMin, out yMax);
    }

    private static int GetAreaPriority(CameraLockArea area)
    {
        if (area == null) return 0;
        if (area.MaxPriority) return 2;
        if (area.UseExplicitCameraBounds) return 1;
        return 0;
    }

    private CameraLockArea FindOuterBaseRoomArea(CameraLockArea exclude)
    {
        for (int i = 0; i < lockZoneList.Count; i++)
        {
            CameraLockArea candidate = lockZoneList[i];
            if (candidate != null && candidate != exclude && candidate.isActiveAndEnabled && GetAreaPriority(candidate) == 0)
            {
                return candidate;
            }
        }

        return null;
    }

    private static void ComputeBoxLockBounds(
        CameraLockArea area,
        float halfWidth,
        float halfHeight,
        out float xMin,
        out float xMax,
        out float yMin,
        out float yMax)
    {
        xMin = area.MinX + halfWidth;
        xMax = area.MaxX - halfWidth;
        if (xMin > xMax)
        {
            float centerX = (area.MinX + area.MaxX) * 0.5f;
            xMin = centerX;
            xMax = centerX;
        }

        if (area.LockYToCenter)
        {
            float centerY = (area.MinY + area.MaxY) * 0.5f;
            yMin = centerY;
            yMax = centerY;
        }
        else
        {
            yMin = area.MinY + halfHeight;
            yMax = area.MaxY - halfHeight;
            if (yMin > yMax)
            {
                float centerY = (area.MinY + area.MaxY) * 0.5f;
                yMin = centerY;
                yMax = centerY;
            }
        }
    }

    /// <summary>
    /// Clamps <paramref name="position"/> inside the active <see cref="CameraLockArea"/> viewport bounds.
    /// </summary>
    public Vector2 ClampToCurrentArea(Vector2 position, Camera cam, Transform target, float cameraDistanceZ)
    {
        if (!TryGetLockBounds(currentArea, cam, target, cameraDistanceZ, out float xMin, out float xMax, out float yMin, out float yMax))
        {
            return position;
        }

        return new Vector2(Mathf.Clamp(position.x, xMin, xMax), Mathf.Clamp(position.y, yMin, yMax));
    }

    private void PruneInactiveAreas()
    {
        for (int i = lockZoneList.Count - 1; i >= 0; i--)
        {
            if (lockZoneList[i] == null || !lockZoneList[i].isActiveAndEnabled)
            {
                lockZoneList.RemoveAt(i);
            }
        }
    }

    private CameraLockArea ResolveTopPriorityArea()
    {
        CameraLockArea best = null;
        int bestTier = -1;
        for (int i = lockZoneList.Count - 1; i >= 0; i--)
        {
            int tier = GetAreaPriority(lockZoneList[i]);
            if (tier > bestTier)
            {
                bestTier = tier;
                best = lockZoneList[i];
                if (bestTier == 2) break;
            }
        }

        return best ?? lockZoneList[lockZoneList.Count - 1];
    }

    private static void ComputeHalfViewport(Camera cam, Transform target, float cameraDistanceZ, out float halfWidth, out float halfHeight)
    {
        halfHeight = cam.orthographic
            ? cam.orthographicSize
            : Mathf.Abs(cameraDistanceZ - (target != null ? target.position.z : 0f)) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        halfWidth = halfHeight * cam.aspect;
    }
}
