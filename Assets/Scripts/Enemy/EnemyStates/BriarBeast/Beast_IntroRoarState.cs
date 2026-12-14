using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Encounter intro roar state for <see cref="Boss_BriarBeast"/> (export_alt roar-antic -> roar -> roar-end).
/// </summary>
public class Beast_IntroRoarState : EnemyState
{
    private readonly Boss_BriarBeast beast;
    private int phase; // 0 = roarAntic, 1 = roar, 2 = roarEnd
    private float timer;

    public Beast_IntroRoarState(Boss_BriarBeast beast, StateMachine stateMachine, string animBoolName)
        : base(beast, stateMachine, animBoolName)
    {
        this.beast = beast;
    }

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        timer = 0.25f;
        beast.SetInvulnerable(true);
        beast.SetExclusiveAnimBool("roarAntic");
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    public override void Exit()
    {
        base.Exit();
        beast.SetInvulnerable(false);
        beast.ClearAllAnimBools();
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;
        if (phase == 0 && timer <= 0f)
        {
            phase = 1;
            timer = 0.55f;
            beast.SetExclusiveAnimBool("roar");
            EventBus.Publish(new CameraShakeEvent(0.55f));
        }
        else if (phase == 1 && timer <= 0f)
        {
            phase = 2;
            timer = 0.25f;
            beast.SetExclusiveAnimBool("roarEnd");
        }
        else if (phase == 2 && timer <= 0f)
        {
            stateMachine.ChangeState(beast.ScuttleState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        float vy = rb != null ? rb.linearVelocity.y : 0f;
        beast.SetMovementVelocity(0f, vy, allowFlip: false);
    }
}
