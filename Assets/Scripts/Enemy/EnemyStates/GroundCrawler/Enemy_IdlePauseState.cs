using System;
using UnityEngine;

/// <summary>
/// Brief grounded idle pause state before turning around to continue patrolling.
/// </summary>
public class Enemy_IdlePauseState : EnemyState
{
    private readonly Func<EnemyState> getNextState;
    private readonly bool flipOnExit;
    private readonly Func<bool> tryEnterAggro;

    /// <summary>
    /// Initializes an idle pause state.
    /// </summary>
    /// <param name="enemy">Owning enemy controller.</param>
    /// <param name="stateMachine">Parent state machine.</param>
    /// <param name="animBoolName">Animator bool active while paused.</param>
    /// <param name="getNextState">Factory returning the state transitioned into after the pause completes.</param>
    /// <param name="flipOnExit">Whether to flip facing direction upon leaving the pause.</param>
    /// <param name="tryEnterAggro">Optional aggro predicate evaluated while waiting.</param>
    public Enemy_IdlePauseState(
        Enemy enemy,
        StateMachine stateMachine,
        string animBoolName,
        Func<EnemyState> getNextState,
        bool flipOnExit = true,
        Func<bool> tryEnterAggro = null) : base(enemy, stateMachine, animBoolName)
    {
        this.getNextState = getNextState;
        this.flipOnExit = flipOnExit;
        this.tryEnterAggro = tryEnterAggro;
    }

    /// <summary>
    /// Halts horizontal movement and initializes the pause timer.
    /// </summary>
    public override void Enter()
    {
        base.Enter();
        stateTimer = enemy.TurnPauseDuration;
        enemy.SetMovementVelocity(0f, rb.linearVelocity.y, allowFlip: false);
    }

    /// <summary>
    /// Waits out the pause duration unless interrupted by aggro, then flips and resumes patrol.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (tryEnterAggro != null && tryEnterAggro()) return;

        enemy.SetMovementVelocity(0f, rb.linearVelocity.y, allowFlip: false);

        if (stateTimer <= 0f)
        {
            if (flipOnExit) enemy.Flip();
            EnemyState nextState = getNextState != null ? getNextState() : null;
            if (nextState != null) stateMachine.ChangeState(nextState);
        }
    }
}
