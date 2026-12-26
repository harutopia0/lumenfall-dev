using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Slash-activated elevator lever matching export_alt Control Lever &amp; Lift Call Lever:
/// keeps the stone base stationary, rotates the ornate lever arm around its dome pivot
/// (cabin lever holds engaged angle while riding and returns to center on arrival; call lever
/// springs back to center after calling), and plays subtle blocked rattle when the lift is busy
/// or already at the requested floor.
/// </summary>
public class BoneLiftChain : MonoBehaviour, IBreakable
{
    public enum ChainAction
    {
        ToggleCabin = 0,
        CallToBottom = 1,
        CallToTop = 2
    }

    [Header("Lift Target")]
    [SerializeField] private BoneLift targetLift;
    [SerializeField] private ChainAction action = ChainAction.ToggleCabin;

    [Header("Cross-Scene Remote Recall (Optional)")]
    [Tooltip("Optional global flag key matching the remote BoneLift's liftStateGlobalFlagKey (e.g. rh03_bone_lift_at_top). Used when targetLift is in another scene.")]
    [SerializeField] private string targetLiftStateGlobalFlagKey = "";
    [SerializeField] private CameraShakeCue remoteCallShake = CameraShakeCue.Small;

    [Header("Hit Rules & Feedback")]
    [SerializeField] private bool nailOnly = true;
    [SerializeField] private float hitCooldown = 0.35f;
    [SerializeField] private Transform chainVisualRoot;
    [SerializeField] private Transform leverArmPivot;
    [SerializeField] private float engagedAngle = 38f;
    [SerializeField] private float engageDuration = 0.10f;
    [SerializeField] private float returnDuration = 0.22f;
    [SerializeField] private float callHoldDuration = 0.14f;
    [SerializeField] private float blockedRattleAngle = 7f;
    [SerializeField] private float blockedRattleDuration = 0.18f;
    [SerializeField] private SoundCue chainHitCue;

    private float hitCooldownTimer;
    private BoneLift subscribedLift;
    private Quaternion armBaseRotation = Quaternion.identity;
    private float currentArmAngle;
    private float startArmAngle;
    private float targetArmAngle;
    private float animTimer;
    private float animDuration;
    private float holdTimer;
    private bool springBackAfterHold;
    private float rattleTimer;
    private float rattleDirection = 1f;

    public bool IsBroken => false;
    public ChainAction Action => action;
    public BoneLift TargetLift => targetLift;
    public string TargetLiftStateGlobalFlagKey => targetLiftStateGlobalFlagKey;
    public Transform LeverArmPivot => leverArmPivot;
    public float CurrentArmAngle => currentArmAngle;

    private void Awake()
    {
        if (targetLift == null)
        {
            targetLift = GetComponentInParent<BoneLift>();
        }

        if (chainVisualRoot == null)
        {
            chainVisualRoot = transform;
        }

        Transform arm = ResolveArmTransform();
        if (arm != null)
        {
            armBaseRotation = arm.localRotation;
        }
    }

    private void OnEnable()
    {
        EnsureLiftSubscription();
    }

    private void Start()
    {
        EnsureLiftSubscription();
    }

    private void OnDisable()
    {
        ClearLiftSubscription();
    }

    private void OnDestroy()
    {
        ClearLiftSubscription();
    }

    private void Update()
    {
        if (hitCooldownTimer > 0f)
        {
            hitCooldownTimer = Mathf.Max(0f, hitCooldownTimer - Time.deltaTime);
        }

        Transform arm = ResolveArmTransform();
        if (arm == null) return;

        if (holdTimer > 0f && animTimer <= 0f)
        {
            holdTimer -= Time.deltaTime;
            if (holdTimer <= 0f && springBackAfterHold)
            {
                springBackAfterHold = false;
                BeginArmTransition(0f, returnDuration);
            }
        }

        if (animTimer > 0f)
        {
            animTimer = Mathf.Max(0f, animTimer - Time.deltaTime);
            float u = animDuration > 0.0001f ? 1f - (animTimer / animDuration) : 1f;
            float smooth = u * u * (3f - 2f * u);
            currentArmAngle = Mathf.Lerp(startArmAngle, targetArmAngle, smooth);
        }
        else if (rattleTimer <= 0f)
        {
            currentArmAngle = targetArmAngle;
        }

        float finalAngle = currentArmAngle;
        if (rattleTimer > 0f)
        {
            rattleTimer = Mathf.Max(0f, rattleTimer - Time.deltaTime);
            float t = blockedRattleDuration > 0.0001f ? rattleTimer / blockedRattleDuration : 0f;
            finalAngle += Mathf.Sin((1f - t) * Mathf.PI * 2f) * blockedRattleAngle * t * rattleDirection;
        }

        arm.localRotation = armBaseRotation * Quaternion.Euler(0f, 0f, finalAngle);
    }

    public BreakHitResult TryHit(in BreakHitInfo hit)
    {
        if (nailOnly && !BreakRequirementUtility.IsNailSource(hit.Source))
        {
            return BreakHitResult.Rejected;
        }

        if (hitCooldownTimer > 0f)
        {
            return BreakHitResult.Ignored;
        }

        EnsureLiftSubscription();
        hitCooldownTimer = hitCooldown;

        bool accepted = false;
        bool isCabinToggle = action == ChainAction.ToggleCabin;

        if (targetLift != null)
        {
            switch (action)
            {
                case ChainAction.ToggleCabin:
                    accepted = targetLift.RequestToggle();
                    break;
                case ChainAction.CallToBottom:
                    accepted = targetLift.RequestCallToBottom();
                    break;
                case ChainAction.CallToTop:
                    accepted = targetLift.RequestCallToTop();
                    break;
            }
        }
        else if (!string.IsNullOrEmpty(targetLiftStateGlobalFlagKey))
        {
            bool hadSavedState = SceneData.Instance.TryGetGlobalBool(targetLiftStateGlobalFlagKey, out bool currentAtTop);
            bool desiredAtTop = action switch
            {
                ChainAction.CallToTop => true,
                ChainAction.CallToBottom => false,
                _ => !currentAtTop
            };
            SceneData.Instance.SetGlobalBool(targetLiftStateGlobalFlagKey, desiredAtTop);
            accepted = !hadSavedState || currentAtTop != desiredAtTop;
            if (accepted && remoteCallShake != CameraShakeCue.Custom)
            {
                EventBus.Publish(new CameraShakeEvent(remoteCallShake));
            }
        }

        if (!accepted)
        {
            rattleDirection = hit.HitDirection.x < 0f ? 1f : -1f;
            rattleTimer = blockedRattleDuration;
            return BreakHitResult.Ignored;
        }

        if (chainHitCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(chainHitCue, transform.position);
        }

        EventBus.Publish(new HitStopRequestedEvent(0.025f, 0f, 0.03f, 0.03f));

        if (isCabinToggle && targetLift != null)
        {
            springBackAfterHold = false;
            holdTimer = 0f;
            BeginArmTransition(targetLift.MovingToTop ? engagedAngle : -engagedAngle, engageDuration);
        }
        else
        {
            float pushDir = hit.HitDirection.x < 0f ? 1f : -1f;
            springBackAfterHold = true;
            holdTimer = callHoldDuration;
            BeginArmTransition(engagedAngle * pushDir, engageDuration);
        }

        return BreakHitResult.Damaged;
    }

    public void Break(Vector2 hitPoint, Vector2 hitDirection)
    {
        TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, hitPoint, hitDirection));
    }

    private Transform ResolveArmTransform()
    {
        return leverArmPivot != null ? leverArmPivot : chainVisualRoot;
    }

    private void BeginArmTransition(float goalAngle, float duration)
    {
        rattleTimer = 0f;
        startArmAngle = currentArmAngle;
        targetArmAngle = goalAngle;
        animDuration = Mathf.Max(0.001f, duration);
        animTimer = animDuration;
    }

    private void EnsureLiftSubscription()
    {
        if (subscribedLift == targetLift) return;
        ClearLiftSubscription();
        if (targetLift == null) return;

        subscribedLift = targetLift;
        subscribedLift.OnMoveStarted += HandleLiftMoveStarted;
        subscribedLift.OnArrived += HandleLiftArrived;
    }

    private void ClearLiftSubscription()
    {
        if (subscribedLift == null) return;
        subscribedLift.OnMoveStarted -= HandleLiftMoveStarted;
        subscribedLift.OnArrived -= HandleLiftArrived;
        subscribedLift = null;
    }

    private void HandleLiftMoveStarted(bool movingToTop)
    {
        if (action != ChainAction.ToggleCabin) return;
        springBackAfterHold = false;
        holdTimer = 0f;
        BeginArmTransition(movingToTop ? engagedAngle : -engagedAngle, engageDuration);
    }

    private void HandleLiftArrived(bool _)
    {
        if (action != ChainAction.ToggleCabin) return;
        springBackAfterHold = false;
        holdTimer = 0f;
        BeginArmTransition(0f, returnDuration);
    }
}
