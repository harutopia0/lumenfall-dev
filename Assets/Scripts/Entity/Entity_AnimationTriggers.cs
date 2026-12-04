using UnityEngine;

/// <summary>
/// Animator child relay forwarding AnimationClip events to the parent <see cref="Entity"/> and <see cref="Entity_Combat"/>.
/// </summary>
public class Entity_AnimationTriggers : MonoBehaviour
{
    private Entity entity;
    private Entity_Combat entityCombat;

    private void Awake()
    {
        entity = GetComponentInParent<Entity>();
        entityCombat = GetComponentInParent<Entity_Combat>();
    }

    private void CurrentStateTrigger()
    {
        entity?.CurrentState?.AnimationTrigger();
    }

    private void CustomAnimationTrigger(string triggerName)
    {
        entity?.CurrentState?.AnimationTrigger(triggerName);
    }

    private void AttackTrigger()
    {
        entityCombat?.PerformAttack();
    }
}
