using UnityEngine;

/// <summary>
/// Abstract base for homing flyers (Folly / Mage Balloon archetype: Ashwraith, Prism Wisp).
/// Telegraphs briefly on player detection, then accelerates smoothly toward the player with 2D hit bounce.
/// </summary>
public abstract class Enemy_HomingFlyer : Enemy
{
    [Header("Homing Flyer Settings (export_alt Folly)")]
    [SerializeField] private float startleDuration = 0.2f;
    [SerializeField] private float chaseAcceleration = 8.5f;
    [SerializeField] private float attentionSpan = 6f;

    public HomingFlyer_IdleState IdleState { get; private set; }
    public HomingFlyer_StartleState StartleState { get; private set; }
    public HomingFlyer_ChaseState ChaseState { get; private set; }

    public Transform Target { get; private set; }
    public float StartleDuration => startleDuration;
    public float ChaseAcceleration => chaseAcceleration;
    public float AttentionSpan => attentionSpan;

    protected virtual void Reset()
    {
        moveSpeed = 5.5f;
        detectionRadius = 7.8f;
        loseAggroRadius = 15f;
        knockbackMultiplier = 1.4f;
        Enemy_Health hp = GetComponent<Enemy_Health>();
        if (hp != null) hp.InitializeDefaultHp(13f);
    }

    protected override void Awake()
    {
        base.Awake();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        IdleState = new HomingFlyer_IdleState(this, stateMachine, "");
        StartleState = new HomingFlyer_StartleState(this, stateMachine, "spawn");
        ChaseState = new HomingFlyer_ChaseState(this, stateMachine, "");
        deadState = new Enemy_DeadState(this, stateMachine, "dead");
    }

    protected override void Start()
    {
        base.Start();
        stateMachine.Initalize(IdleState);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (Health != null) Health.OnHit += OnDamaged;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (Health != null) Health.OnHit -= OnDamaged;
    }

    private void OnDamaged(Transform attacker)
    {
        if (Target == null && CurrentState == IdleState)
        {
            Transform resolved = ResolveAggroTargetFromAttacker(attacker);
            if (resolved != null)
            {
                Target = resolved;
                stateMachine.ChangeState(ChaseState);
            }
        }
    }

    public void SetTarget(Transform target) => Target = target;

    protected override void HandlePlayerDeath()
    {
        base.HandlePlayerDeath();
        Target = null;
        if (Health == null || !Health.IsDead)
        {
            stateMachine.ChangeState(IdleState);
        }
    }
}
