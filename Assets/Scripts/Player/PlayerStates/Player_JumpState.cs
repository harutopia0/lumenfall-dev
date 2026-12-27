using UnityEngine;

/// <summary>
/// Ascending jump state implementing <c>export_alt</c> step-hold vertical velocity
/// (<c>JUMP_SPEED = 16.65</c> for up to <c>0.18s</c>, cutting to <c>0</c> on release after <c>0.08s</c>).
/// </summary>
public class Player_JumpState : Player_AiredState
{
    private float jumpElapsed;
    private bool isJumpHolding;
    private bool releaseQueued;

    public Player_JumpState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        player.DetachFromPlatform();
        player.CancelPogoBounce();
        jumpElapsed = 0f;
        isJumpHolding = true;
        releaseQueued = !input.Player.Jump.IsPressed();

        player.SetVelocity(rb.linearVelocity.x, player.jumpHoldSpeed);
        player.playerVfx.PlayJumpPuffVfx(rb);
        player.playerAudio?.PlayJump();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        if (!input.Player.Jump.IsPressed())
        {
            releaseQueued = true;
        }

        if (!isJumpHolding) return;

        if (player.ceilingDetected)
        {
            isJumpHolding = false;
            return;
        }

        if (releaseQueued && jumpElapsed >= player.jumpMinHoldDuration)
        {
            player.SetVelocity(rb.linearVelocity.x, 0f);
            isJumpHolding = false;
            return;
        }

        if (jumpElapsed < player.jumpHoldDuration)
        {
            player.SetVelocity(rb.linearVelocity.x, player.jumpHoldSpeed);
            jumpElapsed += Time.fixedDeltaTime;
        }
        else
        {
            isJumpHolding = false;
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

        if (input.Player.Jump.WasPressedThisFrame() && player.canSeraphJump && (player.abilities == null || player.abilities.HasSeraphWings))
        {
            stateMachine.ChangeState(player.seraphJumpState);
            return;
        }

        if (!isJumpHolding)
        {
            if (player.groundDetected && rb.linearVelocity.y <= Mathf.Max(0.1f, player.ActiveLiftVelocityY + 0.1f))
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
