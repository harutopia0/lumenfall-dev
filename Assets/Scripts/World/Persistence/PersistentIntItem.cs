using UnityEngine;
using UnityEngine.Events;
using Lumenfall.Core;

/// <summary>
/// Persists an integer state for this GameObject in <see cref="SceneData"/> across scene transitions.
/// </summary>
public class PersistentIntItem : MonoBehaviour, IPersistentItem
{
    public delegate void IntEvent(int value);
    public delegate void IntRefEvent(ref int value);

    [SerializeField] public bool semiPersistent;
    [SerializeField] public PersistentIntData persistentIntData = new PersistentIntData();

    [Tooltip("If checked, reads saved state on Start without writing back on level unload.")]
    [SerializeField] private bool dontSave;

    [Header("Inspector Callbacks")]
    [SerializeField] private UnityEvent<int> onStateLoaded;

    private bool started;

    public event IntEvent OnSetSaveState;
    public event IntRefEvent OnGetSaveState;

    private void Awake()
    {
        persistentIntData ??= new PersistentIntData();
        persistentIntData.semiPersistent = semiPersistent;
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
        PersistentIntData saved = SceneData.Instance.FindMyState(persistentIntData);
        if (saved != null)
        {
            persistentIntData.value = saved.value;
            OnSetSaveState?.Invoke(saved.value);
            onStateLoaded?.Invoke(saved.value);
        }
        else
        {
            OnGetSaveState?.Invoke(ref persistentIntData.value);
        }
    }

    /// <summary>
    /// Captures the current object integer state and writes it to <see cref="SceneData"/>.
    /// </summary>
    public void SaveState()
    {
        SetMyID();
        OnGetSaveState?.Invoke(ref persistentIntData.value);
        if (!dontSave)
        {
            SceneData.Instance.SaveMyState(persistentIntData);
        }
    }

    /// <summary>
    /// Resets semi-persistent integer state back to <c>-1</c>.
    /// </summary>
    public void ResetState()
    {
        if (!semiPersistent) return;
        persistentIntData.value = -1;
        OnSetSaveState?.Invoke(-1);
    }

    public string GetId() => persistentIntData.id;
    public string GetSceneName() => persistentIntData.sceneName;
    public bool GetIsSemiPersistent() => persistentIntData.semiPersistent;

    private void OnSaveLevelStateRequested(SaveLevelStateRequestedEvent _) => SaveState();
    private void OnResetSemiPersistentRequested(ResetSemiPersistentRequestedEvent _) => ResetState();

    private void SetMyID()
    {
        if (string.IsNullOrEmpty(persistentIntData.id))
        {
            persistentIntData.id = gameObject.name;
        }

        if (string.IsNullOrEmpty(persistentIntData.sceneName))
        {
            persistentIntData.sceneName = gameObject.scene.name;
        }
    }
}
