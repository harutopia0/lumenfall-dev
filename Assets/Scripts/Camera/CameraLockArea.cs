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

    public const float UnspecifiedBound = -1f;

    [Header("Lock Area Behavior (export_alt Parity)")]
    [Tooltip("If true, this lock area overrides non-priority room zones without erasing them from the stack.")]
    [SerializeField] private bool maxPriority;

    [Tooltip("Prevents vertical look-up scouting from pushing the camera above this zone's top bound.")]
    [SerializeField] private bool preventLookUp;

    [Tooltip("Prevents vertical look-down scouting from pushing the camera below this zone's bottom bound.")]
    [SerializeField] private bool preventLookDown;

    [Tooltip("Locks the vertical camera bound to the vertical center of this zone (boss arena parity).")]
    [SerializeField] private bool lockYToCenter;

    [Header("Explicit Camera Bounds (export_alt Parity, Optional)")]
    [Tooltip("When true, uses cameraXMin/Max and cameraYMin/Max as camera-center limits; values < 0 inherit the outer room zone bound (matching export_alt -1f).")]
    [SerializeField] private bool useExplicitCameraBounds;

    [Tooltip("Minimum camera center X (< 0 inherits outer room bound).")]
    [SerializeField] private float cameraXMin = UnspecifiedBound;

    [Tooltip("Maximum camera center X (< 0 inherits outer room bound).")]
    [SerializeField] private float cameraXMax = UnspecifiedBound;

    [Tooltip("Minimum camera center Y (< 0 inherits outer room bound).")]
    [SerializeField] private float cameraYMin = UnspecifiedBound;

    [Tooltip("Maximum camera center Y (< 0 inherits outer room bound).")]
    [SerializeField] private float cameraYMax = UnspecifiedBound;

    [Header("Camera Zoom Override (Optional)")]
    [Tooltip("When true, smoothly shifts camera Z distance to targetCameraDistanceZ while this zone is active.")]
    [SerializeField] private bool overrideCameraDistanceZ;

    [Tooltip("Target world Z distance while active (e.g., -12.85f expands FOV 70 viewport to 32.0u x 18.0u for boss arenas).")]
    [SerializeField] private float targetCameraDistanceZ = -12.85f;

    [Header("Gizmos")]
    [Tooltip("Toggles rendering of boundary gizmos in the Scene view.")]
    [SerializeField] private bool showGizmos = true;

    [Tooltip("Gizmo rendering style (Wireframe, Fill, or Both).")]
    [SerializeField] private GizmoDrawMode drawMode = GizmoDrawMode.Both;

    [Tooltip("Color and opacity of the boundary gizmo.")]
    [SerializeField] private Color gizmoColor = new Color(0f, 1f, 0.5f, 0.2f);

    private BoxCollider2D box;
    private BoxCollider2D[] allBoxes;

    private BoxCollider2D Box
    {
        get
        {
            if (box == null) box = GetComponent<BoxCollider2D>();
            return box;
        }
    }

    private BoxCollider2D[] AllBoxes
    {
        get
        {
            if (allBoxes == null || allBoxes.Length == 0)
            {
                allBoxes = GetComponents<BoxCollider2D>();
            }
            return allBoxes;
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

    /// <summary>Gets whether explicit per-edge camera-center bounds are enabled (<c>export_alt</c> parity).</summary>
    public bool UseExplicitCameraBounds => useExplicitCameraBounds;

    /// <summary>Gets the explicit minimum camera center X (<c>&lt; 0</c> inherits outer room bound).</summary>
    public float CameraXMin => cameraXMin;

    /// <summary>Gets the explicit maximum camera center X (<c>&lt; 0</c> inherits outer room bound).</summary>
    public float CameraXMax => cameraXMax;

    /// <summary>Gets the explicit minimum camera center Y (<c>&lt; 0</c> inherits outer room bound).</summary>
    public float CameraYMin => cameraYMin;

    /// <summary>Gets the explicit maximum camera center Y (<c>&lt; 0</c> inherits outer room bound).</summary>
    public float CameraYMax => cameraYMax;

    /// <summary>Gets whether this zone overrides the active camera Z distance.</summary>
    public bool OverrideCameraDistanceZ => overrideCameraDistanceZ;

    /// <summary>Gets the target camera Z distance when <see cref="OverrideCameraDistanceZ"/> is enabled.</summary>
    public float TargetCameraDistanceZ => targetCameraDistanceZ;

    /// <summary>Sets the <see cref="MaxPriority"/> flag at runtime or in tests.</summary>
    public void SetMaxPriority(bool value) => maxPriority = value;

    /// <summary>Sets the <see cref="LockYToCenter"/> flag at runtime or in tests.</summary>
    public void SetLockYToCenter(bool value) => lockYToCenter = value;

    /// <summary>Sets the <see cref="PreventLookUp"/> flag at runtime or in tests.</summary>
    public void SetPreventLookUp(bool value) => preventLookUp = value;

    /// <summary>Sets the <see cref="PreventLookDown"/> flag at runtime or in tests.</summary>
    public void SetPreventLookDown(bool value) => preventLookDown = value;

    /// <summary>Configures a camera Z distance zoom override for this zone at runtime or in tests.</summary>
    public void SetCameraDistanceZOverride(bool enable, float distanceZ)
    {
        overrideCameraDistanceZ = enable;
        targetCameraDistanceZ = distanceZ;
    }

    /// <summary>
    /// Enables explicit per-edge camera bounds matching <c>export_alt</c> (<c>&lt; 0</c> inherits outer room bounds).
    /// </summary>
    public void ConfigureExplicitBounds(
        float xMin = UnspecifiedBound,
        float xMax = UnspecifiedBound,
        float yMin = UnspecifiedBound,
        float yMax = UnspecifiedBound)
    {
        useExplicitCameraBounds = true;
        cameraXMin = xMin;
        cameraXMax = xMax;
        cameraYMin = yMin;
        cameraYMax = yMax;
    }

    /// <summary>Gets whether <paramref name="worldPoint"/> lies inside any enabled <see cref="BoxCollider2D"/> on this zone.</summary>
    public bool ContainsPoint(Vector2 worldPoint)
    {
        BoxCollider2D[] boxes = AllBoxes;
        for (int i = 0; i < boxes.Length; i++)
        {
            BoxCollider2D b = boxes[i];
            if (b == null || !b.enabled) continue;
            Bounds bounds = b.bounds;
            if (worldPoint.x >= bounds.min.x && worldPoint.x <= bounds.max.x &&
                worldPoint.y >= bounds.min.y && worldPoint.y <= bounds.max.y)
            {
                return true;
            }
        }
        return false;
    }

    private void Awake()
    {
        box = GetComponent<BoxCollider2D>();
        allBoxes = GetComponents<BoxCollider2D>();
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
        if (IsPlayer(other) && !IsPlayerStillOverlappingAnyBox(other))
        {
            EventBus.Publish(new CameraAreaChangedEvent(this, false));
        }
    }

    private bool IsPlayerStillOverlappingAnyBox(Collider2D other)
    {
        if (other == null || !other.isActiveAndEnabled) return false;
        BoxCollider2D[] boxes = AllBoxes;
        for (int i = 0; i < boxes.Length; i++)
        {
            BoxCollider2D b = boxes[i];
            if (b == null || !b.isActiveAndEnabled) continue;
            if (Physics2D.Distance(b, other).isOverlapped)
            {
                return true;
            }
        }
        return false;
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

                BoxCollider2D[] boxes = GetComponents<BoxCollider2D>();
                if (boxes.Length > 1)
                {
                    Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.45f);
                    for (int i = 1; i < boxes.Length; i++)
                    {
                        if (boxes[i] != null && boxes[i].enabled)
                        {
                            Gizmos.DrawWireCube(boxes[i].bounds.center, boxes[i].bounds.size);
                        }
                    }
                }
            }

            if (useExplicitCameraBounds)
            {
                Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.85f);
                Bounds b = Box.bounds;
                if (cameraYMin >= 0f)
                {
                    Gizmos.DrawLine(new Vector3(b.min.x, cameraYMin, b.center.z), new Vector3(b.max.x, cameraYMin, b.center.z));
                }
                if (cameraYMax >= 0f)
                {
                    Gizmos.DrawLine(new Vector3(b.min.x, cameraYMax, b.center.z), new Vector3(b.max.x, cameraYMax, b.center.z));
                }
                if (cameraXMin >= 0f)
                {
                    Gizmos.DrawLine(new Vector3(cameraXMin, b.min.y, b.center.z), new Vector3(cameraXMin, b.max.y, b.center.z));
                }
                if (cameraXMax >= 0f)
                {
                    Gizmos.DrawLine(new Vector3(cameraXMax, b.min.y, b.center.z), new Vector3(cameraXMax, b.max.y, b.center.z));
                }
            }
        }
    }
}
