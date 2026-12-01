using UnityEngine;
using UnityEngine.SceneManagement;
using Lumenfall.Core;

/// <summary>
/// Resolves room spawn points, player activation/input gating, and initial camera lock area placement.
/// </summary>
public static class PlayerSpawnResolver
{
    /// <summary>
    /// Enables or disables the active <see cref="Player"/> GameObject and synchronizes input state accordingly.
    /// </summary>
    /// <param name="active"><c>true</c> to activate the player GameObject; <c>false</c> to deactivate it.</param>
    /// <param name="enableInput">Whether input should also be enabled when activating the player.</param>
    public static void SetPlayerActive(bool active, bool enableInput = true)
    {
        Player player = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        if (player == null) return;

        player.gameObject.SetActive(active);
        SetPlayerInputEnabled(player, active && enableInput);
    }

    /// <summary>
    /// Enables or disables player input actions on the active <see cref="Player"/> instance.
    /// </summary>
    /// <param name="enabled"><c>true</c> to enable player input actions; <c>false</c> to disable them.</param>
    public static void SetPlayerInputEnabled(bool enabled)
    {
        Player player = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        SetPlayerInputEnabled(player, enabled);
    }

    /// <summary>
    /// Places the <see cref="Player"/> at the resolved <see cref="SpawnPoint"/> in <paramref name="targetScene"/> and notifies camera bounds via <see cref="EventBus"/>.
    /// </summary>
    /// <param name="spawnPointName">Primary spawn point object name requested by the incoming transition.</param>
    /// <param name="defaultSpawnPointName">Fallback spawn point object name when <paramref name="spawnPointName"/> is missing.</param>
    /// <param name="targetScene">Newly loaded destination scene to search for spawn markers and camera zones.</param>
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
                player.transform.position = spawnPoint.transform.position;
                targetPosition = spawnPoint.transform.position;
                if (player.TryGetComponent<Rigidbody2D>(out var rb))
                {
                    rb.position = spawnPoint.transform.position;
                    rb.linearVelocity = Vector2.zero;
                }
            }
            else
            {
                targetPosition = player.transform.position;
            }
        }

        Physics2D.SyncTransforms();

        CameraLockArea area = FindTargetAreaInScene(targetScene, targetPosition);
        if (area != null)
        {
            EventBus.Publish(new CameraForceAreaEvent(area));
        }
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
                SpawnPoint sp = root.GetComponentInChildren<SpawnPoint>(true);
                if (sp != null) return sp.gameObject;
            }
        }

        return null;
    }

    private static CameraLockArea FindTargetAreaInScene(Scene scene, Vector2 position)
    {
        if (!scene.IsValid() || !scene.isLoaded) return null;

        CameraLockArea fallbackArea = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            CameraLockArea[] areas = root.GetComponentsInChildren<CameraLockArea>(true);
            foreach (CameraLockArea area in areas)
            {
                if (fallbackArea == null) fallbackArea = area;

                if (position.x >= area.MinX && position.x <= area.MaxX &&
                    position.y >= area.MinY && position.y <= area.MaxY)
                {
                    return area;
                }
            }
        }

        return fallbackArea;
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
