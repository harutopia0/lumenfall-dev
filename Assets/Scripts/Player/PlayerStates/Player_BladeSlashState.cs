using UnityEngine;

/// <summary>
/// Executes directional melee nail slashes (<c>Slash</c>, <c>SlashAlt</c>, <c>UpSlash</c>, <c>DownSlash</c>)
/// with <c>export_alt</c> <c>0.1s</c> recovery cancel into Jump, Double Jump, Wall Jump, Dash, or Spells.
/// </summary>
public class Player_BladeSlashState : PlayerState
{
    private readonly Entity_Combat combat;
    private float slashElapsed;

    public override bool CanGaleStepDuringState => player.bladeSlash != null
        ? player.bladeSlash.CanCancelRecovery(slashElapsed)
        : slashElapsed >= 0.1f;

    public Player_BladeSlashState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
        combat = player.GetComponent<Entity_Combat>();
    }

    public override void Enter()
    {
        base.Enter();
        slashElapsed = 0f;

        bool isGrounded = player.groundDetected || player.IsRidingLift;
        if (player.bladeSlash != null)
        {
            BladeSlashType slashType = player.bladeSlash.ResolveSlashType(player.moveInput, isGrounded, isWallSliding: false);
            BladeSlashProfile profile = player.bladeSlash.StartSlash(slashType);
            anim.SetInteger("bladeSlashDirY", profile.slashDirY);
            anim.SetBool("bladeSlashAlt", profile.isAltAnim);
            return;
        }

        player.lastAttackTime = Time.time;
        if (player.moveInput.y > 0.5f)
        {
            combat.currentAttackDir = Entity_Combat.AttackDirection.Up;
            anim.SetInteger("bladeSlashDirY", 1);
        }
        else if (player.moveInput.y < -0.5f && !isGrounded)
        {
            combat.currentAttackDir = Entity_Combat.AttackDirection.Down;
            anim.SetInteger("bladeSlashDirY", -1);
        }
        else
        {
            combat.currentAttackDir = Entity_Combat.AttackDirection.Side;
            anim.SetInteger("bladeSlashDirY", 0);
        }

        anim.SetBool("bladeSlashAlt", false);
        combat.ArmSlashWindow();
        player.playerVfx.PlaySlashVfx(combat.currentAttackDir);
        player.playerAudio?.PlaySlashSwing();
    }

    public override void Exit()
    {
        anim.SetBool("bladeSlashAlt", false);
        if (player.bladeSlash != null)
        {
            player.bladeSlash.StopSlash();
        }
        else
        {
            combat.CancelSlashWindow();
            player.playerVfx.StopSlashVfx();
        }
        base.Exit();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        combat.TickSlashWindow();

        float targetVx = player.moveInput.x != 0 ? player.moveInput.x * player.moveSpeed : 0f;
        bool canTurn = player.bladeSlash != null
            ? player.bladeSlash.CanCancelRecovery(slashElapsed)
            : slashElapsed >= 0.1f;

        if (canTurn)
        {
            player.SetVelocity(targetVx, rb.linearVelocity.y);
        }
        else if (!player.IsKnocked)
        {
            rb.linearVelocity = new Vector2(targetVx, rb.linearVelocity.y);
        }
    }

    public override void Update()
    {
        slashElapsed += Time.deltaTime;
        base.Update();

        if (stateMachine.currentState != this) return;

        if (player.groundDetected && player.ShouldHardLand())
        {
            stateMachine.ChangeState(player.hardLandState);
            return;
        }

        bool canCancelRecovery = player.bladeSlash != null
            ? player.bladeSlash.CanCancelRecovery(slashElapsed)
            : slashElapsed >= 0.1f;

        if (canCancelRecovery)
        {
            if (input.Player.Cast.WasPressedThisFrame() && TryTransitionToSpellState())
            {
                return;
            }

            if (player.groundDetected)
            {
                if (player.jumpBufferTimer > 0 && !player.ceilingDetected)
                {
                    player.jumpBufferTimer = 0;
                    player.coyoteTimer = 0;
                    stateMachine.ChangeState(player.jumpState);
                    return;
                }
            }
            else if (input.Player.Jump.WasPressedThisFrame())
            {
                if (player.wallDetected && (player.abilities == null || player.abilities.HasBriarGrip))
                {
                    stateMachine.ChangeState(player.briarLeapState);
                    return;
                }

                if (player.canSeraphJump && !player.ceilingDetected && (player.abilities == null || player.abilities.HasSeraphWings))
                {
                    stateMachine.ChangeState(player.seraphJumpState);
                    return;
                }
            }
        }

        float attackDuration = player.bladeSlash != null ? player.bladeSlash.AttackDuration : 0.35f;
        if (triggerCalled || slashElapsed >= attackDuration)
        {
            if (player.groundDetected || player.IsRidingLift)
            {
                stateMachine.ChangeState(player.moveInput.x != 0 ? (EntityState)player.runState : player.idleState);
            }
            else
            {
                stateMachine.ChangeState(player.fallState);
            }
        }
    }
}
