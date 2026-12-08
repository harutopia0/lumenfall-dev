using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Charges Crystal Heart / Super Dash while anchored on ground or clinging to a wall, holding in Charged state until button release.
/// </summary>
public class Player_SuperDashChargeState : PlayerState
{
    private float chargeTimer;
    private bool isFromWall;
    private bool isFullyCharged;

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
        isFullyCharged = false;

        rb.gravityScale = 0;
        player.SetVelocity(0, 0);

        anim.SetBool("isWallCharge", isFromWall);
        player.playerVfx.SetSuperDashCharging(true, isFromWall);
        player.playerAudio?.SetSuperDashChargeLoop(true);

        if (player.health != null)
        {
            player.health.OnDamaged += HandleDamagedWhileCharging;
        }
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
    /// Cancels charge on early button release, holds in Charged state once ready, and launches on release.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        bool isHolding = input.Player.SuperDash.IsPressed();

        if (!isFullyCharged)
        {
            if (!isHolding)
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
            if (chargeTimer <= 0f)
            {
                isFullyCharged = true;
                player.vfx?.SetSuperDashFlashing(true);
                player.playerAudio?.PlaySuperDashReady();
                EventBus.Publish(new CameraShakeEvent(0.12f));
            }
        }
        else if (!isHolding)
        {
            stateMachine.ChangeState(player.superDashState);
        }
    }

    /// <summary>
    /// Resets wall-charge animation flags, detaches damage handler, and triggers crystal arch shrink VFX upon exit.
    /// </summary>
    public override void Exit()
    {
        base.Exit();
        if (player.health != null)
        {
            player.health.OnDamaged -= HandleDamagedWhileCharging;
        }
        anim.SetBool("isWallCharge", false);
        player.vfx?.SetSuperDashFlashing(false);
        player.playerVfx.SetSuperDashCharging(false);
        player.playerAudio?.SetSuperDashChargeLoop(false);
        rb.gravityScale = player.defaultGravityScale;
    }

    private void HandleDamagedWhileCharging()
    {
        if (stateMachine.currentState != this) return;
        stateMachine.ChangeState(player.groundDetected ? (EntityState)player.idleState : player.fallState);
    }
}
