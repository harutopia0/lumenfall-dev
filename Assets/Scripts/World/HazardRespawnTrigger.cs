using UnityEngine;

/// <summary>
/// Trigger zone that records the paired <see cref="HazardRespawnMarker"/>
/// as the player's active hazard respawn coordinate upon entry.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class HazardRespawnTrigger : MonoBehaviour
{
    [Header("Respawn Checkpoint")]
    [Tooltip("Safe ground marker where the player respawns after passing through this trigger.")]
    [SerializeField] private HazardRespawnMarker respawnMarker;

    [Tooltip("If enabled, this trigger records its respawn marker only once per scene load.")]
    [SerializeField] private bool fireOnce;

    [Header("Gizmos")]
    [Tooltip("Toggles always-visible trigger wireframe and marker connector gizmos in the Scene view.")]
    [SerializeField] private bool showGizmos = true;

    private bool inactive;

    /// <summary>
    /// Gets the assigned safe respawn marker targeted by this trigger zone.
    /// </summary>
    public HazardRespawnMarker RespawnMarker => respawnMarker;

    private void Awake()
    {
        if (respawnMarker == null)
        {
            Debug.LogWarning($"{name} does not have a HazardRespawnMarker assigned.", this);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (inactive || other == null || respawnMarker == null) return;

        Player player = ResolvePlayer(other);
        if (player == null) return;

        player.SetHazardRespawn(respawnMarker.RespawnPosition);
        if (fireOnce)
        {
            inactive = true;
        }
    }

    /// <summary>
    /// Assigns the target <see cref="HazardRespawnMarker"/> from code or Editor setup utilities.
    /// </summary>
    /// <param name="marker">Marker defining the safe ground respawn coordinate.</param>
    public void Configure(HazardRespawnMarker marker, bool triggerOnce = false)
    {
        respawnMarker = marker;
        fireOnce = triggerOnce;
        inactive = false;
    }

    private static Player ResolvePlayer(Collider2D other)
    {
        bool isPlayerTagged = other.CompareTag("Player")
            || (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"));
        return isPlayerTagged ? other.GetComponentInParent<Player>() : null;
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;
        DrawTriggerGizmos(selected: false);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;
        DrawTriggerGizmos(selected: true);
    }

    private void DrawTriggerGizmos(bool selected)
    {
        Color wireColor = new Color(0.2f, 0.95f, 0.75f, selected ? 1f : 0.7f);
        Color fillColor = new Color(0.2f, 0.95f, 0.75f, 0.14f);
        Color lineColor = selected ? Color.cyan : new Color(0.2f, 0.95f, 0.75f, 0.6f);

        TriggerGizmoDrawer.DrawTriggerGizmo(
            transform,
            GetComponent<Collider2D>(),
            wireColor,
            fillColor,
            selected,
            respawnMarker != null ? respawnMarker.transform : null,
            lineColor);
    }
}
