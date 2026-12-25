using System.Collections;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Floating Boss Death Mask reward spawned for non-skill <see cref="Boss_LumenDouble"/> encounters
/// (Guardian and Finale). Bobs smoothly inside a stationary hollow luminous ring aura; inspecting it keeps
/// the player free to move while shattering the mask into 3-tone homing light motes that refill missing HP
/// and grant +1 Max Mask via <see cref="Player_Health.AddMaxMask"/>.
/// </summary>
public class MaxMaskPickup : MonoBehaviour, IWorldInteractable
{
    private static readonly Color DefaultCoreColor = new Color(1f, 0.99f, 0.94f, 1f);
    private static readonly Color DefaultPrimaryColor = new Color(0.58f, 0.95f, 1f, 1f);
    private static readonly Color DefaultAccentColor = new Color(0.26f, 0.58f, 0.92f, 1f);

    [Header("Persistence")]
    [SerializeField] private string sharedGlobalFlagKey = "";

    [Header("Visuals & Prompt")]
    [SerializeField] private PromptMarker promptMarker;
    [SerializeField] private string promptActionText = "INSPECT";
    [SerializeField] private GameObject activeOrbVisual;
    [SerializeField] private SpriteRenderer deathMaskRenderer;
    [SerializeField] private SpriteRenderer auraRingRenderer;
    [SerializeField] private WaveEffectControl whiteWaveEffect;
    [SerializeField] private Collider2D triggerCollider;
    [SerializeField] private float waveInterval = 2.2f;
    [SerializeField] private float bobAmplitude = 0.09f;
    [SerializeField] private float bobSpeed = 2.2f;

    [Header("Audio")]
    [SerializeField] private AudioSource ambientLoopSource;

    private bool isCollected;
    private bool isAcquiring;
    private bool rewardGranted;
    private float waveTimer;
    private Vector3 baseOrbLocalPos;
    private bool hasCachedBasePos;
    private Sprite maskSprite;
    private Player pendingPlayer;
    private Vector2 maskVisualOffset;
    private Color coreColor = DefaultCoreColor;
    private Color primaryColor = DefaultPrimaryColor;
    private Color accentColor = DefaultAccentColor;

    public bool IsCollected => isCollected;
    public int InteractionPriority => 22;
    public string SharedGlobalFlagKey => sharedGlobalFlagKey;
    public Vector3 OrbWorldPosition => activeOrbVisual != null ? activeOrbVisual.transform.position : transform.position;

    private void Awake()
    {
        if (triggerCollider == null) triggerCollider = GetComponent<Collider2D>();
        if (triggerCollider != null) triggerCollider.isTrigger = true;

        if (activeOrbVisual != null)
        {
            baseOrbLocalPos = activeOrbVisual.transform.localPosition;
            hasCachedBasePos = true;
            DisableCenterOrbDot();
        }
    }

    private void Start()
    {
        if (!string.IsNullOrEmpty(sharedGlobalFlagKey) && SceneData.Instance.GetGlobalBool(sharedGlobalFlagKey))
        {
            MarkCollectedImmediate();
        }
    }

    private void OnDisable()
    {
        if (isAcquiring && !rewardGranted && pendingPlayer != null)
        {
            GrantMaxMaskReward(pendingPlayer);
        }
    }

    public void Configure(string globalFlagKey, Sprite bossMaskSprite)
    {
        Configure(globalFlagKey, bossMaskSprite, Vector2.zero, DefaultCoreColor, DefaultPrimaryColor, DefaultAccentColor);
    }

    public void Configure(string globalFlagKey, Sprite bossMaskSprite, Vector2 visualOffset, Color core, Color primary, Color accent)
    {
        sharedGlobalFlagKey = globalFlagKey;
        maskVisualOffset = visualOffset;
        coreColor = core;
        primaryColor = primary;
        accentColor = accent;
        SetDeathMaskVisual(bossMaskSprite);

        if (whiteWaveEffect != null)
        {
            whiteWaveEffect.SetTintColor(primaryColor);
        }
        if (auraRingRenderer != null)
        {
            auraRingRenderer.color = new Color(primaryColor.r, primaryColor.g, primaryColor.b, 0.72f);
        }

        if (!string.IsNullOrEmpty(sharedGlobalFlagKey) && SceneData.Instance.GetGlobalBool(sharedGlobalFlagKey))
        {
            MarkCollectedImmediate();
        }
    }

    public void SetDeathMaskVisual(Sprite sprite)
    {
        maskSprite = sprite;
        DisableCenterOrbDot();

        if (deathMaskRenderer != null)
        {
            deathMaskRenderer.sprite = sprite;
            deathMaskRenderer.transform.localPosition = new Vector3(maskVisualOffset.x, maskVisualOffset.y, -0.001f);
            deathMaskRenderer.gameObject.SetActive(sprite != null);
        }
        if (auraRingRenderer != null)
        {
            auraRingRenderer.gameObject.SetActive(sprite != null);
        }
    }

    private void DisableCenterOrbDot()
    {
        if (activeOrbVisual == null) return;
        if (activeOrbVisual.TryGetComponent(out SpriteRenderer orbSr))
        {
            orbSr.enabled = false;
        }
        if (activeOrbVisual.TryGetComponent(out Animator orbAnim))
        {
            orbAnim.enabled = false;
        }
    }

    private void Update()
    {
        if (isCollected || isAcquiring) return;

        if (activeOrbVisual != null && activeOrbVisual.activeSelf && hasCachedBasePos)
        {
            activeOrbVisual.transform.localPosition = baseOrbLocalPos;

            float yOff = (bobAmplitude > 0.0001f) ? Mathf.Sin(Time.time * bobSpeed) * bobAmplitude : 0f;

            if (deathMaskRenderer != null)
            {
                deathMaskRenderer.transform.localPosition = new Vector3(maskVisualOffset.x, maskVisualOffset.y + yOff, -0.001f);
            }

            if (auraRingRenderer != null && auraRingRenderer.gameObject.activeSelf)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.6f);
                float ringScale = Mathf.Lerp(0.68f, 0.75f, pulse);
                auraRingRenderer.transform.localPosition = new Vector3(0f, yOff, 0.002f);
                auraRingRenderer.transform.localScale = new Vector3(ringScale, ringScale, 1f);
                auraRingRenderer.color = new Color(primaryColor.r, primaryColor.g, primaryColor.b, Mathf.Lerp(0.55f, 0.85f, pulse));
            }

            if (whiteWaveEffect != null)
            {
                waveTimer -= Time.deltaTime;
                if (waveTimer <= 0f)
                {
                    waveTimer = waveInterval;
                    whiteWaveEffect.SetTintColor(primaryColor);
                    whiteWaveEffect.gameObject.SetActive(false);
                    whiteWaveEffect.gameObject.SetActive(true);
                }
            }
        }
    }

    public bool CanInteract(Player player)
    {
        return !isCollected && !isAcquiring && player != null && !player.IsAcquiringAbility;
    }

    public bool TryInteract(Player player)
    {
        if (!CanInteract(player)) return false;

        isAcquiring = true;
        rewardGranted = false;
        pendingPlayer = player;
        player.SetNearInteractable(false, this);

        if (triggerCollider != null) triggerCollider.enabled = false;
        if (promptMarker != null) promptMarker.HideImmediate();
        if (whiteWaveEffect != null) whiteWaveEffect.gameObject.SetActive(false);
        if (ambientLoopSource != null && ambientLoopSource.isPlaying) ambientLoopSource.Stop();

        Vector3 orbWorldPos = OrbWorldPosition;
        if (activeOrbVisual != null) activeOrbVisual.SetActive(false);

        ArenaPresentationConfig cfg = ArenaPresentationService.Current;
        if (cfg != null && cfg.defaultHeartPieceCollectCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(cfg.defaultHeartPieceCollectCue);
        }
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Average));

        bool dissolveSpawned = false;
        if (cfg != null && cfg.defaultDeathMaskDissolveVfxPrefab != null)
        {
            GameObject vfxGo = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(cfg.defaultDeathMaskDissolveVfxPrefab, orbWorldPos, Quaternion.identity)
                : Instantiate(cfg.defaultDeathMaskDissolveVfxPrefab, orbWorldPos, Quaternion.identity);
            if (vfxGo != null && vfxGo.TryGetComponent(out DeathMaskDissolveVFX dissolve))
            {
                dissolveSpawned = true;
                dissolve.Play(maskSprite, player, coreColor, primaryColor, accentColor, maskVisualOffset);
            }
        }

        if (gameObject.activeInHierarchy)
        {
            StartCoroutine(CollectAndGrantRoutine(player, dissolveSpawned ? 0.93f : 0.15f));
        }
        else
        {
            GrantMaxMaskReward(player);
            MarkCollectedImmediate();
        }

        return true;
    }

    private IEnumerator CollectAndGrantRoutine(Player player, float absorbWait)
    {
        yield return new WaitForSeconds(absorbWait);

        ArenaPresentationConfig cfg = ArenaPresentationService.Current;
        if (player != null)
        {
            Vector3 pPos = player.transform.position;
            if (cfg != null && cfg.defaultRewardConvergeBurstPrefab != null)
            {
                Vector3 burstPos = new Vector3(pPos.x, pPos.y, pPos.z - 0.02f);
                if (PoolManager.HasInstance) PoolManager.Instance.Spawn(cfg.defaultRewardConvergeBurstPrefab, burstPos, Quaternion.identity);
                else Instantiate(cfg.defaultRewardConvergeBurstPrefab, burstPos, Quaternion.identity);
            }
            if (cfg != null && cfg.defaultRewardConvergeCue.IsValid && AudioManager.HasInstance)
            {
                AudioManager.Instance.Play2D(cfg.defaultRewardConvergeCue);
            }
            EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Small));

            if (cfg != null && cfg.defaultRewardLightStreamPrefab != null)
            {
                GameObject moverGo = PoolManager.HasInstance
                    ? PoolManager.Instance.Spawn(cfg.defaultRewardLightStreamPrefab, pPos, Quaternion.identity)
                    : Instantiate(cfg.defaultRewardLightStreamPrefab, pPos, Quaternion.identity);
                if (moverGo != null && moverGo.TryGetComponent(out BossRewardLightStreamVFX stream))
                {
                    Vector3 hudTarget = pPos + new Vector3(-5.5f, 6.2f, 0f);
                    stream.LaunchWithPalette(pPos, new Vector3(-1.5f, 2.5f, 0f), hudTarget, 0.65f, coreColor, primaryColor, accentColor);
                }
            }
            if (cfg != null && cfg.defaultHudMoverCue.IsValid && AudioManager.HasInstance)
            {
                AudioManager.Instance.Play2D(cfg.defaultHudMoverCue);
            }

            if (player.health != null)
            {
                int guard = 0;
                while (player.health.CanHeal() && guard++ < 10)
                {
                    player.health.Heal(1);
                    yield return new WaitForSeconds(0.15f);
                }
            }
        }

        GrantMaxMaskReward(player);
        MarkCollectedImmediate();
    }

    private void GrantMaxMaskReward(Player player)
    {
        if (rewardGranted) return;
        rewardGranted = true;

        if (!string.IsNullOrEmpty(sharedGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(sharedGlobalFlagKey, true);
        }

        if (player != null && player.health != null)
        {
            player.health.AddMaxMask(1);
        }

        ArenaPresentationConfig cfg = ArenaPresentationService.Current;
        if (cfg != null && cfg.defaultFinalHeartPieceCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(cfg.defaultFinalHeartPieceCue);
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
        gameObject.SetActive(false);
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
}
