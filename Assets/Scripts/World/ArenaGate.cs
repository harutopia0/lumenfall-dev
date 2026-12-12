using UnityEngine;

/// <summary>
/// Arena door/gate barrier that locks solid colliders and disables linked <see cref="TransitionPoint"/>
/// triggers during boss, mini-boss, or wave ambush encounters.
/// </summary>
public class ArenaGate : MonoBehaviour
{
    [SerializeField] private Collider2D barrierCollider;
    [SerializeField] private GameObject gateVisual;
    [SerializeField] private TransitionPoint linkedTransition;
    [SerializeField] private bool startLocked;

    /// <summary>Gets whether this gate is currently locked.</summary>
    public bool IsLocked { get; private set; }

    private void Awake()
    {
        if (barrierCollider == null) barrierCollider = GetComponent<Collider2D>();
        SetLocked(startLocked);
    }

    /// <summary>Locks or unlocks the physical barrier, visual, and optional <see cref="TransitionPoint"/>.</summary>
    public void SetLocked(bool locked)
    {
        IsLocked = locked;
        if (barrierCollider != null) barrierCollider.enabled = locked;
        if (gateVisual != null) gateVisual.SetActive(locked);
        if (linkedTransition != null) linkedTransition.enabled = !locked;
    }
}
