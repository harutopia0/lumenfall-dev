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
    [SerializeField] private SpriteRenderer bossDeathMaskRenderer;
    [SerializeField] private SpriteRenderer bossAuraRingRenderer;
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

    [Header("Gizmos")]
    [SerializeField] private bool showGizmos = true;

#if UNITY_EDITOR
    private static GUIStyle cachedGizmoLabelStyle;
#endif

    private bool isCollected;
    private bool isAcquiring;
    private float missingWarningTimer;
    private float waveTimer;
    private Vector3 baseOrbLocalPos;
    private bool hasCachedBasePos;

    private Sprite bossDeathMaskSprite;
    private Vector2 bossMaskOffset;
    private Color bossCoreColor = new Color(1f, 0.99f, 0.94f, 1f);
    private Color bossPrimaryColor = new Color(0.58f, 0.95f, 1f, 1f);
    private Color bossAccentColor = new Color(0.26f, 0.58f, 0.92f, 1f);

    public AbilityId AbilityId => abilityId;
    public Sprite BossDeathMaskSprite => bossDeathMaskSprite;
    public Vector3 OrbWorldPosition => activeOrbVisual != null ? activeOrbVisual.transform.position : transform.position;
    public bool IsCollected => isCollected;
    public int InteractionPriority => 20;

    private void OnValidate()
    {
#if UNITY_EDITOR
        if (promptMarker != null)
        {
            promptMarker.SetActionLabel(promptActionText);
        }
#endif
    }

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
            activeOrbVisual.transform.localPosition = baseOrbLocalPos;

            float yOff = (bobAmplitude > 0.0001f) ? Mathf.Sin(Time.time * bobSpeed) * bobAmplitude : 0f;

            if (bossDeathMaskSprite != null && bossDeathMaskRenderer != null)
            {
                bossDeathMaskRenderer.transform.localPosition = new Vector3(bossMaskOffset.x, bossMaskOffset.y + yOff, -0.001f);
            }

            if (bossDeathMaskSprite != null && bossAuraRingRenderer != null && bossAuraRingRenderer.gameObject.activeSelf)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.6f);
                float ringScale = Mathf.Lerp(0.68f, 0.75f, pulse);
                bossAuraRingRenderer.transform.localPosition = new Vector3(0f, yOff, 0.002f);
                bossAuraRingRenderer.transform.localScale = new Vector3(ringScale, ringScale, 1f);
                bossAuraRingRenderer.color = new Color(bossPrimaryColor.r, bossPrimaryColor.g, bossPrimaryColor.b, Mathf.Lerp(0.55f, 0.85f, pulse));
            }

            if (!isCollected && whiteWaveEffect != null)
            {
                waveTimer -= Time.deltaTime;
                if (waveTimer <= 0f)
                {
                    waveTimer = waveInterval;
                    if (bossDeathMaskSprite != null)
                    {
                        whiteWaveEffect.SetTintColor(bossPrimaryColor);
                    }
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

    /// <summary>
    /// Displays a bobbing Boss Death Mask sprite inside the hollow luminous pickup aura (for Echo bosses).
    /// </summary>
    public void SetBossDeathMaskVisual(Sprite maskSprite)
    {
        SetBossDeathMaskVisual(
            maskSprite,
            Vector2.zero,
            new Color(1f, 0.99f, 0.94f, 1f),
            new Color(0.58f, 0.95f, 1f, 1f),
            new Color(0.26f, 0.58f, 0.92f, 1f));
    }

    public void SetBossDeathMaskVisual(Sprite maskSprite, Vector2 visualOffset, Color coreColor, Color primaryColor, Color accentColor)
    {
        bossDeathMaskSprite = maskSprite;
        bossMaskOffset = visualOffset;
        bossCoreColor = coreColor;
        bossPrimaryColor = primaryColor;
        bossAccentColor = accentColor;

        if (maskSprite == null)
        {
            if (bossDeathMaskRenderer != null) bossDeathMaskRenderer.gameObject.SetActive(false);
            if (bossAuraRingRenderer != null) bossAuraRingRenderer.gameObject.SetActive(false);
            if (activeOrbVisual != null)
            {
                if (activeOrbVisual.TryGetComponent(out SpriteRenderer orbSr)) orbSr.enabled = true;
                if (activeOrbVisual.TryGetComponent(out Animator orbAnim)) orbAnim.enabled = true;
            }
            if (whiteWaveEffect != null) whiteWaveEffect.SetTintColor(Color.white);
            return;
        }

        if (activeOrbVisual != null)
        {
            if (activeOrbVisual.TryGetComponent(out SpriteRenderer orbSr)) orbSr.enabled = false;
            if (activeOrbVisual.TryGetComponent(out Animator orbAnim)) orbAnim.enabled = false;

            if (bossDeathMaskRenderer == null)
            {
                Transform existing = activeOrbVisual.transform.Find("DeathMaskVisual");
                GameObject go = existing != null ? existing.gameObject : new GameObject("DeathMaskVisual");
                go.transform.SetParent(activeOrbVisual.transform, false);
                go.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
                bossDeathMaskRenderer = go.GetComponent<SpriteRenderer>();
                if (bossDeathMaskRenderer == null) bossDeathMaskRenderer = go.AddComponent<SpriteRenderer>();
                bossDeathMaskRenderer.sortingLayerName = "Gameplay";
                bossDeathMaskRenderer.sortingOrder = 0;
            }

            if (bossAuraRingRenderer == null)
            {
                Transform existingRing = activeOrbVisual.transform.Find("BossAuraRing");
                GameObject ringGo = existingRing != null ? existingRing.gameObject : new GameObject("BossAuraRing");
                ringGo.transform.SetParent(activeOrbVisual.transform, false);
                ringGo.transform.localPosition = new Vector3(0f, 0f, 0.002f);
                ringGo.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
                bossAuraRingRenderer = ringGo.GetComponent<SpriteRenderer>();
                if (bossAuraRingRenderer == null) bossAuraRingRenderer = ringGo.AddComponent<SpriteRenderer>();
                bossAuraRingRenderer.sortingLayerName = "Gameplay";
                bossAuraRingRenderer.sortingOrder = 0;
                if (whiteWaveEffect != null && whiteWaveEffect.TryGetComponent(out SpriteRenderer waveSr))
                {
                    bossAuraRingRenderer.sprite = waveSr.sprite;
                    bossAuraRingRenderer.sharedMaterial = waveSr.sharedMaterial;
                }
            }
        }

        if (bossDeathMaskRenderer != null)
        {
            bossDeathMaskRenderer.sprite = maskSprite;
            bossDeathMaskRenderer.transform.localPosition = new Vector3(bossMaskOffset.x, bossMaskOffset.y, -0.001f);
            bossDeathMaskRenderer.gameObject.SetActive(true);
        }

        if (bossAuraRingRenderer != null)
        {
            bossAuraRingRenderer.color = new Color(bossPrimaryColor.r, bossPrimaryColor.g, bossPrimaryColor.b, 0.72f);
            bossAuraRingRenderer.gameObject.SetActive(true);
        }

        if (whiteWaveEffect != null)
        {
            whiteWaveEffect.SetTintColor(bossPrimaryColor);
        }

        bobAmplitude = 0.09f;
        bobSpeed = 2.2f;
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
        Vector3 orbWorldPos = OrbWorldPosition;
        if (activeOrbVisual != null) activeOrbVisual.SetActive(false);
        if (ambientLoopSource != null && ambientLoopSource.isPlaying) ambientLoopSource.Stop();

        ArenaPresentationConfig cfg = ArenaPresentationService.Current;
        if (cfg != null && cfg.defaultDeathMaskDissolveVfxPrefab != null)
        {
            GameObject vfxGo = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(cfg.defaultDeathMaskDissolveVfxPrefab, orbWorldPos, Quaternion.identity)
                : Instantiate(cfg.defaultDeathMaskDissolveVfxPrefab, orbWorldPos, Quaternion.identity);

            if (vfxGo != null && vfxGo.TryGetComponent(out DeathMaskDissolveVFX dissolve))
            {
                if (bossDeathMaskSprite != null)
                {
                    dissolve.Play(bossDeathMaskSprite, player, bossCoreColor, bossPrimaryColor, bossAccentColor, bossMaskOffset);
                }
                else
                {
                    Color core = Color.white;
                    Color primary = data.orbTintColor.a > 0.01f ? data.orbTintColor : new Color(0.75f, 0.96f, 1f, 1f);
                    Color accent = data.flashColor.a > 0.01f ? data.flashColor : new Color(0.95f, 0.90f, 0.72f, 1f);
                    bool spawnMotes = data.acquireStyle == AbilityAcquireStyle.NormalItem;
                    dissolve.PlayOrbShatter(player, core, primary, accent, spawnMotes);
                }
            }
        }

        bool started = player.BeginAbilityAcquire(abilityId, data, orbWorldPos, MarkCollectedImmediate);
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
        Player player = other.GetComponent<Player>();
        if (player == null) player = other.GetComponentInParent<Player>();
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
        Player player = other.GetComponent<Player>();
        if (player == null) player = other.GetComponentInParent<Player>();
        if (player == null) return;

        player.SetNearInteractable(false, this);
        if (promptMarker != null) promptMarker.Hide();
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;
        DrawAbilityGizmos(selected: false);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;
        DrawAbilityGizmos(selected: true);
    }

    private void DrawAbilityGizmos(bool selected)
    {
        Color baseColor = new Color(1f, 0.88f, 0.25f, 1f);
        Color wireColor = new Color(baseColor.r, baseColor.g, baseColor.b, selected ? 1f : 0.9f);
        Color fillColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0.16f);

        Collider2D col = triggerCollider != null ? triggerCollider : GetComponent<Collider2D>();
        Vector3 center = TriggerGizmoDrawer.DrawTriggerGizmo(transform, col, wireColor, fillColor, selected, null, wireColor);

#if UNITY_EDITOR
        if (UnityEditor.SceneView.currentDrawingSceneView != null)
        {
            if (cachedGizmoLabelStyle == null)
            {
                cachedGizmoLabelStyle = new GUIStyle
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }

            cachedGizmoLabelStyle.normal.textColor = wireColor;
            string labelText = $"[ABILITY] {abilityId}";
            float halfHeight = col != null ? col.bounds.extents.y : 0.5f;
            Vector3 labelPos = center + Vector3.up * (halfHeight + 0.55f);
            UnityEditor.Handles.Label(labelPos, labelText, cachedGizmoLabelStyle);
        }
#endif
    }
}
