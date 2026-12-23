using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Bidirectional gate or floor hatch controlled by <see cref="FountainLockSwitch"/> state A/B.
/// Supports both cross-scene initialization from <see cref="SceneData"/> and live toggling.
/// </summary>
public class FountainGate : MonoBehaviour
{
    [Header("Fountain Lock Binding")]
    [SerializeField] private string lockFlagKey = "fountain_lock_state_b";
    [Tooltip("If true, gate opens when Fountain Lock is in State B. If false, gate opens in State A.")]
    [SerializeField] private bool openInStateB = true;

    [Header("Gate Motion")]
    [SerializeField] private Vector3 openOffset = new Vector3(0f, 5f, 0f);
    [SerializeField] private float slideDuration = 0.6f;
    [SerializeField] private Transform gateVisualRoot;
    [SerializeField] private SpriteRenderer gateSpriteRenderer;
    [SerializeField] private Collider2D[] gateColliders;

    [Header("Feedback")]
    [SerializeField] private SoundCue moveCue;

    private Vector3 closedLocalPos;
    private Vector3 openLocalPos;
    private Vector3 animStartPos;
    private Vector3 animTargetPos;
    private float slideElapsed;
    private bool isSliding;
    private bool isOpen;

    public bool IsOpen => isOpen;
    public bool OpenInStateB => openInStateB;

    private void Awake()
    {
        if (gateVisualRoot == null) gateVisualRoot = transform;
        closedLocalPos = gateVisualRoot.localPosition;
        openLocalPos = closedLocalPos + openOffset;

        if (gateColliders == null || gateColliders.Length == 0)
        {
            gateColliders = GetComponents<Collider2D>();
        }
        if (gateSpriteRenderer != null && gateSpriteRenderer.drawMode == SpriteDrawMode.Tiled && gateColliders != null && gateColliders.Length > 0 && gateColliders[0] is BoxCollider2D box)
        {
            gateSpriteRenderer.size = box.size;
        }
    }

    private void OnEnable()
    {
        EventBus.Subscribe<FountainLockStateChangedEvent>(OnFountainStateChanged);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<FountainLockStateChangedEvent>(OnFountainStateChanged);
    }

    private void Start()
    {
        bool currentStateB = !string.IsNullOrEmpty(lockFlagKey) && SceneData.Instance.GetGlobalBool(lockFlagKey);
        ApplyState(currentStateB, immediate: true);
    }

    private void Update()
    {
        if (!isSliding || gateVisualRoot == null) return;

        slideElapsed += Time.deltaTime;
        float t = slideDuration > 0.001f ? Mathf.Clamp01(slideElapsed / slideDuration) : 1f;
        float smoothT = t * t * (3f - 2f * t);
        gateVisualRoot.localPosition = Vector3.Lerp(animStartPos, animTargetPos, smoothT);

        if (t >= 1f)
        {
            isSliding = false;
            gateVisualRoot.localPosition = animTargetPos;
        }
    }

    /// <summary>
    /// Configures lock key and open condition programmatically.
    /// </summary>
    public void Configure(string flagKey, bool shouldOpenInStateB, Vector3 offset)
    {
        lockFlagKey = flagKey;
        openInStateB = shouldOpenInStateB;
        openOffset = offset;
        if (gateVisualRoot != null)
        {
            closedLocalPos = gateVisualRoot.localPosition;
            openLocalPos = closedLocalPos + openOffset;
        }
    }

    private void OnFountainStateChanged(FountainLockStateChangedEvent evt)
    {
        if (!string.IsNullOrEmpty(lockFlagKey) && evt.LockFlagKey != lockFlagKey) return;
        ApplyState(evt.IsStateB, immediate: false);
    }

    /// <summary>
    /// Opens or closes the gate based on whether <paramref name="isStateB"/> matches <see cref="openInStateB"/>.
    /// </summary>
    public void ApplyState(bool isStateB, bool immediate)
    {
        bool shouldOpen = isStateB == openInStateB;
        if (!immediate && shouldOpen == isOpen) return;

        isOpen = shouldOpen;
        SetCollidersEnabled(!shouldOpen);

        Vector3 target = shouldOpen ? openLocalPos : closedLocalPos;
        if (immediate || slideDuration <= 0.001f)
        {
            isSliding = false;
            if (gateVisualRoot != null) gateVisualRoot.localPosition = target;
            return;
        }

        animStartPos = gateVisualRoot != null ? gateVisualRoot.localPosition : closedLocalPos;
        animTargetPos = target;
        slideElapsed = 0f;
        isSliding = true;

        if (moveCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(moveCue, transform.position);
        }
    }

    private void SetCollidersEnabled(bool enabledState)
    {
        if (gateColliders == null) return;
        for (int i = 0; i < gateColliders.Length; i++)
        {
            if (gateColliders[i] != null) gateColliders[i].enabled = enabledState;
        }
    }
}
