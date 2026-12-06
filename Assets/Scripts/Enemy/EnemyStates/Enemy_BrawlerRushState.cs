using System;
using UnityEngine;

/// <summary>
/// Grounded aggro rush state for <see cref="Enemy_LichenBrawler"/> that spots the player,
/// winds up briefly, charges horizontally along solid ground, and holds cleanly at edges before disengaging.
/// </summary>
public class Enemy_BrawlerRushState : EnemyState
{
    private readonly EnemyState fallbackPatrolState;
    private readonly float rushSpeed;
    private readonly float anticipationDuration;
    private readonly float maxVerticalDiff;
    private readonly float turnCommitDuration;
    private readonly float edgeWaitDuration;
    private readonly Action onEdgeAbort;

    private Transform target;
    private float anticipationTimer;
    private float turnCommitTimer;
    private float edgeWaitTimer;
    private int rushDirection = 1;
    private int blockedDirection;
    private bool isWaitingAtEdge;

    /// <summary>
    /// Initializes a grounded rush state.
    /// </summary>
    /// <param name="enemy">Owning enemy controller.</param>
    /// <param name="stateMachine">Parent state machine.</param>
    /// <param name="animBoolName">Animator bool active while rushing.</param>
    /// <param name="fallbackPatrolState">Patrol state returned to upon losing aggro or timing out at a ledge/wall.</param>
    /// <param name="rushSpeed">Horizontal charge speed toward the player.</param>
    /// <param name="anticipationDuration">Brief anticipation pause before starting the rush.</param>
    /// <param name="maxVerticalDiff">Maximum vertical gap before disengaging chase.</param>
    /// <param name="turnCommitDuration">Minimum commit duration before reversing rush direction after overshooting.</param>
    /// <param name="edgeWaitDuration">Seconds spent idling facing the player at a ledge/wall before walking away.</param>
    /// <param name="onEdgeAbort">Callback invoked when timing out at an unreachable edge to trigger rush cooldown.</param>
    public Enemy_BrawlerRushState(
        Enemy enemy,
        StateMachine stateMachine,
        string animBoolName,
        EnemyState fallbackPatrolState,
        float rushSpeed = 4.8f,
        float anticipationDuration = 0.15f,
        float maxVerticalDiff = 2.5f,
        float turnCommitDuration = 0.3f,
        float edgeWaitDuration = 1.5f,
        Action onEdgeAbort = null) : base(enemy, stateMachine, animBoolName)
    {
        this.fallbackPatrolState = fallbackPatrolState;
        this.rushSpeed = rushSpeed;
        this.anticipationDuration = anticipationDuration;
        this.maxVerticalDiff = maxVerticalDiff;
        this.turnCommitDuration = turnCommitDuration;
        this.edgeWaitDuration = edgeWaitDuration;
        this.onEdgeAbort = onEdgeAbort;
    }

    /// <summary>
    /// Assigns the tracked player transform before entering rush state.
    /// </summary>
    /// <param name="playerTarget">Target player transform.</param>
    public void SetTarget(Transform playerTarget)
    {
        target = playerTarget;
    }

    /// <summary>
    /// Faces the player and begins the short anticipation wind-up, or waits at an immediate ledge/wall.
    /// </summary>
    public override void Enter()
    {
        base.Enter();
        turnCommitTimer = 0f;
        isWaitingAtEdge = false;
        edgeWaitTimer = 0f;

        if (target != null)
        {
            FacePlayerDirection();
        }
        else
        {
            rushDirection = enemy.facingDir;
        }

        enemy.EnemyAudio?.PlayAlert();
        enemy.EnemyAudio?.SetMovementLoop(true);

        if (enemy.wallDetected || !enemy.HasGroundAhead())
        {
            BeginEdgeWait();
            return;
        }

        anticipationTimer = anticipationDuration;
        if (anticipationTimer > 0f)
        {
            enemy.SetAnimBoolSafe("anticipation", true);
        }
    }

    /// <summary>
    /// Clears optional anticipation and edge-idle animator flags on exit.
    /// </summary>
    public override void Exit()
    {
        enemy.EnemyAudio?.SetMovementLoop(false);
        enemy.SetAnimBoolSafe("anticipation", false);
        enemy.SetAnimBoolSafe("idle", false);
        isWaitingAtEdge = false;
        base.Exit();
    }

    /// <summary>
    /// Runs anticipation wind-up, edge-wait glare, or horizontal rush along solid ground.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (ShouldDisengage())
        {
            AbortToPatrol(triggerCooldown: false);
            return;
        }

        if (isWaitingAtEdge)
        {
            UpdateEdgeWait();
            return;
        }

        if (anticipationTimer > 0f)
        {
            UpdateAnticipation();
            return;
        }

        UpdateRushCharge();
    }

    private void UpdateAnticipation()
    {
        anticipationTimer -= Time.deltaTime;
        if (anticipationTimer <= 0f) enemy.SetAnimBoolSafe("anticipation", false);
        enemy.SetMovementVelocity(0f, rb.linearVelocity.y, allowFlip: false);
    }

    private void UpdateRushCharge()
    {
        UpdateRushDirection();

        if (enemy.wallDetected || !enemy.HasGroundAhead())
        {
            BeginEdgeWait();
            return;
        }

        enemy.SetMovementVelocity(rushDirection * rushSpeed, rb.linearVelocity.y, allowFlip: false);
    }

    private void BeginEdgeWait()
    {
        isWaitingAtEdge = true;
        edgeWaitTimer = edgeWaitDuration;
        blockedDirection = enemy.facingDir;
        enemy.SetAnimBoolSafe("anticipation", false);
        enemy.SetAnimBoolSafe(animBoolName, false);
        enemy.SetAnimBoolSafe("idle", true);
        enemy.SetMovementVelocity(0f, rb.linearVelocity.y, allowFlip: false);
    }

    private void UpdateEdgeWait()
    {
        enemy.SetMovementVelocity(0f, rb.linearVelocity.y, allowFlip: false);

        if (target != null)
        {
            int desiredDir = target.position.x >= enemy.transform.position.x ? 1 : -1;
            if (desiredDir != blockedDirection)
            {
                ResumeRushFromEdge();
                return;
            }
        }

        edgeWaitTimer -= Time.deltaTime;
        if (edgeWaitTimer <= 0f)
        {
            AbortToPatrol(triggerCooldown: true);
        }
    }

    private void ResumeRushFromEdge()
    {
        isWaitingAtEdge = false;
        enemy.SetAnimBoolSafe("idle", false);
        enemy.SetAnimBoolSafe(animBoolName, true);
        FacePlayerDirection();
        turnCommitTimer = turnCommitDuration;
    }

    private void AbortToPatrol(bool triggerCooldown)
    {
        if (triggerCooldown)
        {
            onEdgeAbort?.Invoke();
        }

        enemy.SetMovementVelocity(0f, rb.linearVelocity.y, allowFlip: false);
        stateMachine.ChangeState(fallbackPatrolState);
    }

    private void UpdateRushDirection()
    {
        if (target == null) return;

        if (turnCommitTimer > 0f)
        {
            turnCommitTimer -= Time.deltaTime;
            return;
        }

        int desiredDir = target.position.x >= enemy.transform.position.x ? 1 : -1;
        if (desiredDir != rushDirection)
        {
            FacePlayerDirection();
            turnCommitTimer = turnCommitDuration;
        }
    }

    private void FacePlayerDirection()
    {
        float deltaX = target.position.x - enemy.transform.position.x;
        rushDirection = deltaX >= 0f ? 1 : -1;
        enemy.HandleFlip(rushDirection);
    }

    private bool ShouldDisengage()
    {
        if (target == null) return true;

        float dist = Vector2.Distance(enemy.transform.position, target.position);
        float verticalDiff = Mathf.Abs(target.position.y - enemy.transform.position.y);
        return dist > enemy.LoseAggroRadius || verticalDiff > maxVerticalDiff;
    }
}
