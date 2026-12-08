using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Manages player physics, velocity, sprite visibility, and carryover abilities during cross-scene transitions
/// across exit, room placement, entry movement, and completion.
/// </summary>
public class Player_SceneTransitionState : PlayerState
{
    public const float MinJumpSpeed = 3f;
    public const float SpeedToEnterSceneHor = 6f;
    public const float SpeedToEnterSceneUp = 9.4f;
    public const float SpeedToEnterSceneDown = -12f;
    public const float TimeToEnterSceneBot = 0.1f;
    public const float PreFadeWait = 0.165f;
    public const float PostFadeBaseDelay = 0.2f;
    public const float WalkInBaseDuration = 0.33f;
    public const float SuperDashEnterDuration = 0.25f;
    public const float DoorEnterDelay = 0.4f;
    public const float DoorWalkOutDuration = 0.33f;

    private const float PitApexClearance = 1.6f;
    private const float PitRimClearOffset = 0.1f;
    private const float PitDefaultClimb = 4.5f;
    private const float PitMaxHorSpeed = 10.5f;
    private const float PitPostFadeLaunchDelay = 0.05f;

    public enum HeroTransitionPhase
    {
        Inactive,
        ExitingScene,
        WaitingToEnterLevel,
        EnteringScene,
        DroppingDown
    }

    public override bool CanDashDuringState => false;

    public HeroTransitionPhase Phase { get; private set; } = HeroTransitionPhase.Inactive;

    private Vector2 activeVelocity;
    private bool maintainVelocity;
    private float dropHorizontalSpeed;
    private bool pitAscentHorizontalLocked;
    private float pitRimClearY;
    private float savedLinearDamping;
    private bool linearDampingOverridden;
    private SpriteRenderer cachedRenderer;
    private bool animIdle;
    private bool animRun;
    private bool animMidAir;
    private bool animSuperDash;
    private bool animDive;

    public Player_SceneTransitionState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        triggerCalled = false;
        if (cachedRenderer == null)
        {
            cachedRenderer = player.GetComponentInChildren<SpriteRenderer>();
        }

        player.ClearKnockback();
        player.ResetFallTimer();
        player.playerAudio?.SetFallingLoop(false);
        player.ClearFallRumble();
        player.SetInputIgnored(true);
    }

    public override void Exit()
    {
        maintainVelocity = false;
        pitAscentHorizontalLocked = false;
        if (linearDampingOverridden && rb != null)
        {
            rb.linearDamping = savedLinearDamping;
            linearDampingOverridden = false;
        }
        Phase = HeroTransitionPhase.Inactive;
        ClearTransitionAnim();

        if (cachedRenderer != null)
        {
            cachedRenderer.enabled = true;
        }
    }

    public override void Update()
    {
        UpdateAnimationParameters();
    }

    public override void PhysicsUpdate()
    {
        if (rb == null) return;

        if (Phase == HeroTransitionPhase.ExitingScene || Phase == HeroTransitionPhase.EnteringScene)
        {
            if (maintainVelocity)
            {
                rb.linearVelocity = activeVelocity;
            }
        }
        else if (Phase == HeroTransitionPhase.DroppingDown)
        {
            if (pitAscentHorizontalLocked && (player.transform.position.y >= pitRimClearY || rb.linearVelocity.y <= 0f))
            {
                pitAscentHorizontalLocked = false;
            }

            float vx = pitAscentHorizontalLocked ? 0f : dropHorizontalSpeed;
            float clampedY = Mathf.Max(rb.linearVelocity.y, -player.maxFallSpeed);
            rb.linearVelocity = new Vector2(vx, clampedY);
        }
    }

    public override void UpdateAnimationParameters()
    {
        if (anim == null || rb == null) return;
        anim.SetFloat("yVelocity", rb.linearVelocity.y);
    }

    /// <summary>
    /// Configures exit velocity, gravity, and ability carryover flags when leaving a room through a gate.
    /// </summary>
    public void ConfigureExit(GatePosition leaveDirection, EntityState previousState)
    {
        Phase = HeroTransitionPhase.ExitingScene;
        maintainVelocity = true;

        switch (leaveDirection)
        {
            case GatePosition.Right:
                player.SetFacing(FacingDirection.Right);
                activeVelocity = new Vector2(player.moveSpeed, 0f);
                rb.gravityScale = 0f;
                SetTransitionAnim(run: true);
                break;

            case GatePosition.Left:
                player.SetFacing(FacingDirection.Left);
                activeVelocity = new Vector2(-player.moveSpeed, 0f);
                rb.gravityScale = 0f;
                SetTransitionAnim(run: true);
                break;

            case GatePosition.Top:
                activeVelocity = new Vector2(0f, MinJumpSpeed);
                rb.gravityScale = 0f;
                SetTransitionAnim(midAir: true);
                break;

            case GatePosition.Bottom:
                float downSpeed = rb.linearVelocity.y < 0f ? rb.linearVelocity.y : SpeedToEnterSceneDown;
                activeVelocity = new Vector2(0f, downSpeed);
                rb.gravityScale = player.defaultGravityScale;
                SetTransitionAnim(midAir: true, dive: player.ExitedDive);
                break;

            case GatePosition.Door:
            default:
                activeVelocity = Vector2.zero;
                maintainVelocity = false;
                rb.gravityScale = 0f;
                SetTransitionAnim(idle: true);
                break;
        }

        if (player.ExitedSuperDashing && (leaveDirection == GatePosition.Left || leaveDirection == GatePosition.Right))
        {
            float dir = leaveDirection == GatePosition.Right ? 1f : -1f;
            activeVelocity = new Vector2(dir * player.superDashSpeed, 0f);
            rb.gravityScale = 0f;
            SetTransitionAnim(superDash: true);
            player.playerVfx?.SetSuperDashTrail(true);
            player.playerAudio?.SetSuperDashFlightLoop(true);
        }
        else if (player.ExitedDive && leaveDirection == GatePosition.Bottom)
        {
            float diveSpeed = player.spells != null ? player.spells.DiveFallSpeed : SpeedToEnterSceneDown;
            activeVelocity = new Vector2(0f, diveSpeed);
            rb.gravityScale = 0f;
            SetTransitionAnim(dive: true);
            player.playerVfx?.SetDiveTrailVfx(true);
        }

        rb.linearVelocity = activeVelocity;
    }

    /// <summary>
    /// Holds the player stationary while the new scene activates and camera snaps.
    /// </summary>
    public void PrepareWaitingToEnter()
    {
        Phase = HeroTransitionPhase.WaitingToEnterLevel;
        maintainVelocity = false;
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        player.playerVfx?.SetSuperDashTrail(false);
        player.playerAudio?.SetSuperDashFlightLoop(false);
        player.playerVfx?.SetDiveTrailVfx(false);
    }

    /// <summary>
    /// Positions the player at the target <see cref="TransitionPoint"/> before fade-in begins.
    /// </summary>
    public void PlaceAtGate(TransitionPoint enterGate)
    {
        if (enterGate == null) return;

        PrepareWaitingToEnter();

        if (cachedRenderer == null)
        {
            cachedRenderer = player.GetComponentInChildren<SpriteRenderer>();
        }

        GatePosition gatePos = enterGate.GetGatePosition();
        Vector3 gateWorld = enterGate.transform.position;
        Vector2 targetPos = gateWorld;

        switch (gatePos)
        {
            case GatePosition.Left:
            {
                float x = gateWorld.x + enterGate.entryOffset.x - 1f;
                float fallbackY = enterGate.respawnMarker != null ? enterGate.respawnMarker.position.y : gateWorld.y;
                float groundY = player.FindGroundPointY(x + 3f, gateWorld.y + 1f, 12f, fallbackY) + enterGate.entryOffset.y;
                float y = ResolveHorizontalEntryY(enterGate, groundY, gateWorld.y);
                targetPos = new Vector2(x, y);
                player.SetFacing(FacingDirection.Right);
                SetTransitionAnim(superDash: player.ExitedSuperDashing, run: !player.ExitedSuperDashing);
                break;
            }

            case GatePosition.Right:
            {
                float x = gateWorld.x + enterGate.entryOffset.x + 1f;
                float fallbackY = enterGate.respawnMarker != null ? enterGate.respawnMarker.position.y : gateWorld.y;
                float groundY = player.FindGroundPointY(x - 3f, gateWorld.y + 1f, 12f, fallbackY) + enterGate.entryOffset.y;
                float y = ResolveHorizontalEntryY(enterGate, groundY, gateWorld.y);
                targetPos = new Vector2(x, y);
                player.SetFacing(FacingDirection.Left);
                SetTransitionAnim(superDash: player.ExitedSuperDashing, run: !player.ExitedSuperDashing);
                break;
            }

            case GatePosition.Top:
            {
                targetPos = new Vector2(gateWorld.x + enterGate.entryOffset.x, gateWorld.y + enterGate.entryOffset.y);
                if (cachedRenderer != null)
                {
                    cachedRenderer.enabled = false;
                }
                SetTransitionAnim(midAir: true);
                break;
            }

            case GatePosition.Bottom:
            {
                targetPos = new Vector2(gateWorld.x + enterGate.entryOffset.x, gateWorld.y + enterGate.entryOffset.y);
                if (cachedRenderer != null)
                {
                    cachedRenderer.enabled = false;
                }

                if (enterGate.alwaysEnterRight)
                {
                    player.SetFacing(FacingDirection.Right);
                }
                else if (enterGate.alwaysEnterLeft)
                {
                    player.SetFacing(FacingDirection.Left);
                }
                else if (enterGate.respawnMarker != null)
                {
                    float dx = enterGate.respawnMarker.position.x - targetPos.x;
                    if (Mathf.Abs(dx) > 0.1f)
                    {
                        player.SetFacing(dx >= 0f ? FacingDirection.Right : FacingDirection.Left);
                    }
                }

                SetTransitionAnim(midAir: true);
                anim?.SetFloat("yVelocity", SpeedToEnterSceneUp);
                break;
            }

            case GatePosition.Door:
            default:
            {
                Vector2 ground = player.FindGroundPoint(gateWorld);
                targetPos = ground + enterGate.entryOffset;
                if (enterGate.alwaysEnterRight)
                {
                    player.SetFacing(FacingDirection.Right);
                }
                else if (enterGate.alwaysEnterLeft)
                {
                    player.SetFacing(FacingDirection.Left);
                }
                SetTransitionAnim(idle: true);
                break;
            }
        }

        player.transform.position = new Vector3(targetPos.x, targetPos.y, player.transform.position.z);
        if (rb != null)
        {
            rb.position = targetPos;
            rb.linearVelocity = Vector2.zero;
        }
        Physics2D.SyncTransforms();
    }

    /// <summary>
    /// Executes the full room-entry choreography concurrent with screen fade-in, then invokes completion callbacks.
    /// </summary>
    public IEnumerator ExecuteEnterRoutine(
        TransitionPoint enterGate,
        float delayBeforeEnter,
        Action onFadeInStart,
        Action<EntityState, bool> onFinished)
    {
        GatePosition gatePos = enterGate != null ? enterGate.GetGatePosition() : GatePosition.Unknown;
        EntityState nextState = player.idleState;
        bool keepCurrentState = false;

        try
        {
            yield return new WaitForSeconds(PreFadeWait);

            float gateDelay = enterGate != null ? enterGate.entryDelay : 0f;

            switch (gatePos)
            {
                case GatePosition.Left:
                case GatePosition.Right:
                {
                    onFadeInStart?.Invoke();

                    float waitTime = Mathf.Max(0f, delayBeforeEnter + gateDelay + PostFadeBaseDelay);
                    if (waitTime > 0f)
                    {
                        yield return new WaitForSeconds(waitTime);
                    }

                    float dir = gatePos == GatePosition.Left ? 1f : -1f;
                    player.SetFacing(dir > 0f ? FacingDirection.Right : FacingDirection.Left);

                    if (player.ExitedSuperDashing)
                    {
                        player.ExitedSuperDashing = false;
                        keepCurrentState = true;
                        player.EnterCarryoverSuperDash();
                        yield return new WaitForSeconds(SuperDashEnterDuration);
                        nextState = player.superDashState;
                        break;
                    }

                    Phase = HeroTransitionPhase.EnteringScene;
                    SetTransitionAnim(run: true);
                    activeVelocity = new Vector2(dir * player.moveSpeed, 0f);
                    maintainVelocity = true;
                    rb.gravityScale = 0f;
                    rb.linearVelocity = activeVelocity;

                    float walkTime = WalkInBaseDuration + (player.moveSpeed > 0.01f ? 1f / player.moveSpeed : 0.1f);
                    if (enterGate != null && player.moveSpeed > 0.01f && enterGate.TryGetComponent<Collider2D>(out var gateCol))
                    {
                        float clearDistance = gatePos == GatePosition.Left
                            ? (gateCol.bounds.max.x + 0.6f - player.transform.position.x)
                            : (player.transform.position.x - (gateCol.bounds.min.x - 0.6f));
                        if (clearDistance > 0f)
                        {
                            walkTime = Mathf.Max(walkTime, clearDistance / player.moveSpeed);
                        }
                    }

                    yield return new WaitForSeconds(walkTime);
                    rb.gravityScale = player.defaultGravityScale;
                    nextState = Mathf.Abs(player.moveInput.x) > 0.01f ? (EntityState)player.runState : player.idleState;
                    break;
                }

                case GatePosition.Top:
                {
                    onFadeInStart?.Invoke();

                    float waitTime = Mathf.Max(0f, delayBeforeEnter + gateDelay + PostFadeBaseDelay);
                    if (waitTime > 0f)
                    {
                        yield return new WaitForSeconds(waitTime);
                    }

                    if (cachedRenderer != null)
                    {
                        cachedRenderer.enabled = true;
                    }

                    if (enterGate != null && enterGate.hardLandOnExit)
                    {
                        player.ForceHardLandOnEntry = true;
                    }

                    if (player.ExitedDive)
                    {
                        player.ExitedDive = false;
                        keepCurrentState = true;
                        player.EnterCarryoverDiveFall();
                        yield return new WaitForSeconds(0.25f);
                        nextState = player.diveFallState;
                        break;
                    }

                    Phase = HeroTransitionPhase.EnteringScene;
                    SetTransitionAnim(midAir: true);
                    rb.gravityScale = player.defaultGravityScale;
                    maintainVelocity = false;
                    rb.linearVelocity = new Vector2(0f, SpeedToEnterSceneDown);

                    float elapsed = 0f;
                    while (elapsed < 0.33f && !player.groundDetected)
                    {
                        elapsed += Time.deltaTime;
                        yield return null;
                    }

                    if (player.groundDetected)
                    {
                        nextState = player.ShouldHardLand() ? (EntityState)player.hardLandState : player.landState;
                    }
                    else
                    {
                        nextState = player.fallState;
                    }
                    break;
                }

                case GatePosition.Bottom:
                {
                    float waitTime = Mathf.Max(0f, delayBeforeEnter + gateDelay + PostFadeBaseDelay);
                    if (waitTime > 0f)
                    {
                        yield return new WaitForSeconds(waitTime);
                    }

                    float startX = player.transform.position.x;
                    float startY = player.transform.position.y;
                    float gravity = Mathf.Max(1f, Mathf.Abs(Physics2D.gravity.y * player.defaultGravityScale));
                    float launchVy;

                    if (enterGate != null && enterGate.respawnMarker != null)
                    {
                        float ledgeY = enterGate.respawnMarker.position.y;
                        float targetX = enterGate.respawnMarker.position.x;
                        float apexY = Mathf.Max(startY + PitDefaultClimb, ledgeY + PitApexClearance);
                        pitRimClearY = ledgeY - PitRimClearOffset;
                        float climbHeight = Mathf.Max(1.5f, apexY - startY);
                        launchVy = Mathf.Sqrt(2f * gravity * climbHeight);

                        float tRimUp = Mathf.Sqrt(2f * Mathf.Max(0.25f, apexY - pitRimClearY) / gravity);
                        float tRimDown = Mathf.Sqrt(2f * Mathf.Max(0.25f, apexY - ledgeY) / gravity);
                        float arcTime = Mathf.Max(0.25f, tRimUp + tRimDown);
                        float dx = targetX - startX;
                        float dir = Mathf.Abs(dx) > 0.1f ? Mathf.Sign(dx) : player.facingDir;
                        player.SetFacing(dir >= 0f ? FacingDirection.Right : FacingDirection.Left);
                        dropHorizontalSpeed = dir * Mathf.Clamp(Mathf.Abs(dx) / arcTime, SpeedToEnterSceneHor, PitMaxHorSpeed);
                    }
                    else
                    {
                        pitRimClearY = startY + PitDefaultClimb * 0.55f;
                        launchVy = Mathf.Sqrt(2f * gravity * PitDefaultClimb);
                        dropHorizontalSpeed = player.facingDir * SpeedToEnterSceneHor;
                    }

                    onFadeInStart?.Invoke();

                    yield return new WaitForSeconds(PitPostFadeLaunchDelay);

                    if (cachedRenderer != null)
                    {
                        cachedRenderer.enabled = true;
                    }

                    if (!linearDampingOverridden)
                    {
                        savedLinearDamping = rb.linearDamping;
                        linearDampingOverridden = true;
                    }
                    rb.linearDamping = 0f;

                    maintainVelocity = false;
                    pitAscentHorizontalLocked = true;
                    Phase = HeroTransitionPhase.DroppingDown;
                    SetTransitionAnim(midAir: true);
                    rb.gravityScale = player.defaultGravityScale;
                    rb.linearVelocity = new Vector2(0f, launchVy);
                    anim?.SetFloat("yVelocity", launchVy);

                    float elapsed = 0f;
                    const float maxDropWait = 2.5f;
                    while (elapsed < maxDropWait && !(player.groundDetected && rb.linearVelocity.y <= 0.05f && !pitAscentHorizontalLocked))
                    {
                        elapsed += Time.deltaTime;
                        yield return null;
                    }

                    if (player.groundDetected)
                    {
                        if (player.ShouldHardLand())
                        {
                            nextState = player.hardLandState;
                        }
                        else
                        {
                            nextState = Mathf.Abs(player.moveInput.x) > 0.01f ? (EntityState)player.runState : player.landState;
                        }
                    }
                    else
                    {
                        nextState = player.fallState;
                    }
                    break;
                }

                case GatePosition.Door:
                default:
                {
                    float waitTime = Mathf.Max(0f, delayBeforeEnter + gateDelay + DoorEnterDelay);
                    if (waitTime > 0f)
                    {
                        yield return new WaitForSeconds(waitTime);
                    }

                    onFadeInStart?.Invoke();
                    Phase = HeroTransitionPhase.EnteringScene;
                    rb.gravityScale = player.defaultGravityScale;

                    if (enterGate != null && enterGate.dontWalkOutOfDoor)
                    {
                        maintainVelocity = false;
                        rb.linearVelocity = Vector2.zero;
                        SetTransitionAnim(idle: true);
                    }
                    else
                    {
                        SetTransitionAnim(run: true);
                        activeVelocity = new Vector2(player.facingDir * (player.moveSpeed * 0.5f), 0f);
                        maintainVelocity = true;
                        rb.linearVelocity = activeVelocity;
                    }

                    yield return new WaitForSeconds(DoorWalkOutDuration);
                    nextState = player.idleState;
                    break;
                }
            }
        }
        finally
        {
            if (cachedRenderer != null)
            {
                cachedRenderer.enabled = true;
            }

            maintainVelocity = false;
            pitAscentHorizontalLocked = false;
            if (linearDampingOverridden && rb != null)
            {
                rb.linearDamping = savedLinearDamping;
                linearDampingOverridden = false;
            }
            if (!keepCurrentState && rb != null)
            {
                rb.gravityScale = player.defaultGravityScale;
            }
        }

        onFinished?.Invoke(nextState, keepCurrentState);
    }

    private float ResolveHorizontalEntryY(TransitionPoint enterGate, float groundY, float gateWorldY)
    {
        if (!player.ExitedSuperDashing) return groundY;

        float desiredY = Mathf.Max(groundY, gateWorldY + player.ExitedSuperDashRelativeY);
        if (enterGate.TryGetComponent<Collider2D>(out var gateCol))
        {
            float minY = Mathf.Max(groundY, gateCol.bounds.min.y + player.GetColliderFeetOffset());
            float maxY = Mathf.Max(minY, gateCol.bounds.max.y - 0.5f);
            return Mathf.Clamp(desiredY, minY, maxY);
        }

        return desiredY;
    }

    private void SetTransitionAnim(bool idle = false, bool run = false, bool midAir = false, bool superDash = false, bool dive = false)
    {
        if (anim == null) return;

        animIdle = idle;
        animRun = run;
        animMidAir = midAir;
        animSuperDash = superDash;
        animDive = dive;

        anim.SetBool("idle", idle);
        anim.SetBool("run", run);
        anim.SetBool("isMidAir", midAir);
        anim.SetBool("superDash", superDash);
        anim.SetBool("diveFall", dive);
    }

    private void ClearTransitionAnim()
    {
        if (anim == null) return;

        if (animIdle) anim.SetBool("idle", false);
        if (animRun) anim.SetBool("run", false);
        if (animMidAir) anim.SetBool("isMidAir", false);
        if (animSuperDash) anim.SetBool("superDash", false);
        if (animDive) anim.SetBool("diveFall", false);

        animIdle = false;
        animRun = false;
        animMidAir = false;
        animSuperDash = false;
        animDive = false;
    }
}
