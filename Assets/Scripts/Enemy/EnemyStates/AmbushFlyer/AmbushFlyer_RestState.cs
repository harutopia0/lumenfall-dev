using UnityEngine;

/// <summary>
/// Hidden resting state for <see cref="Enemy_AmbushFlyer"/> while concealed inside foliage/moss.
/// Disables contact damage and ignores incoming hits until the player enters alert range.
/// </summary>
public class AmbushFlyer_RestState : EnemyState
{
    private readonly Enemy_AmbushFlyer flyer;

    public AmbushFlyer_RestState(Enemy_AmbushFlyer flyer, StateMachine stateMachine, string animBoolName)
        : base(flyer, stateMachine, animBoolName)
    {
        this.flyer = flyer;
    }

    public override void Enter()
    {
        base.Enter();
        flyer.SetInvulnerable(true);
        if (flyer.ContactDamage != null) flyer.ContactDamage.enabled = false;
        flyer.EnemyAudio?.SetMovementLoop(false);
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    public override void Update()
    {
        base.Update();
        if (flyer.TryDetectPlayer(out Transform target, flyer.AlertRadius))
        {
            flyer.SetTarget(target);
            stateMachine.ChangeState(flyer.WakeState);
        }
    }
}
