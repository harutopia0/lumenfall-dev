using UnityEngine;

/// <summary>
/// Trigger hazard for spike tilemaps or spike colliders (Layer 9: Spikes).
/// Deals hazard damage to the player and triggers FSM respawn to the nearest <see cref="HazardRespawnMarker"/>.
/// </summary>
public class SpikeHazard : MonoBehaviour
{
    [Header("Hazard Settings")]
    [SerializeField] private int damage = 1;
    [Tooltip("Optional explicit respawn point for this spike hazard. Uses nearest active HazardRespawnMarker when unset.")]
    [SerializeField] private HazardRespawnMarker overrideRespawnPoint;

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryTriggerHazard(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryTriggerHazard(other);
    }

    private void TryTriggerHazard(Collider2D other)
    {
        if (other == null) return;
        if (!IsPlayerCollider(other)) return;

        Player player = other.GetComponentInParent<Player>();
        if (player == null || !player.CanTriggerSpikeHazard()) return;

        Vector3 respawnPos = ResolveRespawnPosition(player, player.transform.position);
        player.TriggerSpikeHazard(respawnPos, damage);
    }

    /// <summary>
    /// Resolves the hazard respawn position by checkpoint priority:
    /// explicit override -> last HazardRespawnTrigger/gate checkpoint -> nearest marker -> room spawn -> fallback.
    /// </summary>
    /// <param name="player">Player contacting the hazard.</param>
    /// <param name="fallbackPosition">Fallback world position when no checkpoint or marker exists.</param>
    /// <returns>Safe respawn world coordinate.</returns>
    public Vector3 ResolveRespawnPosition(Player player, Vector3 fallbackPosition)
    {
        if (overrideRespawnPoint != null)
        {
            return overrideRespawnPoint.RespawnPosition;
        }

        if (player != null && player.LastHazardRespawnPosition.HasValue)
        {
            return player.LastHazardRespawnPosition.Value;
        }

        HazardRespawnMarker nearest = HazardRespawnMarker.FindNearest(fallbackPosition);
        if (nearest != null)
        {
            return nearest.RespawnPosition;
        }

        SpawnPoint roomSpawn = FindAnyObjectByType<SpawnPoint>();
        if (roomSpawn != null)
        {
            return roomSpawn.transform.position;
        }

        return fallbackPosition;
    }

    private static bool IsPlayerCollider(Collider2D other)
    {
        return other.CompareTag("Player") ||
               (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"));
    }
}
