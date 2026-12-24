using UnityEngine;

/// <summary>
/// Executes Seraph Wings mid-air double jump matching <c>export_alt</c> <c>DoubleJump()</c>:
/// brief 0.06s wing-flap startup followed by 0.12s upward hold at <c>18.315 u/s</c> and clean release cut.
/// </summary>
public class Player_SeraphJumpState : Player_AiredState
{
    private float elapsed;
    private bool isHolding;
    private bool releaseQueued;

    public Player_SeraphJumpState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        player.CancelPogoBounce();
        player.canSeraphJump = false;
        elapsed = 0f;
        isHolding = true;
        releaseQueued = !input.Player.Jump.IsPressed();

        player.playerVfx.PlaySeraphWingsVfx();
        player.playerAudio?.PlaySeraphJump();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        if (!input.Player.Jump.IsPressed())
        {
            releaseQueued = true;
        }

        elapsed += Time.fixedDeltaTime;

        if (elapsed <= player.seraphJumpStartupDuration)
        {
            return;
        }

        if (!isHolding) return;

        if (player.ceilingDetected)
        {
            isHolding = false;
            return;
        }

        if (releaseQueued)
        {
            player.SetVelocity(rb.linearVelocity.x, 0f);
            isHolding = false;
            return;
        }

        if (elapsed <= player.seraphJumpStartupDuration + player.seraphJumpHoldDuration)
        {
            player.SetVelocity(rb.linearVelocity.x, player.seraphJumpHoldSpeed);
        }
        else
        {
            isHolding = false;
        }
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (!input.Player.Jump.IsPressed())
        {
            releaseQueued = true;
        }

        if (elapsed > player.seraphJumpStartupDuration && !isHolding)
        {
            if (player.groundDetected)
            {
                stateMachine.ChangeState(player.moveInput.x != 0 ? (EntityState)player.runState : player.landState);
                return;
            }

            if (rb.linearVelocity.y < 0f)
            {
                stateMachine.ChangeState(player.fallState);
            }
        }
    }
}
