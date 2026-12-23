#if UNITY_EDITOR || DEBUG
using System;
#endif
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Lumenfall.Core;

/// <summary>
/// Provides runtime keyboard debug shortcuts for testing Lumen, health masks, ability upgrades, and player revival.
/// </summary>
[RequireComponent(typeof(Player), typeof(Player_Health), typeof(Player_Lumen))]
public class Player_DebugTools : MonoBehaviour
{
#if UNITY_EDITOR || DEBUG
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
#endif

    [Header("Debug Settings")]
    [Tooltip("Enables runtime debug hotkeys F1-F6 while playing.")]
    [SerializeField] private bool enableDebugHotkeys = true;

    [Tooltip("SOUL points added per F2 key press.")]
    [SerializeField] private int soulGainStep = 11;

    [Tooltip("Mask count subtracted on F3 or restored on F4.")]
    [SerializeField] private int maskStep = 1;

    private Player player;
    private Player_Health health;
    private Player_Lumen lumen;
    private Player_Abilities abilities;
#if UNITY_EDITOR || DEBUG
    private DebugHotkeyBinding[] bindings;
#endif

    private void Awake()
    {
        player = GetComponent<Player>();
        health = GetComponent<Player_Health>();
        lumen = GetComponent<Player_Lumen>();
        abilities = GetComponent<Player_Abilities>();
#if UNITY_EDITOR || DEBUG
        if (!Debug.isDebugBuild && !Application.isEditor) return;
        bindings = BuildHotkeyBindings();
#endif
    }

#if UNITY_EDITOR || DEBUG
    private void Update()
    {
        if ((!Debug.isDebugBuild && !Application.isEditor) || !enableDebugHotkeys || bindings == null) return;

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
            new DebugHotkeyBinding(Key.F1, KeyCode.F1, FillLumen),
            new DebugHotkeyBinding(Key.F2, KeyCode.F2, AddLumenStep),
            new DebugHotkeyBinding(Key.F3, KeyCode.F3, DamageOneMask),
            new DebugHotkeyBinding(Key.F4, KeyCode.F4, HealOneMask),
            new DebugHotkeyBinding(Key.F5, KeyCode.F5, RevivePlayer),
            new DebugHotkeyBinding(Key.F6, KeyCode.F6, CompleteHudIntro),
            new DebugHotkeyBinding(Key.F7, KeyCode.F7, ToggleAllAbilityUpgrades),
            new DebugHotkeyBinding(Key.F8, KeyCode.F8, ToggleBlademasterGrace)
#else
            new DebugHotkeyBinding(KeyCode.F1, FillLumen),
            new DebugHotkeyBinding(KeyCode.F2, AddLumenStep),
            new DebugHotkeyBinding(KeyCode.F3, DamageOneMask),
            new DebugHotkeyBinding(KeyCode.F4, HealOneMask),
            new DebugHotkeyBinding(KeyCode.F5, RevivePlayer),
            new DebugHotkeyBinding(KeyCode.F6, CompleteHudIntro),
            new DebugHotkeyBinding(KeyCode.F7, ToggleAllAbilityUpgrades),
            new DebugHotkeyBinding(KeyCode.F8, ToggleBlademasterGrace)
#endif
        };
    }

    private static bool WasBindingPressed(in DebugHotkeyBinding binding)
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            return Keyboard.current[binding.InputSystemKey]?.wasPressedThisFrame == true;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(binding.LegacyKey);
#else
        return false;
#endif
    }
#endif

    /// <summary>
    /// Refills the player's Lumen vessel to <see cref="Player_Lumen.MaxLumen"/>.
    /// </summary>
    public void FillLumen()
    {
        if (lumen == null) return;
        lumen.GainLumen(lumen.MaxLumen);
    }

    /// <summary>
    /// Adds the configured <see cref="soulGainStep"/> Lumen to the player vessel.
    /// </summary>
    public void AddLumenStep()
    {
        if (lumen == null) return;
        lumen.GainLumen(soulGainStep);
    }

    /// <summary>
    /// Toggles all 4 upgraded skills (Umbral Veil, Eclipse Lance, Abyssal Cataclysm, Void Tempest) on <see cref="Player_Abilities"/>.
    /// </summary>
    public void ToggleAllAbilityUpgrades()
    {
        abilities?.ToggleAllUpgrades();
    }

    /// <summary>
    /// Toggles Blademaster's Grace (faster Blade Art charge 1.35s -> 0.75s) for debug playtesting.
    /// </summary>
    public void ToggleBlademasterGrace()
    {
        if (abilities == null) return;
        bool next = !abilities.HasBlademasterGrace;
        abilities.SetBlademasterGraceUnlocked(next);
        Debug.Log($"[Player_Abilities] Blademaster's Grace {(next ? "ENABLED (0.75s)" : "DISABLED (1.35s)")}.");
    }

    /// <summary>
    /// Removes <see cref="maskStep"/> mask(s), bypassing i-frames and triggering death when masks hit zero.
    /// </summary>
    public void DamageOneMask()
    {
        if (health == null) return;
        health.ApplyHazardDamage(maskStep);
    }

    /// <summary>
    /// Restores <see cref="maskStep"/> mask(s) when the player is alive and below max masks.
    /// </summary>
    public void HealOneMask()
    {
        if (health == null) return;
        health.Heal(maskStep);
    }

    /// <summary>
    /// Revives the player back to full masks with restored input and physics when currently dead.
    /// </summary>
    public void RevivePlayer()
    {
        if (player == null) return;
        player.Revive();
    }

    /// <summary>
    /// Replays the active room's opening intro when present, or falls back to replaying the HUD appear sequence.
    /// </summary>
    [ContextMenu("Complete / Replay Opening Intro")]
    public void CompleteHudIntro()
    {
        if (EventBus.HasSubscribers<OpeningIntroReplayRequestedEvent>())
        {
            EventBus.Publish(new OpeningIntroReplayRequestedEvent());
            return;
        }

        EventBus.Publish(new IntroCompletedEvent(replayIfAlreadyPlayed: true));
    }
}
