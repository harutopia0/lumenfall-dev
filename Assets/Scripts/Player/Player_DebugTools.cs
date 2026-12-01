using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Provides runtime keyboard debug shortcuts for testing SOUL, health masks, and player revival.
/// </summary>
[RequireComponent(typeof(Player), typeof(Player_Health), typeof(Player_Soul))]
public class Player_DebugTools : MonoBehaviour
{
    private readonly struct DebugHotkeyBinding
    {
#if ENABLE_INPUT_SYSTEM
        public readonly Key InputSystemKey;
#endif
        public readonly KeyCode LegacyKey;
        public readonly Action Callback;

#if ENABLE_INPUT_SYSTEM
        public DebugHotkeyBinding(Key inputSystemKey, KeyCode legacyKey, Action callback)
        {
            InputSystemKey = inputSystemKey;
            LegacyKey = legacyKey;
            Callback = callback;
        }
#else
        public DebugHotkeyBinding(KeyCode legacyKey, Action callback)
        {
            LegacyKey = legacyKey;
            Callback = callback;
        }
#endif
    }

    [Header("Debug Settings")]
    [Tooltip("Enables runtime debug hotkeys F1-F5 while playing.")]
    [SerializeField] private bool enableDebugHotkeys = true;

    [Tooltip("SOUL points added per F2 key press.")]
    [SerializeField] private int soulGainStep = 11;

    [Tooltip("Mask count subtracted on F3 or restored on F4.")]
    [SerializeField] private int maskStep = 1;

    private Player player;
    private Player_Health health;
    private Player_Soul soul;
    private DebugHotkeyBinding[] bindings;

    private void Awake()
    {
        player = GetComponent<Player>();
        health = GetComponent<Player_Health>();
        soul = GetComponent<Player_Soul>();
        bindings = BuildHotkeyBindings();
    }

    private void Update()
    {
        if (!enableDebugHotkeys || bindings == null) return;

        for (int i = 0; i < bindings.Length; i++)
        {
            if (WasBindingPressed(bindings[i]))
            {
                bindings[i].Callback?.Invoke();
            }
        }
    }

    private DebugHotkeyBinding[] BuildHotkeyBindings()
    {
        return new[]
        {
#if ENABLE_INPUT_SYSTEM
            new DebugHotkeyBinding(Key.F1, KeyCode.F1, FillSoul),
            new DebugHotkeyBinding(Key.F2, KeyCode.F2, AddSoulStep),
            new DebugHotkeyBinding(Key.F3, KeyCode.F3, DamageOneMask),
            new DebugHotkeyBinding(Key.F4, KeyCode.F4, HealOneMask),
            new DebugHotkeyBinding(Key.F5, KeyCode.F5, RevivePlayer)
#else
            new DebugHotkeyBinding(KeyCode.F1, FillSoul),
            new DebugHotkeyBinding(KeyCode.F2, AddSoulStep),
            new DebugHotkeyBinding(KeyCode.F3, DamageOneMask),
            new DebugHotkeyBinding(KeyCode.F4, HealOneMask),
            new DebugHotkeyBinding(KeyCode.F5, RevivePlayer)
#endif
        };
    }

    /// <summary>
    /// Refills the player's SOUL vessel to <see cref="Player_Soul.MaxSoul"/>.
    /// </summary>
    public void FillSoul()
    {
        soul.GainSoul(soul.MaxSoul);
    }

    /// <summary>
    /// Adds the configured <see cref="soulGainStep"/> SOUL to the player vessel.
    /// </summary>
    public void AddSoulStep()
    {
        soul.GainSoul(soulGainStep);
    }

    /// <summary>
    /// Removes <see cref="maskStep"/> mask(s), bypassing i-frames and triggering death when masks hit zero.
    /// </summary>
    public void DamageOneMask()
    {
        health.ApplyHazardDamage(maskStep);
    }

    /// <summary>
    /// Restores <see cref="maskStep"/> mask(s) when the player is alive and below max masks.
    /// </summary>
    public void HealOneMask()
    {
        health.Heal(maskStep);
    }

    /// <summary>
    /// Revives the player back to full masks with restored input and physics when currently dead.
    /// </summary>
    public void RevivePlayer()
    {
        player.Revive();
    }

    private static bool WasBindingPressed(in DebugHotkeyBinding binding)
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            return Keyboard.current[binding.InputSystemKey].wasPressedThisFrame;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(binding.LegacyKey);
#else
        return false;
#endif
    }
}
