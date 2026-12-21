using UnityEngine;

/// <summary>
/// Manages sitting, Rest Burst, idle -> Fall Asleep (10s), Startle wake-up, and smooth Get Off
/// on a <see cref="RestBench"/> matching export_alt bench_control.asset timings.
/// </summary>
public class Player_RestBenchState : PlayerState
{
    public enum BenchPhase
    {
        SittingDown,
        RestingIdle,
        FallingAsleep,
        Asleep,
        Startling,
        GettingOff
    }

    private const float SitMoveDuration = 0.20f;
    private const float SitSettleDuration = 0.30f;
    private const float FallAsleepWaitDuration = 10.0f;
    private const float FallAsleepAnimDuration = 0.25f;
    private const float StartleDuration = 0.28f;
    private const float GetOffMoveDuration = 0.20f;
    private const float GetOffTotalDuration = 0.25f;
    private const float MinRestInputDelay = 0.20f;

    public override bool CanGaleStepDuringState => false;

    /// <summary>When true, enters directly into the resting idle pose (used on bench respawn after death).</summary>
    public bool RespawnResting { get; set; }

    public BenchPhase Phase { get; private set; }

    private float phaseTimer;
    private float restElapsed;
    private float sitMoveElapsed;
    private float getOffElapsed;
    private Vector2 sitStartPos;
    private Vector2 sitTargetPos;
    private Vector2 getOffTargetPos;
    private bool hasSitTarget;
    private bool restBurstTriggered;

    public Player_RestBenchState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        triggerCalled = false;
        restElapsed = 0f;
        sitMoveElapsed = 0f;
        getOffElapsed = 0f;
        restBurstTriggered = false;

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
            sitTargetPos = player.transform.position;
        }

        if (RespawnResting)
        {
            RespawnResting = false;
            restBurstTriggered = true;
            if (hasSitTarget)
            {
                SetPlayerPositionImmediate(sitTargetPos);
            }
            Phase = BenchPhase.RestingIdle;
            phaseTimer = 0f;
            SetBenchAnim(sitIdle: true);
        }
        else
        {
            Phase = BenchPhase.SittingDown;
            phaseTimer = SitSettleDuration;
            SetBenchAnim(sit: true);
            player.CurrentBench?.PlayRestAudio(player);
        }
    }

    public override void Exit()
    {
        SetBenchAnim();
        player.CurrentBench?.OnRestEnded();
        if (rb != null)
        {
            rb.gravityScale = player.defaultGravityScale;
        }
    }

    public override void Update()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        switch (Phase)
        {
            case BenchPhase.SittingDown:
                phaseTimer -= Time.deltaTime;
                if (hasSitTarget)
                {
                    sitMoveElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(sitMoveElapsed / SitMoveDuration);
                    float smoothT = t * t * (3f - 2f * t);
                    SetPlayerPositionImmediate(Vector2.Lerp(sitStartPos, sitTargetPos, smoothT));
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
                    Phase = BenchPhase.RestingIdle;
                    SetBenchAnim(sitIdle: true);
                }
                break;

            case BenchPhase.RestingIdle:
                if (hasSitTarget)
                {
                    SetPlayerPositionImmediate(sitTargetPos);
                }
                restElapsed += Time.deltaTime;

                if (restElapsed >= MinRestInputDelay && HasExitInput())
                {
                    BeginGetOff();
                    return;
                }

                if (restElapsed >= FallAsleepWaitDuration)
                {
                    Phase = BenchPhase.FallingAsleep;
                    phaseTimer = FallAsleepAnimDuration;
                    SetBenchAnim(sitFallAsleep: true);
                }
                break;

            case BenchPhase.FallingAsleep:
                if (hasSitTarget)
                {
                    SetPlayerPositionImmediate(sitTargetPos);
                }

                if (HasExitInput())
                {
                    BeginStartle();
                    return;
                }

                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f)
                {
                    Phase = BenchPhase.Asleep;
                    SetBenchAnim(sitAsleep: true);
                }
                break;

            case BenchPhase.Asleep:
                if (hasSitTarget)
                {
                    SetPlayerPositionImmediate(sitTargetPos);
                }

                if (HasExitInput())
                {
                    BeginStartle();
                }
                break;

            case BenchPhase.Startling:
                if (hasSitTarget)
                {
                    SetPlayerPositionImmediate(sitTargetPos);
                }
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f)
                {
                    BeginGetOff();
                }
                break;

            case BenchPhase.GettingOff:
                getOffElapsed += Time.deltaTime;
                phaseTimer -= Time.deltaTime;

                float moveT = Mathf.Clamp01(getOffElapsed / GetOffMoveDuration);
                float smoothMove = moveT * moveT * (3f - 2f * moveT);
                SetPlayerPositionImmediate(Vector2.Lerp(sitTargetPos, getOffTargetPos, smoothMove));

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

        rb.linearVelocity = Vector2.zero;
        if (hasSitTarget && Phase != BenchPhase.GettingOff && Phase != BenchPhase.SittingDown)
        {
            rb.position = sitTargetPos;
        }
    }

    /// <summary>
    /// Starts waking up from the bench (startles first if asleep, otherwise gets off smoothly).
    /// </summary>
    public void BeginWakeUp()
    {
        if (Phase == BenchPhase.GettingOff || Phase == BenchPhase.Startling) return;

        if (Phase == BenchPhase.Asleep || Phase == BenchPhase.FallingAsleep)
        {
            BeginStartle();
        }
        else
        {
            BeginGetOff();
        }
    }

    /// <summary>
    /// Fast-forwards the idle timer in tests to exercise the 10s Fall Asleep transition cleanly.
    /// </summary>
    public void ForceFallAsleepForTest()
    {
        if (Phase == BenchPhase.RestingIdle)
        {
            Phase = BenchPhase.Asleep;
            SetBenchAnim(sitAsleep: true);
        }
    }

    private void BeginStartle()
    {
        Phase = BenchPhase.Startling;
        phaseTimer = StartleDuration;
        SetBenchAnim(sitWake: true);
    }

    private void BeginGetOff()
    {
        triggerCalled = false;
        getOffElapsed = 0f;
        Phase = BenchPhase.GettingOff;
        phaseTimer = GetOffTotalDuration;

        float standingY = player.FindGroundPointY(sitTargetPos.x, sitTargetPos.y + 0.5f, 4f, sitTargetPos.y);
        getOffTargetPos = new Vector2(sitTargetPos.x, standingY);
        SetBenchAnim(sitWake: true);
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
        return Mathf.Abs(move.x) > 0.25f || move.y < -0.5f;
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
        bool sitWake = false)
    {
        if (anim == null) return;

        anim.SetBool("sit", sit);
        anim.SetBool("sitIdle", sitIdle);
        anim.SetBool("sitFallAsleep", sitFallAsleep);
        anim.SetBool("sitAsleep", sitAsleep);
        anim.SetBool("sitWake", sitWake);
    }
}
