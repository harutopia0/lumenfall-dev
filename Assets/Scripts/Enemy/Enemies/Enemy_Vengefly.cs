using UnityEngine;

/// <summary>
/// Airborne chaser (<c>Muỗi rêu / Vengefly</c>) that hovers near its spawn area until detecting
/// the player within aggro range, startles briefly, and homes toward them.
/// </summary>
public class Enemy_Vengefly : Enemy
{
    [Header("Vengefly Flight Settings")]
    [Tooltip("Horizontal patrol wander distance around spawn while hovering idle.")]
    [SerializeField] private float hoverWanderRadius = 2.5f;

    [Tooltip("Brief startle delay in seconds when noticing the player before chasing.")]
    [SerializeField] private float startleDuration = 0.2f;

    [Tooltip("Airborne homing chase speed once aggroed.")]
    [SerializeField] private float chaseSpeed = 6.5f;

    [Tooltip("Steering acceleration during airborne pursuit.")]
    [SerializeField] private float chaseAcceleration = 18f;

    [Tooltip("Duration without line of sight before dropping chase.")]
    [SerializeField] private float loseSightDelay = 2f;

    /// <summary>Airborne hover patrol state.</summary>
    public Enemy_FlyHoverState HoverState { get; private set; }

    /// <summary>Airborne startle and homing pursuit state.</summary>
    public Enemy_FlyChaseState ChaseState { get; private set; }

    private void Reset()
    {
        moveSpeed = 2f;
        detectionRadius = 8f;
        loseAggroRadius = 12f;
        Enemy_Health hp = GetComponent<Enemy_Health>();
        if (hp != null) hp.InitializeDefaultHp(8f);
    }

    /// <summary>
    /// Initializes hover, chase, and death states and disables gravity for flight.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        deadState = new Enemy_DeadState(this, stateMachine, "dead");
        HoverState = new Enemy_FlyHoverState(this, stateMachine, "idle", EngageTarget, hoverWanderRadius);
        ChaseState = new Enemy_FlyChaseState(
            this,
            stateMachine,
            "chase",
            HoverState,
            startleDuration,
            chaseSpeed,
            chaseAcceleration,
            loseSightDelay);

        if (Health != null)
        {
            Health.OnHit += HandleHitAggro;
        }
    }

    /// <summary>
    /// Initializes Vengefly in airborne hover state.
    /// </summary>
    protected override void Start()
    {
        base.Start();
        stateMachine.Initalize(HoverState);
    }

    private void OnDestroy()
    {
        if (Health != null)
        {
            Health.OnHit -= HandleHitAggro;
        }
    }

    /// <summary>
    /// Disengages airborne pursuit and returns to hover state when the player dies.
    /// </summary>
    protected override void HandlePlayerDeath()
    {
        if (stateMachine.currentState == ChaseState)
        {
            stateMachine.ChangeState(HoverState);
        }
    }

    private void EngageTarget(Transform playerTarget)
    {
        if (playerTarget == null || Health.IsDead) return;
        ChaseState.SetTarget(playerTarget);
        stateMachine.ChangeState(ChaseState);
    }

    private void HandleHitAggro(Transform attacker)
    {
        if (stateMachine.currentState != HoverState) return;

        Transform resolved = ResolveAggroTargetFromAttacker(attacker);
        if (resolved != null) EngageTarget(resolved);
    }
}
