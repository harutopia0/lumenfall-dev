using System;
using UnityEngine;

/// <summary>
/// Grounded patrol state moving horizontally until encountering a wall or ledge,
/// then flipping direction or pausing cleanly.
/// </summary>
public class Enemy_PatrolState : EnemyState
{
    private readonly Func<EnemyState> getPauseState;
    private readonly Func<EnemyState> getTurnState;
    private readonly Func<bool> tryEnterAggro;
    private float turnCooldownTimer;

    /// <summary>
    /// Initializes a horizontal patrol state.
    /// </summary>
    /// <param name="enemy">Owning enemy controller.</param>
    /// <param name="stateMachine">Parent state machine.</param>
    /// <param name="animBoolName">Animator bool active while patrolling.</param>
    /// <param name="getPauseState">Optional factory returning the pause state entered at walls or ledges.</param>
    /// <param name="tryEnterAggro">Optional callback checked each frame to enter aggro/rush states.</param>
    public Enemy_PatrolState(
        Enemy enemy,
        StateMachine stateMachine,
        string animBoolName,
        Func<EnemyState> getPauseState = null,
        Func<bool> tryEnterAggro = null,
        Func<EnemyState> getTurnState = null) : base(enemy, stateMachine, animBoolName)
    {
        this.getPauseState = getPauseState;
        this.tryEnterAggro = tryEnterAggro;
        this.getTurnState = getTurnState;
    }

    /// <summary>
    /// Corrects starting direction if spawned directly against a wall or ledge while grounded.
    /// </summary>
    public override void Enter()
    {
        base.Enter();
        turnCooldownTimer = 0f;

        bool isGrounded = enemy.groundDetected || enemy.HasGroundFloorContact();
        if (enemy.wallDetected || (isGrounded && !enemy.HasGroundAhead()))
        {
            enemy.Flip();
            turnCooldownTimer = enemy.TurnCooldown;
        }

        enemy.EnemyAudio?.SetMovementLoop(true);
    }

    public override void Exit()
    {
        enemy.EnemyAudio?.SetMovementLoop(false);
        base.Exit();
    }

    /// <summary>
    /// Evaluates optional aggro transitions and reverses direction at walls or ledges.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (tryEnterAggro != null && tryEnterAggro()) return;

        if (turnCooldownTimer > 0f)
        {
            turnCooldownTimer -= Time.deltaTime;
        }

        bool isGrounded = enemy.groundDetected || enemy.HasGroundFloorContact();
        if (turnCooldownTimer <= 0f && (enemy.wallDetected || (isGrounded && !enemy.HasGroundAhead())))
        {
            HandleEdgeOrWall();
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb != null)
        {
            enemy.SetMovementVelocity(enemy.MoveSpeed * enemy.facingDir, rb.linearVelocity.y, allowFlip: false);
        }
    }

    private void HandleEdgeOrWall()
    {
        EnemyState turnState = getTurnState != null ? getTurnState() : null;
        if (turnState != null)
        {
            enemy.SetMovementVelocity(0f, rb.linearVelocity.y, allowFlip: false);
            stateMachine.ChangeState(turnState);
            return;
        }

        EnemyState pauseState = getPauseState != null ? getPauseState() : null;
        if (pauseState != null && enemy.TurnPauseDuration > 0f)
        {
            enemy.SetMovementVelocity(0f, rb.linearVelocity.y, allowFlip: false);
            stateMachine.ChangeState(pauseState);
            return;
        }

        enemy.Flip();
        turnCooldownTimer = enemy.TurnCooldown;
    }
}
