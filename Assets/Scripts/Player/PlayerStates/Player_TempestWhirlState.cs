using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Executes Tempest Whirl (Cyclone Slash): Start -> Spin/Extend -> End matching export_alt
/// Nail Arts FSM (0.10s start, 0.45s base / 1.20s max spin, 0.25s per-mash hover window at vy >= -4,
/// 0.10s end + Cyclone Effect End).
/// </summary>
public class Player_TempestWhirlState : PlayerState
{
    public enum WhirlPhase
    {
        Starting,
        Spinning,
        Ending
    }

    private readonly Dictionary<IDamageable, float> nextDamageableHitTime = new Dictionary<IDamageable, float>();
    private readonly Dictionary<IBreakable, float> nextBreakableHitTime = new Dictionary<IBreakable, float>();
    private readonly HashSet<IDamageable> scratchBlockedDamageables = new HashSet<IDamageable>();
    private readonly HashSet<IBreakable> scratchBlockedBreakables = new HashSet<IBreakable>();

    private WhirlPhase phase;
    private float phaseTimer;
    private float spinTimer;
    private float totalSpinTimer;
    private float extendTimer;
    private float totalExtendedTime;

    public WhirlPhase CurrentPhase => phase;
    public bool IsHovering => extendTimer > 0f;
    public float SpinTargetDuration
    {
        get
        {
            float baseDur = player.bladeArts != null ? player.bladeArts.TempestWhirlBaseDuration : 0.45f;
            float maxDur = player.bladeArts != null ? player.bladeArts.TempestWhirlMaxDuration : 1.20f;
            return Mathf.Min(maxDur, baseDur + totalExtendedTime);
        }
    }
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
        phaseTimer = player.bladeArts != null ? player.bladeArts.TempestWhirlStartDuration : 0.10f;
        spinTimer = 0f;
        totalSpinTimer = 0f;
        extendTimer = 0f;
        totalExtendedTime = 0f;
        nextDamageableHitTime.Clear();
        nextBreakableHitTime.Clear();

        player.bladeSlash?.ClearAttackBuffer();
        SetPhaseAnim(start: true);
        player.bladeArts?.PlaySharpFlash();
    }

    public override void Update()
    {
        if (stateMachine.currentState != this) return;

        float dt = Time.deltaTime;
        switch (phase)
        {
            case WhirlPhase.Starting:
                if (input != null && input.Player.Attack.WasPressedThisFrame())
                {
                    // export_alt Hover Start: clamp vy immediately without consuming extendTimer.
                    ClampHoverVelocity();
                }

                phaseTimer -= dt;
                if (phaseTimer <= 0f)
                {
                    phase = WhirlPhase.Spinning;
                    SetPhaseAnim(loop: true);
                    player.bladeArts?.StartTempestWhirlVfx();
                    player.bladeArts?.StartTempestWhirlAudio();
                    EventBus.Publish(new CameraShakeEvent(CameraShakeCue.EnemyKill));
                    EvaluateSpinHitboxes();
                }
                break;

            case WhirlPhase.Spinning:
                spinTimer += dt;
                totalSpinTimer += dt;

                if (extendTimer > 0f)
                {
                    ClampHoverVelocity();
                    extendTimer = Mathf.Max(0f, extendTimer - dt);
                }
                else if (input != null && input.Player.Attack.WasPressedThisFrame())
                {
                    ExtendSpinFromMash();
                }

                float baseDur = player.bladeArts != null ? player.bladeArts.TempestWhirlBaseDuration : 0.45f;
                float maxDur = player.bladeArts != null ? player.bladeArts.TempestWhirlMaxDuration : 1.20f;
                if (spinTimer >= baseDur || totalSpinTimer >= maxDur)
                {
                    phase = WhirlPhase.Ending;
                    phaseTimer = player.bladeArts != null ? player.bladeArts.TempestWhirlEndDuration : 0.10f;
                    extendTimer = 0f;
                    SetPhaseAnim(end: true);
                    player.bladeArts?.EndTempestWhirlVfx();
                    player.bladeArts?.FadeOutTempestWhirlAudio();
                }
                break;

            case WhirlPhase.Ending:
                phaseTimer -= dt;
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
        if (extendTimer > 0f && (phase == WhirlPhase.Starting || phase == WhirlPhase.Spinning))
        {
            float minVy = player.bladeArts != null ? player.bladeArts.TempestWhirlHoverMinVy : -4f;
            if (vy < minVy)
            {
                vy = minVy;
            }
        }

        rb.linearVelocity = new Vector2(vx, vy);

        if (phase == WhirlPhase.Spinning)
        {
            EvaluateSpinHitboxes();
        }
    }

    public override void Exit()
    {
        extendTimer = 0f;
        SetPhaseAnim();
        player.bladeSlash?.ClearAttackBuffer();
        player.bladeArts?.SetTempestWhirlVfx(false);
        if (phase != WhirlPhase.Ending)
        {
            player.bladeArts?.StopTempestWhirlAudioImmediate();
        }
        nextDamageableHitTime.Clear();
        nextBreakableHitTime.Clear();
        scratchBlockedDamageables.Clear();
        scratchBlockedBreakables.Clear();
    }

    /// <summary>
    /// Extends spin duration by 0.30s and activates a 0.25s Cyclone Hover air-fall clamp
    /// matching export_alt Cyclone Extend (also callable from tests).
    /// </summary>
    public void ExtendSpinFromMash()
    {
        if (phase != WhirlPhase.Spinning) return;

        float ext = player.bladeArts != null ? player.bladeArts.TempestWhirlMashExtension : 0.30f;
        float extendWin = player.bladeArts != null ? player.bladeArts.TempestWhirlExtendWindow : 0.25f;

        spinTimer -= ext;
        totalExtendedTime += ext;
        extendTimer = extendWin;
        player.ResetFallTimer();
        ClampHoverVelocity();
    }

    private void ClampHoverVelocity()
    {
        if (rb == null) return;
        float minVy = player.bladeArts != null ? player.bladeArts.TempestWhirlHoverMinVy : -4f;
        if (rb.linearVelocity.y < minVy)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, minVy);
        }
    }

    private void EvaluateSpinHitboxes()
    {
        if (player.bladeArts == null) return;

        float now = Time.time;
        float cooldown = player.bladeArts.TempestWhirlHitCooldown;

        scratchBlockedDamageables.Clear();
        foreach (var kvp in nextDamageableHitTime)
        {
            if (now < kvp.Value)
            {
                scratchBlockedDamageables.Add(kvp.Key);
            }
        }

        scratchBlockedBreakables.Clear();
        foreach (var kvp in nextBreakableHitTime)
        {
            if (now < kvp.Value)
            {
                scratchBlockedBreakables.Add(kvp.Key);
            }
        }

        Vector2 sideOffset = player.bladeArts.TempestWhirlSideBoxOffset;
        Vector2 sideSize = player.bladeArts.TempestWhirlSideBoxSize;
        Vector2 pos = player.transform.position;
        float knockbackMult = player.bladeArts.TempestWhirlKnockbackMult;

        // Right wing
        player.bladeArts.EvaluateHitbox(
            pos + new Vector2(sideOffset.x, sideOffset.y),
            sideSize,
            player.bladeArts.TempestWhirlMultiplier,
            BreakAttackSource.NailArtCyclone,
            Vector2.right,
            scratchBlockedDamageables,
            scratchBlockedBreakables,
            knockbackMult);

        // Left wing
        player.bladeArts.EvaluateHitbox(
            pos + new Vector2(-sideOffset.x, sideOffset.y),
            sideSize,
            player.bladeArts.TempestWhirlMultiplier,
            BreakAttackSource.NailArtCyclone,
            Vector2.left,
            scratchBlockedDamageables,
            scratchBlockedBreakables,
            knockbackMult);

        foreach (IDamageable d in scratchBlockedDamageables)
        {
            if (!(d is Enemy_Health) && (!nextDamageableHitTime.TryGetValue(d, out float nextT) || now >= nextT))
            {
                nextDamageableHitTime[d] = now + cooldown;
            }
        }

        foreach (IBreakable b in scratchBlockedBreakables)
        {
            if (!nextBreakableHitTime.TryGetValue(b, out float nextT) || now >= nextT)
            {
                nextBreakableHitTime[b] = now + cooldown;
            }
        }
    }

    private void SetPhaseAnim(bool start = false, bool loop = false, bool end = false)
    {
        if (anim == null) return;
        anim.SetBool("tempestWhirlStart", start);
        anim.SetBool("tempestWhirlLoop", loop);
        anim.SetBool("tempestWhirlEnd", end);
    }
}
