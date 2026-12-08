using System;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Manages player SOUL storage, melee hit gains, Focus/spell spending, and SOUL HUD change broadcasts.
/// </summary>
public class Player_Soul : MonoBehaviour
{
    [Header("Soul Settings")]
    [Tooltip("Maximum SOUL stored in the primary vessel.")]
    [SerializeField] private int maxSoul = 99;

    [Tooltip("Current SOUL amount available to the player.")]
    [SerializeField] private int currentSoul = 0;

    [Tooltip("SOUL gained per enemy hit with the nail.")]
    [SerializeField] private int soulPerHit = 11;

    [Tooltip("SOUL required and drained per healed mask when channeling Focus.")]
    [SerializeField] private int focusSoulCost = 33;

    /// <summary>Gets the current SOUL amount.</summary>
    public int CurrentSoul => currentSoul;

    /// <summary>Gets the maximum SOUL vessel capacity.</summary>
    public int MaxSoul => maxSoul;

    /// <summary>Gets the SOUL awarded per nail strike.</summary>
    public int SoulPerHit => soulPerHit;

    /// <summary>Gets the configured SOUL cost required per Focus heal.</summary>
    public int FocusSoulCost => focusSoulCost;

    private void OnEnable()
    {
        EventBus.Subscribe<HudRefreshRequestedEvent>(OnHudRefreshRequested);
        EventBus.Publish(new PlayerSoulChangedEvent(currentSoul, maxSoul, true, focusSoulCost));
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<HudRefreshRequestedEvent>(OnHudRefreshRequested);
    }

    private void OnHudRefreshRequested(HudRefreshRequestedEvent _)
    {
        EventBus.Publish(new PlayerSoulChangedEvent(currentSoul, maxSoul, true, focusSoulCost));
    }

    private void Start()
    {
        EventBus.Publish(new PlayerSoulChangedEvent(currentSoul, maxSoul, true, focusSoulCost));
    }

    /// <summary>
    /// Checks whether the player currently holds at least <paramref name="amount"/> SOUL.
    /// </summary>
    /// <param name="amount">Required SOUL amount.</param>
    /// <returns><c>true</c> if current SOUL is greater than or equal to <paramref name="amount"/>.</returns>
    public bool HasEnoughSoul(int amount) => currentSoul >= amount;

    /// <summary>
    /// Deducts <paramref name="amount"/> SOUL if available and broadcasts <see cref="PlayerSoulChangedEvent"/>.
    /// </summary>
    /// <param name="amount">SOUL points to subtract.</param>
    /// <param name="isGradual"><c>true</c> during per-frame Focus channel ticks to avoid tween lag on the HUD.</param>
    /// <returns><c>true</c> if the deduction succeeded; <c>false</c> if SOUL was insufficient.</returns>
    public bool ConsumeSoul(int amount, bool isGradual = false)
    {
        if (amount <= 0) return true;
        if (currentSoul < amount) return false;

        currentSoul -= amount;
        EventBus.Publish(new PlayerSoulChangedEvent(currentSoul, maxSoul, false, focusSoulCost, isGradual));
        return true;
    }

    /// <summary>
    /// Adds <paramref name="amount"/> SOUL clamped to <see cref="MaxSoul"/> and notifies subscribers.
    /// </summary>
    /// <param name="amount">SOUL points gained.</param>
    public void GainSoul(int amount)
    {
        currentSoul = Mathf.Clamp(currentSoul + amount, 0, maxSoul);
        EventBus.Publish(new PlayerSoulChangedEvent(currentSoul, maxSoul, true, focusSoulCost));
    }

    /// <summary>
    /// Restores <paramref name="amount"/> SOUL during reaction-grace cancellation without triggering gain wave or threshold VFX.
    /// </summary>
    /// <param name="amount">SOUL points to refund.</param>
    public void RefundSoul(int amount)
    {
        if (amount <= 0) return;

        currentSoul = Mathf.Clamp(currentSoul + amount, 0, maxSoul);
        EventBus.Publish(new PlayerSoulChangedEvent(currentSoul, maxSoul, true, focusSoulCost, isGradual: true));
    }

    /// <summary>
    /// Clears all stored SOUL (used on death respawn and main menu reset).
    /// </summary>
    public void ClearSoul()
    {
        currentSoul = 0;
        EventBus.Publish(new PlayerSoulChangedEvent(currentSoul, maxSoul, false, focusSoulCost, isGradual: true));
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            currentSoul = Mathf.Clamp(currentSoul, 0, maxSoul);
            EventBus.Publish(new PlayerSoulChangedEvent(currentSoul, maxSoul, true, focusSoulCost));
        }
    }
#endif
}
