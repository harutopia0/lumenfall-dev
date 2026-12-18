using UnityEngine;

/// <summary>
/// Launches the player diagonally away from a wall with brief steering lockout and variable jump cut.
/// </summary>
public class Player_BriarLeapState : PlayerState
{
    private int jumpDir;
    private bool isJumpCut;
    private float pushOffTimer;

    public Player_BriarLeapState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        player.canAirGaleStep = true;
        player.canSeraphJump = true;

        jumpDir = -player.facingDir;
        pushOffTimer = player.briarLeapPushOffDuration;
        isJumpCut = false;

        player.SetVelocity(jumpDir * player.briarLeapForce.x, player.briarLeapForce.y);

        player.playerVfx.PlayBriarLeapPuffVfx(player.transform.position, jumpDir);
        player.playerAudio?.PlayBriarLeap();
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
            player.SetVelocity(jumpDir * player.briarLeapForce.x, rb.linearVelocity.y);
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

        if (player.TryConsumeBufferedSlash())
        {
            stateMachine.ChangeState(player.bladeSlashState);
            return;
        }

        if (pushOffTimer <= 0 && player.wallDetected && rb.linearVelocity.y < 0 && (player.abilities == null || player.abilities.HasBriarGrip))
        {
            stateMachine.ChangeState(player.briarClingState);
            return;
        }

        if (rb.linearVelocity.y < 0)
        {
            stateMachine.ChangeState(player.fallState);
        }
    }
}
