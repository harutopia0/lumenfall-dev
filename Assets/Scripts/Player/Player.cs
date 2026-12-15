using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Core player controller owning input bindings, sibling ability components, and the player FSM states.
/// </summary>
[RequireComponent(typeof(Player_Spells), typeof(Player_VFX))]
public class Player : Entity
{
    /// <summary>Gets the active Unity Input System action bindings.</summary>
    public PlayerInputSet input { get; private set; }

    /// <summary>Gets the player health component.</summary>
    public Player_Health health { get; private set; }

    /// <summary>Gets the player SOUL management component.</summary>
    public Player_Soul soul { get; private set; }

    /// <summary>Gets the player VFX coordinator component.</summary>
    public Player_VFX playerVfx { get; private set; }

    /// <summary>Gets the player audio coordinator component.</summary>
    public Player_Audio playerAudio { get; private set; }

    /// <summary>Gets the player spells coordinator component.</summary>
    public Player_Spells spells { get; private set; }

    /// <summary>Idle grounded state.</summary>
    public Player_IdleState idleState { get; private set; }

    /// <summary>Grounded run movement state.</summary>
    public Player_RunState runState { get; private set; }

    /// <summary>Ascending jump state.</summary>
    public Player_JumpState jumpState { get; private set; }

    /// <summary>Mid-air falling state.</summary>
    public Player_FallState fallState { get; private set; }

    /// <summary>Wall cling and slide state.</summary>
    public Player_WallSlideState wallSlideState { get; private set; }

    /// <summary>Wall kick-off jump state.</summary>
    public Player_WallJumpState wallJumpState { get; private set; }

    /// <summary>Horizontal dash state.</summary>
    public Player_DashState dashState { get; private set; }

    /// <summary>Directional nail slash state.</summary>
    public Player_SlashState slashState { get; private set; }

    /// <summary>Wall-slide outward nail slash state.</summary>
    public Player_WallSlashState wallSlashState { get; private set; }

    /// <summary>Terminal player death state.</summary>
    public Player_DeadState deadState { get; private set; }

    /// <summary>Dash recovery transition state returning to idle.</summary>
    public Player_DashToIdleState dashToIdleState { get; private set; }

    /// <summary>Brief ground landing transition state.</summary>
    public Player_LandState landState { get; private set; }

    /// <summary>Heavy fall landing recovery state.</summary>
    public Player_HardLandState hardLandState { get; private set; }

    /// <summary>Super Dash charge-up state.</summary>
    public Player_SuperDashChargeState superDashChargeState { get; private set; }

    /// <summary>Super Dash early release cancel state.</summary>
    public Player_SuperDashChargeCancelState superDashChargeCancelState { get; private set; }

    /// <summary>High-speed Super Dash flight state.</summary>
    public Player_SuperDashState superDashState { get; private set; }

    /// <summary>Super Dash mid-air manual brake state.</summary>
    public Player_SuperDashAirBrakeState superDashAirBrakeState { get; private set; }

    /// <summary>Super Dash wall collision impact state.</summary>
    public Player_SuperDashHitWallState superDashHitWallState { get; private set; }

    /// <summary>Monarch Wings mid-air double jump state.</summary>
    public Player_DoubleJumpState doubleJumpState { get; private set; }

    /// <summary>Initial Focus mask healing channel state.</summary>
    public Player_FocusChargeState focusChargeState { get; private set; }

    /// <summary>Continuous subsequent Focus healing state.</summary>
    public Player_FocusGetState focusGetState { get; private set; }

    /// <summary>Post-first-heal recovery beat before looping Focus.</summary>
    public Player_FocusGetOnceState focusGetOnceState { get; private set; }

    /// <summary>Focus stand-down exit transition state.</summary>
    public Player_FocusEndState focusEndState { get; private set; }

    /// <summary>Vengeful Spirit horizontal fireball cast state.</summary>
    public Player_FireballState fireballState { get; private set; }

    /// <summary>Howling Wraiths upward scream cast state.</summary>
    public Player_ScreamState screamState { get; private set; }

    /// <summary>Desolate Dive airborne hover anticipation state.</summary>
    public Player_DiveAnticState diveAnticState { get; private set; }

    /// <summary>Desolate Dive downward plummet state.</summary>
    public Player_DiveFallState diveFallState { get; private set; }

    /// <summary>Desolate Dive ground impact and shockwave state.</summary>
    public Player_DiveLandState diveLandState { get; private set; }

    /// <summary>Desolate Dive recovery transition returning to idle.</summary>
    public Player_DiveToIdleState diveToIdleState { get; private set; }

    /// <summary>Environmental spike hit, screen fade, and respawn teleport state.</summary>
    public Player_SpikeHitState spikeHitState { get; private set; }

    /// <summary>Non-lethal combat knockback stagger state.</summary>
    public Player_HurtState hurtState { get; private set; }

    /// <summary>Post-teleport hazard recovery state playing stand-up animation.</summary>
    public Player_HazardRespawnState hazardRespawnState { get; private set; }

    /// <summary>Opening intro ground wake-up state.</summary>
    public Player_WakeUpGroundState wakeUpGroundState { get; private set; }

    /// <summary>Cross-scene transition state handling exit/entry velocity, pit leaps, and carryover.</summary>
    public Player_SceneTransitionState sceneTransitionState { get; private set; }

    /// <summary>Bench sitting, resting, and wake-up state.</summary>
    public Player_RestBenchState restBenchState { get; private set; }

    /// <summary>Temporary input lock during main boss encounter roars.</summary>
    public Player_RoarLockState roarLockState { get; private set; }

    public bool IsInSceneTransition => stateMachine != null && stateMachine.currentState == sceneTransitionState;
    public bool IsSittingOnBench => stateMachine != null && stateMachine.currentState == restBenchState;
    public bool IsHurt => stateMachine != null && stateMachine.currentState == hurtState;
    public bool IsDead => stateMachine != null && stateMachine.currentState == deadState;
    public bool IsDashing => stateMachine != null && stateMachine.currentState == dashState;
    public bool IsSuperDashing => stateMachine != null && stateMachine.currentState == superDashState;
    public bool IsDiveFalling => stateMachine != null && stateMachine.currentState == diveFallState;
    public bool IsWallSliding => stateMachine != null && stateMachine.currentState == wallSlideState;
    public bool IsWallSlashing => stateMachine != null && stateMachine.currentState == wallSlashState;
    public Player_NailSlashController nailSlash { get; private set; }
    public bool IsInputIgnored { get; private set; }
    public bool IsEnteringFromTransition { get; set; }
    public bool ExitedSuperDashing { get; set; }
    public float ExitedSuperDashRelativeY { get; set; }
    public bool ExitedDive { get; set; }
    public bool ForceHardLandOnEntry { get; set; }
    public bool NearBench { get; private set; }
    public RestBench CurrentBench { get; private set; }
    public TransitionPoint CurrentDoor { get; private set; }

    /// <summary>
    /// Maximum horizontal walking speed.
    /// </summary>
    [Header("Movements details")]
    public float moveSpeed = 8.5f;

    /// <summary>Initial vertical upward velocity on jump.</summary>
    public float jumpForce = 13.5f;

    /// <summary>Velocity multiplier applied when jump input is released early.</summary>
    public float jumpCutMultiplier = 0.5f;

    /// <summary>Gravity scale multiplier applied while falling downward.</summary>
    public float fallGravityMultiplier = 1.4f;

    /// <summary>Grace duration after leaving ground when jump remains available.</summary>
    public float coyoteTime = 0.1f;

    /// <summary>Gets or sets remaining coyote time window in seconds.</summary>
    public float coyoteTimer { get; set; }

    /// <summary>Pre-landing jump input buffer window in seconds.</summary>
    public float jumpBufferTime = 0.1f;

    /// <summary>Gets or sets remaining buffered jump timer in seconds.</summary>
    public float jumpBufferTimer { get; set; }

    [Header("Hard Landing Details")]
    /// <summary>Continuous falling duration in seconds before triggering hard-landing effects and recovery.</summary>
    public float bigFallTime = 1.1f;

    /// <summary>Duration in seconds of the grounded hard-landing recovery lock.</summary>
    public float hardLandingTime = 0.8f;

    /// <summary>Maximum downward fall speed clamp.</summary>
    public float maxFallSpeed = 20f;

    [Tooltip("Continuous camera rumble trauma intensity active while falling past bigFallTime.")]
    [SerializeField] private float fallRumbleIntensity = 0.25f;

    /// <summary>Gets accumulated continuous falling duration in seconds.</summary>
    public float fallTimer { get; private set; }

    [Header("Opening Intro")]
    [Tooltip("Delay in seconds the player remains lying motionless after the first gameplay input before waking up (default 27/18s = 1.5s).")]
    [Min(0f)]
    [SerializeField] private float wakeUpGroundInputDelay = 27f / 18f;

    [Tooltip("Duration in seconds of the 19-frame 18 FPS Wake Up Ground animation clip (frames 27-45).")]
    [Min(0f)]
    [SerializeField] private float wakeUpGroundDuration = 19f / 18f;

    /// <summary>Gets delay in seconds after the first gameplay input before starting Wake Up Ground playback.</summary>
    public float WakeUpGroundInputDelay => wakeUpGroundInputDelay;

    /// <summary>Gets duration in seconds of the opening Wake Up Ground animation clip.</summary>
    public float WakeUpGroundDuration => wakeUpGroundDuration;

    [Header("Slash Cooldown")]
    /// <summary>Minimum cooldown interval in seconds between nail slashes.</summary>
    public float attackCooldown = 0.41f;

    /// <summary>Gets or sets timestamp of the most recent nail slash.</summary>
    public float lastAttackTime { get; set; } = -10f;

    /// <summary>Active horizontal dash duration in seconds.</summary>
    public float dashDuration = 0.25f;

    /// <summary>Horizontal velocity during dash.</summary>
    public float dashSpeed = 25f;

    /// <summary>Minimum cooldown between dashes in seconds.</summary>
    public float dashCooldown = 0.6f;

    /// <summary>Gets or sets timestamp of the last dash start.</summary>
    public float lastDashTime { get; set; }

    /// <summary>Gets or sets whether air dash is currently available.</summary>
    public bool canAirDash { get; set; } = true;

    /// <summary>Gets the latest 2D directional movement input vector.</summary>
    public Vector2 moveInput { get; private set; }

    /// <summary>
    /// Launch velocity applied when wall-jumping away from a wall.
    /// </summary>
    [Header("Wall Jump Details")]
    public Vector2 wallJumpForce = new Vector2(10f, 14f);

    /// <summary>Horizontal steering lockout duration right after a wall jump.</summary>
    public float wallJumpPushOffDuration = 0.16f;

    /// <summary>Maximum downward speed during normal wall slide.</summary>
    public float wallSlideSpeed = 4.5f;

    /// <summary>Maximum downward speed when holding down during wall slide.</summary>
    public float wallSlideFastSpeed = 12f;

    /// <summary>
    /// Initial vertical upward velocity for Monarch Wings double jump.
    /// </summary>
    [Header("Double Jump Details")]
    public float doubleJumpForce = 21f;

    /// <summary>Gets or sets whether mid-air double jump is currently available.</summary>
    public bool canDoubleJump { get; set; } = true;

    /// <summary>
    /// Horizontal speed during launched Super Dash.
    /// </summary>
    [Header("Super Dash details")]
    public float superDashSpeed = 24f;

    /// <summary>Required hold duration in seconds to complete Super Dash charge.</summary>
    public float superDashChargeTime = 0.8f;

    /// <summary>Contact damage dealt to enemies struck during Super Dash burst and flight.</summary>
    public float superDashDamage = 10f;

    /// <summary>Overlap hitbox size for Super Dash contact damage.</summary>
    public Vector2 superDashHitboxSize = new Vector2(1.5f, 1.17f);

    /// <summary>Overlap hitbox offset relative to player center (X flipped by launch direction).</summary>
    public Vector2 superDashHitboxOffset = new Vector2(0f, -0.35f);

    /// <summary>Enemy layer mask damaged during Super Dash flight.</summary>
    public LayerMask superDashWhatIsEnemy;

    /// <summary>Initial lock duration in seconds before Super Dash can be air-braked.</summary>
    public float superDashCancelableDelay = 0.2f;

    /// <summary>Per-50Hz-step exponential horizontal velocity multiplier during Super Dash air brake.</summary>
    public float superDashAirBrakeDeceleration = 0.9f;

    /// <summary>Maximum fallback duration in seconds for Super Dash air brake recovery.</summary>
    public float superDashAirBrakeMaxDuration = 0.54f;

    /// <summary>Camera trauma published when air-braking out of Super Dash.</summary>
    public float superDashAirBrakeCameraTrauma = 0.25f;

    /// <summary>
    /// Base Focus channel duration in seconds (7 frames @ 8 FPS = 0.875s).
    /// </summary>
    [Header("Focus Details")]
    public float focusChargeTime = 7f / 8f;

    [Header("Hurt & Hazard Respawn Config")]
    [Header("Ability & Hazard Timing")]
    [Tooltip("Impact freeze duration in seconds after touching spikes before fading out.")]
    [SerializeField] private float hazardImpactDuration = 0.38f;

    [Tooltip("Screen fade out/in duration in seconds during spike hazard respawn.")]
    [SerializeField] private float hazardFadeDuration = 0.18f;

    [Tooltip("Total stand-up animation recovery duration in seconds after hazard teleport (20 frames @ 26 FPS).")]
    [SerializeField] private float hazardRespawnDuration = 0.77f;

    [Tooltip("Camera trauma impulse triggered on spike hazard impact.")]
    [SerializeField] private float hazardImpactCameraTrauma = 0.45f;

    /// <summary>Gets impact freeze duration in seconds after touching spikes.</summary>
    public float HazardImpactDuration => hazardImpactDuration;

    /// <summary>Gets screen fade duration in seconds for hazard respawn transitions.</summary>
    public float HazardFadeDuration => hazardFadeDuration;

    /// <summary>Gets stand-up animation duration in seconds after teleporting to safe ground.</summary>
    public float HazardRespawnDuration => hazardRespawnDuration;

    /// <summary>Gets camera trauma intensity triggered on spike hazard impact.</summary>
    public float HazardImpactCameraTrauma => hazardImpactCameraTrauma;

    /// <summary>Gets the initial Rigidbody2D gravity scale recorded on Awake.</summary>
    public float defaultGravityScale { get; private set; }

    private Collider2D mainCollider;
    private readonly Collider2D[] hardLandCheckBuffer = new Collider2D[4];
    private bool isFallRumbleActive;

    /// <summary>
    /// Gets the last recorded safe hazard respawn coordinate (updated by <see cref="HazardRespawnTrigger"/> and room entry gates).
    /// </summary>
    public Vector3? LastHazardRespawnPosition { get; private set; }

    /// <summary>
    /// Records a safe world-space respawn position used when touching spikes or environmental hazards.
    /// </summary>
    /// <param name="position">World-space safe ground respawn coordinate.</param>
    public void SetHazardRespawn(Vector3 position)
    {
        LastHazardRespawnPosition = position;
    }

    /// <summary>
    /// Initializes player components, input bindings, default gravity, and all FSM states.
    /// </summary>
    protected override void Awake()
    {
        defaultFacing = FacingDirection.Left;
        base.Awake();

        input = new PlayerInputSet();
        health = GetComponent<Player_Health>();
        soul = GetComponent<Player_Soul>();
        playerVfx = GetComponent<Player_VFX>();
        playerAudio = GetComponent<Player_Audio>();
        spells = GetComponent<Player_Spells>();
        nailSlash = GetComponent<Player_NailSlashController>();
        mainCollider = GetComponent<Collider2D>();
        defaultGravityScale = rb.gravityScale;

        InitializeStates();
    }

    private void InitializeStates()
    {
        idleState = new Player_IdleState(this, stateMachine, "idle");
        runState = new Player_RunState(this, stateMachine, "run");
        jumpState = new Player_JumpState(this, stateMachine, "isMidAir");
        fallState = new Player_FallState(this, stateMachine, "isMidAir");
        wallSlideState = new Player_WallSlideState(this, stateMachine, "wallSlide");
        wallJumpState = new Player_WallJumpState(this, stateMachine, "wallJump");
        dashState = new Player_DashState(this, stateMachine, "dash");
        slashState = new Player_SlashState(this, stateMachine, "slash");
        wallSlashState = new Player_WallSlashState(this, stateMachine, "wallSlash");
        deadState = new Player_DeadState(this, stateMachine, "dead");
        dashToIdleState = new Player_DashToIdleState(this, stateMachine, "dashToIdle");
        landState = new Player_LandState(this, stateMachine, "land");
        hardLandState = new Player_HardLandState(this, stateMachine, "hardLand");
        superDashChargeState = new Player_SuperDashChargeState(this, stateMachine, "superDashCharge");
        superDashChargeCancelState = new Player_SuperDashChargeCancelState(this, stateMachine, "superDashChargeCancel");
        superDashState = new Player_SuperDashState(this, stateMachine, "superDash");
        superDashAirBrakeState = new Player_SuperDashAirBrakeState(this, stateMachine, "superDashAirBrake");
        superDashHitWallState = new Player_SuperDashHitWallState(this, stateMachine, "superDashHitWall");
        doubleJumpState = new Player_DoubleJumpState(this, stateMachine, "doubleJump");
        focusChargeState = new Player_FocusChargeState(this, stateMachine, "focus");
        focusGetState = new Player_FocusGetState(this, stateMachine, "focusGet");
        focusGetOnceState = new Player_FocusGetOnceState(this, stateMachine, "focusGetOnce");
        focusEndState = new Player_FocusEndState(this, stateMachine, "focusEnd");
        fireballState = new Player_FireballState(this, stateMachine, "fireball");
        screamState = new Player_ScreamState(this, stateMachine, "scream");
        diveAnticState = new Player_DiveAnticState(this, stateMachine, "diveAntic");
        diveFallState = new Player_DiveFallState(this, stateMachine, "diveFall");
        diveLandState = new Player_DiveLandState(this, stateMachine, "diveLand");
        diveToIdleState = new Player_DiveToIdleState(this, stateMachine, "diveToIdle");
        spikeHitState = new Player_SpikeHitState(this, stateMachine, "spikeDeath");
        hurtState = new Player_HurtState(this, stateMachine, "hurt");
        hazardRespawnState = new Player_HazardRespawnState(this, stateMachine, "hazardRespawn");
        wakeUpGroundState = new Player_WakeUpGroundState(this, stateMachine, "wakeUpGround");
        sceneTransitionState = new Player_SceneTransitionState(this, stateMachine, string.Empty);
        restBenchState = new Player_RestBenchState(this, stateMachine, string.Empty);
        roarLockState = new Player_RoarLockState(this, stateMachine, "idle");
    }

    /// <summary>
    /// Updates coyote time and jump buffer timers before running the active state's frame update.
    /// </summary>
    protected override void Update()
    {
        if (groundDetected)
            coyoteTimer = coyoteTime;
        else
            coyoteTimer -= Time.deltaTime;

        if (!IsInputIgnored && input.Player.Jump.WasPressedThisFrame())
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer -= Time.deltaTime;

        if (!IsInputIgnored && input.Player.Attack.WasPressedThisFrame() && CanBufferAttackInCurrentState())
            nailSlash?.QueueAttackBuffer();
        else
            nailSlash?.TickAttackBuffer(Time.deltaTime);

        UpdateFallTimer();
        UpdateFallEffects();

        base.Update();
    }

    private void UpdateFallTimer()
    {
        if (stateMachine.currentState == wallSlideState)
        {
            fallTimer = 0f;
        }
        else if (!groundDetected && rb.linearVelocity.y < -0.001f)
        {
            fallTimer += Time.deltaTime;
        }
        else if (rb.linearVelocity.y > 0.01f && !groundDetected)
        {
            fallTimer = 0f;
        }
    }

    private void UpdateFallEffects()
    {
        bool isLongFalling = fallTimer >= bigFallTime && !groundDetected && IsAirborneLongFallState();
        playerAudio?.SetFallingLoop(isLongFalling);
        if (isLongFalling == isFallRumbleActive) return;

        isFallRumbleActive = isLongFalling;
        EventBus.Publish(new CameraRumbleEvent(isLongFalling, isLongFalling ? fallRumbleIntensity : 0f));
    }

    private bool IsAirborneLongFallState()
    {
        EntityState current = stateMachine.currentState;
        return current != wallSlideState
            && current != dashState
            && current != diveFallState
            && current != spikeHitState
            && current != deadState
            && current != wakeUpGroundState
            && current != sceneTransitionState
            && current != restBenchState;
    }

    private bool CanBufferAttackInCurrentState()
    {
        EntityState current = stateMachine.currentState;
        return current != deadState
            && current != sceneTransitionState
            && current != restBenchState
            && current != wakeUpGroundState
            && current != spikeHitState
            && current != hazardRespawnState
            && current != hardLandState
            && current != roarLockState;
    }

    /// <summary>Returns <c>true</c> when the nail attack cooldown has elapsed.</summary>
    public bool CanSlash() => nailSlash != null ? nailSlash.CanSlash() : Time.time >= lastAttackTime + attackCooldown;

    /// <summary>Consumes a queued attack buffer (or immediate press fallback) when nail cooldown has elapsed.</summary>
    public bool TryConsumeBufferedSlash()
    {
        if (nailSlash != null)
        {
            return nailSlash.TryConsumeBufferedAttack();
        }

        return input != null && input.Player.Attack.WasPressedThisFrame() && CanSlash();
    }

    /// <summary>Resets accumulated falling duration used to detect hard landings.</summary>
    public void ResetFallTimer() => fallTimer = 0f;

    /// <summary>
    /// Returns the world-space position at the bottom center of the player's active collider.
    /// </summary>
    public Vector3 GetFeetPosition()
    {
        if (mainCollider != null && mainCollider.enabled)
        {
            Bounds b = mainCollider.bounds;
            return new Vector3(b.center.x, b.min.y, transform.position.z);
        }
        return transform.position;
    }

    /// <summary>
    /// Returns the vertical distance from the player root down to the active collider's bottom edge,
    /// computed from collider geometry to stay immune to <see cref="Rigidbody2D"/> interpolation lag.
    /// </summary>
    public float GetColliderFeetOffset()
    {
        if (mainCollider == null || !mainCollider.enabled) return 0f;

        float scaleY = Mathf.Abs(transform.lossyScale.y);
        if (mainCollider is CapsuleCollider2D capsule)
        {
            return (-capsule.offset.y + capsule.size.y * 0.5f) * scaleY;
        }

        if (mainCollider is BoxCollider2D box)
        {
            return (-box.offset.y + box.size.y * 0.5f) * scaleY;
        }

        return transform.position.y - mainCollider.bounds.min.y;
    }

    /// <summary>
    /// Evaluates whether the player has fallen long enough for a hard landing and is not landing on a <see cref="NoHardLanding"/> surface.
    /// </summary>
    public bool ShouldHardLand()
    {
        bool forced = ForceHardLandOnEntry;
        ForceHardLandOnEntry = false;
        if (!forced && fallTimer < bigFallTime) return false;

        Vector2 feet = GetFeetPosition();
        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = false,
            useLayerMask = true
        };
        filter.SetLayerMask(whatIsGround);

        int count = Physics2D.OverlapBox(feet, new Vector2(0.7f, 0.25f), 0f, filter, hardLandCheckBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D col = hardLandCheckBuffer[i];
            if (col == null) continue;
            NoHardLanding nhl = col.GetComponent<NoHardLanding>();
            if (nhl != null && nhl.active) return false;
        }

        return true;
    }

    /// <summary>
    /// Initializes the player state machine into <see cref="idleState"/> if no intro state is already active.
    /// </summary>
    protected override void Start()
    {
        base.Start();
        if (stateMachine.currentState == null)
        {
            stateMachine.Initalize(idleState);
        }
    }

    /// <summary>
    /// Resets horizontal facing to <see cref="Entity.defaultFacing"/>.
    /// </summary>
    public void FaceDefaultDirection()
    {
        if (facingDirection != defaultFacing)
        {
            Flip();
        }
    }

    /// <summary>
    /// Ensures the player faces the requested horizontal direction.
    /// </summary>
    public void SetFacing(FacingDirection direction)
    {
        if (facingDirection != direction)
        {
            Flip();
        }
    }

    /// <summary>
    /// Clears any active long-fall camera rumble.
    /// </summary>
    public void ClearKnockback()
    {
        ResetKnockback();
    }

    public void ZeroVelocity()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    public void ClearFallRumble()
    {
        if (isFallRumbleActive)
        {
            isFallRumbleActive = false;
            EventBus.Publish(new CameraRumbleEvent(false, 0f));
        }
    }

    public void SetNearBench(bool isNear, RestBench bench)
    {
        NearBench = isNear;
        CurrentBench = isNear ? bench : (CurrentBench == bench ? null : CurrentBench);
    }

    public void SetNearDoor(bool isNear, TransitionPoint door)
    {
        if (isNear)
        {
            CurrentDoor = door;
        }
        else if (CurrentDoor == door)
        {
            CurrentDoor = null;
        }
    }

    /// <summary>
    /// Ignores player ability/jump/dash inputs without disabling the input asset,
    /// allowing held directional movement to remain readable across scene transitions.
    /// </summary>
    public void SetInputIgnored(bool ignored)
    {
        IsInputIgnored = ignored;
    }

    /// <summary>
    /// Transitions the player into <see cref="sceneTransitionState"/> when leaving a room through a gate.
    /// </summary>
    public void LeaveScene(GatePosition leaveDirection)
    {
        if (stateMachine == null || sceneTransitionState == null) return;

        EntityState previousState = stateMachine.currentState;
        ExitedSuperDashing = previousState == superDashState;
        ExitedDive = previousState == diveFallState;
        ExitedSuperDashRelativeY = (ExitedSuperDashing && TransitionPoint.LastEntered != null)
            ? transform.position.y - TransitionPoint.LastEntered.transform.position.y
            : 0f;

        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        SetInputIgnored(true);
        playerAudio?.SetFallingLoop(false);
        ClearFallRumble();

        stateMachine.canChangeState = true;
        stateMachine.ChangeState(sceneTransitionState);
        sceneTransitionState.ConfigureExit(leaveDirection, previousState);
    }

    /// <summary>
    /// Enters <see cref="superDashState"/> seamlessly from a scene transition without flipping or re-playing burst VFX.
    /// </summary>
    public void EnterCarryoverSuperDash()
    {
        if (stateMachine == null || superDashState == null) return;

        superDashState.ResumeFromSceneTransition = true;
        stateMachine.canChangeState = true;
        stateMachine.ChangeState(superDashState);
        anim?.Play("playerSuperDash", 0, 0f);
    }

    /// <summary>
    /// Enters <see cref="diveFallState"/> seamlessly from a scene transition without re-playing cast SFX.
    /// </summary>
    public void EnterCarryoverDiveFall()
    {
        if (stateMachine == null || diveFallState == null) return;

        diveFallState.ResumeFromSceneTransition = true;
        stateMachine.canChangeState = true;
        stateMachine.ChangeState(diveFallState);
        anim?.Play("playerDiveFall", 0, 0f);
    }

    /// <summary>
    /// Places the player into <see cref="sceneTransitionState"/> at <paramref name="enterGate"/> before fade-in begins.
    /// </summary>
    public void PrepareEnterScene(TransitionPoint enterGate)
    {
        if (stateMachine == null || sceneTransitionState == null) return;

        stateMachine.canChangeState = true;
        stateMachine.ChangeState(sceneTransitionState);
        sceneTransitionState.PlaceAtGate(enterGate);
    }

    /// <summary>
    /// Finalizes room entry, restores input (including continuous horizontal hold), and updates hazard respawn.
    /// </summary>
    public void FinishedEnteringScene(
        EntityState nextState,
        bool setHazardRespawn = true,
        Vector3? hazardRespawnOverride = null,
        bool keepCurrentState = false)
    {
        IsEnteringFromTransition = false;
        SetInputIgnored(false);
        if (input != null)
        {
            input.Enable();
            moveInput = input.Player.Movement.ReadValue<Vector2>();
        }

        canAirDash = true;
        canDoubleJump = true;
        ResetFallTimer();

        if (setHazardRespawn)
        {
            SetHazardRespawn(hazardRespawnOverride ?? transform.position);
        }

        if (!keepCurrentState)
        {
            EntityState resolvedState = nextState ?? (Mathf.Abs(moveInput.x) > 0.01f ? (EntityState)runState : idleState);
            if (resolvedState == runState && Mathf.Abs(moveInput.x) > 0.01f)
            {
                SetFacing(moveInput.x > 0f ? FacingDirection.Right : FacingDirection.Left);
            }

            stateMachine.canChangeState = true;
            stateMachine.ChangeState(resolvedState);
        }
    }

    /// <summary>
    /// Enters <see cref="restBenchState"/> on the specified <see cref="RestBench"/>.
    /// </summary>
    public void EnterBench(RestBench bench, bool respawnResting = false)
    {
        if (bench == null || stateMachine == null || restBenchState == null) return;

        CurrentBench = bench;
        NearBench = true;
        restBenchState.RespawnResting = respawnResting;
        stateMachine.canChangeState = true;
        stateMachine.ChangeState(restBenchState);
    }

    /// <summary>
    /// Raycasts downward from (<paramref name="x"/>, <paramref name="startY"/>) against <see cref="Entity.whatIsGround"/>
    /// and returns the root Y coordinate that places the collider's feet flush on the floor.
    /// </summary>
    public float FindGroundPointY(float x, float startY, float maxDistance = 12f, float? fallbackY = null)
    {
        float probeY = startY;
        float remaining = maxDistance;
        for (int attempt = 0; attempt < 4 && remaining > 0.1f; attempt++)
        {
            RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, probeY), Vector2.down, remaining, whatIsGround);
            if (hit.collider == null) break;
            if (hit.fraction > 0f)
            {
                return hit.point.y + GetColliderFeetOffset();
            }

            probeY -= 0.5f;
            remaining -= 0.5f;
        }

        return fallbackY ?? startY;
    }

    /// <summary>
    /// Finds the nearest grounded player root position directly below <paramref name="startPoint"/>.
    /// </summary>
    public Vector2 FindGroundPoint(Vector2 startPoint, float maxDistance = 12f)
    {
        return new Vector2(startPoint.x, FindGroundPointY(startPoint.x, startPoint.y + 1f, maxDistance));
    }

    /// <summary>
    /// Resets session-level player state when returning to the main menu.
    /// </summary>
    public void ResetSessionState()
    {
        IsEnteringFromTransition = false;
        SetInputIgnored(false);
        ExitedSuperDashing = false;
        ExitedSuperDashRelativeY = 0f;
        ExitedDive = false;
        ForceHardLandOnEntry = false;
        NearBench = false;
        CurrentBench = null;
        CurrentDoor = null;

        playerAudio?.StopAllLoops();
        ClearFallRumble();
        ResetKnockback();
        ResetFallTimer();
        ClearBufferedInputs();

        health?.ResetToFullForNewSession();
        soul?.ClearSoul();

        if (rb != null)
        {
            rb.simulated = true;
            rb.gravityScale = defaultGravityScale;
            rb.linearVelocity = Vector2.zero;
        }
    }

    /// <summary>
    /// Clears cached directional, coyote, and jump-buffer input values.
    /// </summary>
    public void ClearBufferedInputs()
    {
        moveInput = Vector2.zero;
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
    }

    /// <summary>Refreshes cached movement input from the active InputAction.</summary>
    public void RefreshMoveInput()
    {
        if (input != null && input.Player.enabled)
        {
            moveInput = input.Player.Movement.ReadValue<Vector2>();
        }
    }

    /// <summary>
    /// Transitions the player into <see cref="wakeUpGroundState"/> lying motionless at frame 0.
    /// </summary>
    /// <param name="isReplay"><c>true</c> for debug <c>F6</c> replays; <c>false</c> for first room entry.</param>
    public void StartOpeningWakeUpIntro(bool isReplay)
    {
        wakeUpGroundState.Configure(isReplay);
        stateMachine.canChangeState = true;
        if (stateMachine.currentState == null)
        {
            stateMachine.Initalize(wakeUpGroundState);
            return;
        }

        stateMachine.ChangeState(wakeUpGroundState);
    }

    /// <summary>
    /// Restores full gameplay input after the HUD intro sequence finishes appearing.
    /// </summary>
    public void UnlockInputAfterOpeningIntro()
    {
        ResetFallTimer();
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        input?.Enable();
        if (input != null)
        {
            moveInput = input.Player.Movement.ReadValue<Vector2>();
        }
    }

    /// <summary>
    /// Broadcasts <see cref="PlayerDeathEvent"/> via <see cref="EventBus"/> and switches FSM to <see cref="deadState"/>.
    /// </summary>
    public override void EntityDeath()
    {
        base.EntityDeath();
        EventBus.Publish(new PlayerDeathEvent(transform.position));
        stateMachine.ChangeState(deadState);
    }

    /// <summary>
    /// Checks whether the player is alive and not currently dead or already respawning from a spike hazard.
    /// </summary>
    /// <returns><c>true</c> if spike hazard contact should trigger damage and respawn; otherwise <c>false</c>.</returns>
    public bool CanTriggerSpikeHazard()
    {
        return stateMachine != null &&
               stateMachine.currentState != deadState &&
               stateMachine.currentState != spikeHitState &&
               stateMachine.currentState != hazardRespawnState &&
               stateMachine.currentState != sceneTransitionState &&
               stateMachine.currentState != restBenchState &&
               health != null &&
               !health.IsDead;
    }

    /// <summary>
    /// Applies environmental spike damage and transitions to <see cref="spikeHitState"/> when the player survives.
    /// </summary>
    /// <param name="respawnPosition">World-space safe ground coordinate where the player will respawn.</param>
    /// <param name="damage">Number of health masks deducted by the hazard.</param>
    public void TriggerSpikeHazard(Vector3 respawnPosition, int damage = 1)
    {
        if (!CanTriggerSpikeHazard()) return;

        if (!health.ApplyHazardDamage(damage))
        {
            return;
        }

        spikeHitState.SetRespawnPosition(respawnPosition);
        stateMachine.ChangeState(spikeHitState);
    }

    /// <summary>
    /// Revives a dead player back into active gameplay with full masks, restored input/physics, and idle FSM state.
    /// </summary>
    public void Revive()
    {
        if (health == null || !health.IsDead) return;

        health.Revive();
        soul?.ClearSoul();
        ResetKnockback();
        playerAudio?.StopAllLoops();

        if (rb != null)
        {
            rb.simulated = true;
            rb.gravityScale = defaultGravityScale;
            rb.linearVelocity = Vector2.zero;
        }

        canAirDash = true;
        canDoubleJump = true;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        moveInput = Vector2.zero;

        stateMachine.canChangeState = true;
        stateMachine.ChangeState(idleState);
        if (input != null)
        {
            input.Enable();
        }
    }

    private void OnEnable()
    {
        input.Enable();
        input.Player.Movement.performed += OnMovementPerformed;
        input.Player.Movement.canceled += OnMovementCanceled;

        if (health != null)
        {
            health.OnDamaged += HandleDamaged;
        }
        EventBus.Subscribe<BossRoarEvent>(HandleBossRoar);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<BossRoarEvent>(HandleBossRoar);
        if (health != null)
        {
            health.OnDamaged -= HandleDamaged;
        }

        if (anim != null)
        {
            anim.speed = 1f;
        }

        wakeUpGroundState?.CleanupOnDisable();
        playerAudio?.SetFallingLoop(false);

        if (isFallRumbleActive)
        {
            isFallRumbleActive = false;
            EventBus.Publish(new CameraRumbleEvent(false, 0f));
        }

        input.Player.Movement.performed -= OnMovementPerformed;
        input.Player.Movement.canceled -= OnMovementCanceled;
        input.Disable();
    }

    private void HandleBossRoar(BossRoarEvent evt)
    {
        if (!evt.LockPlayer || stateMachine == null || roarLockState == null) return;
        if (health != null && health.IsDead) return;
        if (stateMachine.currentState == deadState ||
            stateMachine.currentState == spikeHitState ||
            stateMachine.currentState == hazardRespawnState ||
            stateMachine.currentState == sceneTransitionState ||
            stateMachine.currentState == restBenchState ||
            stateMachine.currentState == wakeUpGroundState)
        {
            return;
        }

        roarLockState.Configure(evt.SourcePosition, evt.Duration);
        stateMachine.ChangeState(roarLockState);
    }

    private void HandleDamaged()
    {
        if (health == null || health.IsDead || stateMachine == null) return;
        if (stateMachine.currentState == deadState ||
            stateMachine.currentState == spikeHitState ||
            stateMachine.currentState == hazardRespawnState ||
            stateMachine.currentState == sceneTransitionState)
        {
            return;
        }

        stateMachine.ChangeState(hurtState);
    }

    private void OnMovementPerformed(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
    {
        moveInput = ctx.ReadValue<Vector2>();
    }

    private void OnMovementCanceled(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
    {
        moveInput = Vector2.zero;
    }
}
