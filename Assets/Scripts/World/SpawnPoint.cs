using UnityEngine;

/// <summary>
/// Marks a room entry spawn point and previews the player silhouette gizmo in the Scene view.
/// </summary>
public class SpawnPoint : MonoBehaviour
{
    [Header("Gizmos")]
    [Tooltip("Toggles rendering of spawn point gizmos in the Scene view.")]
    [SerializeField] private bool showGizmos = true;

    [Tooltip("Color and opacity of the character silhouette gizmo.")]
    [SerializeField] private Color gizmoColor = new Color(1f, 0.85f, 0.2f, 0.35f);

    [Header("Player Silhouette")]
    [Tooltip("Sprite used to render the player silhouette shape.")]
    [SerializeField] private Sprite playerSprite;

    [Tooltip("Scale multiplier matching the Player visual transform scale.")]
    [SerializeField] private Vector2 visualScale = new Vector2(1.25f, 1.25f);

    [Tooltip("Offset relative to spawn position to match character visual anchor.")]
    [SerializeField] private Vector2 visualOffset = Vector2.zero;

    private readonly PlayerSilhouetteGizmoDrawer silhouetteDrawer = new PlayerSilhouetteGizmoDrawer();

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
