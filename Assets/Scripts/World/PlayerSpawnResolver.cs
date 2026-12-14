using UnityEngine;
using UnityEngine.SceneManagement;
using Lumenfall.Core;

/// <summary>
/// Resolves <see cref="TransitionPoint"/> gates, <see cref="RestBench"/> markers, <see cref="SpawnPoint"/> fallbacks,
/// player activation/input gating, and initial camera lock area placement.
/// </summary>
public static class PlayerSpawnResolver
{
    public static void SetPlayerActive(bool active, bool enableInput = true)
    {
        Player player = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        if (player == null) return;

        player.gameObject.SetActive(active);
        SetPlayerInputEnabled(player, active && enableInput);
    }

    public static void SetPlayerInputEnabled(bool enabled)
    {
        Player player = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        SetPlayerInputEnabled(player, enabled);
    }

    /// <summary>
    /// Finds the target <see cref="TransitionPoint"/> matching <paramref name="entryPointName"/> in <paramref name="targetScene"/>.
    /// </summary>
    public static TransitionPoint FindTransitionPointInScene(Scene targetScene, string entryPointName)
    {
        if (string.IsNullOrEmpty(entryPointName) || !targetScene.IsValid() || !targetScene.isLoaded) return null;

        foreach (TransitionPoint tp in TransitionPoint.TransitionPoints)
        {
            if (tp != null && tp.gameObject.scene == targetScene &&
                string.Equals(tp.gameObject.name, entryPointName, System.StringComparison.OrdinalIgnoreCase))
            {
                return tp;
            }
        }

        foreach (GameObject root in targetScene.GetRootGameObjects())
        {
            TransitionPoint[] gates = root.GetComponentsInChildren<TransitionPoint>(true);
            foreach (TransitionPoint tp in gates)
            {
                if (tp != null && string.Equals(tp.gameObject.name, entryPointName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return tp;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Finds a <see cref="RestBench"/> matching <paramref name="markerName"/> in <paramref name="targetScene"/>.
    /// </summary>
    public static RestBench FindRestBenchInScene(Scene targetScene, string markerName)
    {
        if (!targetScene.IsValid() || !targetScene.isLoaded) return null;

        RestBench fallback = null;
        foreach (GameObject root in targetScene.GetRootGameObjects())
        {
            RestBench[] benches = root.GetComponentsInChildren<RestBench>(true);
            foreach (RestBench bench in benches)
            {
                if (bench == null) continue;
                if (fallback == null) fallback = bench;
                if (!string.IsNullOrEmpty(markerName) &&
                    string.Equals(bench.gameObject.name, markerName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return bench;
                }
            }
        }

        return fallback;
    }

    /// <summary>
    /// Places the <see cref="Player"/> at the resolved <see cref="RespawnMarker"/> or <see cref="SpawnPoint"/>
    /// in <paramref name="targetScene"/> and notifies camera bounds via <see cref="EventBus"/>.
    /// </summary>
    public static void PlacePlayerInScene(string spawnPointName, string defaultSpawnPointName, Scene targetScene)
    {
        GameObject spawnPoint = ResolveSpawnPointObject(spawnPointName, defaultSpawnPointName, targetScene);
        Player player = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);

        Vector2 targetPosition = Vector2.zero;
        if (player != null)
        {
            if (!player.gameObject.activeSelf)
            {
                player.gameObject.SetActive(true);
            }

            if (spawnPoint != null)
            {
                RespawnMarker marker = spawnPoint.GetComponent<RespawnMarker>();
                Vector3 spawnWorldPos = marker != null ? marker.GetRespawnPosition() : spawnPoint.transform.position;
                player.transform.position = spawnWorldPos;
                targetPosition = spawnWorldPos;

                if (marker != null)
                {
                    player.SetFacing(marker.respawnFacingRight ? FacingDirection.Right : FacingDirection.Left);
                }

                if (player.TryGetComponent<Rigidbody2D>(out var rb))
                {
                    rb.position = spawnWorldPos;
                    rb.linearVelocity = Vector2.zero;
                }
            }
            else
            {
                targetPosition = player.transform.position;
            }

            player.SetHazardRespawn(targetPosition);
        }

        Physics2D.SyncTransforms();

        CameraLockArea area = FindTargetAreaInScene(targetScene, targetPosition);
        if (area != null)
        {
            EventBus.Publish(new CameraForceAreaEvent(area));
        }
    }

    public static CameraLockArea FindTargetAreaInScene(Scene scene, Vector2 position)
    {
        if (!scene.IsValid() || !scene.isLoaded) return null;

        CameraLockArea fallbackArea = null;
        CameraLockArea priorityMatch = null;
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
                    if (!area.MaxPriority) return area;
                    if (priorityMatch == null) priorityMatch = area;
                }
            }
        }

        return priorityMatch != null ? priorityMatch : fallbackArea;
    }

    private static void SetPlayerInputEnabled(Player player, bool enabled)
    {
        if (player == null || player.input == null) return;

        if (enabled) player.input.Enable();
        else player.input.Disable();
    }

    private static GameObject ResolveSpawnPointObject(string spawnPointName, string defaultSpawnPointName, Scene targetScene)
    {
        if (!string.IsNullOrEmpty(spawnPointName))
        {
            GameObject named = FindObjectInScene(targetScene, spawnPointName);
            if (named != null) return named;
        }

        if (!string.IsNullOrEmpty(defaultSpawnPointName))
        {
            GameObject defaultObj = FindObjectInScene(targetScene, defaultSpawnPointName);
            if (defaultObj != null) return defaultObj;
        }

        GameObject fallbackObj = FindObjectInScene(targetScene, "Spawn_Default");
        if (fallbackObj != null) return fallbackObj;

        if (targetScene.IsValid())
        {
            foreach (GameObject root in targetScene.GetRootGameObjects())
            {
                RespawnMarker rm = root.GetComponentInChildren<RespawnMarker>(true);
                if (rm != null) return rm.gameObject;

                SpawnPoint sp = root.GetComponentInChildren<SpawnPoint>(true);
                if (sp != null) return sp.gameObject;
            }
        }

        return null;
    }

    private static GameObject FindObjectInScene(Scene scene, string objectName)
    {
        if (string.IsNullOrEmpty(objectName) || !scene.IsValid() || !scene.isLoaded) return null;

        string cleanPath = objectName.TrimStart('/');
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == cleanPath) return root;

            if (cleanPath.StartsWith(root.name + "/"))
            {
                string subPath = cleanPath.Substring(root.name.Length + 1);
                Transform pathTarget = root.transform.Find(subPath);
                if (pathTarget != null) return pathTarget.gameObject;
            }

            Transform directTarget = root.transform.Find(cleanPath);
            if (directTarget != null) return directTarget.gameObject;

            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in children)
            {
                if (child.name == cleanPath) return child.gameObject;
            }
        }

        return null;
    }
}
