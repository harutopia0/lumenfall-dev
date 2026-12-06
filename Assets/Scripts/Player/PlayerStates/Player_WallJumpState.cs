using UnityEngine;

/// <summary>
/// Launches the player diagonally away from a wall with brief steering lockout and variable jump cut.
/// </summary>
public class Player_WallJumpState : PlayerState
{
    private int jumpDir;
    private bool isJumpCut;
    private float pushOffTimer;

    /// <summary>
    /// Initializes a new wall jump state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_WallJumpState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Restores air movement charges, applies opposite wall-jump impulse, and spawns wall-jump puff VFX.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        player.canAirDash = true;
        player.canDoubleJump = true;

        jumpDir = -player.facingDir;
        pushOffTimer = player.wallJumpPushOffDuration;
        isJumpCut = false;

        player.SetVelocity(jumpDir * player.wallJumpForce.x, player.wallJumpForce.y);

        player.playerVfx.PlayWallJumpPuffVfx(player.transform.position, jumpDir);
        player.playerAudio?.PlayWallJump();
    }

    /// <summary>
    /// Maintains forced push-off horizontal velocity during lockout, applies jump-cut, and restores air steering afterward.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        pushOffTimer -= Time.fixedDeltaTime;

        if (!isJumpCut && !input.Player.Jump.IsPressed() && rb.linearVelocity.y > 0)
        {
            isJumpCut = true;
            player.SetVelocity(rb.linearVelocity.x, rb.linearVelocity.y * player.jumpCutMultiplier);
        }

        if (pushOffTimer > 0)
        {
            player.SetVelocity(jumpDir * player.wallJumpForce.x, rb.linearVelocity.y);
        }
        else
        {
            if (player.moveInput.x != 0)
            {
                player.SetVelocity(player.moveInput.x * player.moveSpeed, rb.linearVelocity.y);
            }
            else
            {
                player.SetVelocity(0, rb.linearVelocity.y);
            }
        }
    }

    /// <summary>
    /// Handles mid-air slash transition and switches to wall slide or fall when descending.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (input.Player.Attack.WasPressedThisFrame() && player.CanSlash())
        {
            stateMachine.ChangeState(player.slashState);
            return;
        }

        if (pushOffTimer <= 0 && player.wallDetected && rb.linearVelocity.y < 0)
        {
            stateMachine.ChangeState(player.wallSlideState);
            return;
        }

        if (rb.linearVelocity.y < 0)
        {
            stateMachine.ChangeState(player.fallState);
        }
    }
}
