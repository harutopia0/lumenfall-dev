using UnityEngine;

/// <summary>
/// Shared base state for player Focus phases, locking movement/actions, handling ground loss and hit interruption,
/// and tracking progressive SOUL drain across active heal channels.
/// </summary>
public abstract class Player_FocusState : PlayerState
{
    /// <summary>Initial wind-up delay in seconds before Focus begins consuming SOUL on the first mask.</summary>
    protected const float FOCUS_STARTUP_DURATION = 0.25f;

    /// <summary>First-mask reaction grace duration in seconds after SOUL drain starts.</summary>
    protected const float FIRST_REACTION_GRACE_DURATION = 0.20f;

    /// <summary>Post-heal continuation reaction grace duration in seconds.</summary>
    protected const float REACTION_GRACE_DURATION = 0.45f;

    /// <summary>Total loop duration in seconds for post-heal Focus continuation (10 frames at 12 FPS).</summary>
    protected const float FOCUS_GET_LOOP_DURATION = 10f / 12f;

    private readonly struct SoulDrainSnapshot
    {
        public readonly float Duration;
        public readonly float Delay;
        public readonly float GraceDuration;
        public readonly float Elapsed;
        public readonly float TickInterval;
        public readonly float TickTimer;
        public readonly int Drained;
        public readonly int TargetCost;

        public SoulDrainSnapshot(float duration, float delay, float graceDuration, float elapsed, float tickInterval, float tickTimer, int drained, int targetCost)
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
    private int drainedSoul;
    private int targetDrainCost;
    private SoulDrainSnapshot? pendingTransfer;

    /// <summary>
    /// Gets whether dashing is permitted during Focus; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    /// <summary>
    /// Initializes a new Focus state instance bound to the player FSM.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    protected Player_FocusState(Player player, StateMachine stateMachine, string animBoolName)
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

        if (!player.groundDetected)
        {
            stateMachine.ChangeState(player.fallState);
        }
    }

    /// <summary>
    /// Gets the remaining SOUL cost unpaid for the currently active Focus drain cycle.
    /// </summary>
    protected int RemainingDrainCost => Mathf.Max(0, targetDrainCost - drainedSoul);

    /// <summary>
    /// Clears any unconsumed drain transfer on state exit.
    /// </summary>
    public override void Exit()
    {
        base.Exit();
        pendingTransfer = null;
    }

    /// <summary>
    /// Returns whether the player currently holds at least <paramref name="requiredSoul"/> SOUL.
    /// </summary>
    /// <param name="requiredSoul">Minimum SOUL needed to start or finish a mask heal.</param>
    /// <returns><c>true</c> if no SOUL meter exists or available SOUL meets the threshold.</returns>
    protected bool HasAvailableSoul(int requiredSoul)
    {
        return player.soul == null || player.soul.HasEnoughSoul(requiredSoul);
    }

    /// <summary>
    /// Returns whether the player holds enough SOUL for a complete Focus mask heal cost.
    /// </summary>
    /// <returns><c>true</c> if no SOUL meter exists or current SOUL meets <see cref="Player_Soul.FocusSoulCost"/>.</returns>
    protected bool HasEnoughSoulForFullCost()
    {
        int fullCost = player.soul != null ? player.soul.FocusSoulCost : 0;
        return HasAvailableSoul(fullCost);
    }

    /// <summary>
    /// Resets progressive SOUL drain tracking for a channel lasting <paramref name="duration"/> seconds,
    /// waiting <paramref name="startupDelay"/> seconds before subtracting SOUL.
    /// </summary>
    /// <param name="duration">Total duration of the current heal channel in seconds.</param>
    /// <param name="startupDelay">Initial wind-up delay in seconds during which no SOUL is consumed.</param>
    protected void BeginSoulDrain(float duration, float startupDelay = 0f, float graceDuration = REACTION_GRACE_DURATION)
    {
        drainDuration = Mathf.Max(0f, duration);
        drainDelay = Mathf.Clamp(startupDelay, 0f, drainDuration);
        drainGraceDuration = Mathf.Max(0f, graceDuration);
        drainElapsed = 0f;
        drainedSoul = 0;
        targetDrainCost = player.soul != null ? player.soul.FocusSoulCost : 0;
        float activeDuration = Mathf.Max(0f, drainDuration - drainDelay);
        drainTickInterval = targetDrainCost > 0 && activeDuration > 0f ? activeDuration / targetDrainCost : 0f;
        drainTickTimer = 0f;
        pendingTransfer = null;
    }

    /// <summary>
    /// Attempts to resume an in-progress SOUL drain transferred from the previous Focus state.
    /// </summary>
    /// <returns><c>true</c> if a pending transfer existed and was restored; otherwise <c>false</c>.</returns>
    protected bool ResumeTransferredSoulDrain()
    {
        if (!pendingTransfer.HasValue) return false;

        SoulDrainSnapshot snapshot = pendingTransfer.Value;
        pendingTransfer = null;
        drainDuration = snapshot.Duration;
        drainDelay = snapshot.Delay;
        drainGraceDuration = snapshot.GraceDuration;
        drainElapsed = snapshot.Elapsed;
        drainTickInterval = snapshot.TickInterval;
        drainTickTimer = snapshot.TickTimer;
        drainedSoul = snapshot.Drained;
        targetDrainCost = snapshot.TargetCost;
        return true;
    }

    /// <summary>
    /// Transfers the active SOUL drain progress so the next Focus state finishes the remaining portion smoothly.
    /// </summary>
    /// <param name="nextState">Target Focus state that will continue and settle the current drain cycle.</param>
    protected void TransferSoulDrainTo(Player_FocusState nextState)
    {
        if (nextState == null) return;
        nextState.pendingTransfer = new SoulDrainSnapshot(drainDuration, drainDelay, drainGraceDuration, drainElapsed, drainTickInterval, drainTickTimer, drainedSoul, targetDrainCost);
    }

    /// <summary>
    /// Refunds any SOUL already deducted during the active reaction grace window when stopping cleanly.
    /// </summary>
    /// <returns><c>true</c> if still within the grace window; otherwise <c>false</c>.</returns>
    protected bool RefundIfWithinReactionGrace()
    {
        float activeElapsed = Mathf.Max(0f, drainElapsed - drainDelay);
        if (activeElapsed > drainGraceDuration) return false;

        if (drainedSoul > 0 && player.soul != null)
        {
            player.soul.RefundSoul(drainedSoul);
            drainedSoul = 0;
        }

        return true;
    }

    /// <summary>
    /// Advances discrete 1-SOUL-per-tick consumption during Focus channeling.
    /// </summary>
    /// <param name="deltaTime">Elapsed frame time in seconds.</param>
    /// <returns><c>true</c> if SOUL remains sufficient for the channel; <c>false</c> if SOUL ran out unexpectedly.</returns>
    protected bool StepSoulDrain(float deltaTime)
    {
        if (player.soul == null || targetDrainCost <= 0 || drainedSoul >= targetDrainCost) return true;

        float prevElapsed = drainElapsed;
        drainElapsed += deltaTime;
        if (drainElapsed < drainDelay) return true;

        float activeStep = prevElapsed < drainDelay
            ? drainElapsed - drainDelay
            : deltaTime;

        if (drainTickInterval <= 0f)
        {
            return CompleteSoulDrain();
        }

        drainTickTimer += activeStep;
        while (drainTickTimer >= drainTickInterval && drainedSoul < targetDrainCost)
        {
            drainTickTimer -= drainTickInterval;
            if (!player.soul.ConsumeSoul(1, isGradual: true))
            {
                return false;
            }
            drainedSoul++;
        }

        return true;
    }

    /// <summary>
    /// Consumes any remaining fractional SOUL required to reach the configured Focus cost when healing finishes.
    /// </summary>
    /// <returns><c>true</c> if the full Focus SOUL cost was satisfied; otherwise <c>false</c>.</returns>
    protected bool CompleteSoulDrain()
    {
        if (player.soul == null) return true;

        int remaining = targetDrainCost - drainedSoul;
        if (remaining <= 0) return true;

        if (!player.soul.ConsumeSoul(remaining, isGradual: true))
        {
            return false;
        }

        drainedSoul += remaining;
        return true;
    }
}
