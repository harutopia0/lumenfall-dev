using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Hit-activated fountain switch (e.g. Trefoil Sanctum 04) that toggles a cross-scene global boolean
/// between State A (<c>false</c>) and State B (<c>true</c>) and notifies all <see cref="FountainGate"/>s.
/// </summary>
public class FountainLockSwitch : MonoBehaviour, IBreakable
{
    [Header("Cross-Scene State")]
    [SerializeField] private string lockFlagKey = "fountain_lock_state_b";
    [SerializeField] private float hitCooldown = 0.40f;

    [Header("Visuals & Audio")]
    [SerializeField] private GameObject stateAVisual;
    [SerializeField] private GameObject stateBVisual;
    [SerializeField] private SoundCue toggleSoundCue;
    [SerializeField] private CameraShakeCue toggleShake = CameraShakeCue.Average;

    private bool isStateB;
    private float cooldownTimer;

    public string LockFlagKey => lockFlagKey;
    public bool IsStateB => isStateB;
    public bool IsBroken => false;

    private void Start()
    {
        isStateB = !string.IsNullOrEmpty(lockFlagKey) && SceneData.Instance.GetGlobalBool(lockFlagKey);
        ApplyVisuals();
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
        {
            cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
        }
    }

    public BreakHitResult TryHit(in BreakHitInfo hit)
    {
        if (cooldownTimer > 0f) return BreakHitResult.Ignored;
        if (!BreakRequirementUtility.IsNailSource(hit.Source)) return BreakHitResult.Rejected;

        cooldownTimer = hitCooldown;
        ToggleState(immediate: false);
        return BreakHitResult.Damaged;
    }

    public void Break(Vector2 hitPoint, Vector2 hitDirection)
    {
        TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, hitPoint, hitDirection));
    }

    /// <summary>
    /// Toggles State A &lt;-&gt; State B, updates <see cref="SceneData"/>, and broadcasts <see cref="FountainLockStateChangedEvent"/>.
    /// </summary>
    public void ToggleState(bool immediate = false)
    {
        isStateB = !isStateB;
        if (!string.IsNullOrEmpty(lockFlagKey))
        {
            SceneData.Instance.SetGlobalBool(lockFlagKey, isStateB);
        }

        ApplyVisuals();

        if (!immediate)
        {
            if (toggleSoundCue.IsValid && AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayAtPosition(toggleSoundCue, transform.position);
            }
            EventBus.Publish(new HitStopRequestedEvent(0.035f, 0f, 0.04f, 0.04f));
            if (toggleShake != CameraShakeCue.Custom)
            {
                EventBus.Publish(new CameraShakeEvent(toggleShake));
            }
        }

        EventBus.Publish(new FountainLockStateChangedEvent(lockFlagKey, isStateB));
    }

    private void ApplyVisuals()
    {
        if (stateAVisual != null) stateAVisual.SetActive(!isStateB);
        if (stateBVisual != null) stateBVisual.SetActive(isStateB);
    }
}
