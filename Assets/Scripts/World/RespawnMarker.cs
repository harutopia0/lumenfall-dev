using UnityEngine;

/// <summary>
/// Marks a respawn coordinate and facing direction for <c>Spawn_Default</c> or <see cref="RestBench"/> reloads.
/// </summary>
public class RespawnMarker : MonoBehaviour
{
    [Tooltip("True if the player should face Right upon respawning at this marker.")]
    public bool respawnFacingRight = true;

    [Tooltip("Optional world-space offset added to this transform's position.")]
    public Vector2 spawnOffset;

    /// <summary>
    /// Returns the world-space respawn coordinate for this marker.
    /// </summary>
    public Vector3 GetRespawnPosition()
    {
        return transform.position + (Vector3)spawnOffset;
    }
}
