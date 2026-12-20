using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Charges Crystal Heart / Super Dash while anchored on ground or clinging to a wall, holding in Charged state until button release.
/// </summary>
public class Player_AstralSurgeChargeState : PlayerState
{
    private float chargeTimer;
    private bool isFromWall;
    private bool isFullyCharged;

    public override bool CanGaleStepDuringState => false;

    public Player_AstralSurgeChargeState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        chargeTimer = player.astralSurgeChargeTime;
        isFromWall = player.wallDetected;
        isFullyCharged = false;

        rb.gravityScale = 0;
        player.SetVelocity(0, 0);

        anim.SetBool("isWallCharge", isFromWall);
        player.playerVfx.SetAstralSurgeCharging(true, isFromWall);
        player.playerAudio?.SetAstralSurgeChargeLoop(true);
        EventBus.Publish(new CameraRumbleEvent(true, 0.015f));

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
                    stateMachine.ChangeState(player.briarClingState);
                }
                else
                {
                    stateMachine.ChangeState(player.astralSurgeChargeCancelState);
                }
                return;
            }

            chargeTimer -= Time.deltaTime;
            if (chargeTimer <= 0f)
            {
                isFullyCharged = true;
                player.vfx?.SetAstralSurgeFlashing(true);
                player.playerAudio?.PlayAstralSurgeReady();
                EventBus.Publish(new CameraRumbleEvent(false, 0f));
                EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Average));
            }
        }
        else if (!isHolding)
        {
            stateMachine.ChangeState(player.astralSurgeState);
        }
    }

    public override void Exit()
    {
        base.Exit();
        if (player.health != null)
        {
            player.health.OnDamaged -= HandleDamagedWhileCharging;
        }
        anim.SetBool("isWallCharge", false);
        player.vfx?.SetAstralSurgeFlashing(false);
        player.playerVfx.SetAstralSurgeCharging(false);
        player.playerAudio?.SetAstralSurgeChargeLoop(false);
        EventBus.Publish(new CameraRumbleEvent(false, 0f));
        rb.gravityScale = player.defaultGravityScale;
    }

    private void HandleDamagedWhileCharging()
    {
        if (stateMachine.currentState != this) return;
        stateMachine.ChangeState(player.groundDetected ? (EntityState)player.idleState : player.fallState);
    }
}
