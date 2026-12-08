using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Core camera follow coordinator combining Cinemachine exponential damping, vertical asymmetry,
/// scouting offsets, zone clamping via <see cref="CameraAreaResolver"/>, and trauma shake via <see cref="CameraShake"/>.
/// </summary>
[RequireComponent(typeof(Camera), typeof(CameraAreaResolver), typeof(CameraShake))]
public class CameraController : Singleton<CameraController>
{
    [Header("1. Tracking Target & Offset")]
    [Tooltip("Target transform that the camera follows.")]
    [SerializeField] private Transform target;

    [Tooltip("World-space offset applied to the target focus point.")]
    [SerializeField] private Vector2 targetOffset = new Vector2(0f, 3f);

    [Header("2. Cinemachine Damping")]
    [Tooltip("Horizontal damping time using Cinemachine exponential decay.")]
    [SerializeField] private float dampingX = 1f;

    [Tooltip("Vertical damping time for normal traversal.")]
    [SerializeField] private float dampingY = 1f;

    [Header("3. Vertical Asymmetry")]
    [Tooltip("Enables distinct vertical damping and look-ahead logic for jumping and falling.")]
    [SerializeField] private bool enableVerticalAsymmetry = true;

    [Tooltip("Vertical damping time when the target is ascending (jumping).")]
    [SerializeField] private float jumpDampingY = 1.4f;

    [Tooltip("Base vertical damping time when the target begins falling.")]
    [SerializeField] private float fallDampingY = 0.25f;

    [Tooltip("Tight vertical damping time during fast free fall to stay glued to the target.")]
    [SerializeField] private float fastFallDampingY = 0.05f;

    [Tooltip("Maximum allowed vertical distance the target can drop below camera view before hard-locking.")]
    [SerializeField] private float maxFallLagDistance = 2.5f;

    [Tooltip("Downwards look-ahead distance applied during rapid descent.")]
    [SerializeField] private float fallLeadDistance = 2.5f;

    [Tooltip("Speed at which the fall lead offset smoothly glides back to zero upon landing.")]
    [SerializeField] private float fallLeadReturnSpeed = 6f;

    [Tooltip("Downward vertical velocity threshold required to trigger falling camera behavior.")]
    [SerializeField] private float fallVelocityThreshold = -4f;

    [Header("4. Look Up & Look Down Scouting")]
    [SerializeField] private CameraScoutingModule scouting = new CameraScoutingModule();

    [Header("5. Anti-Jitter")]
    [Tooltip("Automatically sets Rigidbody2D interpolation to Interpolate on target to eliminate physics jitter.")]
    [SerializeField] private bool autoEnableRigidbodyInterpolation = true;

    [Header("6. Camera Distance")]
    [Tooltip("Z-axis world position of the camera relative to target.")]
    [SerializeField] private float cameraDistanceZ = -10f;

    private Camera cam;

    /// <summary>
    /// Gets the attached <see cref="Camera"/> component.
    /// </summary>
    public Camera Cam => cam != null ? cam : (cam = GetComponent<Camera>());

    private CameraAreaResolver areaResolver;
    private CameraShake cameraShake;
    private Rigidbody2D targetRb;
    private Player player;
    private float currentFallLeadOffset;
    private Vector2 logicalPosition;
    private bool hasLogicalPosition;
    private bool isFrozen;

    /// <summary>
    /// Initializes singleton registration, sibling camera components, and initial target references.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        if (instance != this) return;

        cam = GetComponent<Camera>();
        areaResolver = GetComponent<CameraAreaResolver>();
        cameraShake = GetComponent<CameraShake>();
        EnsureTargetReferences();
    }

    private void OnEnable()
    {
        EventBus.Subscribe<CameraSnapRequestedEvent>(OnSnapRequested);
        EventBus.Subscribe<CameraAreaChangedEvent>(OnAreaChanged);
        EventBus.Subscribe<CameraForceAreaEvent>(OnForceArea);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<CameraSnapRequestedEvent>(OnSnapRequested);
        EventBus.Unsubscribe<CameraAreaChangedEvent>(OnAreaChanged);
        EventBus.Unsubscribe<CameraForceAreaEvent>(OnForceArea);
    }

    private void OnSnapRequested(CameraSnapRequestedEvent _) => SnapToTarget();

    private void OnAreaChanged(CameraAreaChangedEvent evt)
    {
        if (evt.IsRegistered) RegisterArea(evt.Area);
        else UnregisterArea(evt.Area);
    }

    private void OnForceArea(CameraForceAreaEvent evt) => ForceSetArea(evt.Area);

    private void Start()
    {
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
    /// Registers an active <see cref="CameraLockArea"/> overlap candidate for zone resolution.
    /// </summary>
    /// <param name="area">Lock area overlapping the tracking target.</param>
    public void RegisterArea(CameraLockArea area) => areaResolver.RegisterArea(area, target);

    /// <summary>
    /// Unregisters a <see cref="CameraLockArea"/> overlap candidate and re-evaluates the active zone.
    /// </summary>
    /// <param name="area">Lock area no longer overlapping the tracking target.</param>
    public void UnregisterArea(CameraLockArea area) => areaResolver.UnregisterArea(area, target);

    /// <summary>
    /// Replaces active lock areas with <paramref name="newArea"/> and snaps the camera immediately to target.
    /// </summary>
    /// <param name="newArea">Explicit camera zone to enforce.</param>
    public void ForceSetArea(CameraLockArea newArea)
    {
        areaResolver.ForceSetArea(newArea);
        SnapToTarget();
    }

    /// <summary>
    /// Freezes camera tracking in place during scene fade-out so it does not follow the player past room edges.
    /// </summary>
    public void FreezeInPlace()
    {
        isFrozen = true;
    }

    /// <summary>
    /// Resumes camera tracking after a freeze.
    /// </summary>
    public void Unfreeze()
    {
        isFrozen = false;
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
    /// <param name="forceDirect"><c>true</c> for horizontal gate entry; <c>false</c> to include a slight facing offset.</param>
    public void PositionToHero(bool forceDirect)
    {
        isFrozen = false;
        EnsureTargetReferences();
        if (target == null) return;
        if (cam == null) cam = GetComponent<Camera>();

        areaResolver.CancelTransition();
        scouting.Reset();
        currentFallLeadOffset = 0f;

        Vector2 basePos = (Vector2)target.position + targetOffset;
        if (!forceDirect && player != null)
        {
            basePos.x += player.facingDir * 1f;
        }

        Vector2 clamped = areaResolver.ClampToCurrentArea(basePos, cam, target, cameraDistanceZ);
        logicalPosition = clamped;
        hasLogicalPosition = true;
        transform.position = new Vector3(clamped.x, clamped.y, cameraDistanceZ);
        transform.localRotation = Quaternion.identity;
    }

    /// <summary>
    /// Cancels active room transitions and scouting offsets, snapping immediately to the clamped target position.
    /// </summary>
    public void SnapToTarget()
    {
        isFrozen = false;
        EnsureTargetReferences();
        if (target == null) return;

        if (cam == null) cam = GetComponent<Camera>();

        areaResolver.CancelTransition();
        scouting.Reset();
        currentFallLeadOffset = 0f;

        Vector2 desiredPos = areaResolver.ClampToCurrentArea((Vector2)target.position + targetOffset, cam, target, cameraDistanceZ);
        logicalPosition = desiredPos;
        hasLogicalPosition = true;
        transform.position = new Vector3(desiredPos.x, desiredPos.y, cameraDistanceZ);
        transform.localRotation = Quaternion.identity;
    }

    private void LateUpdate()
    {
        if (isFrozen) return;

        EnsureTargetReferences();
        if (target == null) return;
        if (cam == null) cam = GetComponent<Camera>();

        float deltaTime = Time.deltaTime;
        areaResolver.RefreshOverlapIfNeeded(target);

        Vector2 desiredPos = ComputeDesiredCameraPos(deltaTime, out float activeDampingY);
        Vector2 followedPos = ResolveFollowPosition(desiredPos, activeDampingY, deltaTime);
        ApplyTransformAndShake(followedPos, Time.unscaledDeltaTime);
    }

    private Vector2 ComputeDesiredCameraPos(float deltaTime, out float activeDampingY)
    {
        float scoutOffsetY = scouting.Evaluate(deltaTime, player, targetRb);
        activeDampingY = EvaluateVerticalAsymmetry(deltaTime);

        Vector2 rawDesired = (Vector2)target.position + targetOffset + new Vector2(0f, scoutOffsetY + currentFallLeadOffset);
        return areaResolver.ClampToCurrentArea(rawDesired, cam, target, cameraDistanceZ);
    }

    private Vector2 ResolveFollowPosition(Vector2 desiredPos, float activeDampingY, float deltaTime)
    {
        float newX;
        float newY;
        if (!areaResolver.TryStepTransition(desiredPos, targetRb, fallVelocityThreshold, deltaTime, out newX, out newY))
        {
            StepDampedFollow(desiredPos, activeDampingY, deltaTime, out newX, out newY);
        }

        if (enableVerticalAsymmetry && targetRb != null && targetRb.linearVelocity.y < 0f)
        {
            float maxYPos = target.position.y + targetOffset.y + maxFallLagDistance;
            if (newY > maxYPos) newY = maxYPos;
        }

        Vector2 clampedPos = areaResolver.ClampToCurrentArea(new Vector2(newX, newY), cam, target, cameraDistanceZ);
        logicalPosition = clampedPos;
        hasLogicalPosition = true;
        return clampedPos;
    }

    private void ApplyTransformAndShake(Vector2 basePos, float deltaTime)
    {
        cameraShake.EvaluateShake(deltaTime, out Vector3 shakeOffset, out float shakeAngleZ);
        transform.position = new Vector3(basePos.x, basePos.y, cameraDistanceZ) + shakeOffset;
        transform.localRotation = Quaternion.Euler(0f, 0f, shakeAngleZ);
    }

    private float EvaluateVerticalAsymmetry(float deltaTime)
    {
        float activeDampingY = dampingY;
        float targetFallLeadOffset = 0f;

        if (enableVerticalAsymmetry && targetRb != null)
        {
            float vy = targetRb.linearVelocity.y;
            if (vy > 1.5f)
            {
                activeDampingY = jumpDampingY;
            }
            else if (vy < fallVelocityThreshold)
            {
                float fallFactor = Mathf.Clamp01((Mathf.Abs(vy) - Mathf.Abs(fallVelocityThreshold)) / 20f);
                activeDampingY = Mathf.Lerp(fallDampingY, fastFallDampingY, fallFactor);
                targetFallLeadOffset = -fallLeadDistance * fallFactor;
            }
        }

        currentFallLeadOffset = Mathf.MoveTowards(currentFallLeadOffset, targetFallLeadOffset, fallLeadReturnSpeed * deltaTime);
        return activeDampingY;
    }

    private void StepDampedFollow(Vector2 desiredPos, float activeDampingY, float deltaTime, out float newX, out float newY)
    {
        float activeDampingX = dampingX;
        if (targetRb != null && Mathf.Abs(targetRb.linearVelocity.x) > 20f)
        {
            float dashFactor = Mathf.Clamp01((Mathf.Abs(targetRb.linearVelocity.x) - 20f) / 15f);
            activeDampingX = Mathf.Lerp(dampingX, 0.15f, dashFactor);
        }

        Vector2 currentBase = hasLogicalPosition ? logicalPosition : (Vector2)transform.position;
        newX = currentBase.x + CinemachineDamp(desiredPos.x - currentBase.x, activeDampingX, deltaTime);
        newY = currentBase.y + CinemachineDamp(desiredPos.y - currentBase.y, activeDampingY, deltaTime);
    }

    private static float CinemachineDamp(float initial, float dampTime, float deltaTime)
    {
        if (dampTime < 0.0001f || Mathf.Abs(initial) < 0.0001f) return initial;
        if (deltaTime < 0.0001f) return 0f;

        float k = 4.60517f / dampTime;
        return initial * (1.0f - Mathf.Exp(-k * deltaTime));
    }
}
