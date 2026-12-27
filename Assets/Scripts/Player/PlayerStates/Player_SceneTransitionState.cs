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
    public const float ExitDoorToIdleDuration = 7f / 12f;

    private static readonly int HashExitDoorToIdle = Animator.StringToHash("playerExitDoorToIdle");

    public enum HeroTransitionPhase
    {
        Inactive,
        ExitingScene,
        WaitingToEnterLevel,
        EnteringScene,
        DroppingDown
    }

    public override bool CanGaleStepDuringState => false;

    public HeroTransitionPhase Phase { get; private set; } = HeroTransitionPhase.Inactive;

    private Vector2 activeVelocity;
    private bool maintainVelocity;
    private float dropHorizontalSpeed;
    private SpriteRenderer cachedRenderer;
    private bool animIdle;
    private bool animRun;
    private bool animMidAir;
    private bool animSuperDash;
    private bool animDive;
    private bool animExitDoor;

    public bool IsPlayingExitDoor => animExitDoor;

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
        dropHorizontalSpeed = 0f;
        Phase = HeroTransitionPhase.Inactive;
        player.playerAudio?.SetFootstepsRunning(false);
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
            float clampedY = Mathf.Max(rb.linearVelocity.y, -player.maxFallSpeed);
            rb.linearVelocity = new Vector2(dropHorizontalSpeed, clampedY);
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
                float upSpeed = Mathf.Max(MinJumpSpeed, rb.linearVelocity.y + MinJumpSpeed);
                activeVelocity = new Vector2(0f, upSpeed);
                rb.gravityScale = 0f;
                SetTransitionAnim(midAir: true);
                break;

            case GatePosition.Bottom:
                float downSpeed = rb.linearVelocity.y < 0f ? rb.linearVelocity.y : SpeedToEnterSceneDown;
                activeVelocity = new Vector2(0f, downSpeed);
                rb.gravityScale = 0f;
                SetTransitionAnim(midAir: true, dive: player.ExitedStarfall);
                break;

            case GatePosition.Door:
            default:
                activeVelocity = Vector2.zero;
                maintainVelocity = false;
                rb.gravityScale = 0f;
                SetTransitionAnim(idle: true);
                break;
        }

        if (player.ExitedAstralSurging && (leaveDirection == GatePosition.Left || leaveDirection == GatePosition.Right))
        {
            float dir = leaveDirection == GatePosition.Right ? 1f : -1f;
            activeVelocity = new Vector2(dir * player.astralSurgeSpeed, 0f);
            rb.gravityScale = 0f;
            SetTransitionAnim(superDash: true);
            player.playerVfx?.SetAstralSurgeTrail(true);
            player.playerAudio?.SetAstralSurgeFlightLoop(true);
        }
        else if (player.ExitedStarfall && leaveDirection == GatePosition.Bottom)
        {
            float diveSpeed = player.spells != null ? player.spells.StarfallPlungeSpeed : SpeedToEnterSceneDown;
            activeVelocity = new Vector2(0f, diveSpeed);
            rb.gravityScale = 0f;
            SetTransitionAnim(dive: true);
            Player_Abilities.SpellTier activeTier = player.spells != null ? player.spells.ActiveSpellTier : Player_Abilities.SpellTier.Base;
            player.playerVfx?.SetStarfallTrailVfx(true, activeTier);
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
        player.playerVfx?.SetAstralSurgeTrail(false);
        player.playerAudio?.SetAstralSurgeFlightLoop(false);
        player.playerVfx?.SetStarfallTrailVfx(false);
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
                SetTransitionAnim(superDash: player.ExitedAstralSurging, run: !player.ExitedAstralSurging);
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
                SetTransitionAnim(superDash: player.ExitedAstralSurging, run: !player.ExitedAstralSurging);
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
                targetPos = new Vector2(gateWorld.x + enterGate.entryOffset.x, gateWorld.y + enterGate.entryOffset.y + 3f);

                if (enterGate.alwaysEnterRight)
                {
                    player.SetFacing(FacingDirection.Right);
                }
                else if (enterGate.alwaysEnterLeft)
                {
                    player.SetFacing(FacingDirection.Left);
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

                    if (player.ExitedAstralSurging)
                    {
                        player.ExitedAstralSurging = false;
                        keepCurrentState = true;
                        player.EnterCarryoverAstralSurge();
                        yield return new WaitForSeconds(SuperDashEnterDuration);
                        nextState = player.astralSurgeState;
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

                    if (player.ExitedStarfall)
                    {
                        player.ExitedStarfall = false;
                        keepCurrentState = true;
                        player.EnterCarryoverStarfall();
                        yield return new WaitForSeconds(0.25f);
                        nextState = player.starfallPlungeState;
                        break;
                    }

                    dropHorizontalSpeed = 0f;
                    maintainVelocity = false;
                    Phase = HeroTransitionPhase.DroppingDown;
                    SetTransitionAnim(midAir: true);
                    rb.gravityScale = player.defaultGravityScale;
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

                    onFadeInStart?.Invoke();

                    float dir = player.facingDir >= 0 ? 1f : -1f;
                    activeVelocity = new Vector2(dir * SpeedToEnterSceneHor, SpeedToEnterSceneUp);
                    dropHorizontalSpeed = activeVelocity.x;

                    Vector3 gateWorld = enterGate != null ? enterGate.transform.position : player.transform.position;
                    Vector2 entryOffset = enterGate != null ? enterGate.entryOffset : Vector2.zero;
                    Vector2 spawnPos = new Vector2(gateWorld.x + entryOffset.x, gateWorld.y + entryOffset.y + 3f);
                    player.transform.position = new Vector3(spawnPos.x, spawnPos.y, player.transform.position.z);
                    if (rb != null)
                    {
                        rb.position = spawnPos;
                        Physics2D.SyncTransforms();
                    }

                    Phase = HeroTransitionPhase.EnteringScene;
                    maintainVelocity = true;
                    rb.gravityScale = 0f;
                    SetTransitionAnim(midAir: true);
                    rb.linearVelocity = activeVelocity;
                    anim?.SetFloat("yVelocity", SpeedToEnterSceneUp);

                    yield return new WaitForSeconds(TimeToEnterSceneBot);

                    maintainVelocity = false;
                    Phase = HeroTransitionPhase.DroppingDown;
                    rb.gravityScale = player.defaultGravityScale;

                    float elapsed = 0f;
                    const float maxDropWait = 1.5f;
                    while (elapsed < maxDropWait && !(player.groundDetected && rb.linearVelocity.y <= 0.05f))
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
                        yield return new WaitForSeconds(DoorWalkOutDuration);
                    }
                    else
                    {
                        maintainVelocity = false;
                        rb.linearVelocity = Vector2.zero;
                        SetTransitionAnim(exitDoor: true);
                        player.playerAudio?.SetFootstepsRunning(true);
                        yield return new WaitForSeconds(ExitDoorToIdleDuration);
                        player.playerAudio?.SetFootstepsRunning(false);
                    }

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
            dropHorizontalSpeed = 0f;
            player.playerAudio?.SetFootstepsRunning(false);
            if (!keepCurrentState && rb != null)
            {
                rb.gravityScale = player.defaultGravityScale;
            }
        }

        onFinished?.Invoke(nextState, keepCurrentState);
    }

    private float ResolveHorizontalEntryY(TransitionPoint enterGate, float groundY, float gateWorldY)
    {
        if (!player.ExitedAstralSurging) return groundY;

        float desiredY = Mathf.Max(groundY, gateWorldY + player.ExitedAstralSurgeRelativeY);
        if (enterGate.TryGetComponent<Collider2D>(out var gateCol))
        {
            float minY = Mathf.Max(groundY, gateCol.bounds.min.y + player.GetColliderFeetOffset());
            float maxY = Mathf.Max(minY, gateCol.bounds.max.y - 0.5f);
            return Mathf.Clamp(desiredY, minY, maxY);
        }

        return desiredY;
    }

    private void SetTransitionAnim(bool idle = false, bool run = false, bool midAir = false, bool superDash = false, bool dive = false, bool exitDoor = false)
    {
        if (anim == null) return;

        animIdle = idle;
        animRun = run;
        animMidAir = midAir;
        animSuperDash = superDash;
        animDive = dive;
        animExitDoor = exitDoor;

        anim.SetBool("idle", idle);
        anim.SetBool("run", run);
        anim.SetBool("isMidAir", midAir);
        anim.SetBool("astralSurge", superDash);
        anim.SetBool("starfallPlunge", dive);
        anim.SetBool("exitDoor", exitDoor);

        if (exitDoor)
        {
            anim.Play(HashExitDoorToIdle, 0, 0f);
            anim.Update(0f);
        }
    }

    private void ClearTransitionAnim()
    {
        if (anim == null) return;

        if (animIdle) anim.SetBool("idle", false);
        if (animRun) anim.SetBool("run", false);
        if (animMidAir) anim.SetBool("isMidAir", false);
        if (animSuperDash) anim.SetBool("astralSurge", false);
        if (animDive) anim.SetBool("starfallPlunge", false);
        if (animExitDoor) anim.SetBool("exitDoor", false);

        animIdle = false;
        animRun = false;
        animMidAir = false;
        animSuperDash = false;
        animDive = false;
        animExitDoor = false;
    }
}
