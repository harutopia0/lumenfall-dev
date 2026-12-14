using UnityEngine;

/// <summary>
/// Emerge sequence for <see cref="Enemy_AmbushFlyer"/>: WakePause -> Shake -> Appear + MoveUp -> Fly.
/// </summary>
public class AmbushFlyer_WakeState : EnemyState
{
    private readonly Enemy_AmbushFlyer flyer;
    private float timer;
    private int phase; // 0 = shake, 1 = appear + rise

    public AmbushFlyer_WakeState(Enemy_AmbushFlyer flyer, StateMachine stateMachine, string animBoolName)
        : base(flyer, stateMachine, animBoolName)
    {
        this.flyer = flyer;
    }

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        timer = flyer.WakePauseDuration + flyer.ShakeDuration;
        flyer.SetExclusiveAnimBool("shake");
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    public override void Exit()
    {
        base.Exit();
        flyer.SetAnimBoolSafe("shake", false);
        flyer.SetAnimBoolSafe("appear", false);
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;
        if (phase == 0 && timer <= 0f)
        {
            phase = 1;
            timer = flyer.AppearDuration;
            flyer.SetExclusiveAnimBool("appear");
            flyer.SetInvulnerable(false);
            if (flyer.ContactDamage != null) flyer.ContactDamage.enabled = true;
            flyer.PlayEmergeSfx();
        }
        else if (phase == 1 && timer <= 0f)
        {
            stateMachine.ChangeState(flyer.FlyState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (phase == 1)
        {
            Vector2 riseVel = flyer.DeflectFlyVelocityFromWalls(new Vector2(0f, flyer.EmergeRiseSpeed), 0.75f);
            flyer.SetMovementVelocity(riseVel.x, Mathf.Max(0f, riseVel.y), allowFlip: false);
        }
        else
        {
            flyer.SetMovementVelocity(0f, 0f, allowFlip: false);
        }
    }
}
