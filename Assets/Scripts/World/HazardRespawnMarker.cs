using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Marks a safe ground position where the player respawns after touching a spike hazard.
/// Automatically tracks active markers in loaded scenes to resolve the nearest point without allocations.
/// </summary>
public class HazardRespawnMarker : MonoBehaviour
{
    private static readonly List<HazardRespawnMarker> activeMarkers = new List<HazardRespawnMarker>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        activeMarkers.Clear();
    }

    [Header("Gizmos")]
    [Tooltip("Toggles rendering of hazard respawn marker gizmos in the Scene view.")]
    [SerializeField] private bool showGizmos = true;

    [Tooltip("Color and opacity of the character silhouette gizmo.")]
    [SerializeField] private Color gizmoColor = new Color(0.2f, 0.95f, 0.75f, 0.35f);

    [Header("Player Silhouette")]
    [Tooltip("Sprite used to render the player silhouette shape.")]
    [SerializeField] private Sprite playerSprite;

    [Tooltip("Scale multiplier matching the Player visual transform scale.")]
    [SerializeField] private Vector2 visualScale = new Vector2(1.25f, 1.25f);

    [Tooltip("Offset relative to respawn position to match character visual anchor.")]
    [SerializeField] private Vector2 visualOffset = Vector2.zero;

    private readonly PlayerSilhouetteGizmoDrawer silhouetteDrawer = new PlayerSilhouetteGizmoDrawer();

    /// <summary>
    /// Gets the world-space respawn position marked by this transform.
    /// </summary>
    public Vector3 RespawnPosition => transform.position;

#if UNITY_EDITOR
    private void Reset()
    {
        silhouetteDrawer.AutoAssignPlayerSprite(ref playerSprite);
    }

    private void OnValidate()
    {
        silhouetteDrawer.AutoAssignPlayerSprite(ref playerSprite);
        silhouetteDrawer.RebuildMesh(playerSprite);
    }
#endif

    private void OnEnable()
    {
        if (!activeMarkers.Contains(this))
        {
            activeMarkers.Add(this);
        }
    }

    private void OnDisable()
    {
        activeMarkers.Remove(this);
    }

    /// <summary>
    /// Finds the nearest active <see cref="HazardRespawnMarker"/> to <paramref name="worldPosition"/>.
    /// </summary>
    /// <param name="worldPosition">Reference world position used for distance comparison.</param>
    /// <returns>The closest enabled marker, or <c>null</c> if none are active.</returns>
    public static HazardRespawnMarker FindNearest(Vector2 worldPosition)
    {
        HazardRespawnMarker bestMarker = null;
        float bestSqrDist = float.MaxValue;

        for (int i = activeMarkers.Count - 1; i >= 0; i--)
        {
            HazardRespawnMarker marker = activeMarkers[i];
            if (marker == null)
            {
                activeMarkers.RemoveAt(i);
                continue;
            }

            ConsiderMarker(marker, worldPosition, ref bestMarker, ref bestSqrDist);
        }

#if UNITY_EDITOR
        // In EditMode (and non-[ExecuteAlways] unit tests), OnEnable does not populate activeMarkers.
        if (!Application.isPlaying && bestMarker == null)
        {
            HazardRespawnMarker[] sceneMarkers = FindObjectsByType<HazardRespawnMarker>(FindObjectsInactive.Exclude);
            for (int i = 0; i < sceneMarkers.Length; i++)
            {
                ConsiderMarker(sceneMarkers[i], worldPosition, ref bestMarker, ref bestSqrDist);
            }
        }
#endif

        return bestMarker;
    }

    private static void ConsiderMarker(HazardRespawnMarker marker, Vector2 worldPosition, ref HazardRespawnMarker bestMarker, ref float bestSqrDist)
    {
        if (marker == null || !marker.isActiveAndEnabled) return;

        float sqrDist = ((Vector2)marker.transform.position - worldPosition).sqrMagnitude;
        if (sqrDist < bestSqrDist)
        {
            bestSqrDist = sqrDist;
            bestMarker = marker;
        }
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;

        silhouetteDrawer.Draw(transform, ref playerSprite, visualOffset, visualScale, gizmoColor);
    }

    private void OnDestroy()
    {
        silhouetteDrawer.Dispose();
    }
}
