using UnityEngine;

/// <summary>
/// Grounded aggro rush state for <see cref="Enemy_WanderingHusk"/> that spots the player,
/// winds up briefly, and charges horizontally along solid ground without walking off ledges.
/// </summary>
public class Enemy_HuskRushState : EnemyState
{
    private readonly EnemyState fallbackPatrolState;
    private readonly float rushSpeed;
    private readonly float anticipationDuration;
    private readonly float maxVerticalDiff;
    private readonly float turnCommitDuration;

    private Transform target;
    private float anticipationTimer;
    private float turnCommitTimer;
    private int rushDirection = 1;

    /// <summary>
    /// Initializes a grounded rush state.
    /// </summary>
    /// <param name="enemy">Owning enemy controller.</param>
    /// <param name="stateMachine">Parent state machine.</param>
    /// <param name="animBoolName">Animator bool active while rushing.</param>
    /// <param name="fallbackPatrolState">Patrol/pause state returned to upon losing aggro or reaching a ledge/wall.</param>
    /// <param name="rushSpeed">Horizontal charge speed toward the player.</param>
    /// <param name="anticipationDuration">Brief anticipation pause before starting the rush.</param>
    /// <param name="maxVerticalDiff">Maximum vertical gap before disengaging chase.</param>
    /// <param name="turnCommitDuration">Minimum commit duration before reversing rush direction after overshooting.</param>
    public Enemy_HuskRushState(
        Enemy enemy,
        StateMachine stateMachine,
        string animBoolName,
        EnemyState fallbackPatrolState,
        float rushSpeed = 4.8f,
        float anticipationDuration = 0.15f,
        float maxVerticalDiff = 2.5f,
        float turnCommitDuration = 0.3f) : base(enemy, stateMachine, animBoolName)
    {
        this.fallbackPatrolState = fallbackPatrolState;
        this.rushSpeed = rushSpeed;
        this.anticipationDuration = anticipationDuration;
        this.maxVerticalDiff = maxVerticalDiff;
        this.turnCommitDuration = turnCommitDuration;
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
    /// Faces the player and begins the short anticipation wind-up.
    /// </summary>
    public override void Enter()
    {
        base.Enter();
        anticipationTimer = anticipationDuration;
        turnCommitTimer = 0f;

        if (target != null)
        {
            FacePlayerDirection();
        }
        else
        {
            rushDirection = enemy.facingDir;
        }

        if (anticipationTimer > 0f)
        {
            enemy.SetAnimBoolSafe("anticipation", true);
        }
    }

    /// <summary>
    /// Clears optional anticipation animator flag on exit.
    /// </summary>
    public override void Exit()
    {
        enemy.SetAnimBoolSafe("anticipation", false);
        base.Exit();
    }

    /// <summary>
    /// Runs anticipation wind-up, rushes forward horizontally, and disengages at walls, ledges, or escaped targets.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (ShouldDisengage())
        {
            enemy.SetMovementVelocity(0f, rb.linearVelocity.y, allowFlip: false);
            stateMachine.ChangeState(fallbackPatrolState);
            return;
        }

        if (anticipationTimer > 0f)
        {
            anticipationTimer -= Time.deltaTime;
            if (anticipationTimer <= 0f) enemy.SetAnimBoolSafe("anticipation", false);
            enemy.SetMovementVelocity(0f, rb.linearVelocity.y, allowFlip: false);
            return;
        }

        UpdateRushDirection();

        if (enemy.wallDetected || !enemy.HasGroundAhead())
        {
            enemy.SetMovementVelocity(0f, rb.linearVelocity.y, allowFlip: false);
            stateMachine.ChangeState(fallbackPatrolState);
            return;
        }

        enemy.SetMovementVelocity(rushDirection * rushSpeed, rb.linearVelocity.y, allowFlip: false);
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
