using UnityEngine;

public class Player_DiveAnticState : PlayerState
{
    public override bool CanDashDuringState => false;

    private bool wasGroundedOnEnter;
    private float hopTimer;

    public Player_DiveAnticState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        wasGroundedOnEnter = player.groundDetected;
        stateTimer = player.diveAnticDuration;
        hopTimer = wasGroundedOnEnter ? player.diveHopDuration : 0f;

        rb.gravityScale = 0f;
        if (wasGroundedOnEnter)
        {
            rb.linearVelocity = new Vector2(0f, player.diveHopForce);
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        if (hopTimer > 0f)
        {
            hopTimer -= Time.fixedDeltaTime;
            if (hopTimer <= 0f)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (stateTimer <= 0f)
        {
            stateMachine.ChangeState(player.diveFallState);
        }
    }

    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
    }
}
