using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class LumenGate : MonoBehaviour
{
    public enum GizmoDrawMode
    {
        Wireframe,
        Fill,
        Both
    }

    [Header("Destination")]
    [SerializeField] private string targetSceneName;

    [SerializeField] private string targetSpawnPointName;

    [Header("Gizmos")]
    [SerializeField] private bool showGizmos = true;

    [SerializeField] private GizmoDrawMode drawMode = GizmoDrawMode.Both;

    [SerializeField] private Color gizmoColor = new Color(0f, 0.7f, 1f, 0.25f);

    private Collider2D col;

    private Collider2D Col
    {
        get
        {
            if (col == null) col = GetComponent<Collider2D>();
            return col;
        }
    }

    private bool isTransitioning = false;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isTransitioning) return;

        if (other.CompareTag("Player") || (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player")))
        {
            isTransitioning = true;
            SceneTransitionManager.Instance.TransitionToScene(targetSceneName, targetSpawnPointName);
        }
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;

        if (Col != null)
        {
            if (drawMode == GizmoDrawMode.Fill || drawMode == GizmoDrawMode.Both)
            {
                Gizmos.color = gizmoColor;
                Gizmos.DrawCube(Col.bounds.center, Col.bounds.size);
            }

            if (drawMode == GizmoDrawMode.Wireframe || drawMode == GizmoDrawMode.Both)
            {
                Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.85f);
                Gizmos.DrawWireCube(Col.bounds.center, Col.bounds.size);
            }
        }
    }
}
