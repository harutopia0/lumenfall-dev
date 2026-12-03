using UnityEngine;

/// <summary>
/// Passive ground crawler (<c>Bò rêu / Crawlid</c>) that patrols horizontally,
/// turning cleanly at walls and ledges while dealing contact damage.
/// </summary>
public class Enemy_Crawlid : Enemy
{
    /// <summary>Ground patrol movement state.</summary>
    public Enemy_PatrolState PatrolState { get; private set; }

    /// <summary>Optional pause state at walls or ledges when <see cref="Enemy.TurnPauseDuration"/> exceeds zero.</summary>
    public Enemy_IdlePauseState IdlePauseState { get; private set; }

    private void Reset()
    {
        moveSpeed = 2.5f;
        turnPauseDuration = 0f;
        Enemy_Health hp = GetComponent<Enemy_Health>();
        if (hp != null) hp.InitializeDefaultHp(8f);
    }

    /// <summary>
    /// Initializes Crawlid patrol, optional turn pause, and death states.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();

        deadState = new Enemy_DeadState(this, stateMachine, "dead");
        IdlePauseState = new Enemy_IdlePauseState(this, stateMachine, "idle", () => PatrolState);
        PatrolState = new Enemy_PatrolState(this, stateMachine, "move", () => IdlePauseState);
    }

    /// <summary>
    /// Enters the initial ground patrol state.
    /// </summary>
    protected override void Start()
    {
        base.Start();
        stateMachine.Initalize(PatrolState);
    }
}
