using TMPro;
using UnityEngine;
using Lumenfall.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Typewriter NPC dialogue box ported from export_alt <c>DialogueBox.cs</c>:
/// reveals characters progressively, speeds up on first confirm input, advances pages,
/// and publishes <see cref="DialogueEndedEvent"/> on dismissal.
/// </summary>
public class DialogueBoxController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup rootCanvasGroup;
    [SerializeField] private GameObject boxRoot;
    [SerializeField] private TMP_Text speakerNameText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private TMP_Text continueHintText;

    [Header("Typewriter & Audio")]
    [SerializeField] private float revealSpeed = 35f;
    [SerializeField] private SoundCue advanceCue;

    private DialogueSequenceAsset activeSequence;
    private string activeDialogueId = string.Empty;
    private int currentPageIndex;
    private int totalPageLength;
    private float charAccumulator;
    private bool isOpen;
    private bool isTyping;
    private float openGuardTimer;

    public bool IsOpen => isOpen;
    public bool IsTyping => isTyping;
    public int CurrentPageIndex => currentPageIndex;

    private void Awake()
    {
        HideImmediate();
    }

    private void OnEnable()
    {
        EventBus.Subscribe<DialogueRequestedEvent>(OnDialogueRequested);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<DialogueRequestedEvent>(OnDialogueRequested);
    }

    /// <summary>
    /// Programmatically assigns UI references for Editor builders and tests.
    /// </summary>
    public void ConfigureReferences(
        CanvasGroup canvasGroup,
        GameObject root,
        TMP_Text speakerText,
        TMP_Text body,
        TMP_Text continueHint)
    {
        rootCanvasGroup = canvasGroup;
        boxRoot = root;
        speakerNameText = speakerText;
        bodyText = body;
        continueHintText = continueHint;
        HideImmediate();
    }

    /// <summary>
    /// Minimal container binding for headless PlayMode tests without TMP assembly dependencies.
    /// </summary>
    public void ConfigureBasicForTest(CanvasGroup canvasGroup, GameObject root)
    {
        rootCanvasGroup = canvasGroup;
        boxRoot = root;
        HideImmediate();
    }

    /// <summary>
    /// Assigns advance/confirm sound cue.
    /// </summary>
    public void ConfigureAudio(SoundCue confirmCue)
    {
        advanceCue = confirmCue;
    }

    private void OnDialogueRequested(DialogueRequestedEvent evt)
    {
        StartDialogue(evt.Sequence, evt.DialogueId);
    }

    /// <summary>
    /// Opens the dialogue box and starts typing page 0 of <paramref name="sequence"/>.
    /// </summary>
    public void StartDialogue(DialogueSequenceAsset sequence, string dialogueId)
    {
        if (sequence == null || sequence.Pages == null || sequence.Pages.Length == 0)
        {
            EventBus.Publish(new DialogueEndedEvent(dialogueId));
            return;
        }

        activeSequence = sequence;
        activeDialogueId = dialogueId ?? string.Empty;
        currentPageIndex = 0;
        isOpen = true;
        openGuardTimer = 0.12f;

        if (boxRoot != null) boxRoot.SetActive(true);
        if (rootCanvasGroup != null)
        {
            rootCanvasGroup.alpha = 1f;
            rootCanvasGroup.blocksRaycasts = true;
        }

        if (speakerNameText != null)
        {
            speakerNameText.text = sequence.SpeakerName ?? string.Empty;
        }

        if (sequence.VoiceCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(sequence.VoiceCue);
        }

        ShowPage(0);
    }

    /// <summary>
    /// Speeds up/completes typing on the current page, or advances to the next page / closes dialogue.
    /// </summary>
    public void AdvanceOrClose()
    {
        if (!isOpen) return;

        if (isTyping)
        {
            CompleteCurrentPageTyping();
            return;
        }

        if (advanceCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(advanceCue);
        }

        int nextPage = currentPageIndex + 1;
        if (activeSequence != null && activeSequence.Pages != null && nextPage < activeSequence.Pages.Length)
        {
            ShowPage(nextPage);
        }
        else
        {
            CloseDialogue();
        }
    }

    private void ShowPage(int pageIndex)
    {
        currentPageIndex = pageIndex;
        string pageText = activeSequence.Pages[pageIndex] ?? string.Empty;
        totalPageLength = pageText.Length;
        charAccumulator = 0f;
        isTyping = totalPageLength > 0;

        if (bodyText != null)
        {
            bodyText.text = pageText;
            bodyText.maxVisibleCharacters = 0;
        }

        if (continueHintText != null)
        {
            continueHintText.gameObject.SetActive(!isTyping);
        }
    }

    private void CompleteCurrentPageTyping()
    {
        isTyping = false;
        if (bodyText != null)
        {
            bodyText.maxVisibleCharacters = totalPageLength;
        }
        if (continueHintText != null)
        {
            continueHintText.gameObject.SetActive(true);
        }
    }

    private void CloseDialogue()
    {
        string endedId = activeDialogueId;
        HideImmediate();
        EventBus.Publish(new DialogueEndedEvent(endedId));
    }

    private void HideImmediate()
    {
        isOpen = false;
        isTyping = false;
        activeSequence = null;
        activeDialogueId = string.Empty;
        if (rootCanvasGroup != null)
        {
            rootCanvasGroup.alpha = 0f;
            rootCanvasGroup.blocksRaycasts = false;
        }
        if (boxRoot != null) boxRoot.SetActive(false);
    }

    private void Update()
    {
        if (!isOpen) return;

        float dt = Time.unscaledDeltaTime;
        if (openGuardTimer > 0f)
        {
            openGuardTimer = Mathf.Max(0f, openGuardTimer - dt);
        }

        if (isTyping)
        {
            charAccumulator += dt * Mathf.Max(1f, revealSpeed);
            int visible = Mathf.Min(totalPageLength, Mathf.FloorToInt(charAccumulator));
            if (bodyText != null)
            {
                bodyText.maxVisibleCharacters = visible;
            }
            if (visible >= totalPageLength)
            {
                CompleteCurrentPageTyping();
            }
        }
        else if (continueHintText != null)
        {
            float pulse = Mathf.Lerp(0.45f, 1f, (Mathf.Sin(Time.unscaledTime * 5f) + 1f) * 0.5f);
            Color c = continueHintText.color;
            c.a = pulse;
            continueHintText.color = c;
        }

        if (openGuardTimer <= 0f && WasAdvancePressedThisFrame())
        {
            AdvanceOrClose();
        }
    }

    private static bool WasAdvancePressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && (
            Keyboard.current.enterKey.wasPressedThisFrame
            || Keyboard.current.numpadEnterKey.wasPressedThisFrame
            || Keyboard.current.spaceKey.wasPressedThisFrame
            || Keyboard.current.zKey.wasPressedThisFrame
            || Keyboard.current.jKey.wasPressedThisFrame
            || Keyboard.current.kKey.wasPressedThisFrame))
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
