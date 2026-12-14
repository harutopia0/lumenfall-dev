using UnityEngine;

/// <summary>
/// Executes a Hollow Knight-style wall-slide nail slash (<c>WallSlash</c>) swinging outward away
/// from the clung wall while preserving wall-slide vertical clamping and <c>0.1s</c> recovery cancels.
/// </summary>
public class Player_WallSlashState : PlayerState
{
    private readonly Entity_Combat combat;
    private SpriteRenderer bodySr;
    private float slashElapsed;
    private bool appliedFlipX;

    public override bool CanDashDuringState => player.nailSlash != null
        ? player.nailSlash.CanCancelRecovery(slashElapsed)
        : slashElapsed >= 0.1f;

    public Player_WallSlashState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
        combat = player.GetComponent<Entity_Combat>();
    }

    public override void Enter()
    {
        base.Enter();
        slashElapsed = 0f;

        NailSlashProfile profile = player.nailSlash != null
            ? player.nailSlash.StartSlash(NailSlashType.WallSlash)
            : NailSlashConfig.CreateDefaultProfile(NailSlashType.WallSlash);

        appliedFlipX = profile.flipsBodySpriteX;
        bodySr = player.anim != null ? player.anim.GetComponent<SpriteRenderer>() : player.GetComponentInChildren<SpriteRenderer>();
        if (appliedFlipX && bodySr != null)
        {
            bodySr.flipX = true;
        }

        player.playerAudio?.SetWallSlideLoop(true);
    }

    public override void Exit()
    {
        if (appliedFlipX && bodySr != null)
        {
            bodySr.flipX = false;
            appliedFlipX = false;
        }

        if (player.nailSlash != null)
        {
            player.nailSlash.StopSlash();
        }
        else
        {
            combat?.CancelSlashWindow();
            player.playerVfx?.StopSlashVfx();
        }

        player.playerAudio?.SetWallSlideLoop(false);
        base.Exit();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        combat?.TickSlashWindow();

        float targetSlideSpeed = player.moveInput.y < 0 ? -player.wallSlideFastSpeed : -player.wallSlideSpeed;
        float vy = rb.linearVelocity.y < targetSlideSpeed ? targetSlideSpeed : rb.linearVelocity.y;
        rb.linearVelocity = new Vector2(0f, vy);
    }

    public override void Update()
    {
        slashElapsed += Time.deltaTime;
        base.Update();

        if (stateMachine.currentState != this) return;

        if (!player.wallDetected)
        {
            stateMachine.ChangeState(player.fallState);
            return;
        }

        if (player.groundDetected)
        {
            stateMachine.ChangeState(player.idleState);
            return;
        }

        bool canCancelRecovery = player.nailSlash != null
            ? player.nailSlash.CanCancelRecovery(slashElapsed)
            : slashElapsed >= 0.1f;

        if (canCancelRecovery)
        {
            if (input.Player.Jump.WasPressedThisFrame())
            {
                stateMachine.ChangeState(player.wallJumpState);
                return;
            }

            if (input.Player.SuperDash.WasPressedThisFrame())
            {
                stateMachine.ChangeState(player.superDashChargeState);
                return;
            }
        }

        if (triggerCalled)
        {
            stateMachine.ChangeState(player.wallSlideState);
        }
    }
}
