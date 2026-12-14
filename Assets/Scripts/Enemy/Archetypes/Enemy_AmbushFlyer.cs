using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Abstract base for ambush flyers (Mossfly archetype: Sporeflit, Petal Moth).
/// Conceals in foliage until player approaches, shakes and emerges upward, then drifts slowly toward player.
/// </summary>
public abstract class Enemy_AmbushFlyer : Enemy
{
    [Header("Ambush Flyer Settings (export_alt Mossfly)")]
    [SerializeField] private bool startFlying = true;
    [SerializeField] private float alertRadius = 6.12f;
    [SerializeField] private float wakePauseDuration = 0.5f;
    [SerializeField] private float shakeDuration = 0.8f;
    [SerializeField] private float appearDuration = 0.5f;
    [SerializeField] private float emergeRiseSpeed = 1f;
    [SerializeField] private float flyAcceleration = 3f;
    [SerializeField] private float bobAmplitude = 0.45f;
    [SerializeField] private float bobFrequency = 2.6f;

    [Header("Emerge Audio")]
    [SerializeField] private SoundCue emergeCue;

    public AmbushFlyer_RestState RestState { get; private set; }
    public AmbushFlyer_WakeState WakeState { get; private set; }
    public AmbushFlyer_FlyState FlyState { get; private set; }

    public Transform Target { get; private set; }
    public bool StartFlying => startFlying;
    public void ConfigureStartFlying(bool value) => startFlying = value;
    public float AlertRadius => alertRadius;
    public float WakePauseDuration => wakePauseDuration;
    public float ShakeDuration => shakeDuration;
    public float AppearDuration => appearDuration;
    public float EmergeRiseSpeed => emergeRiseSpeed;
    public float FlyAcceleration => flyAcceleration;
    public float BobAmplitude => bobAmplitude;
    public float BobFrequency => bobFrequency;

    protected virtual void Reset()
    {
        moveSpeed = 2f;
        alertRadius = 6.12f;
        detectionRadius = 6.12f;
        loseAggroRadius = 8.5f;
        knockbackMultiplier = 1f;
        Enemy_Health hp = GetComponent<Enemy_Health>();
        if (hp != null) hp.InitializeDefaultHp(15f);
    }

    protected override void Awake()
    {
        base.Awake();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        RestState = new AmbushFlyer_RestState(this, stateMachine, "rest");
        WakeState = new AmbushFlyer_WakeState(this, stateMachine, "");
        FlyState = new AmbushFlyer_FlyState(this, stateMachine, "");
        deadState = new Enemy_DeadState(this, stateMachine, "dead");
    }

    protected override void Start()
    {
        base.Start();
        stateMachine.Initalize(startFlying ? (EnemyState)FlyState : RestState);
    }

    public void SetTarget(Transform target) => Target = target;

    /// <summary>Allows group-wake triggers or damage to wake this flyer from rest.</summary>
    public void WakeUp(Transform target = null)
    {
        if (target != null) Target = target;
        if (CurrentState == RestState)
        {
            stateMachine.ChangeState(WakeState);
        }
    }

    public void PlayEmergeSfx()
    {
        EnemyAudio?.PlayOneShotCue(emergeCue);
    }

    protected override void HandlePlayerDeath()
    {
        base.HandlePlayerDeath();
        Target = null;
    }
}
