using System;
using UnityEngine;

/// <summary>
/// Turn-around animation state for ground-patrolling crawlers (export_alt <c>Crawler.Turn()</c>):
/// halts horizontal velocity, plays the turn clip, flips facing direction, and resumes patrolling or pausing.
/// </summary>
public class Enemy_TurnState : EnemyState
{
    private readonly float turnDuration;
    private readonly Func<EnemyState> getNextState;
    private float timer;

    public Enemy_TurnState(
        Enemy enemy,
        StateMachine stateMachine,
        string animBoolName,
        Func<EnemyState> getNextState,
        float turnDuration = 0.17f) : base(enemy, stateMachine, animBoolName)
    {
        this.getNextState = getNextState;
        this.turnDuration = Mathf.Max(0.05f, turnDuration);
    }

    public override void Enter()
    {
        base.Enter();
        timer = turnDuration;
        if (rb != null)
        {
            enemy.SetMovementVelocity(0f, rb.linearVelocity.y, allowFlip: false);
        }
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            enemy.Flip();
            EnemyState next = getNextState != null ? getNextState() : null;
            if (next != null) stateMachine.ChangeState(next);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb != null)
        {
            enemy.SetMovementVelocity(0f, rb.linearVelocity.y, allowFlip: false);
        }
    }
}
