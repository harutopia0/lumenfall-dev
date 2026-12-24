using UnityEngine;

/// <summary>
/// Shared grounded state handling spell casting, Focus entry, falling off ledges, buffered jumps, attacks, and Super Dash.
/// </summary>
public class Player_GroundedState : PlayerState
{
    private bool wasUpHeld;
    private bool wasDownHeld;

    /// <summary>
    /// Initializes a new grounded state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_GroundedState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Restores air-dash and double-jump availability upon entering any grounded state.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        wasUpHeld = player.moveInput.y > 0.5f;
        wasDownHeld = player.moveInput.y < -0.5f;
        player.canAirGaleStep = true;
        player.canSeraphJump = true;
        player.ResetFallTimer();

    }

    /// <summary>
    /// Checks grounded ability inputs and transition conditions for spells, Focus, falling, jumping, slashing, and Super Dash.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        bool isUpHeld = player.moveInput.y > 0.5f;
        bool upPressedThisFrame = isUpHeld && !wasUpHeld;
        wasUpHeld = isUpHeld;

        bool isDownHeld = player.moveInput.y < -0.5f;
        bool downPressedThisFrame = isDownHeld && !wasDownHeld;
        wasDownHeld = isDownHeld;

        if (upPressedThisFrame)
        {
            if (player.CurrentDoor != null && player.CurrentDoor.TryTriggerDoor(player))
            {
                return;
            }

            if (player.CurrentInteractable != null && player.CurrentInteractable.TryInteract(player))
            {
                return;
            }

            if (player.NearBench && player.CurrentBench != null && player.CurrentBench.TrySit(player))
            {
                return;
            }
        }
        else if (downPressedThisFrame)
        {
            if (player.NearBench && player.CurrentBench != null && player.CurrentBench.TrySit(player))
            {
                return;
            }
        }

        if (input.Player.Cast.WasPressedThisFrame())
        {
            if (TryTransitionToSpellState()) return;
        }

        if (input.Player.Focus.WasPressedThisFrame()
            && player.lumen != null
            && player.lumen.HasEnoughLumen(player.lumen.MendLumenCost))
        {
            stateMachine.ChangeState(player.lumenMendChargeState);
            return;
        }

        if (rb.linearVelocity.y < 0 && !player.groundDetected && !player.IsRidingLift)
        {
            stateMachine.ChangeState(player.fallState);
            return;
        }

        if (player.jumpBufferTimer > 0 && !player.ceilingDetected)
        {
            player.jumpBufferTimer = 0;
            player.coyoteTimer = 0;
            stateMachine.ChangeState(player.jumpState);
            return;
        }

        if (player.TryConsumeBufferedSlash())
        {
            stateMachine.ChangeState(player.bladeSlashState);
            return;
        }

        if (input.Player.SuperDash.WasPressedThisFrame() && (player.abilities == null || player.abilities.HasAstralSurge))
        {
            stateMachine.ChangeState(player.astralSurgeChargeState);
            return;
        }
    }
}
