using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Lumenfall.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Full-screen modal popup matching export_alt's spell/ability information screen:
/// fades in a dark backdrop, shows the custom fantasy icon, ability name, category, description,
/// control hint, and waits for confirm input before publishing <see cref="AbilityAcquirePopupClosedEvent"/>.
/// </summary>
public class AbilityAcquirePopupController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup rootCanvasGroup;
    [SerializeField] private GameObject contentRoot;
    [SerializeField] private Image iconImage;
    [SerializeField] private Image iconGlowImage;
    [SerializeField] private TMP_Text categoryText;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text controlHintText;
    [SerializeField] private TMP_Text continuePromptText;

    [Header("Timing & Audio")]
    [SerializeField] private float fadeInDuration = 0.25f;
    [SerializeField] private float fadeOutDuration = 0.20f;
    [SerializeField] private float minDisplayDuration = 0.60f;
    [SerializeField] private SoundCue openSoundCue;
    [SerializeField] private SoundCue confirmSoundCue;

    private AbilityId activeAbilityId;
    private bool isOpen;
    private bool isClosing;
    private float openElapsed;
    private float closeElapsed;

    public bool IsOpen => isOpen;
    public bool CanDismiss => isOpen && !isClosing && openElapsed >= minDisplayDuration;

    private void Awake()
    {
        HideImmediate();
    }

    private void OnEnable()
    {
        EventBus.Subscribe<AbilityAcquirePopupRequestedEvent>(OnPopupRequested);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<AbilityAcquirePopupRequestedEvent>(OnPopupRequested);
    }

    /// <summary>
    /// Programmatically binds UI references for Editor canvas builders and automated tests.
    /// </summary>
    public void ConfigureReferences(
        CanvasGroup canvasGroup,
        GameObject root,
        Image icon,
        Image glow,
        TMP_Text category,
        TMP_Text title,
        TMP_Text description,
        TMP_Text controlHint,
        TMP_Text continuePrompt)
    {
        rootCanvasGroup = canvasGroup;
        contentRoot = root;
        iconImage = icon;
        iconGlowImage = glow;
        categoryText = category;
        titleText = title;
        descriptionText = description;
        controlHintText = controlHint;
        continuePromptText = continuePrompt;
        HideImmediate();
    }

    /// <summary>
    /// Minimal container binding for headless PlayMode tests without TMP assembly dependencies.
    /// </summary>
    public void ConfigureBasicForTest(CanvasGroup canvasGroup, GameObject root)
    {
        rootCanvasGroup = canvasGroup;
        contentRoot = root;
        HideImmediate();
    }

    /// <summary>
    /// Assigns open and confirm audio cues from Editor builder scripts.
    /// </summary>
    public void ConfigureAudio(SoundCue openCue, SoundCue confirmCue)
    {
        openSoundCue = openCue;
        confirmSoundCue = confirmCue;
    }

    private void OnPopupRequested(AbilityAcquirePopupRequestedEvent evt)
    {
        Show(evt.AbilityId, evt.DisplayData);
    }

    /// <summary>
    /// Displays the popup for <paramref name="abilityId"/> using <paramref name="data"/>.
    /// </summary>
    public void Show(AbilityId abilityId, AbilityDisplayData data)
    {
        activeAbilityId = abilityId;
        isOpen = true;
        isClosing = false;
        openElapsed = 0f;
        closeElapsed = 0f;

        if (contentRoot != null) contentRoot.SetActive(true);
        if (rootCanvasGroup != null)
        {
            rootCanvasGroup.alpha = 0f;
            rootCanvasGroup.blocksRaycasts = true;
            rootCanvasGroup.interactable = true;
        }

        if (iconImage != null)
        {
            iconImage.sprite = data.icon;
            iconImage.enabled = data.icon != null;
            iconImage.preserveAspect = true;
        }

        if (iconGlowImage != null)
        {
            Color c = data.orbTintColor.a > 0.01f ? data.orbTintColor : Color.white;
            c.a = 0.35f;
            iconGlowImage.color = c;
        }

        if (categoryText != null) categoryText.text = string.IsNullOrEmpty(data.categoryLabel) ? "ABILITY" : data.categoryLabel.ToUpperInvariant();
        if (titleText != null) titleText.text = string.IsNullOrEmpty(data.displayName) ? abilityId.ToString() : data.displayName;
        if (descriptionText != null) descriptionText.text = data.description ?? string.Empty;
        if (controlHintText != null) controlHintText.text = data.controlHint ?? string.Empty;
        if (continuePromptText != null) continuePromptText.text = "PRESS JUMP / ATTACK / ENTER TO CONTINUE";

        if (openSoundCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(openSoundCue);
        }
    }

    /// <summary>
    /// Begins closing the popup and notifies listeners once fade-out finishes.
    /// </summary>
    public void Dismiss(bool forceImmediate = false)
    {
        if (!isOpen || isClosing) return;
        if (!forceImmediate && openElapsed < minDisplayDuration) return;

        if (confirmSoundCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(confirmSoundCue);
        }

        if (forceImmediate || fadeOutDuration <= 0.01f)
        {
            CompleteClose();
            return;
        }

        isClosing = true;
        closeElapsed = 0f;
    }

    private void Update()
    {
        if (!isOpen) return;

        float dt = Time.unscaledDeltaTime;

        if (isClosing)
        {
            closeElapsed += dt;
            float t = fadeOutDuration > 0.001f ? Mathf.Clamp01(closeElapsed / fadeOutDuration) : 1f;
            if (rootCanvasGroup != null) rootCanvasGroup.alpha = 1f - t;
            if (t >= 1f)
            {
                CompleteClose();
            }
            return;
        }

        openElapsed += dt;
        float fadeT = fadeInDuration > 0.001f ? Mathf.Clamp01(openElapsed / fadeInDuration) : 1f;
        if (rootCanvasGroup != null) rootCanvasGroup.alpha = fadeT;

        if (iconImage != null)
        {
            float pulse = 1f + Mathf.Sin(openElapsed * 2.8f) * 0.035f;
            iconImage.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
        }

        if (continuePromptText != null)
        {
            float promptAlpha = openElapsed >= minDisplayDuration
                ? Mathf.Lerp(0.45f, 1f, (Mathf.Sin(openElapsed * 4.5f) + 1f) * 0.5f)
                : 0f;
            Color c = continuePromptText.color;
            c.a = promptAlpha;
            continuePromptText.color = c;
        }

        if (CanDismiss && WasConfirmPressedThisFrame())
        {
            Dismiss();
        }
    }

    private void CompleteClose()
    {
        AbilityId closedId = activeAbilityId;
        HideImmediate();
        EventBus.Publish(new AbilityAcquirePopupClosedEvent(closedId));
    }

    private void HideImmediate()
    {
        isOpen = false;
        isClosing = false;
        activeAbilityId = AbilityId.None;
        if (rootCanvasGroup != null)
        {
            rootCanvasGroup.alpha = 0f;
            rootCanvasGroup.blocksRaycasts = false;
            rootCanvasGroup.interactable = false;
        }
        if (contentRoot != null) contentRoot.SetActive(false);
    }

    private static bool WasConfirmPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && (
            Keyboard.current.enterKey.wasPressedThisFrame
            || Keyboard.current.numpadEnterKey.wasPressedThisFrame
            || Keyboard.current.spaceKey.wasPressedThisFrame
            || Keyboard.current.zKey.wasPressedThisFrame
            || Keyboard.current.jKey.wasPressedThisFrame
            || Keyboard.current.kKey.wasPressedThisFrame
            || Keyboard.current.escapeKey.wasPressedThisFrame))
        {
            return true;
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            return true;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0))
        {
            return true;
        }
#endif
        return false;
    }
}
