using TMPro;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// World pedestal or boss-reward pickup granting an <see cref="AbilityId"/> with optional prerequisite
/// enforcement (e.g. Eclipse Lance requiring Lumen Bolt, Void Tempest requiring Astral Wail).
/// </summary>
public class AbilityPickup : MonoBehaviour, IWorldInteractable
{
    [Header("Ability & Catalog")]
    [SerializeField] private AbilityId abilityId = AbilityId.GaleStep;
    [SerializeField] private AbilityCatalogSO catalog;
    [SerializeField] private bool checkPrerequisite = true;
    [SerializeField] private bool hideIfAlreadyOwned = false;
    [SerializeField] private string sharedGlobalFlagKey = "";

    [Header("Visuals & Prompt")]
    [SerializeField] private PromptMarker promptMarker;
    [SerializeField] private string promptActionText = "INSPECT";
    [SerializeField] private GameObject activeOrbVisual;
    [SerializeField] private WaveEffectControl whiteWaveEffect;
    [SerializeField] private SpriteRenderer missingPrereqIconRenderer;
    [SerializeField] private TMP_Text missingPrereqLabel;
    [SerializeField] private Collider2D triggerCollider;

    [Header("Audio & Wave (export_alt Shiny Item)")]
    [SerializeField] private AudioSource ambientLoopSource;
    [SerializeField] private SoundCue rejectCue;
    [SerializeField] private float waveInterval = 2.2f;
    [SerializeField] private float bobAmplitude = 0f;
    [SerializeField] private float bobSpeed = 2.4f;

    private bool isCollected;
    private bool isAcquiring;
    private float missingWarningTimer;
    private float waveTimer;
    private Vector3 baseOrbLocalPos;
    private bool hasCachedBasePos;

    public AbilityId AbilityId => abilityId;
    public bool IsCollected => isCollected;
    public int InteractionPriority => 20;

    private void Awake()
    {
        if (triggerCollider == null) triggerCollider = GetComponent<Collider2D>();
        if (triggerCollider != null) triggerCollider.isTrigger = true;

        if (activeOrbVisual != null)
        {
            baseOrbLocalPos = activeOrbVisual.transform.localPosition;
            hasCachedBasePos = true;
        }

        if (missingPrereqIconRenderer != null) missingPrereqIconRenderer.gameObject.SetActive(false);
        if (missingPrereqLabel != null) missingPrereqLabel.gameObject.SetActive(false);

        if (TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = isCollected;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                if (val) MarkCollectedImmediate();
            };
        }
    }

    private void Start()
    {
        if (!isCollected && !string.IsNullOrEmpty(sharedGlobalFlagKey) && SceneData.Instance.GetGlobalBool(sharedGlobalFlagKey))
        {
            MarkCollectedImmediate();
            return;
        }

        if (!isCollected && hideIfAlreadyOwned)
        {
            Player p = FindAnyObjectByType<Player>(FindObjectsInactive.Exclude);
            if (p != null && p.abilities != null && p.abilities.HasAbility(abilityId))
            {
                MarkCollectedImmediate();
                return;
            }
        }

        ApplyCatalogPreview();
    }

    private void Update()
    {
        if (activeOrbVisual != null && activeOrbVisual.activeSelf && hasCachedBasePos)
        {
            if (bobAmplitude > 0.0001f)
            {
                Vector3 p = baseOrbLocalPos;
                p.y += Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
                activeOrbVisual.transform.localPosition = p;
            }

            if (!isCollected && whiteWaveEffect != null)
            {
                waveTimer -= Time.deltaTime;
                if (waveTimer <= 0f)
                {
                    waveTimer = waveInterval;
                    whiteWaveEffect.gameObject.SetActive(false);
                    whiteWaveEffect.gameObject.SetActive(true);
                }
            }
        }

        if (missingWarningTimer > 0f)
        {
            missingWarningTimer -= Time.deltaTime;
            if (missingWarningTimer <= 0f)
            {
                if (missingPrereqIconRenderer != null) missingPrereqIconRenderer.gameObject.SetActive(false);
                if (missingPrereqLabel != null) missingPrereqLabel.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Configures ability and catalog programmatically (used by boss rewards or PlayMode tests).
    /// </summary>
    public void Configure(AbilityId targetId, AbilityCatalogSO abilityCatalog, bool enforcePrerequisite = true)
    {
        abilityId = targetId;
        catalog = abilityCatalog;
        checkPrerequisite = enforcePrerequisite;
        ApplyCatalogPreview();
    }

    public bool CanInteract(Player player)
    {
        return !isCollected && !isAcquiring && player != null && !player.IsAcquiringAbility;
    }

    public bool TryInteract(Player player)
    {
        if (!CanInteract(player)) return false;

        AbilityCatalogSO activeCatalog = catalog != null ? catalog : player.AbilityCatalog;

        if (checkPrerequisite && player.abilities != null && !player.abilities.MeetsPrerequisite(abilityId, activeCatalog, out AbilityId missing))
        {
            ShowMissingPrerequisiteFeedback(missing, activeCatalog);
            return false;
        }

        AbilityDisplayData data = activeCatalog != null
            ? activeCatalog.GetEntryOrDefault(abilityId)
            : new AbilityDisplayData
            {
                id = abilityId,
                displayName = abilityId.ToString(),
                categoryLabel = "ABILITY",
                acquireStyle = AbilityAcquireStyle.NormalItem,
                orbTintColor = Color.white,
                flashColor = Color.white
            };

        isAcquiring = true;
        player.SetNearInteractable(false, this);
        if (triggerCollider != null) triggerCollider.enabled = false;
        if (promptMarker != null) promptMarker.HideImmediate();
        if (whiteWaveEffect != null) whiteWaveEffect.gameObject.SetActive(false);
        if (activeOrbVisual != null) activeOrbVisual.SetActive(false);
        if (ambientLoopSource != null && ambientLoopSource.isPlaying) ambientLoopSource.Stop();

        bool started = player.BeginAbilityAcquire(abilityId, data, transform.position, MarkCollectedImmediate);
        if (!started)
        {
            isAcquiring = false;
            if (triggerCollider != null) triggerCollider.enabled = true;
            if (activeOrbVisual != null) activeOrbVisual.SetActive(true);
        }
        return started;
    }

    private void ShowMissingPrerequisiteFeedback(AbilityId missing, AbilityCatalogSO activeCatalog)
    {
        missingWarningTimer = 2.0f;
        AbilityDisplayData missingData = activeCatalog != null
            ? activeCatalog.GetEntryOrDefault(missing)
            : new AbilityDisplayData { id = missing, displayName = missing.ToString() };

        if (missingPrereqIconRenderer != null)
        {
            missingPrereqIconRenderer.sprite = missingData.icon;
            missingPrereqIconRenderer.gameObject.SetActive(missingData.icon != null);
        }

        if (missingPrereqLabel != null)
        {
            missingPrereqLabel.text = $"REQUIRES {missingData.displayName.ToUpperInvariant()}";
            missingPrereqLabel.gameObject.SetActive(true);
        }

        if (rejectCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(rejectCue, transform.position);
        }
    }

    private void MarkCollectedImmediate()
    {
        isCollected = true;
        isAcquiring = false;
        if (!string.IsNullOrEmpty(sharedGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(sharedGlobalFlagKey, true);
        }
        if (whiteWaveEffect != null) whiteWaveEffect.gameObject.SetActive(false);
        if (activeOrbVisual != null) activeOrbVisual.SetActive(false);
        if (promptMarker != null) promptMarker.HideImmediate();
        if (ambientLoopSource != null && ambientLoopSource.isPlaying) ambientLoopSource.Stop();
        if (triggerCollider != null) triggerCollider.enabled = false;
    }

    private void ApplyCatalogPreview()
    {
        // export_alt Shiny Item parity: keep the world pickup as a luminous white spark mote,
        // without previewing the ability icon in world space.
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isCollected || isAcquiring) return;
        Player player = other.GetComponent<Player>() ?? other.GetComponentInParent<Player>();
        if (player == null) return;

        player.SetNearInteractable(true, this);
        if (promptMarker != null)
        {
            promptMarker.SetActionLabel(promptActionText);
            promptMarker.Show();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        Player player = other.GetComponent<Player>() ?? other.GetComponentInParent<Player>();
        if (player == null) return;

        player.SetNearInteractable(false, this);
        if (promptMarker != null) promptMarker.Hide();
    }
}
