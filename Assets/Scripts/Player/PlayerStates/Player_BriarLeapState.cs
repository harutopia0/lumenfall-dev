using UnityEngine;

/// <summary>
/// Launches the player diagonally away from a wall with <c>export_alt</c> linear horizontal kickoff
/// deceleration (<c>16 -> 10</c> over <c>0.20s</c>, early unlock at <c>0.10s</c>) and step-hold vertical jump arc.
/// </summary>
public class Player_BriarLeapState : PlayerState
{
    private int jumpDir;
    private float wallLockElapsed;
    private bool wallLocked;
    private float currentHorizontalSpeed;
    private float jumpElapsed;
    private bool isJumpHolding;
    private bool releaseQueued;

    public Player_BriarLeapState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        player.CancelPogoBounce();
        player.canAirGaleStep = true;
        player.canSeraphJump = true;

        jumpDir = -player.facingDir;
        wallLockElapsed = 0f;
        wallLocked = true;
        currentHorizontalSpeed = player.wallJumpKickoffSpeed;
        jumpElapsed = 0f;
        isJumpHolding = true;
        releaseQueued = !input.Player.Jump.IsPressed();

        player.SetVelocity(jumpDir * currentHorizontalSpeed, player.jumpHoldSpeed);
        player.playerVfx.PlayBriarLeapPuffVfx(player.transform.position, jumpDir);
        player.playerAudio?.PlayBriarLeap();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        if (!input.Player.Jump.IsPressed())
        {
            releaseQueued = true;
        }

        float nextY = rb.linearVelocity.y;
        if (isJumpHolding)
        {
            if (player.ceilingDetected)
            {
                isJumpHolding = false;
            }
            else if (releaseQueued && jumpElapsed >= player.jumpMinHoldDuration)
            {
                nextY = 0f;
                isJumpHolding = false;
            }
            else if (jumpElapsed < player.jumpHoldDuration)
            {
                nextY = player.jumpHoldSpeed;
                jumpElapsed += Time.fixedDeltaTime;
            }
            else
            {
                isJumpHolding = false;
            }
        }

        float nextX;
        if (wallLocked)
        {
            wallLockElapsed += Time.fixedDeltaTime;
            float t = player.wallJumpLockDuration > 0f
                ? Mathf.Clamp01(wallLockElapsed / player.wallJumpLockDuration)
                : 1f;
            currentHorizontalSpeed = Mathf.Lerp(player.wallJumpKickoffSpeed, player.moveSpeed, t);
            nextX = jumpDir * currentHorizontalSpeed;

            if (wallLockElapsed >= player.wallJumpLockDuration)
            {
                wallLocked = false;
            }
        }
        else
        {
            nextX = player.moveInput.x != 0f ? player.moveInput.x * player.moveSpeed : 0f;
        }

        player.SetVelocity(nextX, nextY);
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (!input.Player.Jump.IsPressed())
        {
            releaseQueued = true;
        }

        if (wallLocked &&
            wallLockElapsed >= player.wallJumpShortLockDuration &&
            player.moveInput.x != 0f &&
            Mathf.Sign(player.moveInput.x) == -jumpDir)
        {
            wallLocked = false;
        }

        if (player.TryConsumeBufferedSlash())
        {
            stateMachine.ChangeState(player.bladeSlashState);
            return;
        }

        if (!wallLocked && player.wallDetected && rb.linearVelocity.y < 0f && (player.abilities == null || player.abilities.HasBriarGrip))
        {
            stateMachine.ChangeState(player.briarClingState);
            return;
        }

        if (!isJumpHolding)
        {
            if (player.groundDetected && (jumpElapsed > 0.02f || rb.linearVelocity.y <= 0.1f))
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
