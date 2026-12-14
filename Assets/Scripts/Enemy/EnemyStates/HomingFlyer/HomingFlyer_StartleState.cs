using UnityEngine;

/// <summary>
/// Brief telegraph startle state for <see cref="Enemy_HomingFlyer"/> before locking into homing chase.
/// </summary>
public class HomingFlyer_StartleState : EnemyState
{
    private readonly Enemy_HomingFlyer flyer;
    private float timer;

    public HomingFlyer_StartleState(Enemy_HomingFlyer flyer, StateMachine stateMachine, string animBoolName)
        : base(flyer, stateMachine, animBoolName)
    {
        this.flyer = flyer;
    }

    public override void Enter()
    {
        base.Enter();
        timer = flyer.StartleDuration;
        if (flyer.Target != null) flyer.ForceFaceTarget(flyer.Target.position);
        flyer.EnemyAudio?.PlayAlert();
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            stateMachine.ChangeState(flyer.ChaseState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        flyer.SetMovementVelocity(0f, 0f, allowFlip: false);
    }
}
