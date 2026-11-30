using UnityEngine;

public class Player_SuperDashChargeState : PlayerState
{
    private float chargeTimer;
    private bool isFromWall;

    public override bool CanDashDuringState => false;

    public Player_SuperDashChargeState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        chargeTimer = player.superDashChargeTime;
        isFromWall = player.wallDetected;

        rb.gravityScale = 0;
        player.SetVelocity(0, 0);

        anim.SetBool("isWallCharge", isFromWall);
        player.playerVfx?.SetSuperDashCharging(true, isFromWall);
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        player.SetVelocity(0, 0);
    }

    public override void Update()
    {
        base.Update();

        if (input.Player.SuperDash.WasReleasedThisFrame())
        {
            rb.gravityScale = player.defaultGravityScale;

            if (isFromWall && player.wallDetected)
            {
                stateMachine.ChangeState(player.wallSlideState);
            }
            else
            {
                stateMachine.ChangeState(player.superDashChargeCancelState);
            }
            return;
        }

        chargeTimer -= Time.deltaTime;

        if (chargeTimer <= 0)
        {
            stateMachine.ChangeState(player.superDashState);
        }
    }

    public override void Exit()
    {
        base.Exit();
        anim.SetBool("isWallCharge", false);
        player.playerVfx?.SetSuperDashCharging(false);
    }
}
