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

    [Header("Feedback")]
    [SerializeField] private SoundCue openSoundCue;
    [SerializeField] private CameraShakeCue openCameraShake = CameraShakeCue.Average;

    private Vector3 closedLocalPos;
    private Vector3 targetLocalPos;
    private float slideElapsed;
    private bool isSliding;
    private bool isOpen;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        if (gateVisualRoot == null)
        {
            gateVisualRoot = transform;
        }
        closedLocalPos = gateVisualRoot.localPosition;
        targetLocalPos = closedLocalPos + openOffset;

        if (gateColliders == null || gateColliders.Length == 0)
        {
            gateColliders = GetComponents<Collider2D>();
        }
        if (gateSpriteRenderer != null && gateSpriteRenderer.drawMode == SpriteDrawMode.Tiled && gateColliders != null && gateColliders.Length > 0 && gateColliders[0] is BoxCollider2D box)
        {
            gateSpriteRenderer.size = box.size;
        }

        if (TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = isOpen;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                if (val) Open(immediate: true);
            };
        }
    }

    private void Start()
    {
        if (!isOpen && !string.IsNullOrEmpty(sharedGlobalFlagKey) && SceneData.Instance.GetGlobalBool(sharedGlobalFlagKey))
        {
            Open(immediate: true);
        }
    }

    private void Update()
    {
        if (!isSliding || gateVisualRoot == null) return;

        slideElapsed += Time.deltaTime;
        float t = openDuration > 0.001f ? Mathf.Clamp01(slideElapsed / openDuration) : 1f;
        float smoothT = t * t * (3f - 2f * t);
        gateVisualRoot.localPosition = Vector3.Lerp(closedLocalPos, targetLocalPos, smoothT);

        if (t >= 1f)
        {
            isSliding = false;
            gateVisualRoot.localPosition = targetLocalPos;
        }
    }

    /// <summary>
    /// Opens the gate, disables its colliders, writes any shared global flag, and slides it open.
    /// </summary>
    public void Open(bool immediate = false)
    {
        if (isOpen) return;
        isOpen = true;

        if (!string.IsNullOrEmpty(sharedGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(sharedGlobalFlagKey, true);
        }

        if (gateColliders != null)
        {
            for (int i = 0; i < gateColliders.Length; i++)
            {
                if (gateColliders[i] != null)
                {
                    gateColliders[i].enabled = false;
                }
            }
        }

        if (immediate || openDuration <= 0.001f)
        {
            isSliding = false;
            if (gateVisualRoot != null)
            {
                gateVisualRoot.localPosition = targetLocalPos;
            }
            return;
        }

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
}
