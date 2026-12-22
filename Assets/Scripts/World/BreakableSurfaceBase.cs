using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Shared base for persistent world breakables (walls, ceilings, floors) matching export_alt lifecycle,
/// pooled debris/VFX, linked secret mask uncovering, and camera lock disabling.
/// </summary>
public abstract class BreakableSurfaceBase : MonoBehaviour, IBreakable
{
    [Header("Break Rules")]
    [SerializeField] protected BreakRequirement breakRequirement = BreakRequirement.AnyNailOrSpell;

    [Header("Visuals & Colliders")]
    [SerializeField] protected GameObject activeVisualRoot;
    [SerializeField] protected GameObject inactiveVisualRoot;
    [SerializeField] protected Collider2D[] solidColliders;

    [Header("Linked Secret Room & Camera")]
    [SerializeField] protected SecretRoomMask[] linkedMasks;
    [SerializeField] protected GameObject[] cameraLocksToDisable;

    [Header("Cross-Scene Persistence (Optional)")]
    [Tooltip("Optional shared global flag ID (e.g. ts07_ts04_exit_broken) so breaking this surface also unlocks linked ShortcutGates or Breakables in another scene.")]
    [SerializeField] protected string sharedGlobalFlagKey = "";

    [Header("Break Feedback")]
    [SerializeField] protected CameraShakeCue breakCameraShake = CameraShakeCue.Average;
    [SerializeField] protected SoundCue breakSoundCue;
    [SerializeField] protected GameObject breakVfxPrefab;
    [SerializeField] protected GameObject debrisPrefab;
    [SerializeField] protected int debrisCount = 8;
    [SerializeField] protected Vector2 debrisSpeedRange = new Vector2(6f, 14f);
    [SerializeField] protected Vector2 debrisAngleRange = new Vector2(20f, 160f);
    [SerializeField] protected ParticleSystem breakParticles;

    private bool isBroken;

    public bool IsBroken => isBroken;
    public BreakRequirement Requirement => breakRequirement;
    public string SharedGlobalFlagKey => sharedGlobalFlagKey;

    protected virtual void Awake()
    {
        if (solidColliders == null || solidColliders.Length == 0)
        {
            solidColliders = GetComponents<Collider2D>();
        }

        if (inactiveVisualRoot != null && !isBroken)
        {
            inactiveVisualRoot.SetActive(false);
        }

        if (TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = isBroken;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                if (val)
                {
                    ApplyBrokenStateImmediate();
                }
            };
        }
    }

    protected virtual void Start()
    {
        if (!isBroken && !string.IsNullOrEmpty(sharedGlobalFlagKey) && SceneData.Instance.GetGlobalBool(sharedGlobalFlagKey))
        {
            ApplyBrokenStateImmediate();
        }
    }

    public abstract BreakHitResult TryHit(in BreakHitInfo hit);

    public void Break(Vector2 hitPoint, Vector2 hitDirection)
    {
        if (isBroken) return;
        ExecuteBreak(hitPoint, hitDirection, BreakAttackSource.StarfallPlunge);
    }

    /// <summary>
    /// Applies the already-broken state silently when restoring from <see cref="SceneData"/>.
    /// </summary>
    public void ApplyBrokenStateImmediate()
    {
        isBroken = true;
        if (!string.IsNullOrEmpty(sharedGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(sharedGlobalFlagKey, true);
        }
        SetSolidCollidersEnabled(false);

        if (activeVisualRoot != null) activeVisualRoot.SetActive(false);
        if (inactiveVisualRoot != null) inactiveVisualRoot.SetActive(true);

        DisableLinkedCameraLocks();
        UncoverLinkedMasks(immediate: true);
        OnBrokenStateApplied(immediate: true);
    }

    /// <summary>
    /// Executes the full break sequence with SFX, VFX, debris, camera shake, linked masks, and camera locks.
    /// </summary>
    protected void ExecuteBreak(Vector2 hitPoint, Vector2 hitDirection, BreakAttackSource source)
    {
        if (isBroken) return;
        isBroken = true;
        if (!string.IsNullOrEmpty(sharedGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(sharedGlobalFlagKey, true);
        }

        Vector3 effectOrigin = GetEffectOrigin(hitPoint);

        if (breakSoundCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(breakSoundCue, effectOrigin);
        }

        if (breakVfxPrefab != null)
        {
            SpawnPooled(breakVfxPrefab, effectOrigin);
        }

        SpawnDebrisBurst(effectOrigin, debrisCount, debrisSpeedRange, debrisAngleRange);

        if (breakParticles != null)
        {
            breakParticles.Play();
        }

        if (breakCameraShake != CameraShakeCue.Custom)
        {
            EventBus.Publish(new CameraShakeEvent(breakCameraShake));
        }

        EventBus.Publish(new WorldBreakableBrokenEvent(gameObject, hitPoint, hitDirection, source));

        SetSolidCollidersEnabled(false);
        if (activeVisualRoot != null) activeVisualRoot.SetActive(false);
        if (inactiveVisualRoot != null) inactiveVisualRoot.SetActive(true);

        DisableLinkedCameraLocks();
        UncoverLinkedMasks(immediate: false);
        OnBrokenStateApplied(immediate: false);
    }

    protected virtual void OnBrokenStateApplied(bool immediate)
    {
    }

    protected void SetSolidCollidersEnabled(bool enabled)
    {
        if (solidColliders == null) return;
        for (int i = 0; i < solidColliders.Length; i++)
        {
            if (solidColliders[i] != null)
            {
                solidColliders[i].enabled = enabled;
            }
        }
    }

    protected void SpawnDebrisBurst(Vector2 origin, int count, Vector2 speedRange, Vector2 angleRange)
    {
        if (debrisPrefab == null || count <= 0) return;

        float minSpeed = Mathf.Min(speedRange.x, speedRange.y);
        float maxSpeed = Mathf.Max(speedRange.x, speedRange.y);
        float minAngle = Mathf.Min(angleRange.x, angleRange.y);
        float maxAngle = Mathf.Max(angleRange.x, angleRange.y);

        for (int i = 0; i < count; i++)
        {
            GameObject instance = SpawnPooled(debrisPrefab, origin);
            if (instance == null) continue;

            if (instance.TryGetComponent<HardLandRockDebris>(out var debris))
            {
                float angleRad = Random.Range(minAngle, maxAngle) * Mathf.Deg2Rad;
                float speed = Random.Range(minSpeed, maxSpeed);
                Vector2 velocity = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * speed;
                debris.Launch(velocity);
            }
        }
    }

    protected static GameObject SpawnPooled(GameObject prefab, Vector3 position)
    {
        if (prefab == null) return null;
        return PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(prefab, position, Quaternion.identity)
            : Instantiate(prefab, position, Quaternion.identity);
    }

    private Vector3 GetEffectOrigin(Vector2 hitPoint)
    {
        if (hitPoint != Vector2.zero) return hitPoint;
        if (solidColliders != null && solidColliders.Length > 0 && solidColliders[0] != null)
        {
            return solidColliders[0].bounds.center;
        }
        return transform.position;
    }

    private void DisableLinkedCameraLocks()
    {
        if (cameraLocksToDisable == null) return;
        for (int i = 0; i < cameraLocksToDisable.Length; i++)
        {
            if (cameraLocksToDisable[i] != null)
            {
                cameraLocksToDisable[i].SetActive(false);
            }
        }
    }

    private void UncoverLinkedMasks(bool immediate)
    {
        if (linkedMasks == null) return;
        for (int i = 0; i < linkedMasks.Length; i++)
        {
            SecretRoomMask mask = linkedMasks[i];
            if (mask == null) continue;

            if (immediate)
            {
                mask.UncoverImmediate();
            }
            else
            {
                mask.Uncover();
            }
        }
    }
}
