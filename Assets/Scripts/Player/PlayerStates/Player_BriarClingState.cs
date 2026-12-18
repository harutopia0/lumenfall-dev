using UnityEngine;

public class Player_BriarClingState : PlayerState
{
    public Player_BriarClingState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        player.canAirGaleStep = true;
        player.canSeraphJump = true;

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

        if (input.Player.Jump.WasPressedThisFrame())
        {
            stateMachine.ChangeState(player.briarLeapState);
            return;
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
        float targetSlideSpeed = (player.moveInput.y < 0) ? -player.briarClingFastSpeed : -player.briarClingSpeed;

        if (rb.linearVelocity.y < targetSlideSpeed)
        {
            player.SetVelocity(0, targetSlideSpeed);
        }
        else
        {
            player.SetVelocity(0, rb.linearVelocity.y);
        }
    }

}
