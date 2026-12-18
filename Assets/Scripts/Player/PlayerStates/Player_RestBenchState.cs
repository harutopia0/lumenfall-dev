using UnityEngine;

/// <summary>
/// Manages sitting, resting, and waking up on a <see cref="RestBench"/> without polling in <c>Player.Update</c>.
/// </summary>
public class Player_RestBenchState : PlayerState
{
    public enum BenchPhase
    {
        SittingDown,
        RestingIdle,
        WakingUp
    }

    private const float SitMoveDuration = 0.2f;
    private const float SitDownDuration = 0.25f;
    private const float WakeUpDuration = 0.35f;
    private const float MinRestInputDelay = 0.25f;

    public override bool CanGaleStepDuringState => false;

    /// <summary>When true, enters directly into the resting idle pose (used on bench respawn after death).</summary>
    public bool RespawnResting { get; set; }

    public BenchPhase Phase { get; private set; }

    private float phaseTimer;
    private float restElapsed;
    private float sitMoveElapsed;
    private Vector2 sitStartPos;
    private Vector2 sitTargetPos;
    private bool hasSitTarget;
    private bool currentSit;
    private bool currentSitIdle;
    private bool currentSitWake;

    public Player_RestBenchState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        triggerCalled = false;
        restElapsed = 0f;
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
        }

        if (RespawnResting)
        {
            RespawnResting = false;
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
            sitMoveElapsed = 0f;
            Phase = BenchPhase.SittingDown;
            phaseTimer = SitDownDuration;
            SetBenchAnim(sit: true);
        }
    }

    public override void Exit()
    {
        SetBenchAnim();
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
                    Vector2 pos = Vector2.Lerp(sitStartPos, sitTargetPos, smoothT);
                    SetPlayerPositionImmediate(pos);
                }

                if ((triggerCalled && sitMoveElapsed >= SitMoveDuration) || phaseTimer <= 0f)
                {
                    triggerCalled = false;
                    if (hasSitTarget)
                    {
                        SetPlayerPositionImmediate(sitTargetPos);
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
                    BeginWakeUp();
                }
                break;

            case BenchPhase.WakingUp:
                phaseTimer -= Time.deltaTime;
                if (triggerCalled || phaseTimer <= 0f)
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
        if (hasSitTarget && Phase != BenchPhase.WakingUp)
        {
            rb.position = Phase == BenchPhase.RestingIdle
                ? sitTargetPos
                : (Vector2)player.transform.position;
        }
    }

    /// <summary>
    /// Starts the wake-up transition so the player stands back up cleanly.
    /// </summary>
    public void BeginWakeUp()
    {
        if (Phase == BenchPhase.WakingUp) return;

        triggerCalled = false;
        Phase = BenchPhase.WakingUp;
        phaseTimer = WakeUpDuration;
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
        float standingY = player.FindGroundPointY(player.transform.position.x, player.transform.position.y + 0.5f, 4f);
        SetPlayerPositionImmediate(new Vector2(player.transform.position.x, standingY));

        if (rb != null)
        {
            rb.gravityScale = player.defaultGravityScale;
        }

        stateMachine.ChangeState(player.idleState);

        if (player.NearBench && player.CurrentBench != null)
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

    private void SetBenchAnim(bool sit = false, bool sitIdle = false, bool sitWake = false)
    {
        if (anim == null) return;

        currentSit = sit;
        currentSitIdle = sitIdle;
        currentSitWake = sitWake;

        anim.SetBool("sit", sit);
        anim.SetBool("sitIdle", sitIdle);
        anim.SetBool("sitWake", sitWake);
    }
}
