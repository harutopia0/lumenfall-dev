using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Casts Howling Wraiths upward while suspending gravity and velocity until the cast clip finishes.
/// </summary>
public class Player_ScreamState : PlayerState
{
    /// <summary>
    /// Gets whether dashing is permitted during Scream cast; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    /// <summary>
    /// Initializes a new Howling Wraiths cast state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_ScreamState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Halts player velocity and disables gravity for the mid-air scream cast.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        player.ResetFallTimer();
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
    }

    /// <summary>
    /// Spawns the Scream burst damage prefab and publishes camera shake trauma on the cast frame event.
    /// </summary>
    /// <param name="triggerName">Named animation event identifier emitted by the scream clip.</param>
    public override void AnimationTrigger(string triggerName)
    {
        base.AnimationTrigger(triggerName);
        if (triggerName == "ScreamCast")
        {
            player.spells.TriggerScreamCast();
            player.playerAudio?.PlayScreamCast();
            EventBus.Publish(new CameraShakeEvent(0.45f));
        }
    }

    /// <summary>
    /// Keeps the caster stationary throughout the scream physics updates.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        rb.linearVelocity = Vector2.zero;
    }

    /// <summary>
    /// Returns to run, idle, or fall once the scream animation completes.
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
    /// Restores default gravity scale upon exiting Scream cast state.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
    }
}
