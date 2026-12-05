using UnityEngine;

/// <summary>
/// Relays child Blast_VFX AnimationClip events to the parent <see cref="DesolateDive_Shockwave"/> controller.
/// </summary>
public class ShockwaveAnimationEvents : MonoBehaviour
{
    private DesolateDive_Shockwave shockwave;

    private void Awake()
    {
        shockwave = GetComponentInParent<DesolateDive_Shockwave>();
    }

    /// <summary>
    /// Disables the shockwave hitbox at the Blast impact cutoff frame (matching Quake Blast F2 Deactivate Hit).
    /// </summary>
    public void OnBlastHitboxEnd()
    {
        shockwave?.DisableHitbox();
    }
}
