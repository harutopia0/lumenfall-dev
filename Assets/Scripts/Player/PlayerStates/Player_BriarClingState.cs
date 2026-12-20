using UnityEngine;

/// <summary>
/// Briar Grip wall cling and slide state matching <c>export_alt</c> <c>WALLSLIDE_SPEED = -8</c>,
/// <c>WALL_STICKY_STEPS = 3</c> (0.06s), and Down-press flip-off detach.
/// </summary>
public class Player_BriarClingState : PlayerState
{
    private float wallUnstickTimer;
    private bool wasDownPressed;

    public Player_BriarClingState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        player.CancelPogoBounce();
        player.canAirGaleStep = true;
        player.canSeraphJump = true;
        wallUnstickTimer = 0f;
        wasDownPressed = player.moveInput.y < -0.5f;

        anim.Play("playerBriarCling", 0, 0f);
        player.playerAudio?.SetBriarClingLoop(true);
    }

    public override void Exit()
    {
        player.playerAudio?.SetBriarClingLoop(false);
        base.Exit();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        HandleWallSlide();
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (input.Player.Jump.WasPressedThisFrame() || player.jumpBufferTimer > 0f)
        {
            player.jumpBufferTimer = 0f;
            stateMachine.ChangeState(player.briarLeapState);
            return;
        }

        bool downPressed = player.moveInput.y < -0.5f;
        if (downPressed && !wasDownPressed)
        {
            player.Flip();
            stateMachine.ChangeState(player.fallState);
            return;
        }
        wasDownPressed = downPressed;

        if (player.moveInput.x != 0f && Mathf.Sign(player.moveInput.x) == -player.facingDir)
        {
            wallUnstickTimer += Time.deltaTime;
            if (wallUnstickTimer >= player.wallStickyDuration)
            {
                player.Flip();
                stateMachine.ChangeState(player.fallState);
                return;
            }
        }
        else
        {
            wallUnstickTimer = 0f;
        }

        if (!player.wallDetected)
        {
            stateMachine.ChangeState(player.fallState);
            return;
        }

        if (player.groundDetected)
        {
            stateMachine.ChangeState(player.idleState);

            if (player.moveInput.x != 0 && player.facingDir != player.moveInput.x)
            {
                player.Flip();
            }
            return;
        }

        if (input.Player.Cast.WasPressedThisFrame() && TryTransitionToSpellState())
        {
            return;
        }

        if (player.TryConsumeBufferedSlash())
        {
            stateMachine.ChangeState(player.briarWallSlashState);
            return;
        }

        if (input.Player.SuperDash.WasPressedThisFrame() && (player.abilities == null || player.abilities.HasAstralSurge))
        {
            stateMachine.ChangeState(player.astralSurgeChargeState);
            return;
        }
    }

    private void HandleWallSlide()
    {
        float targetSlideSpeed = -player.briarClingSpeed;
        float clampedY = rb.linearVelocity.y < targetSlideSpeed ? targetSlideSpeed : rb.linearVelocity.y;
        player.SetVelocity(0f, clampedY);
    }
}
