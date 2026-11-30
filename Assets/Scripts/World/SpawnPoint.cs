using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    [Header("Gizmos")]
    [SerializeField] private bool showGizmos = true;

    [SerializeField] private Color gizmoColor = new Color(1f, 0.85f, 0.2f, 0.35f);

    [Header("Player Silhouette")]
    [SerializeField] private Sprite playerSprite;

    [SerializeField] private Vector2 visualScale = new Vector2(1.25f, 1.25f);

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
