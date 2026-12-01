using UnityEngine;

/// <summary>
/// Animation event bridge mounted on the fireball muzzle VFX prefab to spawn the projectile at peak cast frame.
/// </summary>
public class Fireball_Muzzle : MonoBehaviour
{
    private Player_Spells spells;

    /// <summary>
    /// Binds the owning <see cref="Player_Spells"/> component responsible for spawning the fireball projectile.
    /// </summary>
    /// <param name="spellsRef">Owning player spells component.</param>
    public void Setup(Player_Spells spellsRef)
    {
        spells = spellsRef;
    }

    /// <summary>
    /// Invoked by the fireballBlast AnimationClip event to spawn and launch the projectile.
    /// </summary>
    public void SpawnFireballTrigger()
    {
        if (spells != null)
        {
            spells.SpawnFireballProjectile();
        }
    }
}
