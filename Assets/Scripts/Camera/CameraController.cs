using UnityEngine;
using Lumenfall.Core;

[RequireComponent(typeof(Camera))]
public class CameraController : Singleton<CameraController>
{
    [Header("1. Tracking Target & Offset")]
    [SerializeField] private Transform target;

    [SerializeField] private Vector2 targetOffset = new Vector2(0f, 3f);

    [Header("2. Cinemachine Damping")]
    [SerializeField] private float dampingX = 1f;

    [SerializeField] private float dampingY = 1f;

    [Header("3. Vertical Asymmetry")]
    [SerializeField] private bool enableVerticalAsymmetry = true;

    [SerializeField] private float jumpDampingY = 1.4f;

    [SerializeField] private float fallDampingY = 0.25f;

    [SerializeField] private float fastFallDampingY = 0.05f;

    [SerializeField] private float maxFallLagDistance = 2.5f;

    [SerializeField] private float fallLeadDistance = 2.5f;

    [SerializeField] private float fallLeadReturnSpeed = 6f;

    [SerializeField] private float fallVelocityThreshold = -4f;

    [Header("4. Look Up & Look Down Scouting")]
    [SerializeField] private CameraScoutingModule scouting = new CameraScoutingModule();

    [Header("5. Anti-Jitter")]
    [SerializeField] private bool autoEnableRigidbodyInterpolation = true;

    [Header("6. Camera Distance")]
    [SerializeField] private float cameraDistanceZ = -10f;

    private Camera cam;
    public Camera Cam => cam != null ? cam : (cam = GetComponent<Camera>());

    private CameraAreaResolver areaResolver;
    private CameraShake cameraShake;
    private Rigidbody2D targetRb;
    private Player player;
    private float currentFallLeadOffset;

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
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<CameraSnapRequestedEvent>(OnSnapRequested);
    }

    private void OnSnapRequested(CameraSnapRequestedEvent _)
    {
        SnapToTarget();
    }

    private void Start()
    {
        EnsureTargetReferences();
        if (target == null) return;

        if (autoEnableRigidbodyInterpolation && targetRb != null && targetRb.interpolation == RigidbodyInterpolation2D.None)
        {
            targetRb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        areaResolver?.InitializeAreasForTarget(target);
        SnapToTarget();
    }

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

    public void RegisterArea(CameraLockArea area) => areaResolver?.RegisterArea(area, target);
    public void UnregisterArea(CameraLockArea area) => areaResolver?.UnregisterArea(area, target);
    public void AddTrauma(float amount) => cameraShake?.AddTrauma(amount);

    public void ForceSetArea(CameraLockArea newArea)
    {
        areaResolver?.ForceSetArea(newArea);
        SnapToTarget();
    }

    public void SnapToTarget()
    {
        EnsureTargetReferences();
        if (target == null) return;

        if (cam == null) cam = GetComponent<Camera>();

        areaResolver?.CancelTransition();
        scouting?.Reset();
        currentFallLeadOffset = 0f;

        Vector2 desiredPos = (Vector2)target.position + targetOffset;
        if (areaResolver != null)
        {
            desiredPos = areaResolver.ClampToCurrentArea(desiredPos, cam, target, cameraDistanceZ);
        }

        transform.position = new Vector3(desiredPos.x, desiredPos.y, cameraDistanceZ);
    }

    private void LateUpdate()
    {
        EnsureTargetReferences();
        if (target == null) return;
        if (cam == null) cam = GetComponent<Camera>();

        areaResolver?.RefreshOverlapIfNeeded(target);

        float deltaTime = Time.deltaTime;
        float scoutOffsetY = scouting != null ? scouting.Evaluate(deltaTime, player, targetRb) : 0f;
        float activeDampingY = EvaluateVerticalAsymmetry(deltaTime);

        Vector2 desiredPos = (Vector2)target.position + targetOffset + new Vector2(0f, scoutOffsetY + currentFallLeadOffset);
        if (areaResolver != null)
        {
            desiredPos = areaResolver.ClampToCurrentArea(desiredPos, cam, target, cameraDistanceZ);
        }

        float newX;
        float newY;
        if (areaResolver != null && areaResolver.TryStepTransition(desiredPos, targetRb, fallVelocityThreshold, deltaTime, out newX, out newY))
        {
            // Area transition handles position interpolation.
        }
        else
        {
            StepDampedFollow(desiredPos, activeDampingY, deltaTime, out newX, out newY);
        }

        if (enableVerticalAsymmetry && targetRb != null && targetRb.linearVelocity.y < 0f)
        {
            float maxYPos = target.position.y + targetOffset.y + maxFallLagDistance;
            if (newY > maxYPos) newY = maxYPos;
        }

        if (areaResolver != null)
        {
            Vector2 clamped = areaResolver.ClampToCurrentArea(new Vector2(newX, newY), cam, target, cameraDistanceZ);
            newX = clamped.x;
            newY = clamped.y;
        }

        Vector3 shakeOffset = Vector3.zero;
        float shakeAngleZ = 0f;
        cameraShake?.EvaluateShake(deltaTime, out shakeOffset, out shakeAngleZ);

        transform.position = new Vector3(newX, newY, cameraDistanceZ) + shakeOffset;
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

        newX = transform.position.x + CinemachineDamp(desiredPos.x - transform.position.x, activeDampingX, deltaTime);
        newY = transform.position.y + CinemachineDamp(desiredPos.y - transform.position.y, activeDampingY, deltaTime);
    }

    private static float CinemachineDamp(float initial, float dampTime, float deltaTime)
    {
        if (dampTime < 0.0001f || Mathf.Abs(initial) < 0.0001f) return initial;
        if (deltaTime < 0.0001f) return 0f;

        float k = 4.60517f / dampTime;
        return initial * (1.0f - Mathf.Exp(-k * deltaTime));
    }
}
