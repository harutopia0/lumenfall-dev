using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Gate that remains locked until the player holds <see cref="requiredAbility"/>
/// (or an optional <see cref="requiredGlobalFlagKey"/>), opening immediately on room load or live on unlock.
/// </summary>
public class AbilityGate : MonoBehaviour
{
    [Header("Unlock Condition")]
    [SerializeField] private AbilityId requiredAbility = AbilityId.None;
    [SerializeField] private string requiredGlobalFlagKey = "";

    [Header("Gate Motion")]
    [SerializeField] private Vector3 openOffset = new Vector3(0f, 5f, 0f);
    [SerializeField] private float openDuration = 0.6f;
    [SerializeField] private Transform gateVisualRoot;
    [SerializeField] private SpriteRenderer gateSpriteRenderer;
    [SerializeField] private Collider2D[] gateColliders;

    [Header("Feedback")]
    [SerializeField] private SoundCue openSoundCue;
    [SerializeField] private CameraShakeCue openCameraShake = CameraShakeCue.Small;

    private Vector3 closedLocalPos;
    private Vector3 targetLocalPos;
    private float slideElapsed;
    private bool isSliding;
    private bool isOpen;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        if (gateVisualRoot == null) gateVisualRoot = transform;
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

    private void OnEnable()
    {
        EventBus.Subscribe<AbilityUnlockedEvent>(OnAbilityUnlocked);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<AbilityUnlockedEvent>(OnAbilityUnlocked);
    }

    private void Start()
    {
        if (isOpen) return;

        if (!string.IsNullOrEmpty(requiredGlobalFlagKey) && SceneData.Instance.GetGlobalBool(requiredGlobalFlagKey))
        {
            Open(immediate: true);
            return;
        }

        if (requiredAbility != AbilityId.None)
        {
            Player p = FindAnyObjectByType<Player>(FindObjectsInactive.Exclude);
            if (p != null && p.abilities != null && p.abilities.HasAbility(requiredAbility))
            {
                Open(immediate: true);
            }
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

    private void OnAbilityUnlocked(AbilityUnlockedEvent evt)
    {
        if (isOpen || requiredAbility == AbilityId.None) return;
        if (evt.AbilityId == requiredAbility)
        {
            Open(immediate: false);
        }
    }

    /// <summary>
    /// Configures required ability programmatically (for tests or runtime spawning).
    /// </summary>
    public void Configure(AbilityId ability, string globalFlagKey = "")
    {
        requiredAbility = ability;
        requiredGlobalFlagKey = globalFlagKey;
    }

    /// <summary>
    /// Opens the gate, disables colliders, and plays slide animation + feedback.
    /// </summary>
    public void Open(bool immediate = false)
    {
        if (isOpen) return;
        isOpen = true;

        if (gateColliders != null)
        {
            for (int i = 0; i < gateColliders.Length; i++)
            {
                if (gateColliders[i] != null) gateColliders[i].enabled = false;
            }
        }

        if (immediate || openDuration <= 0.001f)
        {
            isSliding = false;
            if (gateVisualRoot != null) gateVisualRoot.localPosition = targetLocalPos;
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
