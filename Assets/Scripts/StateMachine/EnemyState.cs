using UnityEngine;

/// <summary>
/// Shared base FSM state for enemy archetypes with safe animator parameter synchronization.
/// </summary>
public abstract class EnemyState : EntityState
{
    protected Enemy enemy;

    /// <summary>
    /// Initializes a new enemy state bound to <paramref name="enemy"/> and <paramref name="stateMachine"/>.
    /// </summary>
    /// <param name="enemy">Owning <see cref="Enemy"/> controller.</param>
    /// <param name="stateMachine">Parent FSM managing enemy transitions.</param>
    /// <param name="animBoolName">Optional Animator boolean parameter toggled by this state.</param>
    protected EnemyState(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(stateMachine, animBoolName)
    {
        this.enemy = enemy;
        rb = enemy.rb;
        anim = enemy.anim;
    }

    /// <summary>
    /// Resets animation completion flag and safely activates <see cref="EntityState.animBoolName"/>.
    /// </summary>
    public override void Enter()
    {
        triggerCalled = false;
        if (!string.IsNullOrEmpty(animBoolName))
        {
            enemy.SetExclusiveAnimBool(animBoolName);
        }
    }

    /// <summary>
    /// Safely clears <see cref="EntityState.animBoolName"/> on state exit.
    /// </summary>
    public override void Exit()
    {
        if (!string.IsNullOrEmpty(animBoolName))
        {
            enemy.SetAnimBoolSafe(animBoolName, false);
        }
    }

    /// <summary>
    /// Safely synchronizes optional horizontal speed parameters present on the enemy animator.
    /// </summary>
    public override void UpdateAnimationParameters()
    {
        if (rb != null)
        {
            enemy.SetAnimFloatSafe("xVelocity", rb.linearVelocity.x);
        }
    }
}
