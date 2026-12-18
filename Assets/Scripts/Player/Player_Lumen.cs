using UnityEngine;
using UnityEngine.Serialization;
using Lumenfall.Core;

/// <summary>
/// Manages player Lumen storage, melee hit gains, Mend/spell spending, and Lumen HUD change broadcasts.
/// </summary>
public class Player_Lumen : MonoBehaviour
{
    [Header("Lumen Settings")]
    [Tooltip("Maximum Lumen stored in the primary vessel.")]
    [FormerlySerializedAs("maxSoul")]
    [SerializeField] private int maxLumen = 99;

    [Tooltip("Current Lumen amount available to the player.")]
    [FormerlySerializedAs("currentSoul")]
    [SerializeField] private int currentLumen = 0;

    [Tooltip("Lumen gained per enemy hit with the Glimmer Blade.")]
    [FormerlySerializedAs("soulPerHit")]
    [SerializeField] private int lumenPerHit = 11;

    [Tooltip("Lumen required and drained per healed mask when channeling Lumen Mend.")]
    [FormerlySerializedAs("focusSoulCost")]
    [SerializeField] private int mendLumenCost = 33;

    /// <summary>Gets the current Lumen amount.</summary>
    public int CurrentLumen => currentLumen;

    /// <summary>Gets the maximum Lumen vessel capacity.</summary>
    public int MaxLumen => maxLumen;

    /// <summary>Gets the Lumen awarded per blade strike.</summary>
    public int LumenPerHit => lumenPerHit;

    /// <summary>Gets the configured Lumen cost required per Mend heal.</summary>
    public int MendLumenCost => mendLumenCost;

    private void OnEnable()
    {
        EventBus.Subscribe<HudRefreshRequestedEvent>(OnHudRefreshRequested);
        EventBus.Publish(new PlayerLumenChangedEvent(currentLumen, maxLumen, true, mendLumenCost));
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<HudRefreshRequestedEvent>(OnHudRefreshRequested);
    }

    private void OnHudRefreshRequested(HudRefreshRequestedEvent _)
    {
        EventBus.Publish(new PlayerLumenChangedEvent(currentLumen, maxLumen, true, mendLumenCost));
    }

    private void Start()
    {
        EventBus.Publish(new PlayerLumenChangedEvent(currentLumen, maxLumen, true, mendLumenCost));
    }

    /// <summary>
    /// Checks whether the player currently holds at least <paramref name="amount"/> Lumen.
    /// </summary>
    /// <param name="amount">Required Lumen amount.</param>
    /// <returns><c>true</c> if current Lumen is greater than or equal to <paramref name="amount"/>.</returns>
    public bool HasEnoughLumen(int amount) => currentLumen >= amount;

    /// <summary>
    /// Deducts <paramref name="amount"/> Lumen if available and broadcasts <see cref="PlayerLumenChangedEvent"/>.
    /// </summary>
    /// <param name="amount">Lumen points to subtract.</param>
    /// <param name="isGradual"><c>true</c> during per-frame Mend channel ticks to avoid tween lag on the HUD.</param>
    /// <returns><c>true</c> if the deduction succeeded; <c>false</c> if Lumen was insufficient.</returns>
    public bool ConsumeLumen(int amount, bool isGradual = false)
    {
        if (amount <= 0) return true;
        if (currentLumen < amount) return false;

        currentLumen -= amount;
        EventBus.Publish(new PlayerLumenChangedEvent(currentLumen, maxLumen, false, mendLumenCost, isGradual));
        return true;
    }

    /// <summary>
    /// Adds <paramref name="amount"/> Lumen clamped to <see cref="MaxLumen"/> and notifies subscribers.
    /// </summary>
    /// <param name="amount">Lumen points gained.</param>
    public void GainLumen(int amount)
    {
        currentLumen = Mathf.Clamp(currentLumen + amount, 0, maxLumen);
        EventBus.Publish(new PlayerLumenChangedEvent(currentLumen, maxLumen, true, mendLumenCost));
    }

    /// <summary>
    /// Restores <paramref name="amount"/> Lumen during reaction-grace cancellation without triggering gain wave or threshold VFX.
    /// </summary>
    /// <param name="amount">Lumen points to refund.</param>
    public void RefundLumen(int amount)
    {
        if (amount <= 0) return;

        currentLumen = Mathf.Clamp(currentLumen + amount, 0, maxLumen);
        EventBus.Publish(new PlayerLumenChangedEvent(currentLumen, maxLumen, true, mendLumenCost, isGradual: true));
    }

    /// <summary>
    /// Clears all stored Lumen (used on death respawn and main menu reset).
    /// </summary>
    public void ClearLumen()
    {
        currentLumen = 0;
        EventBus.Publish(new PlayerLumenChangedEvent(currentLumen, maxLumen, false, mendLumenCost, isGradual: true));
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            currentLumen = Mathf.Clamp(currentLumen, 0, maxLumen);
            EventBus.Publish(new PlayerLumenChangedEvent(currentLumen, maxLumen, true, mendLumenCost));
        }
    }
#endif
}
