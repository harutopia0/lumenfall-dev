using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Slide-open shortcut gate or one-way hatch supporting both local <see cref="PersistentBoolItem"/>
/// and cross-scene <see cref="sharedGlobalFlagKey"/> synchronization via <see cref="SceneData"/>.
/// </summary>
public class ShortcutGate : MonoBehaviour
{
    [Header("Gate Motion")]
    [SerializeField] private Vector3 openOffset = new Vector3(0f, 4f, 0f);
    [SerializeField] private float openDuration = 0.6f;
    [SerializeField] private Transform gateVisualRoot;
    [SerializeField] private SpriteRenderer gateSpriteRenderer;
    [SerializeField] private Collider2D[] gateColliders;

    [Header("Cross-Scene Persistence (Optional)")]
    [Tooltip("Optional shared global flag ID (e.g. rh14_rh02_hatch) so opening in one scene opens the linked gate in another.")]
    [SerializeField] private string sharedGlobalFlagKey = "";

    [Header("Initial State & Close Behavior (Optional)")]
    [Tooltip("If true, the gate starts open (e.g. TS19 finale hatch) and can be slammed shut via ShortcutGateTrigger.")]
    [SerializeField] private bool startOpen = false;
    [SerializeField] private float closeDuration = 0.25f;
    [SerializeField] private SoundCue closeSoundCue;
    [SerializeField] private CameraShakeCue closeCameraShake = CameraShakeCue.Average;

    [Header("Feedback")]
    [SerializeField] private SoundCue openSoundCue;
    [SerializeField] private CameraShakeCue openCameraShake = CameraShakeCue.Average;

    private Vector3 closedLocalPos;
    private Vector3 openLocalPos;
    private Vector3 slideStartLocalPos;
    private Vector3 slideTargetLocalPos;
    private float activeSlideDuration;
    private float slideElapsed;
    private bool isSliding;
    private bool isOpen;

    public bool IsOpen => isOpen;
    public bool StartOpen => startOpen;

    private void Awake()
    {
        if (gateVisualRoot == null)
        {
            gateVisualRoot = transform;
        }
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

        if (startOpen)
        {
            ApplyImmediateState(open: true);
        }

        if (TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = startOpen ? !isOpen : isOpen;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                if (!startOpen)
                {
                    if (val) Open(immediate: true);
                }
                else
                {
                    if (val) Close(immediate: true);
                    else Open(immediate: true);
                }
            };
        }
    }

    private void Start()
    {
        if (!string.IsNullOrEmpty(sharedGlobalFlagKey) && SceneData.Instance.GetGlobalBool(sharedGlobalFlagKey))
        {
            if (startOpen)
            {
                if (isOpen) Close(immediate: true);
            }
            else if (!isOpen)
            {
                Open(immediate: true);
            }
        }
    }

    private void Update()
    {
        if (!isSliding || gateVisualRoot == null) return;

        slideElapsed += Time.deltaTime;
        float t = activeSlideDuration > 0.001f ? Mathf.Clamp01(slideElapsed / activeSlideDuration) : 1f;
        float smoothT = t * t * (3f - 2f * t);
        gateVisualRoot.localPosition = Vector3.Lerp(slideStartLocalPos, slideTargetLocalPos, smoothT);

        if (t >= 1f)
        {
            isSliding = false;
            gateVisualRoot.localPosition = slideTargetLocalPos;
        }
    }

    /// <summary>
    /// Configures whether the gate starts open (for tests or runtime spawning) and snaps to that state immediately.
    /// </summary>
    public void ConfigureStartOpen(bool shouldStartOpen)
    {
        startOpen = shouldStartOpen;
        ApplyImmediateState(shouldStartOpen);
    }

    /// <summary>
    /// Opens the gate, disables its colliders, writes any shared global flag, and slides it open.
    /// </summary>
    public void Open(bool immediate = false)
    {
        if (isOpen) return;
        isOpen = true;

        if (!startOpen && !string.IsNullOrEmpty(sharedGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(sharedGlobalFlagKey, true);
        }

        SetCollidersEnabled(false);

        if (immediate || openDuration <= 0.001f)
        {
            isSliding = false;
            if (gateVisualRoot != null)
            {
                gateVisualRoot.localPosition = openLocalPos;
            }
            return;
        }

        slideStartLocalPos = gateVisualRoot != null ? gateVisualRoot.localPosition : closedLocalPos;
        slideTargetLocalPos = openLocalPos;
        activeSlideDuration = openDuration;
        slideElapsed = 0f;
        isSliding = true;

        if (openSoundCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(openSoundCue, transform.position);
        }

        if (openCameraShake != CameraShakeCue.Custom)
        {
            EventBus.Publish(new CameraShakeEvent(openCameraShake));
        }
    }

    /// <summary>
    /// Closes the gate, enables its colliders, writes any shared global flag (when <see cref="startOpen"/> is true), and slides it shut.
    /// </summary>
    public void Close(bool immediate = false)
    {
        if (!isOpen) return;
        isOpen = false;

        if (startOpen && !string.IsNullOrEmpty(sharedGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(sharedGlobalFlagKey, true);
        }

        SetCollidersEnabled(true);

        if (immediate || closeDuration <= 0.001f)
        {
            isSliding = false;
            if (gateVisualRoot != null)
            {
                gateVisualRoot.localPosition = closedLocalPos;
            }
            return;
        }

        slideStartLocalPos = gateVisualRoot != null ? gateVisualRoot.localPosition : openLocalPos;
        slideTargetLocalPos = closedLocalPos;
        activeSlideDuration = closeDuration;
        slideElapsed = 0f;
        isSliding = true;

        SoundCue cue = closeSoundCue.IsValid ? closeSoundCue : openSoundCue;
        if (cue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(cue, transform.position);
        }

        if (closeCameraShake != CameraShakeCue.Custom)
        {
            EventBus.Publish(new CameraShakeEvent(closeCameraShake));
        }
    }

    private void ApplyImmediateState(bool open)
    {
        isOpen = open;
        isSliding = false;
        SetCollidersEnabled(!open);
        if (gateVisualRoot != null)
        {
            gateVisualRoot.localPosition = open ? openLocalPos : closedLocalPos;
        }
    }

    private void SetCollidersEnabled(bool enabledState)
    {
        if (gateColliders == null) return;
        for (int i = 0; i < gateColliders.Length; i++)
        {
            if (gateColliders[i] != null)
            {
                gateColliders[i].enabled = enabledState;
            }
        }
    }
}
