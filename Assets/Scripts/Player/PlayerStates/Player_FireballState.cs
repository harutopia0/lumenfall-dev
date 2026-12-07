using UnityEngine;

/// <summary>
/// Casts Vengeful Spirit horizontally while hovering at zero gravity until the cast animation finishes.
/// </summary>
public class Player_FireballState : PlayerState
{
    /// <summary>
    /// Gets whether dashing is permitted during Fireball cast; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    /// <summary>
    /// Initializes a new Fireball cast state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_FireballState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Freezes vertical motion and gravity while preparing the cast animation.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        player.ResetFallTimer();
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
    }

    /// <summary>
    /// Spawns the fireball muzzle flash when the cast animation reaches its blast frame.
    /// </summary>
    /// <param name="triggerName">Named animation event identifier emitted by the cast clip.</param>
    public override void AnimationTrigger(string triggerName)
    {
        base.AnimationTrigger(triggerName);

        if (triggerName == "FireballCast")
        {
            player.spells.TriggerFireballCast();
        }
    }

    /// <summary>
    /// Exponentially damps horizontal cast recoil back toward zero while keeping vertical velocity locked at zero.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        rb.linearVelocity = new Vector2(Mathf.Lerp(rb.linearVelocity.x, 0f, Time.fixedDeltaTime * 12f), 0f);
    }

    /// <summary>
    /// Transitions back to run, idle, or fall once the fireball cast animation completes.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (triggerCalled)
        {
            if (player.groundDetected)
            {
                if (player.moveInput.x != 0)
                    stateMachine.ChangeState(player.runState);
                else
                    stateMachine.ChangeState(player.idleState);
            }
            else
            {
                stateMachine.ChangeState(player.fallState);
            }
        }
    }

    /// <summary>
    /// Restores default gravity scale when exiting the Fireball cast state.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
    }
}
