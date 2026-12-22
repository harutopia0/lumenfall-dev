using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Crystal target for <see cref="PrismBeamEmitter"/> puzzles (e.g. Trefoil Sanctum 10).
/// Once illuminated continuously for <see cref="requiredChargeDuration"/>, locks into solved state
/// and opens linked <see cref="ShortcutGate"/>s.
/// </summary>
public class PrismCrystalReceiver : MonoBehaviour
{
    [Header("Charge & Persistence")]
    [SerializeField] private float requiredChargeDuration = 0.45f;
    [SerializeField] private string sharedGlobalFlagKey = "";

    [Header("Linked Rewards")]
    [SerializeField] private ShortcutGate[] linkedGates;
    [SerializeField] private GameObject[] activateOnSolved;
    [SerializeField] private SpriteRenderer crystalRenderer;
    [SerializeField] private Color idleColor = new Color(0.55f, 0.85f, 1f, 0.8f);
    [SerializeField] private Color solvedColor = new Color(1f, 0.95f, 0.7f, 1f);
    [SerializeField] private SoundCue solvedCue;

    private float chargeTimer;
    private bool hitThisStep;
    private bool isSolved;

    public bool IsSolved => isSolved;

    private void Awake()
    {
        if (TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = isSolved;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                if (val) MarkSolved(immediate: true);
            };
        }
    }

    private void Start()
    {
        if (!isSolved && !string.IsNullOrEmpty(sharedGlobalFlagKey) && SceneData.Instance.GetGlobalBool(sharedGlobalFlagKey))
        {
            MarkSolved(immediate: true);
            return;
        }

        if (crystalRenderer != null && !isSolved)
        {
            crystalRenderer.color = idleColor;
        }
    }

    private void FixedUpdate()
    {
        if (isSolved) return;

        if (hitThisStep)
        {
            hitThisStep = false;
            chargeTimer += Time.fixedDeltaTime;
            if (crystalRenderer != null)
            {
                float t = requiredChargeDuration > 0.01f ? Mathf.Clamp01(chargeTimer / requiredChargeDuration) : 1f;
                crystalRenderer.color = Color.Lerp(idleColor, solvedColor, t);
            }

            if (chargeTimer >= requiredChargeDuration)
            {
                MarkSolved(immediate: false);
            }
        }
        else if (chargeTimer > 0f)
        {
            chargeTimer = Mathf.Max(0f, chargeTimer - Time.fixedDeltaTime * 2f);
            if (crystalRenderer != null)
            {
                float t = requiredChargeDuration > 0.01f ? Mathf.Clamp01(chargeTimer / requiredChargeDuration) : 0f;
                crystalRenderer.color = Color.Lerp(idleColor, solvedColor, t);
            }
        }
    }

    /// <summary>
    /// Configures linked gates and charge duration programmatically.
    /// </summary>
    public void Configure(ShortcutGate[] gates, float chargeSeconds = 0.45f)
    {
        linkedGates = gates;
        requiredChargeDuration = Mathf.Max(0.05f, chargeSeconds);
    }

    /// <summary>
    /// Called by <see cref="PrismBeamEmitter"/> during <c>FixedUpdate</c> while the ray strikes this receiver.
    /// </summary>
    public void NotifyBeamHit()
    {
        if (!isSolved)
        {
            hitThisStep = true;
        }
    }

    private void MarkSolved(bool immediate)
    {
        if (isSolved) return;
        isSolved = true;

        if (!string.IsNullOrEmpty(sharedGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(sharedGlobalFlagKey, true);
        }

        if (crystalRenderer != null) crystalRenderer.color = solvedColor;

        if (!immediate)
        {
            if (solvedCue.IsValid && AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayAtPosition(solvedCue, transform.position);
            }
            EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Average));
        }

        if (linkedGates != null)
        {
            for (int i = 0; i < linkedGates.Length; i++)
            {
                if (linkedGates[i] != null) linkedGates[i].Open(immediate);
            }
        }

        if (activateOnSolved != null)
        {
            for (int i = 0; i < activateOnSolved.Length; i++)
            {
                if (activateOnSolved[i] != null) activateOnSolved[i].SetActive(true);
            }
        }
    }
}
