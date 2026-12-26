using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Kinematic vertical shaft elevator matching export_alt RuinsLift / LiftPlatform behavior:
/// carries the DontDestroyOnLoad player smoothly without SetParent, supports cabin toggle + top/bottom call chains,
/// optional progressive shaft-chain hiding, persistent stop state, and unlocking linked gates on reaching the top.
/// </summary>
[DefaultExecutionOrder(20)]
[RequireComponent(typeof(Rigidbody2D))]
public class BoneLift : MonoBehaviour
{
    [Header("Stop Positions")]
    [Tooltip("If false, Bottom/Top Y are derived from initial placement Y and Travel Distance. If true, uses Bottom Stop Y and Top Stop Y directly.")]
    [SerializeField] private bool useAbsoluteWorldY = false;
    [SerializeField] private float travelDistance = 188f;
    [SerializeField] private float bottomStopY = 3f;
    [SerializeField] private float topStopY = 191f;
    [SerializeField] private bool startAtTop = false;
    [SerializeField] private bool rememberStopPosition = true;
    [Tooltip("Optional cross-scene global flag storing whether the cabin is at Top (true) or Bottom (false), allowing a BoneLiftChain in another scene (e.g. RH02) to summon this lift.")]
    [SerializeField] private string liftStateGlobalFlagKey = "";

    [Header("Motion & Feel")]
    [SerializeField] private float rideSpeed = 10f;
    [SerializeField] private float callSpeed = 18f;
    [SerializeField] private float easeDuration = 0.45f;
    [SerializeField] private float startDelay = 0.15f;
    [SerializeField] private float arrivalPauseDuration = 0.25f;

    [Header("Cabin & Passenger Carry")]
    [SerializeField] private Transform cabinVisualRoot;
    [SerializeField] private Vector2 passengerCheckOffset = new Vector2(0f, 0.35f);
    [SerializeField] private Vector2 passengerCheckSize = new Vector2(15.6f, 0.7f);
    [SerializeField] private LayerMask passengerLayerMask;
    [SerializeField] private float landingDipDistance = 0.09f;
    [SerializeField] private float landingDipHalfDuration = 0.12f;

    [Header("Optional Shaft Chains (export_alt RuinsLift)")]
    [SerializeField] private Transform shaftChainsParent;
    [SerializeField] private float shaftChainAttachOffsetY = 7.5f;

    [Header("Built-in Tiled Shaft Chain")]
    [SerializeField] private SpriteRenderer tiledShaftChainRenderer;
    [SerializeField] private float shaftChainAttachLocalY = 9.55f;
    [SerializeField] private float shaftChainCeilingOffsetY = 14f;
    [SerializeField] private float shaftChainWidth = 0.65625f;
    [SerializeField] private float shaftChainLocalZ = 0.0013f;

    [Header("Unlock Gates on Reaching Top")]
    [SerializeField] private ShortcutGate[] linkedGatesOnReachTop;
    [Tooltip("Optional global flag set when the cabin reaches the top (e.g. rh03_gc03_lift_grate).")]
    [SerializeField] private string onReachTopGlobalFlagKey = "";

    [Header("Audio & Feedback")]
    [SerializeField] private AudioSource movingLoopSource;
    [SerializeField] private SoundCue activateCue;
    [SerializeField] private SoundCue arriveCue;
    [SerializeField] private CameraShakeCue activateShake = CameraShakeCue.Small;
    [SerializeField] private CameraShakeCue arriveShake = CameraShakeCue.Small;

    private readonly Collider2D[] passengerBuffer = new Collider2D[4];
    private readonly List<Transform> shaftChains = new List<Transform>();

    private Rigidbody2D rb;
    private float fixedX;
    private float initialAnchorY;
    private Vector3 visualStartLocalPos;
    private bool isAtTop;
    private bool isMoving;
    private bool isWaitingStartDelay;
    private bool movingToTop;
    private float activeMaxSpeed;
    private float moveElapsed;
    private float startDelayTimer;
    private float arrivalPauseTimer;
    private float lastShaftChainY = float.NaN;
    private bool hadPassengerLastStep;
    private bool isDippingDown;
    private bool isDippingUp;
    private float dipTimer;
    private bool stateRestoredFromSave;
    private bool isCarryingPassenger;
    private float lastAppliedLiftVelY;
    private Player carriedPassenger;
    private bool chainsMoveWithCabin;

    public bool IsMoving => isMoving || isWaitingStartDelay;
    public bool MovingToTop => movingToTop;
    public bool IsAtTop => isAtTop;
    public bool IsAtBottom => !isAtTop;
    public bool HasPassenger => DetectPassenger() != null;
    public float BottomStopY => bottomStopY;
    public float TopStopY => topStopY;
    public float RideSpeed => rideSpeed;
    public float CallSpeed => callSpeed;
    public string OnReachTopGlobalFlagKey => onReachTopGlobalFlagKey;
    public string LiftStateGlobalFlagKey => liftStateGlobalFlagKey;
    public SpriteRenderer TiledShaftChainRenderer => tiledShaftChainRenderer;

    public event System.Action<bool> OnMoveStarted;
    public event System.Action<bool> OnArrived;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.useFullKinematicContacts = true;
        rb.gravityScale = 0f;

        if (passengerLayerMask == 0)
        {
            passengerLayerMask = LayerMask.GetMask("Player");
        }

        if (cabinVisualRoot != null)
        {
            visualStartLocalPos = cabinVisualRoot.localPosition;
        }

        fixedX = transform.position.x;
        initialAnchorY = transform.position.y;
        ResolveStopBounds();
        isAtTop = startAtTop;

        if (rememberStopPosition && TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = isAtTop;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                stateRestoredFromSave = true;
                bool targetAtTop = !string.IsNullOrEmpty(liftStateGlobalFlagKey)
                    && SceneData.Instance.TryGetGlobalBool(liftStateGlobalFlagKey, out bool globalAtTop)
                    ? globalAtTop
                    : val;
                SetStopImmediate(targetAtTop);
            };
        }
    }

    private void Start()
    {
        ResolveStopBounds();
        CollectShaftChains();

        if (!string.IsNullOrEmpty(liftStateGlobalFlagKey)
            && SceneData.Instance.TryGetGlobalBool(liftStateGlobalFlagKey, out bool globalStopAtTop))
        {
            stateRestoredFromSave = true;
            SetStopImmediate(globalStopAtTop);
        }
        else if (!stateRestoredFromSave)
        {
            SetStopImmediate(startAtTop);
        }
        else
        {
            SetStopImmediate(isAtTop);
        }

        if (!string.IsNullOrEmpty(liftStateGlobalFlagKey)
            && !SceneData.Instance.TryGetGlobalBool(liftStateGlobalFlagKey, out _))
        {
            SceneData.Instance.SetGlobalBool(liftStateGlobalFlagKey, isAtTop);
        }

        if (isAtTop || (!string.IsNullOrEmpty(onReachTopGlobalFlagKey) && SceneData.Instance.GetGlobalBool(onReachTopGlobalFlagKey)))
        {
            UnlockTopGates(immediate: true);
        }
    }

    private void OnDisable()
    {
        if (IsMoving && !string.IsNullOrEmpty(liftStateGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(liftStateGlobalFlagKey, movingToTop);
        }
        ReleaseCarriedPassenger();
        StopMovingAudio();
    }

    private void FixedUpdate()
    {
        if (arrivalPauseTimer > 0f)
        {
            arrivalPauseTimer = Mathf.Max(0f, arrivalPauseTimer - Time.fixedDeltaTime);
        }

        Player passenger = DetectPassenger();
        UpdateLandingDip(passenger);
        hadPassengerLastStep = passenger != null;

        if (isWaitingStartDelay)
        {
            startDelayTimer -= Time.fixedDeltaTime;
            if (startDelayTimer <= 0f)
            {
                isWaitingStartDelay = false;
                isMoving = true;
                moveElapsed = 0f;
                StartMovingAudio();
            }
            return;
        }

        if (!isMoving)
        {
            return;
        }

        moveElapsed += Time.fixedDeltaTime;
        float currentY = rb.position.y;
        float targetY = movingToTop ? topStopY : bottomStopY;
        float distRemaining = Mathf.Abs(targetY - currentY);

        if (distRemaining <= 0.001f)
        {
            CompleteArrival(targetY);
            return;
        }

        float currentSpeed = ComputeEasedSpeed(distRemaining);
        float nextY = Mathf.MoveTowards(currentY, targetY, currentSpeed * Time.fixedDeltaTime);
        float deltaY = nextY - currentY;

        rb.MovePosition(new Vector2(fixedX, nextY));
        CarryPassenger(passenger, currentY, deltaY);
        UpdateShaftChains(nextY);

        if (Mathf.Abs(targetY - nextY) <= 0.001f)
        {
            CompleteArrival(targetY);
        }
    }

    /// <summary>
    /// Toggles the cabin toward the opposite stop (used by the cabin interior chain).
    /// </summary>
    public bool RequestToggle()
    {
        if (IsMoving || arrivalPauseTimer > 0f) return false;
        BeginMove(!isAtTop);
        return true;
    }

    /// <summary>
    /// Calls the cabin to the bottom stop if it is currently at the top.
    /// </summary>
    public bool RequestCallToBottom()
    {
        if (IsMoving || arrivalPauseTimer > 0f || !isAtTop) return false;
        BeginMove(false);
        return true;
    }

    /// <summary>
    /// Calls the cabin to the top stop if it is currently at the bottom.
    /// </summary>
    public bool RequestCallToTop()
    {
        if (IsMoving || arrivalPauseTimer > 0f || isAtTop) return false;
        BeginMove(true);
        return true;
    }

    /// <summary>
    /// Immediately positions the cabin at either the top or bottom stop without audio or travel.
    /// </summary>
    public void SetStopImmediate(bool atTop)
    {
        ResolveStopBounds();
        isMoving = false;
        isWaitingStartDelay = false;
        isAtTop = atTop;
        movingToTop = atTop;
        ReleaseCarriedPassenger();
        StopMovingAudio();

        float targetY = atTop ? topStopY : bottomStopY;
        if (rb != null)
        {
            rb.position = new Vector2(fixedX, targetY);
        }
        transform.position = new Vector3(fixedX, targetY, transform.position.z);
        lastShaftChainY = float.NaN;
        UpdateShaftChains(targetY);
        OnArrived?.Invoke(isAtTop);
    }

    private void BeginMove(bool toTop)
    {
        ResolveStopBounds();
        movingToTop = toTop;
        activeMaxSpeed = DetectPassenger() != null ? Mathf.Max(0.1f, rideSpeed) : Mathf.Max(0.1f, callSpeed);
        moveElapsed = 0f;

        if (activateCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(activateCue, transform.position);
        }

        if (activateShake != CameraShakeCue.Custom)
        {
            EventBus.Publish(new CameraShakeEvent(activateShake));
        }

        OnMoveStarted?.Invoke(movingToTop);

        if (startDelay > 0.001f)
        {
            isWaitingStartDelay = true;
            startDelayTimer = startDelay;
        }
        else
        {
            isWaitingStartDelay = false;
            isMoving = true;
            StartMovingAudio();
        }
    }

    private float ComputeEasedSpeed(float distRemaining)
    {
        float minSpeed = Mathf.Max(2f, activeMaxSpeed * 0.15f);
        float ease = Mathf.Max(0.01f, easeDuration);

        float accelFactor = easeDuration > 0.001f ? Mathf.Clamp01(moveElapsed / ease) : 1f;
        float smoothAccel = accelFactor * accelFactor * (3f - 2f * accelFactor);

        float decelDist = Mathf.Max(0.25f, 0.5f * activeMaxSpeed * ease);
        float decelFactor = Mathf.Clamp01(distRemaining / decelDist);
        float smoothDecel = decelFactor * decelFactor * (3f - 2f * decelFactor);

        float envelope = Mathf.Min(smoothAccel, smoothDecel);
        return Mathf.Lerp(minSpeed, activeMaxSpeed, envelope);
    }

    private void CompleteArrival(float targetY)
    {
        rb.MovePosition(new Vector2(fixedX, targetY));
        transform.position = new Vector3(fixedX, targetY, transform.position.z);
        StopMovingAudio();

        if (arriveCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(arriveCue, transform.position);
        }

        if (arriveShake != CameraShakeCue.Custom)
        {
            EventBus.Publish(new CameraShakeEvent(arriveShake));
        }

        if (isCarryingPassenger && carriedPassenger != null && carriedPassenger.rb != null && !IsPassengerActivelyLeaving(carriedPassenger))
        {
            carriedPassenger.rb.linearVelocity = new Vector2(carriedPassenger.rb.linearVelocity.x, 0f);
            float expectedY = targetY + carriedPassenger.GetColliderFeetOffset();
            if (Mathf.Abs(expectedY - carriedPassenger.rb.position.y) <= 0.35f)
            {
                carriedPassenger.rb.position = new Vector2(carriedPassenger.rb.position.x, expectedY);
            }
        }
        ReleaseCarriedPassenger();

        isAtTop = movingToTop;
        isMoving = false;
        isWaitingStartDelay = false;
        arrivalPauseTimer = arrivalPauseDuration;
        if (!string.IsNullOrEmpty(liftStateGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(liftStateGlobalFlagKey, isAtTop);
        }
        UpdateShaftChains(targetY);
        OnArrived?.Invoke(isAtTop);

        if (isAtTop)
        {
            UnlockTopGates(immediate: false);
        }
    }

    private void ReleaseCarriedPassenger()
    {
        if (carriedPassenger != null)
        {
            carriedPassenger.ClearActiveLift(this);
        }
        isCarryingPassenger = false;
        lastAppliedLiftVelY = 0f;
        carriedPassenger = null;
    }

    private void CarryPassenger(Player passenger, float currentY, float deltaY)
    {
        float dt = Time.fixedDeltaTime;
        float liftVelY = dt > 0.00001f ? deltaY / dt : 0f;

        if (passenger == null || passenger.rb == null || passenger.IsSittingOnBench || IsPassengerActivelyLeaving(passenger, liftVelY))
        {
            ReleaseCarriedPassenger();
            return;
        }
        if (Mathf.Abs(deltaY) <= 0.00001f) return;

        if (carriedPassenger != null && carriedPassenger != passenger)
        {
            carriedPassenger.ClearActiveLift(this);
        }

        isCarryingPassenger = true;
        carriedPassenger = passenger;

        float gravityStep = Physics2D.gravity.y * passenger.rb.gravityScale * dt;
        float expectedY = currentY + passenger.GetColliderFeetOffset();
        float posError = expectedY - passenger.rb.position.y;
        float correctionVel = Mathf.Abs(posError) <= 0.6f ? Mathf.Clamp(posError / dt, -8f, 8f) : 0f;
        float targetVelY = liftVelY + correctionVel - gravityStep;

        passenger.rb.linearVelocity = new Vector2(passenger.rb.linearVelocity.x, targetVelY);
        passenger.SetActiveLift(this, liftVelY);
        lastAppliedLiftVelY = liftVelY;
    }

    private bool IsPassengerActivelyLeaving(Player passenger, float currentLiftVelY = 0f)
    {
        if (passenger == null || passenger.rb == null) return true;

        EntityState st = passenger.CurrentState;
        if (st != null &&
            (st == passenger.jumpState ||
             st == passenger.seraphJumpState ||
             st == passenger.briarLeapState ||
             st == passenger.galeStepState ||
             st == passenger.astralSurgeState ||
             st == passenger.starfallAnticState ||
             st == passenger.starfallPlungeState))
        {
            return true;
        }

        return passenger.rb.linearVelocity.y > Mathf.Max(1.5f, Mathf.Max(lastAppliedLiftVelY, currentLiftVelY) + 3.0f);
    }

    private Player DetectPassenger()
    {
        if (rb == null) return null;

        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = false,
            useLayerMask = true
        };
        filter.SetLayerMask(passengerLayerMask);

        Vector2 checkOffset = passengerCheckOffset;
        Vector2 checkSize = passengerCheckSize;
        if (isCarryingPassenger)
        {
            checkSize.y += 0.6f;
            checkOffset.y -= 0.1f;
        }

        Vector2 checkCenter = rb.position + checkOffset;
        int hitCount = Physics2D.OverlapBox(checkCenter, checkSize, 0f, filter, passengerBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider2D col = passengerBuffer[i];
            if (col == null) continue;
            Player player = col.GetComponentInParent<Player>();
            if (player != null)
            {
                return player;
            }
        }
        return null;
    }

    private void UpdateLandingDip(Player passenger)
    {
        if (cabinVisualRoot == null || landingDipDistance <= 0.0001f || landingDipHalfDuration <= 0.001f) return;

        if (!IsMoving && !isDippingDown && !isDippingUp && passenger != null && !hadPassengerLastStep
            && passenger.rb != null && passenger.rb.linearVelocity.y <= 0.5f)
        {
            isDippingDown = true;
            dipTimer = 0f;
        }

        if (isDippingDown)
        {
            dipTimer += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(dipTimer / landingDipHalfDuration);
            cabinVisualRoot.localPosition = visualStartLocalPos - new Vector3(0f, landingDipDistance * t, 0f);
            if (t >= 1f)
            {
                isDippingDown = false;
                isDippingUp = true;
                dipTimer = landingDipHalfDuration;
            }
        }
        else if (isDippingUp)
        {
            dipTimer -= Time.fixedDeltaTime;
            float t = Mathf.Clamp01(dipTimer / landingDipHalfDuration);
            cabinVisualRoot.localPosition = visualStartLocalPos - new Vector3(0f, landingDipDistance * t, 0f);
            if (t <= 0f)
            {
                isDippingUp = false;
                cabinVisualRoot.localPosition = visualStartLocalPos;
            }
        }
    }

    private void ResolveStopBounds()
    {
        if (useAbsoluteWorldY)
        {
            if (topStopY < bottomStopY)
            {
                topStopY = bottomStopY;
            }
            return;
        }

        float dist = Mathf.Abs(travelDistance);
        bottomStopY = startAtTop ? initialAnchorY - dist : initialAnchorY;
        topStopY = bottomStopY + dist;
    }

    private void CollectShaftChains()
    {
        shaftChains.Clear();
        chainsMoveWithCabin = false;
        if (shaftChainsParent == null) return;

        // When the built-in continuous Tiled shaft chain is active, hide any legacy scene-placed chain links
        // so they never double-render or pop in/out while the scene is cleaned up.
        if (tiledShaftChainRenderer != null)
        {
            for (int i = 0; i < shaftChainsParent.childCount; i++)
            {
                Transform child = shaftChainsParent.GetChild(i);
                if (child != null)
                {
                    child.gameObject.SetActive(false);
                }
            }
            return;
        }

        chainsMoveWithCabin = shaftChainsParent.IsChildOf(transform);

        for (int i = 0; i < shaftChainsParent.childCount; i++)
        {
            Transform child = shaftChainsParent.GetChild(i);
            if (child != null && child.gameObject.activeSelf)
            {
                shaftChains.Add(child);
            }
        }

        shaftChains.Sort((a, b) => b.position.y.CompareTo(a.position.y));
    }

    private void UpdateShaftChains(float currentY)
    {
        if (Mathf.Approximately(currentY, lastShaftChainY)) return;
        lastShaftChainY = currentY;

        if (tiledShaftChainRenderer != null)
        {
            float hookWorldY = currentY + shaftChainAttachLocalY;
            float ceilingWorldY = topStopY + shaftChainCeilingOffsetY;
            float height = Mathf.Max(0f, ceilingWorldY - hookWorldY);
            tiledShaftChainRenderer.enabled = height > 0.01f;
            tiledShaftChainRenderer.size = new Vector2(shaftChainWidth, height);
            tiledShaftChainRenderer.transform.localPosition = new Vector3(
                0f,
                shaftChainAttachLocalY + height * 0.5f,
                shaftChainLocalZ);
        }

        if (shaftChains.Count == 0) return;

        if (chainsMoveWithCabin)
        {
            float span = Mathf.Max(0.001f, topStopY - bottomStopY);
            float normalized = Mathf.Clamp01((currentY - bottomStopY) / span);
            int hideCount = Mathf.FloorToInt(normalized * shaftChains.Count);

            for (int i = 0; i < shaftChains.Count; i++)
            {
                if (shaftChains[i] != null)
                {
                    shaftChains[i].gameObject.SetActive(i >= hideCount);
                }
            }
            return;
        }

        float hideBelowY = currentY + shaftChainAttachOffsetY;
        for (int i = 0; i < shaftChains.Count; i++)
        {
            if (shaftChains[i] != null)
            {
                shaftChains[i].gameObject.SetActive(shaftChains[i].position.y >= hideBelowY);
            }
        }
    }

    private void UnlockTopGates(bool immediate)
    {
        if (!string.IsNullOrEmpty(onReachTopGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(onReachTopGlobalFlagKey, true);
        }

        if (linkedGatesOnReachTop == null) return;
        for (int i = 0; i < linkedGatesOnReachTop.Length; i++)
        {
            if (linkedGatesOnReachTop[i] != null)
            {
                linkedGatesOnReachTop[i].Open(immediate);
            }
        }
    }

    private void StartMovingAudio()
    {
        if (movingLoopSource != null && movingLoopSource.clip != null && !movingLoopSource.isPlaying)
        {
            movingLoopSource.Play();
        }
    }

    private void StopMovingAudio()
    {
        if (movingLoopSource != null && movingLoopSource.isPlaying)
        {
            movingLoopSource.Stop();
        }
    }

    private void OnDrawGizmosSelected()
    {
        float previewDist = Mathf.Abs(travelDistance);
        float botY = useAbsoluteWorldY ? bottomStopY : (startAtTop ? transform.position.y - previewDist : transform.position.y);
        float topY = useAbsoluteWorldY ? Mathf.Max(bottomStopY, topStopY) : botY + previewDist;
        float x = transform.position.x;

        Vector3 deckSize = new Vector3(passengerCheckSize.x, 2f, 0f);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(new Vector3(x, botY - 1f, 0f), deckSize);

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(new Vector3(x, topY - 1f, 0f), deckSize);

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(x, botY, 0f), new Vector3(x, topY, 0f));

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube(transform.position + (Vector3)passengerCheckOffset, passengerCheckSize);
    }
}
