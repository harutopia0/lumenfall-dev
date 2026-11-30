using UnityEngine;

public class SpikeHazard : MonoBehaviour
{
    [Header("Hazard Settings")]
    [SerializeField] private int damage = 1;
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

        Vector3 respawnPos = ResolveRespawnPosition(player.transform.position);
        player.TriggerSpikeHazard(respawnPos, damage);
    }

    private Vector3 ResolveRespawnPosition(Vector3 fallbackPosition)
    {
        if (overrideRespawnPoint != null)
        {
            return overrideRespawnPoint.RespawnPosition;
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
