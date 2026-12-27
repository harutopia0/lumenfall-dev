using UnityEngine;

/// <summary>
/// Manages sitting, Rest Burst, idle -> Fall Asleep (10s), Startle wake-up (Wake To Sit),
/// smooth Get Off, Idle Pause (0.10s), and RespawnResting (1.20s sleep -> Startle -> RestingIdle)
/// on a <see cref="RestBench"/> matching export_alt bench_control.asset and Knight_1.prefab.
/// </summary>
public class Player_RestBenchState : PlayerState
{
    public enum BenchPhase
    {
        SittingDown,
        RespawnSleeping,
        RestingIdle,
        FallingAsleep,
        Asleep,
        Startling,
        GettingOff,
        IdlePause
    }

    public const float SitMoveDuration = 0.20f;
    public const float SitSettleDuration = 0.30f;
    public const float MinRestInputDelay = 0.50f;
    public const float FallAsleepWaitDuration = 10.0f;
    public const float FallAsleepAnimDuration = 2f / 12f;
    public const float RespawnInitSleepDuration = 1.20f;
    public const float StartleDuration = 9f / 12f;
    public const float GetOffMoveDuration = 0.20f;
    public const float GetOffTotalDuration = 0.25f;
    public const float IdlePauseDuration = 0.10f;

    private static readonly int HashSit = Animator.StringToHash("playerSit");
    private static readonly int HashSitIdle = Animator.StringToHash("playerSitIdle");
    private static readonly int HashSitFallAsleep = Animator.StringToHash("playerSitFallAsleep");
    private static readonly int HashSitAsleep = Animator.StringToHash("playerSitAsleep");
    private static readonly int HashSitWakeToSit = Animator.StringToHash("playerSitWakeToSit");
    private static readonly int HashSitGetOff = Animator.StringToHash("playerSitGetOff");
    private static readonly int HashIdle = Animator.StringToHash("playerIdle");

    public override bool CanGaleStepDuringState => false;

    /// <summary>When true, enters into the respawn sleep pose (1.20s -> Startle -> RestingIdle).</summary>
    public bool RespawnResting { get; set; }

    public BenchPhase Phase { get; private set; }

    private float phaseTimer;
    private float restInputDelayTimer;
    private float fallAsleepTimer;
    private float sitMoveElapsed;
    private float getOffElapsed;
    private Vector2 sitStartPos;
    private Vector2 sitTargetPos;
    private Vector2 getOffTargetPos;
    private Vector2 desiredPhysicsPos;
    private bool hasSitTarget;
    private bool lockPhysicsPosition;
    private bool restBurstTriggered;
    private bool returnToRestingAfterStartle;
    private bool animIdle;

    public Player_RestBenchState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        triggerCalled = false;
        phaseTimer = 0f;
        restInputDelayTimer = 0f;
        fallAsleepTimer = 0f;
        sitMoveElapsed = 0f;
        getOffElapsed = 0f;
        restBurstTriggered = false;
        returnToRestingAfterStartle = false;
        animIdle = false;

        player.ZeroVelocity();
        player.ResetFallTimer();
        player.ClearKnockback();

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
        }

        if (player.CurrentBench != null)
        {
            player.CurrentBench.SetPromptVisible(false);
            Vector3 benchPos = player.CurrentBench.GetSitPosition(player);
            sitStartPos = player.transform.position;
            sitTargetPos = new Vector2(benchPos.x, benchPos.y);
            hasSitTarget = true;
            player.SetFacing(player.CurrentBench.GetSitFacingDirection());
        }
        else
        {
            hasSitTarget = false;
            sitStartPos = player.transform.position;
            sitTargetPos = sitStartPos;
        }

        if (RespawnResting)
        {
            RespawnResting = false;
            restBurstTriggered = true;
            returnToRestingAfterStartle = true;
            EnterPhase(BenchPhase.RespawnSleeping);
        }
        else
        {
            EnterPhase(BenchPhase.SittingDown);
            player.CurrentBench?.PlayRestAudio(player);
        }
    }

    public override void Exit()
    {
        lockPhysicsPosition = false;
        returnToRestingAfterStartle = false;
        ClearBenchAnim();
        player.CurrentBench?.OnRestEnded();
        if (rb != null)
        {
            rb.gravityScale = player.defaultGravityScale;
        }
    }

    public override void Update()
    {
        switch (Phase)
        {
            case BenchPhase.SittingDown:
                phaseTimer -= Time.deltaTime;
                if (hasSitTarget)
                {
                    sitMoveElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(sitMoveElapsed / SitMoveDuration);
                    float smoothT = t * t * (3f - 2f * t);
                    desiredPhysicsPos = Vector2.Lerp(sitStartPos, sitTargetPos, smoothT);
                }

                if (phaseTimer <= 0f)
                {
                    triggerCalled = false;
                    if (hasSitTarget)
                    {
                        SetPlayerPositionImmediate(sitTargetPos);
                    }
                    if (!restBurstTriggered)
                    {
                        restBurstTriggered = true;
                        player.CurrentBench?.OnRestBurstTriggered(player);
                    }
                    restInputDelayTimer = MinRestInputDelay;
                    EnterPhase(BenchPhase.RestingIdle);
                }
                break;

            case BenchPhase.RespawnSleeping:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f)
                {
                    EnterPhase(BenchPhase.Startling);
                }
                break;

            case BenchPhase.RestingIdle:
                if (restInputDelayTimer > 0f)
                {
                    restInputDelayTimer = Mathf.Max(0f, restInputDelayTimer - Time.deltaTime);
                }
                else if (HasExitInput())
                {
                    ApplyExitFacingFromInput();
                    returnToRestingAfterStartle = false;
                    EnterPhase(BenchPhase.GettingOff);
                    return;
                }

                fallAsleepTimer -= Time.deltaTime;
                if (fallAsleepTimer <= 0f)
                {
                    EnterPhase(BenchPhase.FallingAsleep);
                }
                break;

            case BenchPhase.FallingAsleep:
                if (HasExitInput())
                {
                    ApplyExitFacingFromInput();
                    returnToRestingAfterStartle = false;
                    EnterPhase(BenchPhase.Startling);
                    return;
                }

                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f)
                {
                    EnterPhase(BenchPhase.Asleep);
                }
                break;

            case BenchPhase.Asleep:
                if (HasExitInput())
                {
                    ApplyExitFacingFromInput();
                    returnToRestingAfterStartle = false;
                    EnterPhase(BenchPhase.Startling);
                }
                break;

            case BenchPhase.Startling:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f)
                {
                    if (returnToRestingAfterStartle)
                    {
                        returnToRestingAfterStartle = false;
                        restInputDelayTimer = 0f;
                        EnterPhase(BenchPhase.RestingIdle);
                    }
                    else
                    {
                        EnterPhase(BenchPhase.GettingOff);
                    }
                }
                break;

            case BenchPhase.GettingOff:
                getOffElapsed += Time.deltaTime;
                phaseTimer -= Time.deltaTime;

                float moveT = Mathf.Clamp01(getOffElapsed / GetOffMoveDuration);
                float smoothMove = moveT * moveT * (3f - 2f * moveT);
                desiredPhysicsPos = Vector2.Lerp(sitTargetPos, getOffTargetPos, smoothMove);

                if (phaseTimer <= 0f)
                {
                    EnterPhase(BenchPhase.IdlePause);
                }
                break;

            case BenchPhase.IdlePause:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f)
                {
                    FinishWakeUp();
                }
                break;
        }
    }

    public override void PhysicsUpdate()
    {
        if (rb == null) return;

        if (lockPhysicsPosition && hasSitTarget)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
            rb.position = desiredPhysicsPos;
        }
        else if (Phase == BenchPhase.IdlePause)
        {
            rb.gravityScale = player.defaultGravityScale;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    /// <summary>
    /// Starts waking up from the bench (startles first if asleep, otherwise gets off smoothly).
    /// </summary>
    public void BeginWakeUp()
    {
        if (Phase == BenchPhase.RespawnSleeping
            || Phase == BenchPhase.Startling
            || Phase == BenchPhase.GettingOff
            || Phase == BenchPhase.IdlePause)
        {
            return;
        }

        if (Phase == BenchPhase.Asleep || Phase == BenchPhase.FallingAsleep)
        {
            returnToRestingAfterStartle = false;
            EnterPhase(BenchPhase.Startling);
        }
        else
        {
            EnterPhase(BenchPhase.GettingOff);
        }
    }

    /// <summary>
    /// Fast-forwards the idle timer in tests to exercise the 10s Fall Asleep transition cleanly.
    /// </summary>
    public void ForceFallAsleepForTest()
    {
        if (Phase == BenchPhase.RestingIdle)
        {
            EnterPhase(BenchPhase.Asleep);
        }
    }

    private void EnterPhase(BenchPhase nextPhase)
    {
        Phase = nextPhase;

        switch (nextPhase)
        {
            case BenchPhase.SittingDown:
                phaseTimer = SitSettleDuration;
                sitMoveElapsed = 0f;
                lockPhysicsPosition = true;
                desiredPhysicsPos = sitStartPos;
                SetBenchAnim(sit: true);
                break;

            case BenchPhase.RespawnSleeping:
                phaseTimer = RespawnInitSleepDuration;
                lockPhysicsPosition = true;
                desiredPhysicsPos = sitTargetPos;
                if (hasSitTarget) SetPlayerPositionImmediate(sitTargetPos);
                SetBenchAnim(sitFallAsleep: true);
                break;

            case BenchPhase.RestingIdle:
                fallAsleepTimer = FallAsleepWaitDuration;
                lockPhysicsPosition = true;
                desiredPhysicsPos = sitTargetPos;
                if (hasSitTarget) SetPlayerPositionImmediate(sitTargetPos);
                SetBenchAnim(sitIdle: true);
                break;

            case BenchPhase.FallingAsleep:
                phaseTimer = FallAsleepAnimDuration;
                lockPhysicsPosition = true;
                desiredPhysicsPos = sitTargetPos;
                SetBenchAnim(sitFallAsleep: true);
                break;

            case BenchPhase.Asleep:
                phaseTimer = 0f;
                lockPhysicsPosition = true;
                desiredPhysicsPos = sitTargetPos;
                SetBenchAnim(sitAsleep: true);
                break;

            case BenchPhase.Startling:
                phaseTimer = StartleDuration;
                lockPhysicsPosition = true;
                desiredPhysicsPos = sitTargetPos;
                SetBenchAnim(sitWakeToSit: true);
                break;

            case BenchPhase.GettingOff:
                triggerCalled = false;
                getOffElapsed = 0f;
                phaseTimer = GetOffTotalDuration;
                lockPhysicsPosition = true;
                desiredPhysicsPos = sitTargetPos;
                float standingY = player.FindGroundPointY(sitTargetPos.x, sitTargetPos.y + 0.5f, 4f, sitTargetPos.y);
                getOffTargetPos = new Vector2(sitTargetPos.x, standingY);
                SetBenchAnim(sitGetOff: true);
                break;

            case BenchPhase.IdlePause:
                phaseTimer = IdlePauseDuration;
                lockPhysicsPosition = false;
                SetPlayerPositionImmediate(getOffTargetPos);
                if (rb != null)
                {
                    rb.gravityScale = player.defaultGravityScale;
                    rb.linearVelocity = Vector2.zero;
                }
                SetBenchAnim(idle: true);
                break;
        }
    }

    private void ApplyExitFacingFromInput()
    {
        if (player.moveInput.x < -0.25f)
        {
            player.SetFacing(FacingDirection.Left);
        }
        else if (player.moveInput.x > 0.25f)
        {
            player.SetFacing(FacingDirection.Right);
        }
        else if (player.CurrentBench != null)
        {
            player.SetFacing(player.CurrentBench.GetSitFacingDirection());
        }
    }

    private bool HasExitInput()
    {
        if (input == null) return false;

        if (input.Player.Jump.WasPressedThisFrame()
            || input.Player.Attack.WasPressedThisFrame()
            || input.Player.Dash.WasPressedThisFrame()
            || input.Player.Cast.WasPressedThisFrame())
        {
            return true;
        }

        Vector2 move = player.moveInput;
        return Mathf.Abs(move.x) > 0.25f || Mathf.Abs(move.y) > 0.5f;
    }

    private void FinishWakeUp()
    {
        SetPlayerPositionImmediate(getOffTargetPos);

        if (rb != null)
        {
            rb.gravityScale = player.defaultGravityScale;
        }

        stateMachine.ChangeState(player.idleState);

        if (player.NearBench && player.CurrentBench != null && player.CurrentBench.CanSitNow)
        {
            player.CurrentBench.SetPromptVisible(true);
        }
    }

    private void SetPlayerPositionImmediate(Vector2 pos)
    {
        player.transform.position = new Vector3(pos.x, pos.y, player.transform.position.z);
        if (rb != null)
        {
            rb.position = pos;
        }
        Physics2D.SyncTransforms();
    }

    private void SetBenchAnim(
        bool sit = false,
        bool sitIdle = false,
        bool sitFallAsleep = false,
        bool sitAsleep = false,
        bool sitWakeToSit = false,
        bool sitGetOff = false,
        bool idle = false)
    {
        if (anim == null) return;

        animIdle = idle;

        anim.SetBool("sit", sit);
        anim.SetBool("sitIdle", sitIdle);
        anim.SetBool("sitFallAsleep", sitFallAsleep);
        anim.SetBool("sitAsleep", sitAsleep);
        anim.SetBool("sitWakeToSit", sitWakeToSit);
        anim.SetBool("sitGetOff", sitGetOff);
        anim.SetBool("idle", idle);

        int targetHash = 0;
        if (sit) targetHash = HashSit;
        else if (sitIdle) targetHash = HashSitIdle;
        else if (sitFallAsleep) targetHash = HashSitFallAsleep;
        else if (sitAsleep) targetHash = HashSitAsleep;
        else if (sitWakeToSit) targetHash = HashSitWakeToSit;
        else if (sitGetOff) targetHash = HashSitGetOff;
        else if (idle) targetHash = HashIdle;

        if (targetHash != 0)
        {
            anim.Play(targetHash, 0, 0f);
            anim.Update(0f);
        }
    }

    private void ClearBenchAnim()
    {
        if (anim == null) return;

        anim.SetBool("sit", false);
        anim.SetBool("sitIdle", false);
        anim.SetBool("sitFallAsleep", false);
        anim.SetBool("sitAsleep", false);
        anim.SetBool("sitWakeToSit", false);
        anim.SetBool("sitGetOff", false);
        if (animIdle)
        {
            anim.SetBool("idle", false);
            animIdle = false;
        }
    }
}
