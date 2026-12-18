using UnityEngine;

/// <summary>
/// Executes a Hollow Knight-style wall-slide nail slash (<c>WallSlash</c>) swinging outward away
/// from the clung wall while preserving wall-slide vertical clamping and <c>0.1s</c> recovery cancels.
/// </summary>
public class Player_BriarWallSlashState : PlayerState
{
    private readonly Entity_Combat combat;
    private float slashElapsed;

    public override bool CanGaleStepDuringState => player.bladeSlash != null
        ? player.bladeSlash.CanCancelRecovery(slashElapsed)
        : slashElapsed >= 0.1f;

    public Player_BriarWallSlashState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
        combat = player.GetComponent<Entity_Combat>();
    }

    public override void Enter()
    {
        base.Enter();
        slashElapsed = 0f;

        if (player.bladeSlash != null)
        {
            player.bladeSlash.StartSlash(BladeSlashType.WallSlash);
        }

        player.playerAudio?.SetBriarClingLoop(true);
    }

    public override void Exit()
    {
        if (player.bladeSlash != null)
        {
            player.bladeSlash.StopSlash();
        }
        else
        {
            combat?.CancelSlashWindow();
            player.playerVfx?.StopSlashVfx();
        }

        player.playerAudio?.SetBriarClingLoop(false);
        base.Exit();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        combat?.TickSlashWindow();

        float targetSlideSpeed = player.moveInput.y < 0 ? -player.briarClingFastSpeed : -player.briarClingSpeed;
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

        bool canCancelRecovery = player.bladeSlash != null
            ? player.bladeSlash.CanCancelRecovery(slashElapsed)
            : slashElapsed >= 0.1f;

        if (canCancelRecovery)
        {
            if (input.Player.Jump.WasPressedThisFrame())
            {
                stateMachine.ChangeState(player.briarLeapState);
                return;
            }

            if (input.Player.SuperDash.WasPressedThisFrame() && (player.abilities == null || player.abilities.HasAstralSurge))
            {
                stateMachine.ChangeState(player.astralSurgeChargeState);
                return;
            }
        }

        float attackDuration = player.bladeSlash != null ? player.bladeSlash.AttackDuration : 0.35f;
        if (triggerCalled || slashElapsed >= attackDuration)
        {
            stateMachine.ChangeState(player.briarClingState);
        }
    }
}
