using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Trigger hazard for spike tilemaps or spike colliders (Layer 9: Spikes).
/// Deals hazard damage to the player (FSM respawn) and 50 Generic damage to enemies
/// matching export_alt Cave Spikes.
/// </summary>
public class SpikeHazard : MonoBehaviour
{
    [Header("Hazard Settings")]
    [SerializeField] private int damage = 1;
    [Tooltip("Optional explicit respawn point for this spike hazard. Uses nearest active HazardRespawnMarker when unset.")]
    [SerializeField] private HazardRespawnMarker overrideRespawnPoint;

    [Header("Enemy Hazard Settings (export_alt Cave Spikes)")]
    [SerializeField] private bool damageEnemies = true;
    [SerializeField] private float enemyDamage = 50f;
    [SerializeField] private float enemyHitCooldown = 0.25f;
    [SerializeField] private float enemyKnockbackMagnitude = 1f;

    private readonly Dictionary<Enemy_Health, float> nextEnemyHitTime = new Dictionary<Enemy_Health, float>();

    public bool DamageEnemies => damageEnemies;
    public float EnemyDamage => enemyDamage;

    private void OnDisable()
    {
        nextEnemyHitTime.Clear();
    }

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
        if (IsPlayerCollider(other))
        {
            Player player = other.GetComponentInParent<Player>();
            if (player == null || !player.CanTriggerSpikeHazard()) return;

            Vector3 respawnPos = ResolveRespawnPosition(player, player.transform.position);
            player.TriggerSpikeHazard(respawnPos, damage);
            return;
        }

        if (!damageEnemies || enemyDamage <= 0f) return;

        Enemy_Health enemyHealth = other.GetComponent<Enemy_Health>() ?? other.GetComponentInParent<Enemy_Health>();
        if (enemyHealth == null || enemyHealth.IsDead || enemyHealth.ImmuneToSpikeHazards) return;

        float now = Time.time;
        if (nextEnemyHitTime.TryGetValue(enemyHealth, out float nextAllowed) && now < nextAllowed) return;
        nextEnemyHitTime[enemyHealth] = now + Mathf.Max(0.05f, enemyHitCooldown);

        enemyHealth.TakeEnvironmentalSpikeDamage(enemyDamage, transform, Vector2.up, enemyKnockbackMagnitude);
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
