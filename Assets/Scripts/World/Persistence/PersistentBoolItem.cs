using UnityEngine;
using UnityEngine.Events;
using Lumenfall.Core;

/// <summary>
/// Persists a boolean state for this GameObject in <see cref="SceneData"/> across scene transitions.
/// </summary>
public class PersistentBoolItem : MonoBehaviour, IPersistentItem
{
    public delegate void BoolEvent(bool value);
    public delegate void BoolRefEvent(ref bool value);

    [SerializeField] public bool semiPersistent;
    [SerializeField] public PersistentBoolData persistentBoolData = new PersistentBoolData();

    [Tooltip("If checked, reads saved state on Start without writing back on level unload.")]
    [SerializeField] private bool dontSave;

    [Header("Inspector Callbacks")]
    [SerializeField] private UnityEvent<bool> onStateLoaded;

    private bool started;

    public event BoolEvent OnSetSaveState;
    public event BoolRefEvent OnGetSaveState;

    private void Awake()
    {
        persistentBoolData ??= new PersistentBoolData();
        persistentBoolData.semiPersistent = semiPersistent;
    }

    private void OnEnable()
    {
        EventBus.Subscribe<SaveLevelStateRequestedEvent>(OnSaveLevelStateRequested);
        if (semiPersistent)
        {
            EventBus.Subscribe<ResetSemiPersistentRequestedEvent>(OnResetSemiPersistentRequested);
        }
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<SaveLevelStateRequestedEvent>(OnSaveLevelStateRequested);
        EventBus.Unsubscribe<ResetSemiPersistentRequestedEvent>(OnResetSemiPersistentRequested);
    }

    private void Start()
    {
        if (started) return;
        started = true;

        SetMyID();
        PersistentBoolData saved = SceneData.Instance.FindMyState(persistentBoolData);
        if (saved != null)
        {
            persistentBoolData.activated = saved.activated;
            OnSetSaveState?.Invoke(saved.activated);
            onStateLoaded?.Invoke(saved.activated);
        }
        else
        {
            OnGetSaveState?.Invoke(ref persistentBoolData.activated);
        }
    }

    /// <summary>
    /// Captures the current object boolean state and writes it to <see cref="SceneData"/>.
    /// </summary>
    public void SaveState()
    {
        SetMyID();
        OnGetSaveState?.Invoke(ref persistentBoolData.activated);
        if (!dontSave)
        {
            SceneData.Instance.SaveMyState(persistentBoolData);
        }
    }

    /// <summary>
    /// Resets semi-persistent state back to <c>false</c>.
    /// </summary>
    public void ResetState()
    {
        if (!semiPersistent) return;
        persistentBoolData.activated = false;
        OnSetSaveState?.Invoke(false);
    }

    public string GetId() => persistentBoolData.id;
    public string GetSceneName() => persistentBoolData.sceneName;
    public bool GetIsSemiPersistent() => persistentBoolData.semiPersistent;

    private void OnSaveLevelStateRequested(SaveLevelStateRequestedEvent _) => SaveState();
    private void OnResetSemiPersistentRequested(ResetSemiPersistentRequestedEvent _) => ResetState();

    private void SetMyID()
    {
        if (string.IsNullOrEmpty(persistentBoolData.id))
        {
            persistentBoolData.id = gameObject.name;
        }

        if (string.IsNullOrEmpty(persistentBoolData.sceneName))
        {
            persistentBoolData.sceneName = gameObject.scene.name;
        }
    }
}
