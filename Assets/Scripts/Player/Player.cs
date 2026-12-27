using UnityEngine;
using UnityEngine.Serialization;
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

    /// <summary>Gets the player Lumen management component.</summary>
    public Player_Lumen lumen { get; private set; }

    /// <summary>Gets the player ability unlock and spell tier component.</summary>
    public Player_Abilities abilities { get; private set; }

    /// <summary>Gets the player VFX coordinator component.</summary>
    public Player_VFX playerVfx { get; private set; }

    /// <summary>Gets the shared entity flash/invulnerability-pulse VFX component.</summary>
    public Entity_VFX entityVfx { get; private set; }

    /// <summary>Gets the player audio coordinator component.</summary>
    public Player_Audio playerAudio { get; private set; }

    /// <summary>Gets the player spells coordinator component.</summary>
    public Player_Spells spells { get; private set; }

    /// <summary>Gets the player Blade Arts (Nail Arts) charge and hitbox coordinator.</summary>
    public Player_BladeArts bladeArts { get; private set; }

    /// <summary>Idle grounded state.</summary>
    public Player_IdleState idleState { get; private set; }

    /// <summary>Grounded run movement state.</summary>
    public Player_RunState runState { get; private set; }

    /// <summary>Ascending jump state.</summary>
    public Player_JumpState jumpState { get; private set; }

    /// <summary>Mid-air falling state.</summary>
    public Player_FallState fallState { get; private set; }

    /// <summary>Briar Grip wall cling and slide state.</summary>
    public Player_BriarClingState briarClingState { get; private set; }

    /// <summary>Briar Grip wall kick-off leap state.</summary>
    public Player_BriarLeapState briarLeapState { get; private set; }

    /// <summary>Gale Step / Umbral Veil horizontal dash state.</summary>
    public Player_GaleStepState galeStepState { get; private set; }

    /// <summary>Directional Glimmer Blade slash state.</summary>
    public Player_BladeSlashState bladeSlashState { get; private set; }

    /// <summary>Briar Grip wall-cling outward Glimmer Blade slash state.</summary>
    public Player_BriarWallSlashState briarWallSlashState { get; private set; }

    /// <summary>Charged Sunder Slash (Great Slash) Blade Art state.</summary>
    public Player_SunderSlashState sunderSlashState { get; private set; }

    /// <summary>Charged Gale Rend (Dash Slash) Blade Art state.</summary>
    public Player_GaleRendState galeRendState { get; private set; }

    /// <summary>Charged Tempest Whirl (Cyclone Slash) Blade Art state.</summary>
    public Player_TempestWhirlState tempestWhirlState { get; private set; }

    /// <summary>Terminal player death state.</summary>
    public Player_DeadState deadState { get; private set; }

    /// <summary>Gale Step recovery transition state returning to idle.</summary>
    public Player_GaleStepToIdleState galeStepToIdleState { get; private set; }

    /// <summary>Brief ground landing transition state.</summary>
    public Player_LandState landState { get; private set; }

    /// <summary>Heavy fall landing recovery state.</summary>
    public Player_HardLandState hardLandState { get; private set; }

    /// <summary>Astral Surge charge-up state.</summary>
    public Player_AstralSurgeChargeState astralSurgeChargeState { get; private set; }

    /// <summary>Astral Surge early release cancel state.</summary>
    public Player_AstralSurgeChargeCancelState astralSurgeChargeCancelState { get; private set; }

    /// <summary>High-speed Astral Surge flight state.</summary>
    public Player_AstralSurgeState astralSurgeState { get; private set; }

    /// <summary>Astral Surge mid-air manual brake state.</summary>
    public Player_AstralSurgeBrakeState astralSurgeBrakeState { get; private set; }

    /// <summary>Astral Surge wall collision impact state.</summary>
    public Player_AstralSurgeImpactState astralSurgeImpactState { get; private set; }

    /// <summary>Seraph Wings mid-air double jump state.</summary>
    public Player_SeraphJumpState seraphJumpState { get; private set; }

    /// <summary>Initial Lumen Mend mask healing channel state.</summary>
    public Player_LumenMendChargeState lumenMendChargeState { get; private set; }

    /// <summary>Continuous subsequent Lumen Mend healing state.</summary>
    public Player_LumenMendGetState lumenMendGetState { get; private set; }

    /// <summary>Post-first-heal recovery beat before looping Lumen Mend.</summary>
    public Player_LumenMendGetOnceState lumenMendGetOnceState { get; private set; }

    /// <summary>Lumen Mend stand-down exit transition state.</summary>
    public Player_LumenMendEndState lumenMendEndState { get; private set; }

    /// <summary>Lumen Bolt / Eclipse Lance horizontal spell cast state.</summary>
    public Player_LumenBoltState lumenBoltState { get; private set; }

    /// <summary>Astral Wail / Void Tempest upward spell cast state.</summary>
    public Player_AstralWailState astralWailState { get; private set; }

    /// <summary>Starfall Slam / Abyssal Cataclysm airborne hover anticipation state.</summary>
    public Player_StarfallAnticState starfallAnticState { get; private set; }

    /// <summary>Starfall Slam / Abyssal Cataclysm downward plunge state.</summary>
    public Player_StarfallPlungeState starfallPlungeState { get; private set; }

    /// <summary>Starfall Slam / Abyssal Cataclysm ground impact and shockwave state.</summary>
    public Player_StarfallLandState starfallLandState { get; private set; }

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

    /// <summary>Ability acquire sequence state playing modded animations and orb absorption.</summary>
    public Player_AbilityAcquireState abilityAcquireState { get; private set; }

    public bool IsInSceneTransition => stateMachine != null && stateMachine.currentState == sceneTransitionState;
    public bool IsSittingOnBench => stateMachine != null && stateMachine.currentState == restBenchState;
    public bool IsAcquiringAbility => stateMachine != null && stateMachine.currentState == abilityAcquireState;
    public bool IsHurt => stateMachine != null && stateMachine.currentState == hurtState;
    public bool IsDead => stateMachine != null && stateMachine.currentState == deadState;
    public bool IsGaleStepping => stateMachine != null && stateMachine.currentState == galeStepState;
    public bool IsUmbralVeilDashing => IsGaleStepping && galeStepState.IsUmbralVeilDash;
    public bool IsUmbralVeilReady => (abilities != null && abilities.HasUmbralVeil) && umbralVeilTimer <= 0f;
    public bool IsAstralSurging => stateMachine != null && stateMachine.currentState == astralSurgeState;
    public bool IsStarfallPlunging => stateMachine != null && stateMachine.currentState == starfallPlungeState;
    public bool IsBriarClinging => stateMachine != null && stateMachine.currentState == briarClingState;
    public bool IsBriarWallSlashing => stateMachine != null && stateMachine.currentState == briarWallSlashState;
    public bool IsSlashing => stateMachine != null && stateMachine.currentState == bladeSlashState;
    public bool IsUsingBladeArt => stateMachine != null && (stateMachine.currentState == sunderSlashState || stateMachine.currentState == galeRendState || stateMachine.currentState == tempestWhirlState);
    public bool IsCastingOrMending => stateMachine != null && (stateMachine.currentState == lumenBoltState || stateMachine.currentState == astralWailState || stateMachine.currentState == starfallAnticState || stateMachine.currentState == starfallLandState || stateMachine.currentState == lumenMendChargeState || stateMachine.currentState == lumenMendGetState || stateMachine.currentState == lumenMendGetOnceState || stateMachine.currentState == lumenMendEndState);
    public BoneLift ActiveLift { get; private set; }
    public bool IsRidingLift => ActiveLift != null && ActiveLift.IsMoving;
    public float ActiveLiftVelocityY { get; private set; }
    public void SetActiveLift(BoneLift lift, float velocityY) { ActiveLift = lift; ActiveLiftVelocityY = velocityY; }
    public void ClearActiveLift(BoneLift lift) { if (ActiveLift == lift) { ActiveLift = null; ActiveLiftVelocityY = 0f; } }

    /// <summary>
    /// Parents or unparents the player on moving platforms matching <c>export_alt</c> <c>HeroController.SetHeroParent</c>.
    /// Restores <see cref="RigidbodyInterpolation2D.Interpolate"/> and <c>DontDestroyOnLoad</c> when detached.
    /// </summary>
    public void SetHeroParent(Transform newParent)
    {
        if (newParent != null && gameObject.scene.name == "DontDestroyOnLoad")
        {
            persistOnDetach = true;
        }
        if (transform.parent == newParent) return;

        transform.SetParent(newParent, true);

        if (newParent == null)
        {
            if (rb != null)
            {
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            }

            if (persistOnDetach && Application.isPlaying && gameObject.scene.name != "DontDestroyOnLoad")
            {
                DontDestroyOnLoad(gameObject);
            }
        }
    }

    /// <summary>
    /// Cleanly detaches the player from any moving platform or lift before jumping, dying, or changing scenes.
    /// </summary>
    public void DetachFromPlatform()
    {
        if (transform.parent != null)
        {
            HeroPlatformStick stick = transform.parent.GetComponent<HeroPlatformStick>();
            if (stick != null)
            {
                stick.Detach(this);
                return;
            }

            SetHeroParent(null);
        }

        if (ActiveLift != null)
        {
            ClearActiveLift(ActiveLift);
        }
    }

    /// <summary>
    /// Casts 3 downward rays across the full collider width (min.x, center.x, max.x) matching
    /// <c>export_alt</c> <c>HeroController.CheckTouchingGround()</c> so standing on edges or lifts stays reliable.
    /// </summary>
    protected override RaycastHit2D CastGround(float distance)
    {
        if (mainCollider == null || !mainCollider.enabled)
        {
            return base.CastGround(distance);
        }

        Vector2 rbBase = rb != null ? rb.position : (Vector2)transform.position;
        Vector3 lossy = transform.lossyScale;
        float scaleX = Mathf.Abs(lossy.x);
        float scaleY = Mathf.Abs(lossy.y);

        Vector2 localOffset = Vector2.zero;
        Vector2 localSize = Vector2.one;
        if (mainCollider is CapsuleCollider2D capsule)
        {
            localOffset = capsule.offset;
            localSize = capsule.size;
        }
        else if (mainCollider is BoxCollider2D box)
        {
            localOffset = box.offset;
            localSize = box.size;
        }
        else
        {
            return base.CastGround(distance);
        }

        Vector2 center = rbBase + new Vector2(localOffset.x * lossy.x, localOffset.y * scaleY);
        float halfWidth = localSize.x * 0.5f * scaleX;
        float halfHeight = localSize.y * 0.5f * scaleY;

        float extraMargin = Mathf.Max(0.055f, distance - GetColliderFeetOffset());
        float rayDist = halfHeight + extraMargin;
        float inset = Mathf.Min(0.06f, halfWidth * 0.25f);

        ContactFilter2D filter = CreateSolidSensorFilter(whatIsGround);

        Vector2 originCenter = center;
        Vector2 originLeft = new Vector2(center.x - halfWidth + inset, center.y);
        Vector2 originRight = new Vector2(center.x + halfWidth - inset, center.y);

        if (Physics2D.Raycast(originCenter, Vector2.down, filter, playerGroundCastBuffer, rayDist) > 0)
            return playerGroundCastBuffer[0];
        if (Physics2D.Raycast(originLeft, Vector2.down, filter, playerGroundCastBuffer, rayDist) > 0)
            return playerGroundCastBuffer[0];
        if (Physics2D.Raycast(originRight, Vector2.down, filter, playerGroundCastBuffer, rayDist) > 0)
            return playerGroundCastBuffer[0];

        return default;
    }
    public Player_BladeSlashController bladeSlash { get; private set; }
    public bool IsInputIgnored { get; private set; }
    public bool IsEnteringFromTransition { get; set; }
    public bool ExitedAstralSurging { get; set; }
    public float ExitedAstralSurgeRelativeY { get; set; }
    public bool ExitedStarfall { get; set; }
    public bool ForceHardLandOnEntry { get; set; }
    public bool NearBench { get; private set; }
    public RestBench CurrentBench { get; private set; }
    public TransitionPoint CurrentDoor { get; private set; }
    public IWorldInteractable CurrentInteractable { get; private set; }

    [Header("Ability Acquire")]
    [SerializeField] private AbilityCatalogSO abilityCatalog;
    [SerializeField] private GameObject spellGetOrbVfxPrefab;
    [SerializeField] private GameObject itemGetBurstVfxPrefab;
    [SerializeField] private SoundCue acquireNormalStartCue;
    [SerializeField] private SoundCue acquireSpellStartCue;
    [SerializeField] private SoundCue acquireShadowStartCue;
    [SerializeField] private SoundCue acquireOrbPickupCue;
    [SerializeField] private SoundCue acquireFinalBoomCue;

    public AbilityCatalogSO AbilityCatalog => abilityCatalog;
    public GameObject SpellGetOrbVfxPrefab => spellGetOrbVfxPrefab;
    public GameObject ItemGetBurstVfxPrefab => itemGetBurstVfxPrefab;
    public SoundCue AcquireNormalStartCue => acquireNormalStartCue;
    public SoundCue AcquireSpellStartCue => acquireSpellStartCue;
    public SoundCue AcquireShadowStartCue => acquireShadowStartCue;
    public SoundCue AcquireOrbPickupCue => acquireOrbPickupCue;
    public SoundCue AcquireFinalBoomCue => acquireFinalBoomCue;

    /// <summary>
    /// Maximum horizontal walking speed.
    /// </summary>
    [Header("Movements details")]
    public float moveSpeed = 8.5f;

    /// <summary>Initial vertical upward velocity on jump.</summary>
    public float jumpForce = 13.5f;

    /// <summary>Velocity multiplier applied when jump input is released early.</summary>
    public float jumpCutMultiplier = 0.5f;

    /// <summary>Gravity scale multiplier applied while falling downward (1.0 matches export_alt symmetric gravity).</summary>
    public float fallGravityMultiplier = 1f;

    [Header("Step-Hold Jump (export_alt Parity)")]
    /// <summary>Constant upward velocity held while jump button remains pressed.</summary>
    public float jumpHoldSpeed = 16.65f;

    /// <summary>Maximum duration in seconds for holding upward jump velocity (10 fixed steps @ 50Hz = 0.20s).</summary>
    public float jumpHoldDuration = 0.20f;

    /// <summary>Minimum jump hold duration in seconds before early release cuts velocity to 0 (4 steps @ 50Hz).</summary>
    public float jumpMinHoldDuration = 0.08f;

    /// <summary>Grace duration after leaving ground when jump remains available.</summary>
    public float coyoteTime = 0.1f;

    /// <summary>Gets or sets remaining coyote time window in seconds.</summary>
    public float coyoteTimer { get; set; }

    /// <summary>Pre-landing jump input buffer window in seconds.</summary>
    public float jumpBufferTime = 0.1f;

    /// <summary>Gets or sets remaining buffered jump timer in seconds.</summary>
    public float jumpBufferTimer { get; set; }

    /// <summary>Pre-ready dash input buffer window in seconds (10 steps @ 50Hz = 0.20s export_alt DASH_QUEUE_STEPS).</summary>
    public float dashBufferTime = 0.20f;

    /// <summary>Gets or sets remaining buffered dash timer in seconds.</summary>
    public float dashBufferTimer { get; set; }

    [Header("Hard Landing Details")]
    /// <summary>Continuous falling duration in seconds before triggering hard-landing effects and recovery.</summary>
    public float bigFallTime = 1.1f;

    /// <summary>Duration in seconds of the grounded hard-landing recovery lock.</summary>
    public float hardLandingTime = 0.8f;

    /// <summary>Maximum downward fall speed clamp.</summary>
    public float maxFallSpeed = 20f;

    [Tooltip("Continuous camera rumble extent active while falling past bigFallTime (0.015 matches export_alt RumblingFall).")]
    [SerializeField] private float fallRumbleIntensity = 0.015f;

    /// <summary>Gets accumulated continuous falling duration in seconds.</summary>
    public float fallTimer { get; private set; }

    [Header("Look Up / Down (export_alt Parity)")]
    [Tooltip("Hold duration in seconds before idle look-up/down animation begins (0.25s matches export_alt LOOK_ANIM_DELAY).")]
    public float lookAnimDelay = 0.25f;

    [Tooltip("Hold duration in seconds before camera look-up/down pan begins (0.85s matches export_alt LOOK_DELAY).")]
    public float lookCameraDelay = 0.85f;

    public bool IsLookingUp { get; private set; }
    public bool IsLookingDown { get; private set; }
    public bool IsLookingUpAnim { get; private set; }
    public bool IsLookingDownAnim { get; private set; }
    private float lookDelayTimer;

    /// <summary>Advances idle look-up / look-down timers matching <c>export_alt</c> <c>HeroController</c>.</summary>
    public void UpdateIdleLook(float deltaTime)
    {
        if (IsInputIgnored || !groundDetected || Mathf.Abs(moveInput.x) > 0.1f)
        {
            ResetLook();
            return;
        }

        if (moveInput.y > 0.5f)
        {
            if (IsLookingDown || IsLookingDownAnim)
            {
                lookDelayTimer = 0f;
            }

            IsLookingDown = false;
            IsLookingDownAnim = false;
            lookDelayTimer += deltaTime;
            IsLookingUpAnim = lookDelayTimer >= lookAnimDelay;
            IsLookingUp = lookDelayTimer >= lookCameraDelay;
            if (anim != null)
            {
                anim.SetBool("lookUp", IsLookingUpAnim);
                anim.SetBool("lookDown", false);
            }
        }
        else if (moveInput.y < -0.5f)
        {
            if (IsLookingUp || IsLookingUpAnim)
            {
                lookDelayTimer = 0f;
            }

            IsLookingUp = false;
            IsLookingUpAnim = false;
            lookDelayTimer += deltaTime;
            IsLookingDownAnim = lookDelayTimer >= lookAnimDelay;
            IsLookingDown = lookDelayTimer >= lookCameraDelay;
            if (anim != null)
            {
                anim.SetBool("lookDown", IsLookingDownAnim);
                anim.SetBool("lookUp", false);
            }
        }
        else
        {
            ResetLook();
        }
    }

    /// <summary>Clears active look-up / look-down flags, timer, and Animator booleans.</summary>
    public void ResetLook()
    {
        IsLookingUp = false;
        IsLookingDown = false;
        IsLookingUpAnim = false;
        IsLookingDownAnim = false;
        lookDelayTimer = 0f;
        if (anim != null)
        {
            anim.SetBool("lookUp", false);
            anim.SetBool("lookDown", false);
        }
    }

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

    [Header("Gale Step & Umbral Veil")]
    /// <summary>Active horizontal Gale Step duration in seconds.</summary>
    [FormerlySerializedAs("dashDuration")]
    public float galeStepDuration = 0.25f;

    /// <summary>Horizontal velocity during Gale Step / Umbral Veil (20 u/s export_alt DASH_SPEED).</summary>
    [FormerlySerializedAs("dashSpeed")]
    public float galeStepSpeed = 20f;

    /// <summary>Minimum cooldown between Gale Steps in seconds.</summary>
    [FormerlySerializedAs("dashCooldown")]
    public float galeStepCooldown = 0.6f;

    /// <summary>Independent recharge cooldown in seconds for Umbral Veil (1.5s export_alt parity).</summary>
    public float umbralVeilCooldown = 1.5f;

    /// <summary>Gets or sets timestamp of the last Gale Step start.</summary>
    public float lastGaleStepTime { get; set; } = -10f;

    /// <summary>Gets or sets remaining Umbral Veil cooldown timer in seconds.</summary>
    public float umbralVeilTimer { get; set; }

    /// <summary>Gets or sets whether air Gale Step is currently available.</summary>
    public bool canAirGaleStep { get; set; } = true;

    /// <summary>Gets the latest 2D directional movement input vector.</summary>
    public Vector2 moveInput { get; private set; }

    /// <summary>
    /// Launch velocity applied when Briar-leaping away from a wall.
    /// </summary>
    [Header("Briar Grip Details")]
    [FormerlySerializedAs("wallJumpForce")]
    public Vector2 briarLeapForce = new Vector2(10f, 14f);

    /// <summary>Horizontal steering lockout duration right after a Briar Leap.</summary>
    [FormerlySerializedAs("wallJumpPushOffDuration")]
    public float briarLeapPushOffDuration = 0.16f;

    /// <summary>Maximum downward speed during normal Briar Cling (8.0 matches export_alt WALLSLIDE_SPEED).</summary>
    [FormerlySerializedAs("wallSlideSpeed")]
    public float briarClingSpeed = 8f;

    /// <summary>Maximum downward speed when holding down during Briar Cling.</summary>
    [FormerlySerializedAs("wallSlideFastSpeed")]
    public float briarClingFastSpeed = 12f;

    /// <summary>Delay in seconds holding away from wall before detaching (3 steps @ 50Hz = 0.06s export_alt WALL_STICKY_STEPS).</summary>
    public float wallStickyDuration = 0.06f;

    /// <summary>Initial horizontal kick-off speed away from wall (16.0 matches export_alt WJ_KICKOFF_SPEED).</summary>
    public float wallJumpKickoffSpeed = 16f;

    /// <summary>Total horizontal wall-jump deceleration lock duration (10 steps @ 50Hz = 0.20s export_alt WJLOCK_STEPS_LONG).</summary>
    public float wallJumpLockDuration = 0.20f;

    /// <summary>Minimum wall-jump lock duration before pressing back unlocks steering early (5 steps @ 50Hz = 0.10s export_alt WJLOCK_STEPS_SHORT).</summary>
    public float wallJumpShortLockDuration = 0.10f;

    /// <summary>
    /// Initial vertical upward velocity for Seraph Wings double jump.
    /// </summary>
    [Header("Seraph Wings Details")]
    [FormerlySerializedAs("doubleJumpForce")]
    public float seraphJumpForce = 21f;

    /// <summary>Initial wing-flap startup delay in seconds before double-jump thrust fires (3 steps @ 50Hz = 0.06s).</summary>
    public float seraphJumpStartupDuration = 0.06f;

    /// <summary>Upward velocity held during Seraph Wings thrust (16.65 * 1.1 = 18.315 export_alt DoubleJump).</summary>
    public float seraphJumpHoldSpeed = 18.315f;

    /// <summary>Duration of upward Seraph Wings thrust hold in seconds (6 steps @ 50Hz = 0.12s).</summary>
    public float seraphJumpHoldDuration = 0.12f;

    /// <summary>Gets or sets whether mid-air Seraph Wings double jump is currently available.</summary>
    public bool canSeraphJump { get; set; } = true;

    /// <summary>
    /// Horizontal speed during launched Astral Surge.
    /// </summary>
    [Header("Astral Surge Details")]
    [FormerlySerializedAs("superDashSpeed")]
    public float astralSurgeSpeed = 30f;

    /// <summary>Required hold duration in seconds to complete Astral Surge charge.</summary>
    [FormerlySerializedAs("superDashChargeTime")]
    public float astralSurgeChargeTime = 0.8f;

    /// <summary>Contact damage dealt to enemies struck during Astral Surge burst and flight.</summary>
    [FormerlySerializedAs("superDashDamage")]
    public float astralSurgeDamage = 10f;

    /// <summary>Overlap hitbox size for Astral Surge contact damage.</summary>
    [FormerlySerializedAs("superDashHitboxSize")]
    public Vector2 astralSurgeHitboxSize = new Vector2(2.1f, 2.0f);

    /// <summary>Overlap hitbox offset relative to player center (X flipped by launch direction).</summary>
    [FormerlySerializedAs("superDashHitboxOffset")]
    public Vector2 astralSurgeHitboxOffset = new Vector2(0.45f, -0.27f);

    /// <summary>Enemy layer mask damaged during Astral Surge flight.</summary>
    [FormerlySerializedAs("superDashWhatIsEnemy")]
    public LayerMask astralSurgeWhatIsEnemy;

    /// <summary>Initial lock duration in seconds before Astral Surge can be air-braked.</summary>
    [FormerlySerializedAs("superDashCancelableDelay")]
    public float astralSurgeCancelableDelay = 0.2f;

    /// <summary>Per-50Hz-step exponential horizontal velocity multiplier during Astral Surge air brake.</summary>
    [FormerlySerializedAs("superDashAirBrakeDeceleration")]
    public float astralSurgeBrakeDeceleration = 0.9f;

    /// <summary>Maximum fallback duration in seconds for Astral Surge air brake recovery.</summary>
    [FormerlySerializedAs("superDashAirBrakeMaxDuration")]
    public float astralSurgeBrakeMaxDuration = 0.54f;

    /// <summary>Camera trauma published when air-braking out of Astral Surge.</summary>
    [FormerlySerializedAs("superDashAirBrakeCameraTrauma")]
    public float astralSurgeBrakeCameraTrauma = 0.25f;

    /// <summary>
    /// Base Lumen Mend channel duration in seconds (7 frames @ 8 FPS = 0.875s).
    /// </summary>
    [Header("Lumen Mend Details")]
    [FormerlySerializedAs("focusChargeTime")]
    public float lumenMendChargeTime = 7f / 8f;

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
    private readonly RaycastHit2D[] playerGroundCastBuffer = new RaycastHit2D[1];
    private bool persistOnDetach;
    private bool isFallRumbleActive;
    private float pogoBounceTimer;
    private float pogoBounceSpeed;
    private int horizontalRecoilDir;
    private float horizontalRecoilSpeed;
    private int horizontalRecoilStepsRemaining;

    public int PendingHurtRecoilDir { get; private set; } = 1;
    public float PendingHurtFreezeDuration { get; private set; } = 0.25f;
    public Vector2 PendingHurtRecoilVelocity { get; private set; } = new Vector2(11.5f, 4.5f);
    public float PendingHurtRecoilDuration { get; private set; } = 0.16f;
    public bool IsPogoBouncing => pogoBounceTimer > 0f;
    public bool IsHorizontalRecoiling => horizontalRecoilDir != 0 && horizontalRecoilStepsRemaining > 0;

    /// <summary>Starts sustained <c>export_alt</c> horizontal melee/tink recoil for <paramref name="steps"/> fixed steps.</summary>
    public void BeginHorizontalRecoil(int awayDir, float speed, int steps = 8)
    {
        if (IsHorizontalRecoiling || IsHurt || IsDead || IsInSceneTransition) return;

        if (IsGaleStepping && stateMachine != null)
        {
            stateMachine.ChangeState(groundDetected ? (EntityState)idleState : fallState);
        }

        horizontalRecoilDir = awayDir >= 0 ? 1 : -1;
        horizontalRecoilSpeed = Mathf.Abs(speed);
        horizontalRecoilStepsRemaining = Mathf.Max(1, steps);

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(horizontalRecoilDir * horizontalRecoilSpeed, rb.linearVelocity.y);
        }
    }

    /// <summary>Cancels any active horizontal melee/tink recoil immediately.</summary>
    public void CancelHorizontalRecoil()
    {
        horizontalRecoilDir = 0;
        horizontalRecoilSpeed = 0f;
        horizontalRecoilStepsRemaining = 0;
    }

    /// <summary>Stores parameters for the 2-phase <c>export_alt</c> hurt freeze and recoil sequence.</summary>
    public void PrepareHurtRecoil(int awayDir, float freezeDuration, Vector2 recoilVelocity, float recoilDuration)
    {
        PendingHurtRecoilDir = awayDir >= 0 ? 1 : -1;
        PendingHurtFreezeDuration = freezeDuration;
        PendingHurtRecoilVelocity = recoilVelocity;
        PendingHurtRecoilDuration = recoilDuration;
    }

    /// <summary>Starts a sustained <c>export_alt</c> pogo bounce holding upward velocity for <paramref name="duration"/> seconds.</summary>
    public void BeginPogoBounce(float speed, float duration)
    {
        canAirGaleStep = true;
        canSeraphJump = true;
        ResetFallTimer();
        pogoBounceSpeed = speed;
        pogoBounceTimer = Mathf.Max(0f, duration);
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, speed);
        }
    }

    /// <summary>Cancels any active sustained pogo bounce timer.</summary>
    public void CancelPogoBounce()
    {
        pogoBounceTimer = 0f;
    }

    /// <summary>
    /// Schedules <c>export_alt</c> <c>NailParryRecover()</c> on the next frame
    /// (<c>Pause Frame (NextFrameEvent) -> NailParryRecover</c>), resetting slash cooldown
    /// and cleanly exiting <see cref="bladeSlashState"/> for immediate chain-parrying.
    /// </summary>
    public void ScheduleNailParryRecover()
    {
        if (!gameObject.activeInHierarchy)
        {
            ExecuteNailParryRecover();
            return;
        }

        if (parryRecoverCo != null) StopCoroutine(parryRecoverCo);
        parryRecoverCo = StartCoroutine(NailParryRecoverNextFrameCo());
    }

    private Coroutine parryRecoverCo;

    private System.Collections.IEnumerator NailParryRecoverNextFrameCo()
    {
        yield return null;
        parryRecoverCo = null;
        ExecuteNailParryRecover();
    }

    private void ExecuteNailParryRecover()
    {
        bladeSlash?.ResetSlashCooldownForParry();

        if (stateMachine != null && stateMachine.currentState == bladeSlashState)
        {
            if (groundDetected || IsRidingLift)
            {
                stateMachine.ChangeState(moveInput.x != 0 ? (EntityState)runState : idleState);
            }
            else
            {
                stateMachine.ChangeState(fallState);
            }
        }
    }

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
        lumen = GetComponent<Player_Lumen>();
        abilities = GetComponent<Player_Abilities>();
        playerVfx = GetComponent<Player_VFX>();
        entityVfx = GetComponent<Entity_VFX>();
        playerAudio = GetComponent<Player_Audio>();
        spells = GetComponent<Player_Spells>();
        bladeSlash = GetComponent<Player_BladeSlashController>();
        bladeArts = GetComponent<Player_BladeArts>();
        mainCollider = GetComponent<Collider2D>();
        defaultGravityScale = rb.gravityScale;
        persistOnDetach = gameObject.scene.name == "DontDestroyOnLoad" ||
                          string.Equals(gameObject.scene.name, SceneNames.PersistentCore, System.StringComparison.OrdinalIgnoreCase);

        InitializeStates();
    }

    private void InitializeStates()
    {
        idleState = new Player_IdleState(this, stateMachine, "idle");
        runState = new Player_RunState(this, stateMachine, "run");
        jumpState = new Player_JumpState(this, stateMachine, "isMidAir");
        fallState = new Player_FallState(this, stateMachine, "isMidAir");
        briarClingState = new Player_BriarClingState(this, stateMachine, "briarCling");
        briarLeapState = new Player_BriarLeapState(this, stateMachine, "briarLeap");
        galeStepState = new Player_GaleStepState(this, stateMachine, "galeStep");
        bladeSlashState = new Player_BladeSlashState(this, stateMachine, "bladeSlash");
        briarWallSlashState = new Player_BriarWallSlashState(this, stateMachine, "briarWallSlash");
        sunderSlashState = new Player_SunderSlashState(this, stateMachine, "sunderSlash");
        galeRendState = new Player_GaleRendState(this, stateMachine, "galeRend");
        tempestWhirlState = new Player_TempestWhirlState(this, stateMachine, string.Empty);
        deadState = new Player_DeadState(this, stateMachine, "dead");
        galeStepToIdleState = new Player_GaleStepToIdleState(this, stateMachine, "galeStepToIdle");
        landState = new Player_LandState(this, stateMachine, "land");
        hardLandState = new Player_HardLandState(this, stateMachine, "hardLand");
        astralSurgeChargeState = new Player_AstralSurgeChargeState(this, stateMachine, "astralSurgeCharge");
        astralSurgeChargeCancelState = new Player_AstralSurgeChargeCancelState(this, stateMachine, "astralSurgeChargeCancel");
        astralSurgeState = new Player_AstralSurgeState(this, stateMachine, "astralSurge");
        astralSurgeBrakeState = new Player_AstralSurgeBrakeState(this, stateMachine, "astralSurgeBrake");
        astralSurgeImpactState = new Player_AstralSurgeImpactState(this, stateMachine, "astralSurgeImpact");
        seraphJumpState = new Player_SeraphJumpState(this, stateMachine, "seraphJump");
        lumenMendChargeState = new Player_LumenMendChargeState(this, stateMachine, "lumenMend");
        lumenMendGetState = new Player_LumenMendGetState(this, stateMachine, "lumenMendGet");
        lumenMendGetOnceState = new Player_LumenMendGetOnceState(this, stateMachine, "lumenMendGetOnce");
        lumenMendEndState = new Player_LumenMendEndState(this, stateMachine, "lumenMendEnd");
        lumenBoltState = new Player_LumenBoltState(this, stateMachine, "lumenBolt");
        astralWailState = new Player_AstralWailState(this, stateMachine, "astralWail");
        starfallAnticState = new Player_StarfallAnticState(this, stateMachine, "starfallAntic");
        starfallPlungeState = new Player_StarfallPlungeState(this, stateMachine, "starfallPlunge");
        starfallLandState = new Player_StarfallLandState(this, stateMachine, "starfallLand");
        spikeHitState = new Player_SpikeHitState(this, stateMachine, "spikeDeath");
        hurtState = new Player_HurtState(this, stateMachine, "hurt");
        hazardRespawnState = new Player_HazardRespawnState(this, stateMachine, "hazardRespawn");
        wakeUpGroundState = new Player_WakeUpGroundState(this, stateMachine, "wakeUpGround");
        sceneTransitionState = new Player_SceneTransitionState(this, stateMachine, string.Empty);
        restBenchState = new Player_RestBenchState(this, stateMachine, string.Empty);
        roarLockState = new Player_RoarLockState(this, stateMachine, "idle");
        abilityAcquireState = new Player_AbilityAcquireState(this, stateMachine, string.Empty);
    }

    /// <summary>
    /// Updates coyote time, jump buffer, Umbral Veil cooldown, and attack buffer timers before running active state update.
    /// </summary>
    protected override void Update()
    {
        if (umbralVeilTimer > 0f)
        {
            umbralVeilTimer = Mathf.Max(0f, umbralVeilTimer - Time.deltaTime);
        }

        if (groundDetected || IsRidingLift)
            coyoteTimer = coyoteTime;
        else
            coyoteTimer -= Time.deltaTime;

        if (!IsInputIgnored && !IsHurt && input.Player.Jump.WasPressedThisFrame())
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer -= Time.deltaTime;

        if (!IsInputIgnored && !IsHurt && input.Player.Dash.WasPressedThisFrame())
            dashBufferTimer = dashBufferTime;
        else
            dashBufferTimer -= Time.deltaTime;

        if (!IsInputIgnored && input.Player.Attack.WasPressedThisFrame() && CanBufferAttackInCurrentState())
            bladeSlash?.QueueAttackBuffer();
        else
            bladeSlash?.TickAttackBuffer(Time.deltaTime);

        if (bladeArts != null && input != null && input.Player.enabled)
        {
            bladeArts.TickCharge(Time.deltaTime, input.Player.Attack.IsPressed(), IsGaleStepping);
        }

        UpdateFallTimer();
        UpdateFallEffects();

        base.Update();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();

        if (horizontalRecoilDir != 0)
        {
            if (IsGaleStepping || IsBriarClinging || IsHurt || IsInSceneTransition || IsDead || IsAstralSurging)
            {
                CancelHorizontalRecoil();
            }
            else if (horizontalRecoilStepsRemaining > 0)
            {
                horizontalRecoilStepsRemaining--;
                if (rb != null)
                {
                    float targetVx = horizontalRecoilDir * horizontalRecoilSpeed;
                    float currentVx = rb.linearVelocity.x;
                    float nextVx = horizontalRecoilDir < 0
                        ? (currentVx > targetVx ? targetVx : currentVx - horizontalRecoilSpeed)
                        : (currentVx < targetVx ? targetVx : currentVx + horizontalRecoilSpeed);
                    rb.linearVelocity = new Vector2(nextVx, rb.linearVelocity.y);
                }

                if (horizontalRecoilStepsRemaining <= 0)
                {
                    CancelHorizontalRecoil();
                }
            }
        }

        if (pogoBounceTimer > 0f)
        {
            if ((groundDetected && rb != null && rb.linearVelocity.y <= 0.1f) || IsGaleStepping || IsBriarClinging || IsHurt || IsInSceneTransition || IsDead)
            {
                pogoBounceTimer = 0f;
            }
            else
            {
                pogoBounceTimer -= Time.fixedDeltaTime;
                if (rb != null)
                {
                    if (pogoBounceTimer <= 0f)
                    {
                        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
                    }
                    else
                    {
                        rb.linearVelocity = new Vector2(rb.linearVelocity.x, pogoBounceSpeed);
                    }
                }
            }
        }
    }

    private void UpdateFallTimer()
    {
        if (stateMachine.currentState == briarClingState || IsRidingLift)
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
        return current != briarClingState
            && current != galeStepState
            && current != starfallPlungeState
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
            && current != hurtState
            && current != hazardRespawnState
            && current != hardLandState
            && current != roarLockState
            && current != abilityAcquireState
            && current != sunderSlashState
            && current != galeRendState
            && current != tempestWhirlState;
    }

    /// <summary>Returns <c>true</c> when the blade attack cooldown has elapsed.</summary>
    public bool CanSlash() => bladeSlash != null ? bladeSlash.CanSlash() : Time.time >= lastAttackTime + attackCooldown;

    /// <summary>Consumes a queued attack buffer (or immediate press fallback) when blade cooldown has elapsed.</summary>
    public bool TryConsumeBufferedSlash()
    {
        if (bladeSlash != null)
        {
            return bladeSlash.TryConsumeBufferedAttack();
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
        if (!forced && (IsRidingLift || fallTimer < bigFallTime)) return false;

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

    public void SetNearInteractable(bool isNear, IWorldInteractable interactable)
    {
        if (isNear)
        {
            if (CurrentInteractable == null || (interactable != null && interactable.InteractionPriority >= CurrentInteractable.InteractionPriority))
            {
                CurrentInteractable = interactable;
            }
        }
        else if (CurrentInteractable == interactable)
        {
            CurrentInteractable = null;
        }
    }

    /// <summary>
    /// Starts the modded ability-acquire animation, orb burst, unlock, and popup sequence.
    /// </summary>
    public bool BeginAbilityAcquire(
        AbilityId abilityId,
        AbilityDisplayData displayData,
        Vector3 pickupOrigin,
        System.Action onUnlocked = null,
        bool skipPopupForTest = false,
        float playbackSpeedMultiplier = 1f)
    {
        if (abilityAcquireState == null || stateMachine == null || IsDead || IsInSceneTransition) return false;
        if (abilityId == AbilityId.None) return false;

        abilityAcquireState.Configure(abilityId, displayData, pickupOrigin, onUnlocked, skipPopupForTest, playbackSpeedMultiplier);
        stateMachine.canChangeState = true;
        stateMachine.ChangeState(abilityAcquireState);
        return true;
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
    /// Clears buffered jump/dash/attack inputs and re-reads current directional movement
    /// so post-popup or post-cutscene transitions never suffer stuck or leaked keys.
    /// </summary>
    public void ResyncMovementInputAndClearBuffers()
    {
        jumpBufferTimer = 0f;
        dashBufferTimer = 0f;
        bladeSlash?.TickAttackBuffer(10f);
        bladeArts?.CancelCharge();
        moveInput = (input != null && input.Player.enabled)
            ? input.Player.Movement.ReadValue<Vector2>()
            : Vector2.zero;
    }

    /// <summary>
    /// Transitions the player into <see cref="sceneTransitionState"/> when leaving a room through a gate.
    /// </summary>
    public void LeaveScene(GatePosition leaveDirection)
    {
        DetachFromPlatform();
        if (stateMachine == null || sceneTransitionState == null) return;

        EntityState previousState = stateMachine.currentState;
        ExitedAstralSurging = previousState == astralSurgeState;
        ExitedStarfall = previousState == starfallPlungeState;
        ExitedAstralSurgeRelativeY = (ExitedAstralSurging && TransitionPoint.LastEntered != null)
            ? transform.position.y - TransitionPoint.LastEntered.transform.position.y
            : 0f;

        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        ResetLook();
        CancelHorizontalRecoil();
        SetInputIgnored(true);
        playerAudio?.SetFallingLoop(false);
        ClearFallRumble();

        stateMachine.canChangeState = true;
        stateMachine.ChangeState(sceneTransitionState);
        sceneTransitionState.ConfigureExit(leaveDirection, previousState);
    }

    /// <summary>
    /// Enters <see cref="astralSurgeState"/> seamlessly from a scene transition without flipping or re-playing burst VFX.
    /// </summary>
    public void EnterCarryoverAstralSurge()
    {
        if (stateMachine == null || astralSurgeState == null) return;

        astralSurgeState.ResumeFromSceneTransition = true;
        stateMachine.canChangeState = true;
        stateMachine.ChangeState(astralSurgeState);
        anim?.Play("playerAstralSurge", 0, 0f);
    }

    /// <summary>
    /// Enters <see cref="starfallPlungeState"/> seamlessly from a scene transition without re-playing cast SFX.
    /// </summary>
    public void EnterCarryoverStarfall()
    {
        if (stateMachine == null || starfallPlungeState == null) return;

        starfallPlungeState.ResumeFromSceneTransition = true;
        stateMachine.canChangeState = true;
        stateMachine.ChangeState(starfallPlungeState);
        string clipName = (spells != null && spells.ActiveSpellTier == Player_Abilities.SpellTier.Upgraded)
            ? "playerCataclysmPlunge"
            : "playerStarfallPlunge";
        anim?.Play(clipName, 0, 0f);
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

        canAirGaleStep = true;
        canSeraphJump = true;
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

    public void EnterSunderSlash()
    {
        if (stateMachine == null || sunderSlashState == null) return;
        bladeSlash?.ClearAttackBuffer();
        stateMachine.ChangeState(sunderSlashState);
    }

    public void EnterGaleRend()
    {
        if (stateMachine == null || galeRendState == null) return;
        bladeSlash?.ClearAttackBuffer();
        stateMachine.ChangeState(galeRendState);
    }

    public void EnterTempestWhirl()
    {
        if (stateMachine == null || tempestWhirlState == null) return;
        bladeSlash?.ClearAttackBuffer();
        stateMachine.ChangeState(tempestWhirlState);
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
        DetachFromPlatform();
        IsEnteringFromTransition = false;
        SetInputIgnored(false);
        ExitedAstralSurging = false;
        ExitedAstralSurgeRelativeY = 0f;
        ExitedStarfall = false;
        ForceHardLandOnEntry = false;
        NearBench = false;
        CurrentBench = null;
        CurrentDoor = null;
        CurrentInteractable = null;

        umbralVeilTimer = 0f;
        galeStepState?.RestoreCollisionSafety();
        playerVfx?.StopUmbralVeilRechargeVfx();
        playerVfx?.SetUmbralVeilParticles(false);
        bladeArts?.CancelCharge();
        playerAudio?.StopAllLoops();
        ClearFallRumble();
        ResetLook();
        CancelHorizontalRecoil();
        ResetKnockback();
        ResetFallTimer();
        ClearBufferedInputs();

        health?.ResetToFullForNewSession();
        lumen?.ClearLumen();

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
        DetachFromPlatform();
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
        DetachFromPlatform();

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
        lumen?.ClearLumen();
        umbralVeilTimer = 0f;
        galeStepState?.RestoreCollisionSafety();
        playerVfx?.StopUmbralVeilRechargeVfx();
        playerVfx?.SetUmbralVeilParticles(false);
        ResetLook();
        CancelHorizontalRecoil();
        ResetKnockback();
        playerAudio?.StopAllLoops();

        if (rb != null)
        {
            rb.simulated = true;
            rb.gravityScale = defaultGravityScale;
            rb.linearVelocity = Vector2.zero;
        }

        canAirGaleStep = true;
        canSeraphJump = true;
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
        ResetLook();

        wakeUpGroundState?.CleanupOnDisable();
        galeStepState?.RestoreCollisionSafety();
        playerVfx?.StopUmbralVeilRechargeVfx();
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

        ResetLook();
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

        ResetLook();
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
