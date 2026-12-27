using UnityEngine;

/// <summary>
/// Shared base state for player Lumen Mend phases, locking movement/actions, handling ground loss and hit interruption,
/// and tracking progressive Lumen drain across active heal channels.
/// </summary>
public abstract class Player_LumenMendState : PlayerState
{
    protected const float MEND_STARTUP_DURATION = 0.25f;
    protected const float MEND_ACTIVE_DRAIN_DURATION = 33f * 0.027f; // export_alt Time Per MP Drain UnCH (0.027s/MP)
    protected const float MEND_HEAL_BEAT_DURATION = 0.20f;
    protected const float MEND_GET_ONCE_DURATION = 5f / 21.73913f; // Focus Get Once 5f @ 21.739fps (0.23s)
    protected const float FIRST_REACTION_GRACE_DURATION = 0.20f;
    protected const float REACTION_GRACE_DURATION = 0.45f;
    protected const float MEND_GET_LOOP_DURATION = 10f / 12f;

    private readonly struct LumenDrainSnapshot
    {
        public readonly float Duration;
        public readonly float Delay;
        public readonly float GraceDuration;
        public readonly float Elapsed;
        public readonly float TickInterval;
        public readonly float TickTimer;
        public readonly int Drained;
        public readonly int TargetCost;

        public LumenDrainSnapshot(float duration, float delay, float graceDuration, float elapsed, float tickInterval, float tickTimer, int drained, int targetCost)
        {
            Duration = duration;
            Delay = delay;
            GraceDuration = graceDuration;
            Elapsed = elapsed;
            TickInterval = tickInterval;
            TickTimer = tickTimer;
            Drained = drained;
            TargetCost = targetCost;
        }
    }

    private float drainDuration;
    private float drainDelay;
    private float drainGraceDuration;
    private float drainElapsed;
    private float drainTickInterval;
    private float drainTickTimer;
    private int drainedLumen;
    private int targetDrainCost;
    private LumenDrainSnapshot? pendingTransfer;

    public override bool CanGaleStepDuringState => false;

    protected Player_LumenMendState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Locks player velocity to zero on state entry.
    /// </summary>
    public override void Enter()
    {
        base.Enter();
        player.SetVelocity(0f, 0f);
    }

    /// <summary>
    /// Keeps the player stationary throughout Focus physics updates.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        player.SetVelocity(0f, 0f);
    }

    /// <summary>
    /// Updates animation parameters and drops into <see cref="Player.fallState"/> if ground support disappears beneath the player.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (!player.groundDetected && !player.IsRidingLift)
        {
            stateMachine.ChangeState(player.fallState);
        }
    }

    /// <summary>
    /// Gets the remaining SOUL cost unpaid for the currently active Focus drain cycle.
    /// </summary>
    protected int RemainingDrainCost => Mathf.Max(0, targetDrainCost - drainedLumen);

    protected float DrainElapsed => drainElapsed;
    protected bool IsLumenDrainComplete => drainElapsed >= drainDuration && (player.lumen == null || drainedLumen >= targetDrainCost);

    public override void Exit()
    {
        base.Exit();
        pendingTransfer = null;
    }

    protected bool HasAvailableLumen(int requiredLumen)
    {
        return player.lumen == null || player.lumen.HasEnoughLumen(requiredLumen);
    }

    protected bool HasEnoughLumenForFullCost()
    {
        int fullCost = player.lumen != null ? player.lumen.MendLumenCost : 0;
        return HasAvailableLumen(fullCost);
    }

    protected void BeginLumenDrain(float duration, float startupDelay = 0f, float graceDuration = REACTION_GRACE_DURATION)
    {
        drainDuration = Mathf.Max(0f, duration);
        drainDelay = Mathf.Clamp(startupDelay, 0f, drainDuration);
        drainGraceDuration = Mathf.Max(0f, graceDuration);
        drainElapsed = 0f;
        drainedLumen = 0;
        targetDrainCost = player.lumen != null ? player.lumen.MendLumenCost : 0;
        float activeDuration = Mathf.Max(0f, drainDuration - drainDelay);
        drainTickInterval = targetDrainCost > 0 && activeDuration > 0f ? activeDuration / targetDrainCost : 0f;
        drainTickTimer = 0f;
        pendingTransfer = null;
    }

    protected bool ResumeTransferredLumenDrain()
    {
        if (!pendingTransfer.HasValue) return false;

        LumenDrainSnapshot snapshot = pendingTransfer.Value;
        pendingTransfer = null;
        drainDuration = snapshot.Duration;
        drainDelay = snapshot.Delay;
        drainGraceDuration = snapshot.GraceDuration;
        drainElapsed = snapshot.Elapsed;
        drainTickInterval = snapshot.TickInterval;
        drainTickTimer = snapshot.TickTimer;
        drainedLumen = snapshot.Drained;
        targetDrainCost = snapshot.TargetCost;
        return true;
    }

    protected void TransferLumenDrainTo(Player_LumenMendState nextState)
    {
        if (nextState == null) return;
        nextState.pendingTransfer = new LumenDrainSnapshot(drainDuration, drainDelay, drainGraceDuration, drainElapsed, drainTickInterval, drainTickTimer, drainedLumen, targetDrainCost);
    }

    protected bool RefundIfWithinReactionGrace()
    {
        float activeElapsed = Mathf.Max(0f, drainElapsed - drainDelay);
        if (activeElapsed > drainGraceDuration) return false;

        if (drainedLumen > 0 && player.lumen != null)
        {
            player.lumen.RefundLumen(drainedLumen);
            drainedLumen = 0;
        }

        return true;
    }

    protected bool StepLumenDrain(float deltaTime)
    {
        if (player.lumen == null || targetDrainCost <= 0 || drainedLumen >= targetDrainCost) return true;

        float prevElapsed = drainElapsed;
        drainElapsed += deltaTime;
        if (drainElapsed < drainDelay) return true;

        float activeStep = prevElapsed < drainDelay
            ? drainElapsed - drainDelay
            : deltaTime;

        if (drainTickInterval <= 0f)
        {
            return CompleteLumenDrain();
        }

        drainTickTimer += activeStep;
        while (drainTickTimer >= drainTickInterval && drainedLumen < targetDrainCost)
        {
            drainTickTimer -= drainTickInterval;
            if (!player.lumen.ConsumeLumen(1, isGradual: true))
            {
                return false;
            }
            drainedLumen++;
        }

        return true;
    }

    protected bool CompleteLumenDrain()
    {
        if (player.lumen == null) return true;

        int remaining = targetDrainCost - drainedLumen;
        if (remaining <= 0) return true;

        if (!player.lumen.ConsumeLumen(remaining, isGradual: true))
        {
            return false;
        }

        drainedLumen += remaining;
        return true;
    }
}
