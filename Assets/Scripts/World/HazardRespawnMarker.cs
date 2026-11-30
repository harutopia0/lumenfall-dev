using System.Collections.Generic;
using UnityEngine;

public class HazardRespawnMarker : MonoBehaviour
{
    private static readonly List<HazardRespawnMarker> activeMarkers = new List<HazardRespawnMarker>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        activeMarkers.Clear();
    }

    [Header("Gizmos")]
    [SerializeField] private bool showGizmos = true;

    [SerializeField] private Color gizmoColor = new Color(0.2f, 0.95f, 0.75f, 0.35f);

    [Header("Player Silhouette")]
    [SerializeField] private Sprite playerSprite;

    [SerializeField] private Vector2 visualScale = new Vector2(1.25f, 1.25f);

    [SerializeField] private Vector2 visualOffset = Vector2.zero;

    private readonly PlayerSilhouetteGizmoDrawer silhouetteDrawer = new PlayerSilhouetteGizmoDrawer();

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

        silhouetteDrawer.Draw(transform, ref playerSprite, visualOffset, visualScale, gizmoColor);
    }

    private void OnDestroy()
    {
        silhouetteDrawer.Dispose();
    }
}
