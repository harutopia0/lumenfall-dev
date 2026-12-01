using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Base AI enemy controller managing patrol/battle/attack/death states and player line-of-sight detection.
/// </summary>
public class Enemy : Entity
{
    /// <summary>Idle patrol pause state.</summary>
    public Enemy_IdleState idleState { get; protected set; }

    /// <summary>Patrol movement state.</summary>
    public Enemy_MoveState moveState { get; protected set; }

    /// <summary>Melee attack execution state.</summary>
    public Enemy_AttackState attackState { get; protected set; }

    /// <summary>Combat pursuit/retreat state.</summary>
    public Enemy_BattleState battleState { get; protected set; }

    /// <summary>Death cleanup and pixel-explosion state.</summary>
    public Enemy_DeadState deadState { get; protected set; }

    /// <summary>
    /// Minimum delay between melee attacks in seconds.
    /// </summary>
    [Header("Battle details")]
    public float attackCooldown = 1f;

    /// <summary>Timestamp of the most recent enemy attack.</summary>
    [HideInInspector] public float lastTimeAttacked;

    /// <summary>Movement speed while chasing the player in battle state.</summary>
    public float battleMoveSpeed = 3f;

    /// <summary>Maximum horizontal distance to trigger melee attacks.</summary>
    public float attackDistance = 2f;

    /// <summary>Time spent aggroed in battle state before losing target.</summary>
    public float battleTimeDuration = 3f;

    /// <summary>Distance threshold below which the enemy retreats backward.</summary>
    public float minRetreatDistance = 1f;

    /// <summary>Velocity applied during retreat steps.</summary>
    public Vector2 retreatVelocity;

    /// <summary>
    /// Idle duration between patrol walks.
    /// </summary>
    [Header("Movement details")]
    public float idleTime = 2;

    /// <summary>Standard patrol horizontal move speed.</summary>
    public float moveSpeed = 1.5f;

    /// <summary>Animator speed multiplier while moving.</summary>
    [Range(0,2)]
    public float moveAnimSpeedMultiplier = 1f;

    [Header("Player detection")]
    [SerializeField] private LayerMask whatIsPlayer;
    [SerializeField] private Transform playerCheck;
    [SerializeField] private float playerCheckDistance = 10f;

    /// <summary>Gets the active tracked player transform once aggroed.</summary>
    public Transform player { get; private set; }

    /// <summary>
    /// Transitions the enemy FSM to <see cref="deadState"/> on death.
    /// </summary>
    public override void EntityDeath()
    {
        base.EntityDeath();

        stateMachine.ChangeState(deadState);
    }

    private void OnPlayerDeath(PlayerDeathEvent _)
    {
        HandlePlayerDeath();
    }

    private void HandlePlayerDeath()
    {
        if (stateMachine.currentState == battleState
            || stateMachine.currentState == attackState)
        {
            stateMachine.ChangeState(idleState);
        }
    }

    /// <summary>
    /// Aggroes the enemy toward <paramref name="player"/> and enters <see cref="battleState"/> when idle or patrolling.
    /// </summary>
    /// <param name="player">Transform of the attacking player.</param>
    public void TryToEnterBattleState(Transform player)
    {
        if (stateMachine.currentState == battleState
            || stateMachine.currentState == attackState
            || stateMachine.currentState == deadState)
        {
            return;
        }

        this.player = player;
        stateMachine.ChangeState(battleState);
    }

    /// <summary>
    /// Resolves and caches the tracked player transform using <see cref="PlayerDetected"/> if not yet cached.
    /// </summary>
    /// <returns>Tracked player transform, or <c>null</c> if undetected.</returns>
    public Transform GetPlayerReference()
    {
        if (player == null)
        {
            player = PlayerDetected().transform;
        }

        return player;
    }

    /// <summary>
    /// Casts a forward ray toward ground and player layers to detect unobstructed line of sight to the player.
    /// </summary>
    /// <returns>Raycast hit pointing at the player collider, or default if blocked or out of range.</returns>
    public RaycastHit2D PlayerDetected()
    {
        RaycastHit2D hit = Physics2D.Raycast(playerCheck.position, Vector2.right * facingDir, playerCheckDistance, whatIsPlayer | whatIsGround);

        if (hit.collider == null || hit.collider.gameObject.layer != LayerMask.NameToLayer("Player"))
        {
            return default;
        }

        return hit;
    }

    /// <summary>
    /// Draws line-of-sight, attack range, and retreat range gizmos alongside base entity sensors.
    /// </summary>
    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();

        Gizmos.color = Color.lightSalmon;
        Gizmos.DrawLine(playerCheck.position, new Vector3(playerCheck.position.x + (facingDir * playerCheckDistance), playerCheck.position.y));

        Gizmos.color = Color.mediumSpringGreen;
        Gizmos.DrawLine(playerCheck.position, new Vector3(playerCheck.position.x + (facingDir * attackDistance), playerCheck.position.y));

        Gizmos.color = Color.hotPink;
        Gizmos.DrawLine(playerCheck.position, new Vector3(playerCheck.position.x + (facingDir * minRetreatDistance), playerCheck.position.y));
    }

    private void OnEnable()
    {
        EventBus.Subscribe<PlayerDeathEvent>(OnPlayerDeath);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<PlayerDeathEvent>(OnPlayerDeath);
    }
}
