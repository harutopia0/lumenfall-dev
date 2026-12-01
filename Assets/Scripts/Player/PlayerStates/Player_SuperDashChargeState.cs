using UnityEngine;

/// <summary>
/// Charges Crystal Heart / Super Dash while anchored on ground or clinging to a wall before launch.
/// </summary>
public class Player_SuperDashChargeState : PlayerState
{
    private float chargeTimer;
    private bool isFromWall;

    /// <summary>
    /// Gets whether dashing is permitted while charging Super Dash; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    /// <summary>
    /// Initializes a new Super Dash charge state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_SuperDashChargeState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Locks gravity/velocity, sets wall vs ground charge parameters, and starts crystal arch wave VFX.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        chargeTimer = player.superDashChargeTime;
        isFromWall = player.wallDetected;

        rb.gravityScale = 0;
        player.SetVelocity(0, 0);

        anim.SetBool("isWallCharge", isFromWall);
        player.playerVfx.SetSuperDashCharging(true, isFromWall);
    }

    /// <summary>
    /// Keeps the charging player anchored in place throughout physics steps.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        player.SetVelocity(0, 0);
    }

    /// <summary>
    /// Cancels charge on early button release or launches into <see cref="Player.superDashState"/> once fully charged.
    /// </summary>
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

    /// <summary>
    /// Resets wall-charge animation flags and triggers crystal arch shrink VFX upon exit.
    /// </summary>
    public override void Exit()
    {
        base.Exit();
        anim.SetBool("isWallCharge", false);
        player.playerVfx.SetSuperDashCharging(false);
    }
}
