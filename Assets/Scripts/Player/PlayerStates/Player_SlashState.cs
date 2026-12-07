using UnityEngine;

/// <summary>
/// Executes directional melee nail slashes (side, up, or airborne down) with horizontal movement steering.
/// </summary>
public class Player_SlashState : PlayerState
{
    private Entity_Combat combat;

    /// <summary>
    /// Initializes a new melee slash state instance and caches <see cref="Entity_Combat"/>.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_SlashState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
        combat = player.GetComponent<Entity_Combat>();
    }

    /// <summary>
    /// Selects slash direction from directional input and plays the matching slash VFX clip.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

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

        combat.ArmSlashWindow();
        player.playerVfx.PlaySlashVfx(combat.currentAttackDir);
        player.playerAudio?.PlaySlashSwing();
    }

    public override void Exit()
    {
        combat.CancelSlashWindow();
        player.playerVfx.StopSlashVfx();
        base.Exit();
    }

    /// <summary>
    /// Applies standard horizontal movement steering while retaining vertical momentum.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        combat.TickSlashWindow();

        if (player.moveInput.x != 0)
            player.SetVelocity(player.moveInput.x * player.moveSpeed, rb.linearVelocity.y);
        else
            player.SetVelocity(0, rb.linearVelocity.y);
    }

    /// <summary>
    /// Returns to run, idle, or fall once the slash animation clip completes.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (player.groundDetected && player.ShouldHardLand())
        {
            stateMachine.ChangeState(player.hardLandState);
            return;
        }

        if (triggerCalled)
        {
            if (player.groundDetected)
            {
                if (player.moveInput.x != 0)
                {
                    stateMachine.ChangeState(player.runState);
                }
                else
                {
                    stateMachine.ChangeState(player.idleState);
                }
            }
            else
            {
                stateMachine.ChangeState(player.fallState);
            }
        }
    }


}
