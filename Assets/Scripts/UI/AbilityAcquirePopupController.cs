using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Lumenfall.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Original Lumenfall Widescreen Ribbon Banner ability acquire popup (Ori / Ender Lilies style):
/// subtle full-screen dim, sleek horizontal obsidian ribbon with crystal borders, left diamond crest
/// containing the luminous skill icon, right-aligned category + Trajan title + tapered divider +
/// chamfered keycap + Perpetua description, and bottom-right pulsing diamond continue prompt.
/// </summary>
public class AbilityAcquirePopupController : MonoBehaviour
{
    [Header("Stage Groups")]
    [SerializeField] private CanvasGroup bgCanvasGroup;
    [SerializeField] private GameObject contentRoot;
    [SerializeField] private CanvasGroup ribbonCanvasGroup;
    [SerializeField] private RectTransform ribbonRect;
    [SerializeField] private CanvasGroup emblemGroup;
    [SerializeField] private CanvasGroup textGroup;
    [SerializeField] private CanvasGroup msg2Group;
    [SerializeField] private CanvasGroup stopGroup;
    [SerializeField] private Image stopImage;

    [Header("Accent-Tinted Ribbon Visuals")]
    [SerializeField] private Image ribbonBandImage;
    [SerializeField] private Image ribbonTopBorderImage;
    [SerializeField] private Image ribbonBottomBorderImage;
    [SerializeField] private Image topCrestImage;
    [SerializeField] private Image bottomCrestImage;
    [SerializeField] private Image emblemWingsImage;
    [SerializeField] private Image emblemGlowImage;
    [SerializeField] private Image emblemFrameImage;
    [SerializeField] private Image dividerImage;
    [SerializeField] private Image categoryDotImage;
    [SerializeField] private Image categoryDotRightImage;
    [SerializeField] private Image continueDotImage;
    [SerializeField] private Image continueDotRightImage;

    [Header("Climax Flash Overlay")]
    [SerializeField] private Image whiteFlashImage;

    [Header("Content Elements")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text categoryText;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private RectTransform promptRowRect;
    [SerializeField] private TMP_Text pressText;
    [SerializeField] private RectTransform buttonKeycapRect;
    [SerializeField] private LayoutElement buttonKeycapLayoutElement;
    [SerializeField] private Image buttonKeycapImage;
    [SerializeField] private TMP_Text buttonKeycapLabel;
    [SerializeField] private TMP_Text msg1Text;
    [SerializeField] private TMP_Text msg2Text;
    [SerializeField] private TMP_Text continueText;

    [Header("Timing & Audio (Snappy Dark Card Flow)")]
    [SerializeField] private float bgFadeInDuration = 0.20f;
    [SerializeField] private float ribbonExpandDuration = 0.24f;
    [SerializeField] private float emblemDelay = 0.05f;
    [SerializeField] private float emblemDuration = 0.20f;
    [SerializeField] private float textDelay = 0.08f;
    [SerializeField] private float textDuration = 0.22f;
    [SerializeField] private float msg2Delay = 0.14f;
    [SerializeField] private float msg2Duration = 0.22f;
    [SerializeField] private float stopStageDelay = 0.45f;
    [SerializeField] private float stopStageDuration = 0.18f;
    [SerializeField] private float fadeOutDuration = 0.22f;
    [SerializeField] private float minDisplayDuration = 0.50f;
    [SerializeField] private SoundCue openSoundCue;
    [SerializeField] private SoundCue confirmSoundCue;

    private AbilityId activeAbilityId;
    private bool isOpen;
    private bool isClosing;
    private float openElapsed;
    private float closeElapsed;

    // Climax flash state
    private bool flashActive;
    private float flashElapsed;
    private float flashDuration = 0.45f;
    private float flashPeakAlpha = 0.78f;
    private Color flashColor = Color.white;

    public bool IsOpen => isOpen;
    public bool CanDismiss => isOpen && !isClosing && openElapsed >= minDisplayDuration;

    private void Awake()
    {
        HideImmediate();
        if (whiteFlashImage != null)
        {
            Color c = whiteFlashImage.color;
            c.a = 0f;
            whiteFlashImage.color = c;
            whiteFlashImage.raycastTarget = false;
        }
    }

    private void OnEnable()
    {
        EventBus.Subscribe<AbilityAcquirePopupRequestedEvent>(OnPopupRequested);
        EventBus.Subscribe<AbilityAcquireFlashEvent>(OnFlashRequested);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<AbilityAcquirePopupRequestedEvent>(OnPopupRequested);
        EventBus.Unsubscribe<AbilityAcquireFlashEvent>(OnFlashRequested);
    }

    /// <summary>
    /// Binds all Widescreen Ribbon Banner UI references from Editor builder.
    /// </summary>
    public void ConfigureRibbonReferences(
        CanvasGroup bgGroup,
        GameObject root,
        CanvasGroup ribbonCg,
        RectTransform ribbonRt,
        Image ribbonBand,
        Image topBorder,
        Image bottomBorder,
        CanvasGroup emblemCg,
        Image emblemGlow,
        Image emblemFrame,
        Image icon,
        CanvasGroup textCg,
        Image catDot,
        TMP_Text catLabel,
        TMP_Text title,
        Image divider,
        RectTransform promptRow,
        TMP_Text press,
        RectTransform keycapRect,
        LayoutElement keycapLayout,
        Image keycapImg,
        TMP_Text keycapLbl,
        TMP_Text msg1,
        CanvasGroup msg2Cg,
        TMP_Text msg2Txt,
        CanvasGroup stopCg,
        Image contDot,
        TMP_Text contTxt,
        Image flashOverlay)
    {
        bgCanvasGroup = bgGroup;
        contentRoot = root;
        ribbonCanvasGroup = ribbonCg;
        ribbonRect = ribbonRt;
        ribbonBandImage = ribbonBand;
        ribbonTopBorderImage = topBorder;
        ribbonBottomBorderImage = bottomBorder;
        emblemGroup = emblemCg;
        emblemGlowImage = emblemGlow;
        emblemFrameImage = emblemFrame;
        iconImage = icon;
        textGroup = textCg;
        categoryDotImage = catDot;
        categoryText = catLabel;
        titleText = title;
        dividerImage = divider;
        promptRowRect = promptRow;
        pressText = press;
        buttonKeycapRect = keycapRect;
        buttonKeycapLayoutElement = keycapLayout;
        buttonKeycapImage = keycapImg;
        buttonKeycapLabel = keycapLbl;
        msg1Text = msg1;
        msg2Group = msg2Cg;
        msg2Text = msg2Txt;
        stopGroup = stopCg;
        stopImage = contDot;
        continueDotImage = contDot;
        continueText = contTxt;
        whiteFlashImage = flashOverlay;
        HideImmediate();
    }

    /// <summary>
    /// Minimal container binding for headless PlayMode tests without TMP assembly dependencies.
    /// </summary>
    public void ConfigureBasicForTest(CanvasGroup canvasGroup, GameObject root)
    {
        bgCanvasGroup = canvasGroup;
        contentRoot = root;
        HideImmediate();
    }

    /// <summary>
    /// Assigns open and confirm audio cues.
    /// </summary>
    public void ConfigureAudio(SoundCue openCue, SoundCue confirmCue)
    {
        openSoundCue = openCue;
        confirmSoundCue = confirmCue;
    }

    private void OnFlashRequested(AbilityAcquireFlashEvent evt)
    {
        if (whiteFlashImage == null) return;
        flashActive = true;
        flashElapsed = 0f;
        flashDuration = Mathf.Max(0.15f, evt.Duration);
        flashPeakAlpha = Mathf.Clamp01(evt.PeakAlpha);
        flashColor = evt.FlashColor;
        flashColor.a = 0f;
        whiteFlashImage.color = flashColor;
    }

    private void OnPopupRequested(AbilityAcquirePopupRequestedEvent evt)
    {
        Show(evt.AbilityId, evt.DisplayData);
    }

    /// <summary>
    /// Displays the Widescreen Ribbon popup for <paramref name="abilityId"/> using <paramref name="data"/>.
    /// </summary>
    public void Show(AbilityId abilityId, AbilityDisplayData data)
    {
        activeAbilityId = abilityId;
        isOpen = true;
        isClosing = false;
        openElapsed = 0f;
        closeElapsed = 0f;

        if (contentRoot != null) contentRoot.SetActive(true);
        if (bgCanvasGroup != null)
        {
            bgCanvasGroup.alpha = 0f;
            bgCanvasGroup.blocksRaycasts = true;
            bgCanvasGroup.interactable = true;
        }
        if (ribbonCanvasGroup != null) ribbonCanvasGroup.alpha = 0f;
        if (ribbonRect != null) ribbonRect.localScale = Vector3.one;
        if (emblemGroup != null) emblemGroup.alpha = 0f;
        if (textGroup != null) textGroup.alpha = 0f;
        if (msg2Group != null) msg2Group.alpha = 0f;
        if (stopGroup != null) stopGroup.alpha = 0f;

        ApplyAccentTheme(abilityId);

        if (iconImage != null)
        {
            iconImage.sprite = data.icon;
            iconImage.enabled = data.icon != null;
            iconImage.preserveAspect = true;
        }

        if (categoryText != null)
        {
            categoryText.text = string.IsNullOrEmpty(data.categoryLabel) ? "ABILITY" : data.categoryLabel.ToUpperInvariant();
        }
        if (titleText != null) titleText.text = (string.IsNullOrEmpty(data.displayName) ? abilityId.ToString() : data.displayName).ToUpperInvariant();

        bool hasKeycap = !string.IsNullOrEmpty(data.keycapLabel);
        if (pressText != null)
        {
            bool showPress = hasKeycap && !string.IsNullOrEmpty(data.pressLabel);
            pressText.gameObject.SetActive(showPress);
            pressText.text = showPress ? data.pressLabel : string.Empty;
        }
        if (buttonKeycapImage != null) buttonKeycapImage.gameObject.SetActive(hasKeycap);
        if (buttonKeycapLabel != null)
        {
            buttonKeycapLabel.text = data.keycapLabel ?? string.Empty;
        }
        if (hasKeycap && buttonKeycapRect != null && buttonKeycapLabel != null)
        {
            bool isWide = data.keycapLabel.Length > 1;
            float targetW = isWide ? Mathf.Max(92f, data.keycapLabel.Length * 15f + 34f) : 52f;
            const float targetH = 50f;
            buttonKeycapLabel.fontSize = isWide ? 21f : 25f;
            buttonKeycapRect.sizeDelta = new Vector2(targetW, targetH);
            if (buttonKeycapLayoutElement != null)
            {
                buttonKeycapLayoutElement.minWidth = targetW;
                buttonKeycapLayoutElement.preferredWidth = targetW;
                buttonKeycapLayoutElement.preferredHeight = targetH;
            }
        }
        if (promptRowRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(promptRowRect);
        }
        if (msg1Text != null)
        {
            msg1Text.text = !string.IsNullOrEmpty(data.actionLine) ? data.actionLine : (data.controlHint ?? string.Empty);
        }
        if (msg2Text != null)
        {
            msg2Text.text = data.description ?? string.Empty;
        }
        if (continueText != null)
        {
            continueText.text = "Continue";
        }

        if (openSoundCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(openSoundCue);
        }
    }

    private void ApplyAccentTheme(AbilityId abilityId)
    {
        bool isCobaltWolf = abilityId == AbilityId.EclipseLance
            || abilityId == AbilityId.GaleRend
            || abilityId == AbilityId.TempestWhirl;
        bool isAmberLightning = abilityId == AbilityId.AstralWail;
        bool isVoidCrimson = abilityId == AbilityId.UmbralVeil
            || abilityId == AbilityId.VoidTempest
            || abilityId == AbilityId.AbyssalCataclysm;

        Color accent;
        Color bandColor;
        Color catColor;

        if (isCobaltWolf)
        {
            accent = new Color(0.30f, 0.72f, 1.0f, 1f);
            bandColor = new Color(0.025f, 0.045f, 0.075f, 0.90f);
            catColor = new Color(0.55f, 0.83f, 1.0f, 1f);
        }
        else if (isAmberLightning)
        {
            accent = new Color(1.0f, 0.70f, 0.28f, 1f);
            bandColor = new Color(0.055f, 0.042f, 0.024f, 0.90f);
            catColor = new Color(1.0f, 0.85f, 0.54f, 1f);
        }
        else if (isVoidCrimson)
        {
            accent = new Color(0.90f, 0.22f, 0.34f, 1f);
            bandColor = new Color(0.055f, 0.022f, 0.038f, 0.91f);
            catColor = new Color(1.0f, 0.60f, 0.67f, 1f);
        }
        else
        {
            // Crimson-Silver base abilities (LumenBolt, StarfallSlam, SeraphWings, SunderSlash, AstralSurge, GaleStep, BriarGrip)
            accent = new Color(0.95f, 0.36f, 0.47f, 1f);
            bandColor = new Color(0.042f, 0.028f, 0.038f, 0.89f);
            catColor = new Color(1.0f, 0.70f, 0.76f, 1f);
        }

        Color borderCol = Color.Lerp(Color.white, accent, 0.45f);
        if (ribbonBandImage != null) ribbonBandImage.color = Color.white;
        if (ribbonTopBorderImage != null) ribbonTopBorderImage.color = borderCol;
        if (ribbonBottomBorderImage != null) ribbonBottomBorderImage.color = borderCol;
        if (topCrestImage != null) topCrestImage.color = borderCol;
        if (bottomCrestImage != null) bottomCrestImage.color = borderCol;
        Color wingCol = Color.Lerp(Color.white, accent, 0.42f);
        wingCol.a = 0.88f;
        if (emblemWingsImage != null) emblemWingsImage.color = wingCol;
        if (emblemGlowImage != null) emblemGlowImage.color = new Color(accent.r, accent.g, accent.b, 0.34f);
        if (emblemFrameImage != null) emblemFrameImage.color = Color.Lerp(Color.white, accent, 0.30f);
        if (dividerImage != null) dividerImage.color = accent;
        if (categoryDotImage != null) categoryDotImage.color = accent;
        if (categoryDotRightImage != null) categoryDotRightImage.color = accent;
        if (continueDotImage != null) continueDotImage.color = accent;
        if (continueDotRightImage != null) continueDotRightImage.color = accent;
        if (buttonKeycapImage != null) buttonKeycapImage.color = accent;
        if (categoryText != null) categoryText.color = catColor;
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
        float dt = Time.unscaledDeltaTime;

        UpdateFlashOverlay(dt);

        if (!isOpen) return;

        if (isClosing)
        {
            closeElapsed += dt;
            float t = fadeOutDuration > 0.001f ? Mathf.Clamp01(closeElapsed / fadeOutDuration) : 1f;
            float inv = 1f - Mathf.SmoothStep(0f, 1f, t);
            if (bgCanvasGroup != null) bgCanvasGroup.alpha = inv;
            if (ribbonCanvasGroup != null) ribbonCanvasGroup.alpha = inv;
            if (t >= 1f)
            {
                CompleteClose();
            }
            return;
        }

        openElapsed += dt;

        // Dim & Card smooth expand
        if (bgCanvasGroup != null)
        {
            bgCanvasGroup.alpha = bgFadeInDuration > 0.001f ? Mathf.Clamp01(openElapsed / bgFadeInDuration) : 1f;
        }
        float ribT = ribbonExpandDuration > 0.001f ? Mathf.Clamp01(openElapsed / ribbonExpandDuration) : 1f;
        float ribEase = 1f - Mathf.Pow(1f - ribT, 3f);
        if (ribbonCanvasGroup != null) ribbonCanvasGroup.alpha = ribEase;
        if (ribbonRect != null) ribbonRect.localScale = Vector3.one;

        // Emblem + Icon
        float embT = emblemDuration > 0.001f ? Mathf.Clamp01((openElapsed - emblemDelay) / emblemDuration) : 1f;
        if (emblemGroup != null) emblemGroup.alpha = Mathf.SmoothStep(0f, 1f, embT);

        // Title + Keycap + Action
        float txtT = textDuration > 0.001f ? Mathf.Clamp01((openElapsed - textDelay) / textDuration) : 1f;
        if (textGroup != null) textGroup.alpha = Mathf.SmoothStep(0f, 1f, txtT);

        // Description
        float msg2T = msg2Duration > 0.001f ? Mathf.Clamp01((openElapsed - msg2Delay) / msg2Duration) : 1f;
        if (msg2Group != null) msg2Group.alpha = Mathf.SmoothStep(0f, 1f, msg2T);

        // Continue diamond prompt
        float stopT = stopStageDuration > 0.001f ? Mathf.Clamp01((openElapsed - stopStageDelay) / stopStageDuration) : 1f;
        if (stopGroup != null) stopGroup.alpha = Mathf.SmoothStep(0f, 1f, stopT);
        if (openElapsed >= minDisplayDuration)
        {
            float blink = 0.55f + 0.45f * ((Mathf.Sin((openElapsed - minDisplayDuration) * Mathf.PI * 2f) + 1f) * 0.5f);
            if (stopImage != null)
            {
                Color sc = stopImage.color;
                sc.a = blink;
                stopImage.color = sc;
            }
            if (continueDotRightImage != null)
            {
                Color sc2 = continueDotRightImage.color;
                sc2.a = blink;
                continueDotRightImage.color = sc2;
            }
        }

        if (CanDismiss && WasConfirmPressedThisFrame())
        {
            Dismiss();
        }
    }

    private void UpdateFlashOverlay(float dt)
    {
        if (!flashActive || whiteFlashImage == null) return;

        flashElapsed += dt;
        float riseTime = 0.055f;
        float a;
        if (flashElapsed < riseTime)
        {
            a = Mathf.Lerp(0f, flashPeakAlpha, flashElapsed / riseTime);
        }
        else
        {
            float fadeT = Mathf.Clamp01((flashElapsed - riseTime) / Mathf.Max(0.05f, flashDuration - riseTime));
            a = flashPeakAlpha * Mathf.Pow(1f - fadeT, 2.2f);
            if (fadeT >= 1f)
            {
                flashActive = false;
                a = 0f;
            }
        }

        Color c = flashColor;
        c.a = a;
        whiteFlashImage.color = c;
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
        if (bgCanvasGroup != null)
        {
            bgCanvasGroup.alpha = 0f;
            bgCanvasGroup.blocksRaycasts = false;
            bgCanvasGroup.interactable = false;
        }
        if (ribbonCanvasGroup != null) ribbonCanvasGroup.alpha = 0f;
        if (emblemGroup != null) emblemGroup.alpha = 0f;
        if (textGroup != null) textGroup.alpha = 0f;
        if (msg2Group != null) msg2Group.alpha = 0f;
        if (stopGroup != null) stopGroup.alpha = 0f;
        if (contentRoot != null) contentRoot.SetActive(false);
    }

    private static bool WasConfirmPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && (
            Keyboard.current.spaceKey.wasPressedThisFrame
            || Keyboard.current.enterKey.wasPressedThisFrame
            || Keyboard.current.numpadEnterKey.wasPressedThisFrame
            || Keyboard.current.zKey.wasPressedThisFrame
            || Keyboard.current.fKey.wasPressedThisFrame
            || Keyboard.current.eKey.wasPressedThisFrame))
        {
            return true;
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            return true;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0))
        {
            return true;
        }
#endif
        return false;
    }
}
