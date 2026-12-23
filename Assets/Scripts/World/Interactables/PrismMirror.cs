using UnityEngine;

/// <summary>
/// Two-state optical mirror for Prism Beam reflection puzzles (e.g. Trefoil Sanctum 10).
/// Toggled by <see cref="PrismMirrorBell"/> and persists its state via <see cref="PersistentBoolItem"/>.
/// </summary>
public class PrismMirror : MonoBehaviour
{
    [Header("Reflection Directions (World Space)")]
    [SerializeField] private Vector2 reflectDirectionA = Vector2.down;
    [SerializeField] private Vector2 reflectDirectionB = Vector2.left;
    [SerializeField] private bool isStateB = false;

    [Header("Visual Rotation")]
    [SerializeField] private Transform mirrorVisual;
    [SerializeField] private float angleStateA = 0f;
    [SerializeField] private float angleStateB = 90f;
    [SerializeField] private float rotateSpeed = 360f;

    private float targetAngle;
    private float currentAngle;

    public bool IsStateB => isStateB;
    public Vector2 ActiveReflectDirection => (isStateB ? reflectDirectionB : reflectDirectionA).normalized;

    private void Awake()
    {
        if (mirrorVisual == null) mirrorVisual = transform;
        currentAngle = isStateB ? angleStateB : angleStateA;
        targetAngle = currentAngle;
        ApplyRotationImmediate();

        if (TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = isStateB;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                isStateB = val;
                targetAngle = isStateB ? angleStateB : angleStateA;
                currentAngle = targetAngle;
                ApplyRotationImmediate();
            };
        }
    }

    private void Update()
    {
        if (mirrorVisual == null) return;
        if (Mathf.Approximately(currentAngle, targetAngle)) return;

        currentAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, rotateSpeed * Time.deltaTime);
        ApplyRotationImmediate();
    }

    /// <summary>
    /// Configures directions programmatically (for tests).
    /// </summary>
    public void ConfigureDirections(Vector2 dirA, Vector2 dirB, bool startStateB = false)
    {
        reflectDirectionA = dirA;
        reflectDirectionB = dirB;
        isStateB = startStateB;
        targetAngle = isStateB ? angleStateB : angleStateA;
        currentAngle = targetAngle;
        ApplyRotationImmediate();
    }

    /// <summary>
    /// Toggles between State A and State B reflection angles.
    /// </summary>
    public void ToggleState()
    {
        isStateB = !isStateB;
        targetAngle = isStateB ? angleStateB : angleStateA;
    }

    private void ApplyRotationImmediate()
    {
        if (mirrorVisual == null) return;
        Vector3 euler = mirrorVisual.localEulerAngles;
        euler.z = currentAngle;
        mirrorVisual.localEulerAngles = euler;
    }
}
