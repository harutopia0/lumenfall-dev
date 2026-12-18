using UnityEngine;

/// <summary>
/// Relays child Slash_VFX AnimationClip events to the parent <see cref="Entity_Combat"/> controller.
/// </summary>
public class BladeSlashVfxAnimationEvents : MonoBehaviour
{
    private Entity_Combat combat;

    private void Awake()
    {
        combat = GetComponentInParent<Entity_Combat>();
    }

    /// <summary>
    /// Activates the melee slash hitbox window on the first visible slash arc frame.
    /// </summary>
    public void OnSlashHitboxStart()
    {
        combat?.BeginSlashWindow();
    }

    /// <summary>
    /// Ends the melee slash hitbox window once the slash arc completes.
    /// </summary>
    public void OnSlashHitboxEnd()
    {
        combat?.EndSlashWindow();
    }
}
