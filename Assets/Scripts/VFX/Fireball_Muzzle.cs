using UnityEngine;

// Animation event bridge mounted on the fireball muzzle VFX prefab to spawn the projectile at peak cast frame.
public class Fireball_Muzzle : MonoBehaviour
{
    private Player_Spells spells;

    // Binds the owning Player_Spells component that spawns the fireball projectile.
    public void Setup(Player_Spells spellsRef)
    {
        spells = spellsRef;
    }

    // Invoked by the fireballBlast AnimationClip event to fire the projectile.
    public void SpawnFireballTrigger()
    {
        if (spells != null)
        {
            spells.SpawnFireballProjectile();
        }
    }
}
