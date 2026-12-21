using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Hit-activated shortcut lever/switch supporting directional hit filtering, linked <see cref="ShortcutGate"/>s,
/// local persistence, and optional cross-scene <see cref="sharedGlobalFlagKey"/>.
/// </summary>
public class ShortcutLever : MonoBehaviour, IBreakable
{
    [Header("Activation Rules")]
    [SerializeField] private BreakAllowedDirection allowedHitDirections = BreakAllowedDirection.Any;
    [SerializeField] private ShortcutGate[] linkedGates;
    [SerializeField] private string sharedGlobalFlagKey = "";

    [Header("Visuals & Feedback")]
    [SerializeField] private Transform leverPivot;
    [SerializeField] private float flippedRotationZ = -45f;
    [SerializeField] private SoundCue leverHitCue;

    private bool isActivated;

    public bool IsActivated => isActivated;
    public bool IsBroken => isActivated;

    private void Awake()
    {
        if (leverPivot == null)
        {
            leverPivot = transform;
        }

        if (TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = isActivated;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                if (val) ActivateImmediate();
            };
        }
    }

    private void Start()
    {
        if (!isActivated && !string.IsNullOrEmpty(sharedGlobalFlagKey) && SceneData.Instance.GetGlobalBool(sharedGlobalFlagKey))
        {
            ActivateImmediate();
        }
    }

    public BreakHitResult TryHit(in BreakHitInfo hit)
    {
        if (isActivated) return BreakHitResult.Ignored;
        if (!BreakRequirementUtility.MatchesDirection(allowedHitDirections, hit.HitDirection))
        {
            return BreakHitResult.Rejected;
        }

        Activate(immediate: false);
        return BreakHitResult.Broken;
    }

    public void Break(Vector2 hitPoint, Vector2 hitDirection)
    {
        TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, hitPoint, hitDirection));
    }

    /// <summary>
    /// Immediately applies the flipped state silently on reload.
    /// </summary>
    public void ActivateImmediate()
    {
        Activate(immediate: true);
    }

    private void Activate(bool immediate)
    {
        if (isActivated) return;
        isActivated = true;

        if (!string.IsNullOrEmpty(sharedGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(sharedGlobalFlagKey, true);
        }

        if (leverPivot != null)
        {
            Vector3 euler = leverPivot.localEulerAngles;
            euler.z = flippedRotationZ;
            leverPivot.localEulerAngles = euler;
        }

        if (!immediate)
        {
            if (leverHitCue.IsValid && AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayAtPosition(leverHitCue, transform.position);
            }
            EventBus.Publish(new HitStopRequestedEvent(0.03f, 0f, 0.04f, 0.04f));
            EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Small));
        }

        if (linkedGates != null)
        {
            for (int i = 0; i < linkedGates.Length; i++)
            {
                if (linkedGates[i] != null)
                {
                    linkedGates[i].Open(immediate);
                }
            }
        }
    }
}
