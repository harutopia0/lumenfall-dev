using UnityEngine;

/// <summary>
/// Relays child shockwave AnimationClip events to the parent <see cref="Starfall_Shockwave"/> controller.
/// </summary>
public class StarfallShockwaveEvents : MonoBehaviour
{
    private Starfall_Shockwave shockwave;

    private void Awake()
    {
        shockwave = GetComponentInParent<Starfall_Shockwave>();
    }

    /// <summary>
    /// Enables the shockwave hitbox at the active impact frame (used by Abyssal Cataclysm Wave 2 Mega).
    /// </summary>
    public void OnShockwaveHitboxStart()
    {
        shockwave?.EnableHitbox();
    }

    /// <summary>
    /// Disables the shockwave trigger hitbox when the shockwave animation passes its active cutoff frame.
    /// </summary>
    public void OnShockwaveHitboxEnd()
    {
        shockwave?.DisableHitbox();
    }
}
