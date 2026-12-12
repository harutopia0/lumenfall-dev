using UnityEngine;

/// <summary>
/// Abstract base for passive ground-patrolling crawlers (Crawlid archetype: Turfback, Cinderback, Leafback).
/// Patrols horizontally and turns cleanly at walls and ledges while dealing contact damage.
/// </summary>
public abstract class Enemy_GroundCrawler : Enemy
{
    /// <summary>Ground patrol movement state.</summary>
    public Enemy_PatrolState PatrolState { get; private set; }

    /// <summary>Turn-around animation state at walls and ledges (Crawler.Turn parity).</summary>
    public Enemy_TurnState TurnState { get; private set; }

    /// <summary>Optional pause state at walls or ledges when <see cref="Enemy.TurnPauseDuration"/> exceeds zero.</summary>
    public Enemy_IdlePauseState IdlePauseState { get; private set; }

    protected virtual float DefaultHp => 8f;

    protected virtual void Reset()
    {
        moveSpeed = 2f;
        turnPauseDuration = 0f;
        knockbackMultiplier = 0f;
        Enemy_Health hp = GetComponent<Enemy_Health>();
        if (hp != null) hp.InitializeDefaultHp(DefaultHp);
    }

    protected override void Awake()
    {
        base.Awake();
        if (rb != null)
        {
            rb.gravityScale = 1f * ExportAltGravityScale;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        deadState = new Enemy_DeadState(this, stateMachine, "dead");
        IdlePauseState = new Enemy_IdlePauseState(this, stateMachine, "idle", () => PatrolState);
        TurnState = new Enemy_TurnState(
            this,
            stateMachine,
            "turn",
            () => TurnPauseDuration > 0f ? (EnemyState)IdlePauseState : PatrolState);
        PatrolState = new Enemy_PatrolState(this, stateMachine, "move", () => IdlePauseState, getTurnState: () => TurnState);
    }

    protected override void Start()
    {
        base.Start();
        stateMachine.Initalize(PatrolState);
    }
}
