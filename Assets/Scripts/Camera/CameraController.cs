using UnityEngine;
using UnityEngine.SceneManagement;
using Lumenfall.Core;

/// <summary>
/// Hollow Knight-style 2-layer camera follow coordinator combining <see cref="CameraTarget"/>
/// (look-ahead, dash lead, smooth zone damping, fall catcher), <see cref="CameraAreaResolver"/>
/// (priority lock stack), <see cref="CameraScoutingModule"/>, and <see cref="CameraShake"/>.
/// </summary>
[RequireComponent(typeof(Camera), typeof(CameraAreaResolver), typeof(CameraShake))]
public class CameraController : Singleton<CameraController>
{
    [Header("1. Tracking Target & Offset")]
    [Tooltip("Target transform that the camera follows.")]
    [SerializeField] private Transform target;

    [Tooltip("World-space offset applied to the target focus point.")]
    [SerializeField] private Vector2 targetOffset = Vector2.zero;

    [Header("2. Smooth Follow (export_alt Parity)")]
    [Tooltip("SmoothDamp time for camera movement toward CameraTarget.")]
    [SerializeField] private float dampTime = 0.15f;

    private const float StartLockedDuration = 0.5f;

    [Header("3. Camera Target Tracker")]
    [SerializeField] private CameraTarget cameraTarget = new CameraTarget();

    [Header("4. Look Up & Look Down Scouting")]
    [SerializeField] private CameraScoutingModule scouting = new CameraScoutingModule();

    [Header("5. Anti-Jitter")]
    [Tooltip("Automatically sets Rigidbody2D interpolation to Interpolate on target to eliminate physics jitter.")]
    [SerializeField] private bool autoEnableRigidbodyInterpolation = true;

    [Header("6. Camera Distance")]
    [Tooltip("Z-axis world position of the camera relative to target.")]
    [SerializeField] private float cameraDistanceZ = -11.8f;

    [Tooltip("SmoothDamp time when transitioning camera Z distance for zoom overrides.")]
    [SerializeField] private float zoomDampTime = 0.35f;

    private Camera cam;
    private CameraAreaResolver areaResolver;
    private CameraShake cameraShake;
    private Rigidbody2D targetRb;
    private Player player;

    private Vector2 logicalPosition;
    private Vector2 velocity;
    private float currentCameraDistanceZ;
    private float zoomVelocityZ;
    private bool hasLogicalPosition;
    private bool isFrozen;
    private float startLockedTimer;

    /// <summary>Gets the attached <see cref="Camera"/> component.</summary>
    public Camera Cam => cam != null ? cam : (cam = GetComponent<Camera>());

    /// <summary>Gets the Hollow Knight-style <see cref="CameraTarget"/> tracker.</summary>
    public CameraTarget TargetTracker => cameraTarget;

    /// <summary>Gets the attached <see cref="CameraAreaResolver"/>.</summary>
    public CameraAreaResolver AreaResolver => areaResolver != null ? areaResolver : (areaResolver = GetComponent<CameraAreaResolver>());

    /// <summary>Gets the current unclamped-of-shake logical XY camera position.</summary>
    public Vector2 LogicalPosition => logicalPosition;

    /// <summary>Gets the configured world Z distance for the camera.</summary>
    public float CameraDistanceZ => cameraDistanceZ;

    /// <summary>Gets the current smoothed world Z distance of the camera.</summary>
    public float ActiveCameraDistanceZ => hasLogicalPosition ? currentCameraDistanceZ : cameraDistanceZ;

    protected override void Awake()
    {
        base.Awake();
        if (instance != this) return;

        currentCameraDistanceZ = cameraDistanceZ;
        EnsureComponents();
        EnsureTargetReferences();
    }

    private void OnEnable()
    {
        EventBus.Subscribe<CameraSnapRequestedEvent>(OnSnapRequested);
        EventBus.Subscribe<CameraAreaChangedEvent>(OnAreaChanged);
        EventBus.Subscribe<CameraForceAreaEvent>(OnForceArea);
        EventBus.Subscribe<CameraInitializeSceneAreasEvent>(OnInitializeSceneAreas);
        EventBus.Subscribe<PlayerDeathEvent>(OnPlayerDeath);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<CameraSnapRequestedEvent>(OnSnapRequested);
        EventBus.Unsubscribe<CameraAreaChangedEvent>(OnAreaChanged);
        EventBus.Unsubscribe<CameraForceAreaEvent>(OnForceArea);
        EventBus.Unsubscribe<CameraInitializeSceneAreasEvent>(OnInitializeSceneAreas);
        EventBus.Unsubscribe<PlayerDeathEvent>(OnPlayerDeath);
    }

    private void OnPlayerDeath(PlayerDeathEvent _) => FreezeInPlace(freezeTargetAlso: true);

    private void OnSnapRequested(CameraSnapRequestedEvent _) => SnapToTarget();

    private void OnAreaChanged(CameraAreaChangedEvent evt)
    {
        if (evt.IsRegistered) RegisterArea(evt.Area);
        else UnregisterArea(evt.Area);
    }

    private void OnForceArea(CameraForceAreaEvent evt) => ForceSetArea(evt.Area);

    private void OnInitializeSceneAreas(CameraInitializeSceneAreasEvent evt)
    {
        InitializeAreasForScene(evt.TargetScene, evt.WorldPosition);
    }

    private void Start()
    {
        EnsureComponents();
        EnsureTargetReferences();
        if (target == null) return;

        if (autoEnableRigidbodyInterpolation && targetRb != null && targetRb.interpolation == RigidbodyInterpolation2D.None)
        {
            targetRb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        areaResolver.InitializeAreasForTarget(target);
        SnapToTarget();
    }

    /// <summary>
    /// Resolves target <see cref="Transform"/>, <see cref="Rigidbody2D"/>, and <see cref="Player"/> references if unassigned.
    /// </summary>
    public void EnsureTargetReferences()
    {
        if (target == null)
        {
            Player p = FindAnyObjectByType<Player>(FindObjectsInactive.Include);
            if (p != null) target = p.transform;
        }

        if (target != null)
        {
            if (targetRb == null) targetRb = target.GetComponentInParent<Rigidbody2D>(true);
            if (player == null) player = target.GetComponentInParent<Player>(true);
        }
    }

    /// <summary>
    /// Registers an overlapping <see cref="CameraLockArea"/> and smoothly transitions <see cref="cameraTarget"/> if promoted.
    /// </summary>
    public void RegisterArea(CameraLockArea area)
    {
        EnsureComponents();
        if (!areaResolver.LockToArea(area)) return;

        bool instant = startLockedTimer > 0f;
        if (instant)
        {
            currentCameraDistanceZ = ResolveTargetCameraDistanceZ();
            zoomVelocityZ = 0f;
        }

        if (areaResolver.TryGetLockBounds(areaResolver.CurrentArea, cam, target, currentCameraDistanceZ, out float xMin, out float xMax, out float yMin, out float yMax))
        {
            cameraTarget.EnterLockZone(xMin, xMax, yMin, yMax, GetHeroAimPos(), instant);
            if (instant)
            {
                Vector2 clamped = new Vector2(
                    Mathf.Clamp(cameraTarget.Position.x + cameraTarget.XOffset, xMin, xMax),
                    Mathf.Clamp(cameraTarget.Position.y, yMin, yMax));
                logicalPosition = clamped;
                hasLogicalPosition = true;
                velocity = Vector2.zero;
                transform.position = new Vector3(clamped.x, clamped.y, currentCameraDistanceZ);
            }
        }
    }

    /// <summary>
    /// Unregisters a <see cref="CameraLockArea"/> and smoothly restores any underlying zone or free-follow mode.
    /// </summary>
    public void UnregisterArea(CameraLockArea area)
    {
        EnsureComponents();
        if (!areaResolver.ReleaseLock(area, out CameraLockArea nextArea)) return;

        Vector2 heroAimPos = GetHeroAimPos();
        if (nextArea != null && areaResolver.TryGetLockBounds(nextArea, cam, target, currentCameraDistanceZ, out float xMin, out float xMax, out float yMin, out float yMax))
        {
            cameraTarget.EnterLockZone(xMin, xMax, yMin, yMax, heroAimPos, instant: false);
            return;
        }

        bool isDeadOrTransitioning = player != null && (player.IsInSceneTransition || player.IsDead);
        cameraTarget.ExitLockZone(heroAimPos, isDeadOrTransitioning);
    }

    /// <summary>
    /// Replaces active lock areas with <paramref name="newArea"/> and snaps the camera immediately to target (room entry/respawn).
    /// </summary>
    public void ForceSetArea(CameraLockArea newArea)
    {
        EnsureComponents();
        areaResolver.ForceSetArea(newArea);
        SnapToTarget();
    }

    /// <summary>
    /// Initializes all overlapping <see cref="CameraLockArea"/> zones in <paramref name="scene"/>
    /// at <paramref name="position"/> in priority order and optionally snaps the camera to target.
    /// </summary>
    public void InitializeAreasForScene(Scene scene, Vector2 position, bool snap = true)
    {
        EnsureComponents();
        areaResolver.InitializeAreasForPosition(scene, position);
        startLockedTimer = StartLockedDuration;
        if (snap)
        {
            SnapToTarget();
        }
    }

    /// <summary>
    /// Freezes camera tracking in place during scene fade-out so it does not follow the player past room edges.
    /// </summary>
    public void FreezeInPlace(bool freezeTargetAlso = false)
    {
        isFrozen = true;
        if (freezeTargetAlso)
        {
            cameraTarget.FreezeInPlace();
        }
    }

    /// <summary>
    /// Resumes camera tracking after a freeze.
    /// </summary>
    public void Unfreeze()
    {
        isFrozen = false;
    }

    /// <summary>
    /// Clears the post-load instant-lock timer so subsequent trigger overlaps blend smoothly once fade-in starts.
    /// </summary>
    public void ClearStartLockTimer()
    {
        startLockedTimer = 0f;
    }

    /// <summary>
    /// Clears tracked lock areas when unloading the previous room scene.
    /// </summary>
    public void ClearAreasOnUnload()
    {
        areaResolver?.ClearAllAreas();
    }

    /// <summary>
    /// Unfreezes the camera and snaps to the player inside the new room bounds before fading in.
    /// </summary>
    public void PositionToHero(bool forceDirect)
    {
        SnapInternal(forceDirect);
    }

    /// <summary>
    /// Cancels active room transitions and scouting offsets, snapping immediately to the clamped target position.
    /// </summary>
    public void SnapToTarget()
    {
        SnapInternal(forceDirect: true);
    }

    private void SnapInternal(bool forceDirect)
    {
        isFrozen = false;
        EnsureComponents();
        EnsureTargetReferences();
        if (target == null) return;

        scouting.Reset();
        velocity = Vector2.zero;
        currentCameraDistanceZ = ResolveTargetCameraDistanceZ();
        zoomVelocityZ = 0f;

        Vector2 heroAimPos = GetHeroAimPos();
        bool facingRight = player == null || player.facingDir >= 0;
        bool hasLock = areaResolver.TryGetLockBounds(
            areaResolver.CurrentArea,
            cam,
            target,
            currentCameraDistanceZ,
            out float xMin,
            out float xMax,
            out float yMin,
            out float yMax);

        cameraTarget.PositionToStart(heroAimPos, facingRight, forceDirect, hasLock, xMin, xMax, yMin, yMax);

        Vector2 initialPos = new Vector2(cameraTarget.Position.x + cameraTarget.XOffset, cameraTarget.Position.y);
        if (hasLock)
        {
            initialPos = new Vector2(Mathf.Clamp(initialPos.x, xMin, xMax), Mathf.Clamp(initialPos.y, yMin, yMax));
        }

        logicalPosition = initialPos;
        hasLogicalPosition = true;
        transform.position = new Vector3(initialPos.x, initialPos.y, currentCameraDistanceZ);
        transform.localRotation = Quaternion.identity;
    }

    private void LateUpdate()
    {
        if (isFrozen) return;

        EnsureComponents();
        EnsureTargetReferences();
        if (target == null) return;

        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f)
        {
            ApplyTransformAndShake(hasLogicalPosition ? logicalPosition : (Vector2)transform.position, 0f);
            return;
        }

        if (startLockedTimer > 0f)
        {
            startLockedTimer = Mathf.Max(0f, startLockedTimer - deltaTime);
        }

        currentCameraDistanceZ = Mathf.SmoothDamp(
            currentCameraDistanceZ,
            ResolveTargetCameraDistanceZ(),
            ref zoomVelocityZ,
            zoomDampTime,
            Mathf.Infinity,
            deltaTime);

        bool facingRight = player == null || player.facingDir >= 0;
        bool isDashing = player != null && player.IsGaleStepping;
        bool isSuperDashing = player != null && player.IsAstralSurging;
        bool isQuaking = player != null && player.IsStarfallPlunging;
        bool isTransitioning = player != null && player.IsInSceneTransition;
        bool isWallSliding = player != null && player.IsBriarClinging;
        bool isRidingLift = player != null && player.IsRidingLift;
        bool isFalling = targetRb != null && targetRb.linearVelocity.y < -0.5f &&
            (player == null || (!player.groundDetected && !isRidingLift && !isWallSliding && !isDashing && !isSuperDashing && !isQuaking));

        Vector2 heroAimPos = GetHeroAimPos();

        bool hasLock = areaResolver.TryGetLockBounds(
            areaResolver.CurrentArea,
            cam,
            target,
            currentCameraDistanceZ,
            out float lockXMin,
            out float lockXMax,
            out float lockYMin,
            out float lockYMax);

        if (hasLock)
        {
            cameraTarget.SetLockBounds(lockXMin, lockXMax, lockYMin, lockYMax);
        }

        float camY = hasLogicalPosition ? logicalPosition.y : transform.position.y;
        float heroVelX = targetRb != null ? targetRb.linearVelocity.x : 0f;
        cameraTarget.UpdateTarget(
            heroAimPos,
            facingRight,
            isDashing,
            isSuperDashing,
            isFalling,
            isQuaking,
            isTransitioning,
            heroVelX,
            ref camY,
            deltaTime);

        Vector2 currentPos = hasLogicalPosition ? logicalPosition : (Vector2)transform.position;
        if (cameraTarget.FallStick || cameraTarget.FallCatcher > 0f)
        {
            currentPos.y = camY;
        }

        float lookOffset = scouting.Evaluate(deltaTime, player, targetRb, heroAimPos, cameraTarget.Position);
        bool isLooking = scouting.ActiveLookDirection != 0;
        Vector2 destination = new Vector2(
            cameraTarget.Position.x + cameraTarget.XOffset + cameraTarget.DashOffset,
            cameraTarget.Position.y + lookOffset);

        if (hasLock && areaResolver.CurrentArea != null)
        {
            CameraLockArea activeArea = areaResolver.CurrentArea;
            destination.x = Mathf.Clamp(destination.x, lockXMin, lockXMax);
            if (lookOffset > 0f && activeArea.PreventLookUp && destination.y > lockYMax)
            {
                destination.y = currentPos.y > lockYMax ? destination.y - lookOffset : lockYMax;
            }
            if (lookOffset < 0f && activeArea.PreventLookDown && destination.y < lockYMin)
            {
                destination.y = currentPos.y < lockYMin ? destination.y - lookOffset : lockYMin;
            }
            if (!isLooking)
            {
                destination.y = Mathf.Clamp(destination.y, lockYMin, lockYMax);
            }
        }

        bool hasSafetyBounds = areaResolver.TryGetOuterSafetyBounds(
            cam,
            target,
            currentCameraDistanceZ,
            out float safeXMin,
            out float safeXMax,
            out float safeYMin,
            out float safeYMax);

        if (hasSafetyBounds)
        {
            destination.x = Mathf.Clamp(destination.x, safeXMin, safeXMax);
            destination.y = Mathf.Clamp(destination.y, safeYMin, safeYMax);
        }

        float newX = Mathf.SmoothDamp(currentPos.x, destination.x, ref velocity.x, dampTime, Mathf.Infinity, deltaTime);
        float newY;
        if (isQuaking)
        {
            newY = destination.y;
            velocity.y = 0f;
        }
        else if ((cameraTarget.FallStick || cameraTarget.FallCatcher > 0f) && !isLooking)
        {
            newY = hasLock ? Mathf.Clamp(camY, lockYMin, lockYMax) : camY;
            velocity.y = 0f;
        }
        else
        {
            newY = Mathf.SmoothDamp(currentPos.y, destination.y, ref velocity.y, dampTime, Mathf.Infinity, deltaTime);
        }

        if (hasSafetyBounds)
        {
            newX = Mathf.Clamp(newX, safeXMin, safeXMax);
            newY = Mathf.Clamp(newY, safeYMin, safeYMax);
        }

        logicalPosition = new Vector2(newX, newY);
        hasLogicalPosition = true;
        ApplyTransformAndShake(logicalPosition, deltaTime);
    }

    private void ApplyTransformAndShake(Vector2 basePos, float deltaTime)
    {
        cameraShake.EvaluateShake(deltaTime, out Vector3 shakeOffset, out float shakeAngleZ);
        transform.position = new Vector3(basePos.x, basePos.y, currentCameraDistanceZ) + shakeOffset;
        transform.localRotation = Quaternion.Euler(0f, 0f, shakeAngleZ);
    }

    private float ResolveTargetCameraDistanceZ()
    {
        CameraLockArea active = areaResolver != null ? areaResolver.CurrentArea : null;
        if (active != null && active.OverrideCameraDistanceZ)
        {
            return active.TargetCameraDistanceZ;
        }

        return cameraDistanceZ;
    }

    private Vector2 GetHeroAimPos()
    {
        return target != null ? (Vector2)target.position + targetOffset : targetOffset;
    }

    private void EnsureComponents()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (areaResolver == null) areaResolver = GetComponent<CameraAreaResolver>();
        if (cameraShake == null) cameraShake = GetComponent<CameraShake>();
    }
}
