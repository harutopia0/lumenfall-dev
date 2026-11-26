using UnityEngine;

public class Player_DiveAnticState : PlayerState
{
    public override bool CanDashDuringState => false;

    private bool wasGroundedOnEnter;
    private float hopTimer;
    private const float HOP_DURATION = 0.12f;
    private const float ANTIC_TOTAL_DURATION = 0.28f;

    public Player_DiveAnticState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        wasGroundedOnEnter = player.groundDetected;
        stateTimer = ANTIC_TOTAL_DURATION;
        hopTimer = wasGroundedOnEnter ? HOP_DURATION : 0f;

        rb.gravityScale = 0f;
        if (wasGroundedOnEnter)
        {
            rb.linearVelocity = new Vector2(0f, 9.5f);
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
    }
}
