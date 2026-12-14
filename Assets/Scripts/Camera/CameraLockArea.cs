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

    [Header("Lock Area Behavior (export_alt Parity)")]
    [Tooltip("If true, this lock area overrides non-priority room zones without erasing them from the stack.")]
    [SerializeField] private bool maxPriority;

    [Tooltip("Prevents vertical look-up scouting from pushing the camera above this zone's top bound.")]
    [SerializeField] private bool preventLookUp;

    [Tooltip("Prevents vertical look-down scouting from pushing the camera below this zone's bottom bound.")]
    [SerializeField] private bool preventLookDown;

    [Tooltip("Locks the vertical camera bound to the vertical center of this zone (boss arena parity).")]
    [SerializeField] private bool lockYToCenter;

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

    /// <summary>Gets whether this zone overrides lower-priority room zones without erasing them.</summary>
    public bool MaxPriority => maxPriority;

    /// <summary>Gets whether look-up scouting is clamped inside this zone.</summary>
    public bool PreventLookUp => preventLookUp;

    /// <summary>Gets whether look-down scouting is clamped inside this zone.</summary>
    public bool PreventLookDown => preventLookDown;

    /// <summary>Gets whether the vertical camera bound locks to the zone's center Y.</summary>
    public bool LockYToCenter => lockYToCenter;

    /// <summary>Sets the <see cref="MaxPriority"/> flag at runtime or in tests.</summary>
    public void SetMaxPriority(bool value) => maxPriority = value;

    /// <summary>Sets the <see cref="LockYToCenter"/> flag at runtime or in tests.</summary>
    public void SetLockYToCenter(bool value) => lockYToCenter = value;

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

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!isActiveAndEnabled || Box == null || !Box.isActiveAndEnabled) return;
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
