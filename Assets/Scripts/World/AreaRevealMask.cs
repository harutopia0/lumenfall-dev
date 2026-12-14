using System.Collections;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Hollow Knight-style area darkness mask (<c>MaskerBlackout</c> parity) that conceals an
/// arena interior from adjacent corridors and fades out smoothly when the player enters.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class AreaRevealMask : MonoBehaviour
{
    [Header("Mask Visuals")]
    [SerializeField] private SpriteRenderer[] maskRenderers;
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private LayerMask whatIsPlayer;

    [Header("Encounter Sync")]
    [SerializeField] private ArenaEncounterController linkedEncounter;
    [SerializeField] private bool hideImmediatelyIfEncounterCleared = true;
    [SerializeField] private bool oneShotReveal = true;
    [SerializeField] private bool disableVisualsWhenRevealed = true;

    private BoxCollider2D triggerBox;
    private Coroutine fadeRoutine;
    private bool isRevealed;
    private float currentAlpha = 1f;

    /// <summary>Gets whether the area mask has been triggered to reveal.</summary>
    public bool IsRevealed => isRevealed;

    /// <summary>Gets the current normalized opacity of the darkness mask in [0, 1].</summary>
    public float CurrentAlpha => currentAlpha;

    private void Awake()
    {
        triggerBox = GetComponent<BoxCollider2D>();
        if (triggerBox != null)
        {
            triggerBox.isTrigger = true;
        }

        if (maskRenderers == null || maskRenderers.Length == 0)
        {
            maskRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        if (whatIsPlayer == 0)
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0)
            {
                whatIsPlayer = 1 << playerLayer;
            }
        }

        ApplyAlpha(1f);
    }

    private void OnEnable()
    {
        EventBus.Subscribe<BossEncounterStartedEvent>(OnBossEncounterStarted);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<BossEncounterStartedEvent>(OnBossEncounterStarted);
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }
    }

    private void Start()
    {
        if (hideImmediatelyIfEncounterCleared && linkedEncounter != null && linkedEncounter.IsCompleted)
        {
            Reveal(immediate: true);
            return;
        }

        if (triggerBox != null)
        {
            Player player = FindAnyObjectByType<Player>(FindObjectsInactive.Exclude);
            if (player != null && triggerBox.bounds.Contains(player.transform.position))
            {
                Reveal(immediate: true);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            Reveal(immediate: false);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!oneShotReveal && IsPlayer(other))
        {
            Conceal(immediate: false);
        }
    }

    private void OnBossEncounterStarted(BossEncounterStartedEvent _)
    {
        if (linkedEncounter != null && linkedEncounter.IsActive)
        {
            Reveal(immediate: false);
        }
    }

    /// <summary>
    /// Reveals the arena interior by fading the darkness mask out (or hiding immediately).
    /// </summary>
    public void Reveal(bool immediate = false)
    {
        if (isRevealed && (!immediate || currentAlpha <= 0.001f)) return;
        isRevealed = true;
        StartFade(0f, immediate);
    }

    /// <summary>
    /// Conceals the arena interior by fading the darkness mask back in (or showing immediately).
    /// </summary>
    public void Conceal(bool immediate = false)
    {
        if (!isRevealed && (!immediate || currentAlpha >= 0.999f)) return;
        isRevealed = false;
        StartFade(1f, immediate);
    }

    private void StartFade(float targetAlpha, bool immediate)
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        if (immediate || fadeDuration <= 0f || !gameObject.activeInHierarchy)
        {
            ApplyAlpha(targetAlpha);
            return;
        }

        fadeRoutine = StartCoroutine(FadeToRoutine(targetAlpha));
    }

    private IEnumerator FadeToRoutine(float targetAlpha)
    {
        float startAlpha = currentAlpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            ApplyAlpha(Mathf.Lerp(startAlpha, targetAlpha, t));
            yield return null;
        }

        ApplyAlpha(targetAlpha);
        fadeRoutine = null;
    }

    private void ApplyAlpha(float alpha)
    {
        currentAlpha = Mathf.Clamp01(alpha);
        if (maskRenderers == null) return;

        bool shouldEnable = !disableVisualsWhenRevealed || currentAlpha > 0.001f;
        for (int i = 0; i < maskRenderers.Length; i++)
        {
            SpriteRenderer sr = maskRenderers[i];
            if (sr == null) continue;

            Color c = sr.color;
            c.a = currentAlpha;
            sr.color = c;
            sr.enabled = shouldEnable;
        }
    }

    private bool IsPlayer(Collider2D other)
    {
        if (other == null) return false;
        if (other.CompareTag("Player")) return true;
        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player")) return true;
        return whatIsPlayer != 0 && (whatIsPlayer & (1 << other.gameObject.layer)) != 0;
    }
}
