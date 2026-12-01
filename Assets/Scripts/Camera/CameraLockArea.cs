using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Defines a rectangular camera clamping zone and notifies the camera system via <see cref="EventBus"/> on player entry or exit.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class CameraLockArea : MonoBehaviour
{
    /// <summary>
    /// Scene-view gizmo rendering modes for camera boundary visualization.
    /// </summary>
    public enum GizmoDrawMode
    {
        Wireframe,
        Fill,
        Both
    }

    [Header("Gizmos")]
    [Tooltip("Toggles rendering of boundary gizmos in the Scene view.")]
    [SerializeField] private bool showGizmos = true;

    [Tooltip("Gizmo rendering style (Wireframe, Fill, or Both).")]
    [SerializeField] private GizmoDrawMode drawMode = GizmoDrawMode.Both;

    [Tooltip("Color and opacity of the boundary gizmo.")]
    [SerializeField] private Color gizmoColor = new Color(0f, 1f, 0.5f, 0.2f);

    private BoxCollider2D box;

    private BoxCollider2D Box
    {
        get
        {
            if (box == null) box = GetComponent<BoxCollider2D>();
            return box;
        }
    }

    /// <summary>Gets the world-space minimum X bound of the camera zone.</summary>
    public float MinX => Box.bounds.min.x;

    /// <summary>Gets the world-space maximum X bound of the camera zone.</summary>
    public float MaxX => Box.bounds.max.x;

    /// <summary>Gets the world-space minimum Y bound of the camera zone.</summary>
    public float MinY => Box.bounds.min.y;

    /// <summary>Gets the world-space maximum Y bound of the camera zone.</summary>
    public float MaxY => Box.bounds.max.y;

    /// <summary>Gets the world-space center of the camera zone collider.</summary>
    public Vector2 Center => Box.bounds.center;

    private void Awake()
    {
        box = GetComponent<BoxCollider2D>();
    }

    private void OnDisable()
    {
        EventBus.Publish(new CameraAreaChangedEvent(this, false));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            EventBus.Publish(new CameraAreaChangedEvent(this, true));
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            EventBus.Publish(new CameraAreaChangedEvent(this, false));
        }
    }

    private bool IsPlayer(Collider2D other)
    {
        return other.CompareTag("Player") ||
               (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"));
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;

        if (Box != null)
        {
            if (drawMode == GizmoDrawMode.Fill || drawMode == GizmoDrawMode.Both)
            {
                Gizmos.color = gizmoColor;
                Gizmos.DrawCube(Box.bounds.center, Box.bounds.size);
            }

            if (drawMode == GizmoDrawMode.Wireframe || drawMode == GizmoDrawMode.Both)
            {
                Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.8f);
                Gizmos.DrawWireCube(Box.bounds.center, Box.bounds.size);
            }
        }
    }
}
