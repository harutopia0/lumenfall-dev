using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Executes Tempest Whirl (Cyclone Slash): dual-sided spinning multi-hit attack with
/// Attack-mash duration extension (0.45s -> 1.20s) and air hover clamping matching export_alt.
/// </summary>
public class Player_TempestWhirlState : PlayerState
{
    public enum WhirlPhase
    {
        Starting,
        Spinning,
        Ending
    }

    private const float StartDuration = 0.08f;
    private const float EndDuration = 0.12f;

    private readonly HashSet<IDamageable> hitEnemiesThisPulse = new HashSet<IDamageable>();
    private readonly HashSet<IBreakable> hitBreakablesThisPulse = new HashSet<IBreakable>();

    private WhirlPhase phase;
    private float phaseTimer;
    private float spinElapsed;
    private float spinTargetDuration;
    private float hitPulseTimer;
    private bool isHovering;
    private bool extendedByMash;

    public WhirlPhase CurrentPhase => phase;
    public float SpinTargetDuration => spinTargetDuration;
    public override bool CanGaleStepDuringState => false;

    public Player_TempestWhirlState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        player.ResetFallTimer();
        triggerCalled = false;
        phase = WhirlPhase.Starting;
        phaseTimer = StartDuration;
        spinElapsed = 0f;
        spinTargetDuration = player.bladeArts != null ? player.bladeArts.TempestWhirlBaseDuration : 0.45f;
        hitPulseTimer = 0f;
        isHovering = false;
        extendedByMash = false;

        SetPhaseAnim(start: true);
        player.bladeArts?.SetTempestWhirlVfx(true);
        player.bladeArts?.PlayTempestWhirlAudio(extended: false);
    }

    public override void Update()
    {
        if (stateMachine.currentState != this) return;

        switch (phase)
        {
            case WhirlPhase.Starting:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f)
                {
                    phase = WhirlPhase.Spinning;
                    SetPhaseAnim(loop: true);
                    EvaluateSpinPulse();
                }
                break;

            case WhirlPhase.Spinning:
                spinElapsed += Time.deltaTime;
                hitPulseTimer += Time.deltaTime;

                float hitInterval = player.bladeArts != null ? player.bladeArts.TempestWhirlHitInterval : 0.15f;
                if (hitPulseTimer >= hitInterval)
                {
                    hitPulseTimer -= hitInterval;
                    EvaluateSpinPulse();
                }

                if (input != null && input.Player.Attack.WasPressedThisFrame())
                {
                    ExtendSpinFromMash();
                }

                if (spinElapsed >= spinTargetDuration)
                {
                    phase = WhirlPhase.Ending;
                    phaseTimer = EndDuration;
                    SetPhaseAnim(end: true);
                    player.bladeArts?.SetTempestWhirlVfx(false);
                }
                break;

            case WhirlPhase.Ending:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f)
                {
                    if (player.groundDetected)
                    {
                        stateMachine.ChangeState(player.moveInput.x != 0f
                            ? (EntityState)player.runState
                            : player.idleState);
                    }
                    else
                    {
                        stateMachine.ChangeState(player.fallState);
                    }
                }
                break;
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        float moveSpeed = player.bladeArts != null ? player.bladeArts.TempestWhirlMoveSpeed : 6f;
        float vx = Mathf.Abs(player.moveInput.x) > 0.1f
            ? Mathf.Sign(player.moveInput.x) * moveSpeed
            : 0f;

        float vy = rb.linearVelocity.y;
        if (isHovering && phase == WhirlPhase.Spinning)
        {
            float minVy = player.bladeArts != null ? player.bladeArts.TempestWhirlHoverMinVy : -4f;
            if (vy < minVy)
            {
                vy = minVy;
            }
        }

        rb.linearVelocity = new Vector2(vx, vy);
    }

    public override void Exit()
    {
        SetPhaseAnim();
        player.bladeArts?.SetTempestWhirlVfx(false);
        hitEnemiesThisPulse.Clear();
        hitBreakablesThisPulse.Clear();
    }

    /// <summary>
    /// Extends spin duration and activates Cyclone Hover air-fall clamping (also callable from tests).
    /// </summary>
    public void ExtendSpinFromMash()
    {
        if (phase != WhirlPhase.Spinning) return;

        float maxDur = player.bladeArts != null ? player.bladeArts.TempestWhirlMaxDuration : 1.20f;
        float ext = player.bladeArts != null ? player.bladeArts.TempestWhirlMashExtension : 0.30f;

        spinTargetDuration = Mathf.Min(maxDur, spinTargetDuration + ext);
        isHovering = true;

        if (!extendedByMash)
        {
            extendedByMash = true;
            player.bladeArts?.PlayTempestWhirlAudio(extended: true);
        }
    }

    private void EvaluateSpinPulse()
    {
        if (player.bladeArts == null) return;

        hitEnemiesThisPulse.Clear();
        hitBreakablesThisPulse.Clear();

        Vector2 sideOffset = player.bladeArts.TempestWhirlSideBoxOffset;
        Vector2 sideSize = player.bladeArts.TempestWhirlSideBoxSize;
        Vector2 pos = player.transform.position;

        // Right wing
        player.bladeArts.EvaluateHitbox(
            pos + new Vector2(sideOffset.x, sideOffset.y),
            sideSize,
            player.bladeArts.TempestWhirlMultiplier,
            BreakAttackSource.NailArtCyclone,
            Vector2.right,
            hitEnemiesThisPulse,
            hitBreakablesThisPulse);

        // Left wing
        player.bladeArts.EvaluateHitbox(
            pos + new Vector2(-sideOffset.x, sideOffset.y),
            sideSize,
            player.bladeArts.TempestWhirlMultiplier,
            BreakAttackSource.NailArtCyclone,
            Vector2.left,
            hitEnemiesThisPulse,
            hitBreakablesThisPulse);
    }

    private void SetPhaseAnim(bool start = false, bool loop = false, bool end = false)
    {
        if (anim == null) return;
        anim.SetBool("tempestWhirlStart", start);
        anim.SetBool("tempestWhirlLoop", loop);
        anim.SetBool("tempestWhirlEnd", end);
    }
}
