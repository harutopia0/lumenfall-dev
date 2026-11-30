using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Marks a safe ground position where the player respawns after touching a spike hazard.
/// Automatically tracks active markers in loaded scenes to resolve the nearest point without allocations.
/// </summary>
public class HazardRespawnMarker : MonoBehaviour
{
    private static readonly List<HazardRespawnMarker> activeMarkers = new List<HazardRespawnMarker>();

    [Header("Gizmos")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private Color gizmoColor = new Color(0.2f, 0.95f, 0.75f, 0.85f);

    public Vector3 RespawnPosition => transform.position;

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
    /// Returns the nearest active HazardRespawnMarker to the specified world position, or null if none exist.
    /// </summary>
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

            if (!marker.isActiveAndEnabled) continue;

            float sqrDist = ((Vector2)marker.transform.position - worldPosition).sqrMagnitude;
            if (sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                bestMarker = marker;
            }
        }

        return bestMarker;
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;

        Vector3 pos = transform.position;
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(pos, 0.25f);
        Gizmos.DrawLine(pos + Vector3.up * 0.6f, pos + Vector3.down * 0.1f);
        Gizmos.DrawLine(pos + Vector3.left * 0.35f, pos + Vector3.right * 0.35f);
    }
}
