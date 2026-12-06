using UnityEngine;

/// <summary>
/// Airborne pursuit state for <see cref="Enemy_SporeGnat"/> with an initial startle beat
/// followed by smooth 2D homing toward the player.
/// </summary>
public class Enemy_FlyChaseState : EnemyState
{
    private readonly EnemyState returnHoverState;
    private readonly float startleDuration;
    private readonly float chaseSpeed;
    private readonly float chaseAcceleration;
    private readonly float loseSightDelay;

    private Transform target;
    private float startleTimer;
    private float lostSightTimer;
    private Vector2 currentMoveVel;

    /// <summary>
    /// Initializes an airborne chase state.
    /// </summary>
    /// <param name="enemy">Owning enemy controller.</param>
    /// <param name="stateMachine">Parent state machine.</param>
    /// <param name="animBoolName">Animator bool active during chasing.</param>
    /// <param name="returnHoverState">Fallback hover state when the player escapes aggro.</param>
    /// <param name="startleDuration">Brief alert delay before accelerating toward the player.</param>
    /// <param name="chaseSpeed">Maximum airborne pursuit speed.</param>
    /// <param name="chaseAcceleration">Steering acceleration in units per second squared.</param>
    /// <param name="loseSightDelay">Time without line of sight before disengaging.</param>
    public Enemy_FlyChaseState(
        Enemy enemy,
        StateMachine stateMachine,
        string animBoolName,
        EnemyState returnHoverState,
        float startleDuration = 0.2f,
        float chaseSpeed = 6.5f,
        float chaseAcceleration = 18f,
        float loseSightDelay = 2f) : base(enemy, stateMachine, animBoolName)
    {
        this.returnHoverState = returnHoverState;
        this.startleDuration = startleDuration;
        this.chaseSpeed = chaseSpeed;
        this.chaseAcceleration = chaseAcceleration;
        this.loseSightDelay = loseSightDelay;
    }

    /// <summary>
    /// Assigns the target transform prior to entering chase state.
    /// </summary>
    /// <param name="playerTarget">Target player transform.</param>
    public void SetTarget(Transform playerTarget)
    {
        target = playerTarget;
    }

    /// <summary>
    /// Plays optional startle beat and prepares zero-gravity airborne pursuit.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        if (rb != null) rb.gravityScale = 0f;
        startleTimer = startleDuration;
        lostSightTimer = 0f;
        currentMoveVel = Vector2.zero;

        if (startleTimer > 0f)
        {
            enemy.SetAnimBoolSafe("startle", true);
        }

        if (target != null)
        {
            enemy.HandleFlip(target.position.x - enemy.transform.position.x);
        }

        enemy.EnemyAudio?.PlayAlert();
        enemy.EnemyAudio?.SetMovementLoop(true);
    }

    /// <summary>
    /// Clears optional startle flag when exiting pursuit.
    /// </summary>
    public override void Exit()
    {
        enemy.EnemyAudio?.SetMovementLoop(false);
        enemy.SetAnimBoolSafe("startle", false);
        base.Exit();
    }

    /// <summary>
    /// Executes startle delay, steers smoothly toward the target, and checks leash disengage conditions.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (target == null)
        {
            stateMachine.ChangeState(returnHoverState);
            return;
        }

        if (ShouldDisengage())
        {
            stateMachine.ChangeState(returnHoverState);
            return;
        }

        if (startleTimer > 0f)
        {
            startleTimer -= Time.deltaTime;
            if (startleTimer <= 0f) enemy.SetAnimBoolSafe("startle", false);
            enemy.SetMovementVelocity(0f, 0f, allowFlip: false);
            return;
        }

        Vector2 toTarget = (Vector2)(target.position - enemy.transform.position);
        Vector2 desiredVel = toTarget.sqrMagnitude > 0.01f ? toTarget.normalized * chaseSpeed : Vector2.zero;
        currentMoveVel = Vector2.MoveTowards(currentMoveVel, desiredVel, chaseAcceleration * Time.deltaTime);
        enemy.SetMovementVelocity(currentMoveVel.x, currentMoveVel.y, allowFlip: true);
    }

    private bool ShouldDisengage()
    {
        float dist = Vector2.Distance(enemy.transform.position, target.position);
        if (dist > enemy.LoseAggroRadius) return true;

        bool hasSight = enemy.HasLineOfSight(enemy.transform.position, target.position);
        lostSightTimer = hasSight ? 0f : lostSightTimer + Time.deltaTime;
        return lostSightTimer >= loseSightDelay;
    }
}
