using UnityEngine;

public class Player_DiveLandState : PlayerState
{
    public override bool CanDashDuringState => false;

    public Player_DiveLandState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        player.health.SetInvincible(true);
        rb.gravityScale = player.defaultGravityScale;
        rb.linearVelocity = Vector2.zero;

        if (CameraController.Instance != null)
        {
            CameraController.Instance.AddTrauma(0.75f);
        }

        GameObject shockwave = player.TriggerDiveShockwave();
        if (shockwave == null)
        {
            player.CheckAndBreakFloor();
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        rb.linearVelocity = Vector2.zero;
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (triggerCalled)
        {
            if (player.groundDetected)
            {
                if (player.moveInput.x != 0)
                    stateMachine.ChangeState(player.runState);
                else
                    stateMachine.ChangeState(player.diveToIdleState);
            }
            else
            {
                stateMachine.ChangeState(player.fallState);
            }
        }
    }

    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
        player.health.SetInvincible(false);
    }
}
