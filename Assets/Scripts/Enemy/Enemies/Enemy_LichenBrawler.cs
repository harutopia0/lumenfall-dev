using UnityEngine;

/// <summary>
/// Grounded patrolling charger (<c>Lính rêu / Lichen Brawler</c>) that wanders along platforms
/// and rushes horizontally with arms raised when spotting the player at ground elevation.
/// </summary>
public class Enemy_LichenBrawler : Enemy
{
    [Header("Lichen Brawler Rush Settings")]
    [Tooltip("Horizontal charge speed when rushing toward a spotted player.")]
    [SerializeField] private float rushSpeed = 4.8f;

    [Tooltip("Brief wind-up delay before accelerating into the rush.")]
    [SerializeField] private float anticipationDuration = 0.15f;

    [Tooltip("Maximum vertical difference from player allowed to engage or sustain the rush.")]
    [SerializeField] private float maxVerticalAggroDiff = 2.5f;

    [Tooltip("Minimum delay before turning back if the player jumps over the rushing brawler.")]
    [SerializeField] private float turnCommitDuration = 0.3f;

    [Tooltip("Seconds spent idling at a ledge or low wall facing the player before returning to patrol.")]
    [SerializeField] private float edgeWaitDuration = 1.5f;

    [Tooltip("Cooldown in seconds before rushing again after aborting at an unreachable ledge or wall.")]
    [SerializeField] private float rushCooldown = 1.5f;

    private float rushCooldownTimer;

    /// <summary>Grounded patrol walk state.</summary>
    public Enemy_PatrolState PatrolState { get; private set; }

    /// <summary>Brief pause state before flipping at walls or ledges.</summary>
    public Enemy_IdlePauseState IdlePauseState { get; private set; }

    /// <summary>Horizontal aggro rush state toward the player.</summary>
    public Enemy_BrawlerRushState RushState { get; private set; }

    private void Reset()
    {
        moveSpeed = 1.8f;
        turnPauseDuration = 0.5f;
        detectionRadius = 7f;
        loseAggroRadius = 11f;
        knockbackMultiplier = 0.8f;
        Enemy_Health hp = GetComponent<Enemy_Health>();
        if (hp != null) hp.InitializeDefaultHp(15f);
    }

    /// <summary>
    /// Initializes patrol, turn pause, rush, and death states for Lichen Brawler.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();

        deadState = new Enemy_DeadState(this, stateMachine, "dead");
        IdlePauseState = new Enemy_IdlePauseState(this, stateMachine, "idle", () => PatrolState, true, TryEngagePlayerFromPatrol);
        PatrolState = new Enemy_PatrolState(this, stateMachine, "move", () => IdlePauseState, TryEngagePlayerFromPatrol);
        RushState = new Enemy_BrawlerRushState(
            this,
            stateMachine,
            "rush",
            PatrolState,
            rushSpeed,
            anticipationDuration,
            maxVerticalAggroDiff,
            turnCommitDuration,
            edgeWaitDuration,
            () => rushCooldownTimer = rushCooldown);

        if (Health != null)
        {
            Health.OnHit += HandleHitAggro;
        }
    }

    /// <summary>
    /// Initializes Lichen Brawler in grounded patrol state.
    /// </summary>
    protected override void Start()
    {
        base.Start();
        stateMachine.Initalize(PatrolState);
    }

    /// <summary>
    /// Counts down post-ledge rush cooldown alongside FSM updates.
    /// </summary>
    protected override void Update()
    {
        if (rushCooldownTimer > 0f)
        {
            rushCooldownTimer -= Time.deltaTime;
        }

        base.Update();
    }

    private void OnDestroy()
    {
        if (Health != null)
        {
            Health.OnHit -= HandleHitAggro;
        }
    }

    /// <summary>
    /// Returns to patrol state if the player dies mid-rush.
    /// </summary>
    protected override void HandlePlayerDeath()
    {
        if (stateMachine.currentState == RushState)
        {
            stateMachine.ChangeState(PatrolState);
        }
    }

    private bool TryEngagePlayerFromPatrol()
    {
        if (rushCooldownTimer > 0f) return false;
        if (!TryDetectPlayer(out Transform playerTarget)) return false;

        float verticalDiff = Mathf.Abs(playerTarget.position.y - transform.position.y);
        if (verticalDiff > maxVerticalAggroDiff) return false;

        EngageRush(playerTarget);
        return true;
    }

    private void EngageRush(Transform playerTarget)
    {
        if (playerTarget == null || Health.IsDead) return;
        RushState.SetTarget(playerTarget);
        stateMachine.ChangeState(RushState);
    }

    private void HandleHitAggro(Transform attacker)
    {
        if (stateMachine.currentState == RushState || Health.IsDead) return;

        Transform resolved = ResolveAggroTargetFromAttacker(attacker);

        if (resolved != null && Mathf.Abs(resolved.position.y - transform.position.y) <= maxVerticalAggroDiff)
        {
            EngageRush(resolved);
        }
    }
}
