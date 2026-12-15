using UnityEngine;

/// <summary>
/// Executes directional melee nail slashes (<c>Slash</c>, <c>SlashAlt</c>, <c>UpSlash</c>, <c>DownSlash</c>)
/// with <c>export_alt</c> <c>0.1s</c> recovery cancel into Jump, Double Jump, Wall Jump, Dash, or Spells.
/// </summary>
public class Player_SlashState : PlayerState
{
    private readonly Entity_Combat combat;
    private float slashElapsed;

    public override bool CanDashDuringState => player.nailSlash != null
        ? player.nailSlash.CanCancelRecovery(slashElapsed)
        : slashElapsed >= 0.1f;

    public Player_SlashState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
        combat = player.GetComponent<Entity_Combat>();
    }

    public override void Enter()
    {
        base.Enter();
        slashElapsed = 0f;

        if (player.nailSlash != null)
        {
            NailSlashType slashType = player.nailSlash.ResolveSlashType(player.moveInput, player.groundDetected, isWallSliding: false);
            NailSlashProfile profile = player.nailSlash.StartSlash(slashType);
            anim.SetInteger("slashDirY", profile.slashDirY);
            anim.SetBool("slashAlt", profile.isAltAnim);
            return;
        }

        player.lastAttackTime = Time.time;
        if (player.moveInput.y > 0.5f)
        {
            combat.currentAttackDir = Entity_Combat.AttackDirection.Up;
            anim.SetInteger("slashDirY", 1);
        }
        else if (player.moveInput.y < -0.5f && !player.groundDetected)
        {
            combat.currentAttackDir = Entity_Combat.AttackDirection.Down;
            anim.SetInteger("slashDirY", -1);
        }
        else
        {
            combat.currentAttackDir = Entity_Combat.AttackDirection.Side;
            anim.SetInteger("slashDirY", 0);
        }

        anim.SetBool("slashAlt", false);
        combat.ArmSlashWindow();
        player.playerVfx.PlaySlashVfx(combat.currentAttackDir);
        player.playerAudio?.PlaySlashSwing();
    }

    public override void Exit()
    {
        anim.SetBool("slashAlt", false);
        if (player.nailSlash != null)
        {
            player.nailSlash.StopSlash();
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
        bool canTurn = player.nailSlash != null
            ? player.nailSlash.CanCancelRecovery(slashElapsed)
            : slashElapsed >= 0.1f;

        if (canTurn)
        {
            player.SetVelocity(targetVx, rb.linearVelocity.y);
        }
        else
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

        bool canCancelRecovery = player.nailSlash != null
            ? player.nailSlash.CanCancelRecovery(slashElapsed)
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
                if (player.wallDetected)
                {
                    stateMachine.ChangeState(player.wallJumpState);
                    return;
                }

                if (player.canDoubleJump && !player.ceilingDetected)
                {
                    stateMachine.ChangeState(player.doubleJumpState);
                    return;
                }
            }
        }

        float attackDuration = player.nailSlash != null ? player.nailSlash.AttackDuration : 0.35f;
        if (triggerCalled || slashElapsed >= attackDuration)
        {
            if (player.groundDetected)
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
