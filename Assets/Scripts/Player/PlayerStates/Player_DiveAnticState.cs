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
        Player_Spells spells = player.spells;
        stateTimer = spells != null ? spells.DiveAnticDuration : 0.28f;
        hopTimer = wasGroundedOnEnter && spells != null ? spells.DiveHopDuration : 0f;

        rb.gravityScale = 0f;
        if (wasGroundedOnEnter && spells != null)
        {
            rb.linearVelocity = new Vector2(0f, spells.DiveHopForce);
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
