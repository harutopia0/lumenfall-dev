using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Slash-activated elevator chain matching export_alt Lift Call Lever / cabin chain:
/// reacts to nail hits via <see cref="IBreakable"/>, plays damped pendulum swing feedback,
/// and dispatches toggle or bottom/top call requests to a linked <see cref="BoneLift"/>.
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
    [SerializeField] private bool toggleLeverFlipOnHit = true;
    [SerializeField] private float swingAngle = 14f;
    [SerializeField] private float swingDuration = 0.28f;
    [SerializeField] private SoundCue chainHitCue;

    private float hitCooldownTimer;
    private float swingTimer;
    private float swingDirection = 1f;
    private Quaternion visualBaseRotation;
    private Vector3 visualBaseScale = Vector3.one;
    private bool leverFlipped;

    public bool IsBroken => false;
    public ChainAction Action => action;
    public BoneLift TargetLift => targetLift;
    public string TargetLiftStateGlobalFlagKey => targetLiftStateGlobalFlagKey;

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

        visualBaseRotation = chainVisualRoot.localRotation;
        visualBaseScale = chainVisualRoot.localScale;
    }

    private void Update()
    {
        if (hitCooldownTimer > 0f)
        {
            hitCooldownTimer = Mathf.Max(0f, hitCooldownTimer - Time.deltaTime);
        }

        if (swingTimer > 0f && chainVisualRoot != null)
        {
            swingTimer = Mathf.Max(0f, swingTimer - Time.deltaTime);
            float t = swingDuration > 0.001f ? swingTimer / swingDuration : 0f;
            float angle = Mathf.Sin((1f - t) * Mathf.PI * 2f) * swingAngle * t * swingDirection;
            chainVisualRoot.localRotation = visualBaseRotation * Quaternion.Euler(0f, 0f, angle);

            if (swingTimer <= 0f)
            {
                chainVisualRoot.localRotation = visualBaseRotation;
            }
        }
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

        hitCooldownTimer = hitCooldown;
        swingDirection = hit.HitDirection.x < 0f ? -1f : 1f;
        swingTimer = swingDuration;

        if (toggleLeverFlipOnHit && chainVisualRoot != null)
        {
            leverFlipped = !leverFlipped;
            float baseAbsX = Mathf.Abs(visualBaseScale.x) > 0.0001f ? Mathf.Abs(visualBaseScale.x) : 1f;
            chainVisualRoot.localScale = new Vector3(
                baseAbsX * (leverFlipped ? -1f : 1f),
                visualBaseScale.y,
                visualBaseScale.z);
        }

        if (chainHitCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(chainHitCue, transform.position);
        }

        EventBus.Publish(new HitStopRequestedEvent(0.025f, 0f, 0.03f, 0.03f));

        if (targetLift != null)
        {
            switch (action)
            {
                case ChainAction.ToggleCabin:
                    targetLift.RequestToggle();
                    break;
                case ChainAction.CallToBottom:
                    targetLift.RequestCallToBottom();
                    break;
                case ChainAction.CallToTop:
                    targetLift.RequestCallToTop();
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
            if ((!hadSavedState || currentAtTop != desiredAtTop) && remoteCallShake != CameraShakeCue.Custom)
            {
                EventBus.Publish(new CameraShakeEvent(remoteCallShake));
            }
        }

        return BreakHitResult.Damaged;
    }

    public void Break(Vector2 hitPoint, Vector2 hitDirection)
    {
        TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, hitPoint, hitDirection));
    }
}
