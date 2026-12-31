using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace Lumenfall.Core
{
    /// <summary>
    /// Published whenever the player's health mask count changes or needs a HUD refresh.
    /// </summary>
    public readonly struct PlayerHealthChangedEvent
    {
        /// <summary>Current remaining health masks.</summary>
        public readonly int CurrentHealth;

        /// <summary>Maximum health mask capacity.</summary>
        public readonly int MaxHealth;

        /// <summary><c>true</c> on heal or initial refresh; <c>false</c> on damage.</summary>
        public readonly bool IsIncrease;

        /// <summary>
        /// Initializes a <see cref="PlayerHealthChangedEvent"/> payload.
        /// </summary>
        /// <param name="currentHealth">Updated health mask count.</param>
        /// <param name="maxHealth">Maximum health mask capacity.</param>
        /// <param name="isIncrease"><c>true</c> if health increased or refreshed.</param>
        public PlayerHealthChangedEvent(int currentHealth, int maxHealth, bool isIncrease)
        {
            CurrentHealth = currentHealth;
            MaxHealth = maxHealth;
            IsIncrease = isIncrease;
        }
    }

    /// <summary>
    /// Published whenever the player's Lumen reserve changes or needs a HUD refresh.
    /// </summary>
    public readonly struct PlayerLumenChangedEvent
    {
        /// <summary>Current Lumen points held by the player.</summary>
        public readonly int CurrentLumen;

        /// <summary>Maximum Lumen vessel capacity.</summary>
        public readonly int MaxLumen;

        /// <summary><c>true</c> if Lumen increased or refreshed; <c>false</c> if consumed.</summary>
        public readonly bool IsIncrease;

        /// <summary>Configured Lumen threshold required to highlight a spell or Mend charge.</summary>
        public readonly int LumenCost;

        /// <summary><c>true</c> for continuous per-frame Mend drain ticks; <c>false</c> for burst gains or casts.</summary>
        public readonly bool IsGradual;

        /// <summary>Gets normalized Lumen fill in [0, 1].</summary>
        public float NormalizedCurrent => MaxLumen > 0 ? Mathf.Clamp01((float)CurrentLumen / MaxLumen) : 0f;

        /// <summary>Gets normalized maximum vessel fill (1.0).</summary>
        public float NormalizedMax => 1f;

        /// <summary>Gets the normalized single-charge threshold ratio relative to <see cref="MaxLumen"/>.</summary>
        public float LumenModifier => MaxLumen > 0 ? (float)LumenCost / MaxLumen : 0.3333f;

        /// <summary>Gets whether current Lumen meets or exceeds <see cref="LumenCost"/>.</summary>
        public bool HasCharge => CurrentLumen >= LumenCost;

        /// <summary>Gets whether the primary Lumen vessel is at maximum capacity.</summary>
        public bool IsFullLumen => MaxLumen > 0 && CurrentLumen >= MaxLumen;

        /// <summary>Gets the wave agitation multiplier sent to the HUD vessel shader.</summary>
        public float WaveAffector => IsIncrease ? 1.2f : 0.4f;

        /// <summary>
        /// Initializes a <see cref="PlayerLumenChangedEvent"/> payload.
        /// </summary>
        /// <param name="currentLumen">Updated current Lumen amount.</param>
        /// <param name="maxLumen">Maximum Lumen capacity.</param>
        /// <param name="isIncrease"><c>true</c> on gain/refresh; <c>false</c> on spend.</param>
        /// <param name="lumenCost">Configured single-charge Lumen threshold.</param>
        /// <param name="isGradual"><c>true</c> for smooth Mend drain ticks.</param>
        public PlayerLumenChangedEvent(int currentLumen, int maxLumen, bool isIncrease, int lumenCost = 33, bool isGradual = false)
        {
            CurrentLumen = currentLumen;
            MaxLumen = maxLumen;
            IsIncrease = isIncrease;
            LumenCost = lumenCost;
            IsGradual = isGradual;
        }
    }

    /// <summary>
    /// Published when the player dies so enemies and listeners can disengage cleanly.
    /// </summary>
    public readonly struct PlayerDeathEvent
    {
        /// <summary>World position where the player died.</summary>
        public readonly Vector3 Position;

        /// <summary>
        /// Initializes a <see cref="PlayerDeathEvent"/> payload.
        /// </summary>
        /// <param name="position">World position at death.</param>
        public PlayerDeathEvent(Vector3 position)
        {
            Position = position;
        }
    }

    /// <summary>
    /// Request to transition additively from the current room scene to another scene and entry gate.
    /// </summary>
    public readonly struct SceneTransitionEvent
    {
        /// <summary>Destination Unity scene name.</summary>
        public readonly string SceneName;

        /// <summary>Target entry gate or spawn point identifier inside the destination scene.</summary>
        public readonly string SpawnPointName;

        /// <summary>Gate orientation from which the player is exiting the source scene.</summary>
        public readonly GatePosition LeaveDirection;

        /// <summary>Optional extra delay in seconds before the player enters the destination room.</summary>
        public readonly float EntryDelay;

        /// <summary>When <c>true</c>, skips the default camera/screen fade-out before activating the next scene.</summary>
        public readonly bool PreventCameraFadeOut;

        /// <summary>When <c>true</c>, forces <see cref="Resources.UnloadUnusedAssets"/> after unloading the old room.</summary>
        public readonly bool AlwaysUnloadUnusedAssets;

        /// <summary>Optional ambient audio mixer snapshot applied on transition start.</summary>
        public readonly AudioMixerSnapshot AtmosSnapshot;

        /// <summary>Optional music audio mixer snapshot applied on transition start.</summary>
        public readonly AudioMixerSnapshot MusicSnapshot;

        /// <summary>
        /// Initializes a basic <see cref="SceneTransitionEvent"/> payload.
        /// </summary>
        /// <param name="sceneName">Destination scene name.</param>
        /// <param name="spawnPointName">Entry gate or spawn point name inside the destination scene.</param>
        public SceneTransitionEvent(string sceneName, string spawnPointName)
            : this(sceneName, spawnPointName, GatePosition.Unknown, 0f, false, false, null, null)
        {
        }

        /// <summary>
        /// Initializes a full <see cref="SceneTransitionEvent"/> payload matching <c>TransitionPoint</c> metadata.
        /// </summary>
        public SceneTransitionEvent(
            string sceneName,
            string spawnPointName,
            GatePosition leaveDirection,
            float entryDelay = 0f,
            bool preventCameraFadeOut = false,
            bool alwaysUnloadUnusedAssets = false,
            AudioMixerSnapshot atmosSnapshot = null,
            AudioMixerSnapshot musicSnapshot = null)
        {
            SceneName = sceneName;
            SpawnPointName = spawnPointName;
            LeaveDirection = leaveDirection;
            EntryDelay = entryDelay;
            PreventCameraFadeOut = preventCameraFadeOut;
            AlwaysUnloadUnusedAssets = alwaysUnloadUnusedAssets;
            AtmosSnapshot = atmosSnapshot;
            MusicSnapshot = musicSnapshot;
        }
    }

    /// <summary>
    /// Preset camera shake tiers matching <c>export_alt</c> <c>_GameCameras</c> <c>CameraShake</c> FSM.
    /// </summary>
    public enum CameraShakeCue
    {
        Custom = 0,
        Small = 1,
        EnemyKill = 2,
        Average = 3,
        Big = 4,
        Huge = 5,
        SuperDash = 6
    }

    /// <summary>
    /// Triggers a camera shake impulse via either a legacy normalized trauma value or an <c>export_alt</c> cue tier.
    /// </summary>
    public readonly struct CameraShakeEvent
    {
        /// <summary>Trauma intensity added in the range [0, 1] when <see cref="Cue"/> is <see cref="CameraShakeCue.Custom"/>.</summary>
        public readonly float Trauma;

        /// <summary>Preset shake tier (or <see cref="CameraShakeCue.Custom"/> when initialized from raw trauma).</summary>
        public readonly CameraShakeCue Cue;

        /// <summary>
        /// Initializes a <see cref="CameraShakeEvent"/> payload from a legacy trauma intensity.
        /// </summary>
        /// <param name="trauma">Trauma impulse in [0, 1].</param>
        public CameraShakeEvent(float trauma)
        {
            Trauma = trauma;
            Cue = CameraShakeCue.Custom;
        }

        /// <summary>
        /// Initializes a <see cref="CameraShakeEvent"/> payload from an <c>export_alt</c> shake cue preset.
        /// </summary>
        /// <param name="cue">Preset shake tier.</param>
        public CameraShakeEvent(CameraShakeCue cue)
        {
            Trauma = 0f;
            Cue = cue;
        }
    }

    /// <summary>
    /// Requests the active camera to snap immediately to its tracking target without damping.
    /// </summary>
    public readonly struct CameraSnapRequestedEvent
    {
    }

    /// <summary>
    /// Published by a <see cref="CameraLockArea"/> when the player enters, exits, or disables the trigger zone.
    /// </summary>
    public readonly struct CameraAreaChangedEvent
    {
        /// <summary>The <see cref="CameraLockArea"/> raising the change.</summary>
        public readonly CameraLockArea Area;

        /// <summary><c>true</c> if registering overlap; <c>false</c> if unregistering.</summary>
        public readonly bool IsRegistered;

        /// <summary>
        /// Initializes a <see cref="CameraAreaChangedEvent"/> payload.
        /// </summary>
        /// <param name="area">Affected <see cref="CameraLockArea"/>.</param>
        /// <param name="isRegistered"><c>true</c> on enter; <c>false</c> on exit or disable.</param>
        public CameraAreaChangedEvent(CameraLockArea area, bool isRegistered)
        {
            Area = area;
            IsRegistered = isRegistered;
        }
    }

    /// <summary>
    /// Forces the camera to lock onto a specific <see cref="CameraLockArea"/> and snap immediately.
    /// </summary>
    public readonly struct CameraForceAreaEvent
    {
        /// <summary>Target <see cref="CameraLockArea"/> to activate immediately.</summary>
        public readonly CameraLockArea Area;

        /// <summary>
        /// Initializes a <see cref="CameraForceAreaEvent"/> payload.
        /// </summary>
        /// <param name="area">Zone to enforce immediately.</param>
        public CameraForceAreaEvent(CameraLockArea area)
        {
            Area = area;
        }
    }

    /// <summary>
    /// Event published on scene entry or respawn to initialize the full overlapping
    /// <see cref="CameraLockArea"/> priority stack at the player's world position.
    /// </summary>
    public readonly struct CameraInitializeSceneAreasEvent
    {
        public readonly Scene TargetScene;
        public readonly Vector2 WorldPosition;

        public CameraInitializeSceneAreasEvent(Scene targetScene, Vector2 worldPosition)
        {
            TargetScene = targetScene;
            WorldPosition = worldPosition;
        }
    }

    /// <summary>
    /// Published after scene transition loads the target room and places the player.
    /// </summary>
    public readonly struct SceneTransitionCompletedEvent
    {
        /// <summary>Loaded destination scene.</summary>
        public readonly Scene TargetScene;

        /// <summary><c>true</c> if the destination is a playable room; <c>false</c> for menus or persistent scenes.</summary>
        public readonly bool IsGameplayScene;

        /// <summary>
        /// Initializes a <see cref="SceneTransitionCompletedEvent"/> payload.
        /// </summary>
        /// <param name="targetScene">Loaded destination scene.</param>
        /// <param name="isGameplayScene">Whether the scene is a gameplay room.</param>
        public SceneTransitionCompletedEvent(Scene targetScene, bool isGameplayScene)
        {
            TargetScene = targetScene;
            IsGameplayScene = isGameplayScene;
        }
    }

    /// <summary>
    /// Requests the persistent HUD canvases to become visible or hidden.
    /// </summary>
    public readonly struct HudVisibilityChangedEvent
    {
        /// <summary><c>true</c> to show the HUD; <c>false</c> to hide it.</summary>
        public readonly bool IsVisible;

        /// <summary>
        /// Initializes a <see cref="HudVisibilityChangedEvent"/> payload.
        /// </summary>
        /// <param name="isVisible">Desired HUD visibility.</param>
        public HudVisibilityChangedEvent(bool isVisible)
        {
            IsVisible = isVisible;
        }
    }

    /// <summary>
    /// Requests gameplay components to re-publish their current health and SOUL values for HUD sync.
    /// </summary>
    public readonly struct HudRefreshRequestedEvent
    {
    }

    /// <summary>
    /// Published when the gameplay opening intro finishes (or via debug hotkey) so the HUD reveals cleanly.
    /// </summary>
    public readonly struct IntroCompletedEvent
    {
        /// <summary>
        /// When <c>true</c>, resets and replays the HUD appear sequence even if the intro already completed.
        /// </summary>
        public readonly bool ReplayIfAlreadyPlayed;

        /// <summary>
        /// Initializes an <see cref="IntroCompletedEvent"/> payload.
        /// </summary>
        /// <param name="replayIfAlreadyPlayed"><c>true</c> for debug replay triggers; <c>false</c> for one-shot cutscenes.</param>
        public IntroCompletedEvent(bool replayIfAlreadyPlayed = false)
        {
            ReplayIfAlreadyPlayed = replayIfAlreadyPlayed;
        }
    }

    /// <summary>
    /// Sets the persistent transition screen fade overlay alpha and raycast blocking state.
    /// </summary>
    public readonly struct ScreenFadeSetEvent
    {
        /// <summary>Normalized fade alpha in [0, 1].</summary>
        public readonly float Alpha;

        /// <summary>Whether the fade overlay should block UI raycasts.</summary>
        public readonly bool BlockRaycasts;

        /// <summary>
        /// Initializes a <see cref="ScreenFadeSetEvent"/> payload.
        /// </summary>
        /// <param name="alpha">Normalized fade overlay opacity in [0, 1].</param>
        /// <param name="blockRaycasts"><c>true</c> to block pointer/UI input while faded.</param>
        public ScreenFadeSetEvent(float alpha, bool blockRaycasts)
        {
            Alpha = alpha;
            BlockRaycasts = blockRaycasts;
        }
    }

    /// <summary>
    /// Published whenever an entity's melee attack strikes a living <see cref="IDamageable"/> target.
    /// </summary>
    public readonly struct CombatHitEvent
    {
        /// <summary>Root GameObject of the attacking entity.</summary>
        public readonly GameObject Attacker;

        /// <summary>Collider that received the hit.</summary>
        public readonly Collider2D Target;

        /// <summary>Resolved world-space contact point on the target surface.</summary>
        public readonly Vector2 HitPoint;

        /// <summary>Normalized melee strike direction vector.</summary>
        public readonly Vector2 HitDirection;

        /// <summary>Damage amount dealt by the strike.</summary>
        public readonly float Damage;

        /// <summary>
        /// Initializes a <see cref="CombatHitEvent"/> payload.
        /// </summary>
        /// <param name="attacker">Attacking entity GameObject.</param>
        /// <param name="target">Struck target collider.</param>
        /// <param name="hitPoint">World impact coordinate.</param>
        /// <param name="hitDirection">Normalized attack direction.</param>
        /// <param name="damage">Damage inflicted on the target.</param>
        public CombatHitEvent(GameObject attacker, Collider2D target, Vector2 hitPoint, Vector2 hitDirection, float damage)
        {
            Attacker = attacker;
            Target = target;
            HitPoint = hitPoint;
            HitDirection = hitDirection;
            Damage = damage;
        }
    }

    /// <summary>
    /// Requests a brief unscaled hit-stop / FreezeMoment time-scale pulse handled by <see cref="TimeController"/>.
    /// </summary>
    public readonly struct HitStopRequestedEvent
    {
        /// <summary>Hold duration at <see cref="TimeScale"/> in unscaled seconds.</summary>
        public readonly float Duration;

        /// <summary>Target <see cref="Time.timeScale"/> during the hit-stop window.</summary>
        public readonly float TimeScale;

        /// <summary>Optional ramp-down duration in unscaled seconds before hold.</summary>
        public readonly float RampDownDuration;

        /// <summary>Optional ramp-up duration in unscaled seconds back to 1.0 after hold.</summary>
        public readonly float RampUpDuration;

        /// <summary>
        /// Initializes a <see cref="HitStopRequestedEvent"/> payload.
        /// </summary>
        /// <param name="duration">Unscaled hit-stop hold duration in seconds.</param>
        /// <param name="timeScale">Target time scale clamped to [0, 1].</param>
        /// <param name="rampDownDuration">Optional ramp-down time in seconds (<c>export_alt</c> FreezeMoment parity).</param>
        /// <param name="rampUpDuration">Optional ramp-up time in seconds (<c>export_alt</c> FreezeMoment parity).</param>
        public HitStopRequestedEvent(
            float duration,
            float timeScale = 0f,
            float rampDownDuration = 0f,
            float rampUpDuration = 0f)
        {
            Duration = duration;
            TimeScale = Mathf.Clamp01(timeScale);
            RampDownDuration = Mathf.Max(0f, rampDownDuration);
            RampUpDuration = Mathf.Max(0f, rampUpDuration);
        }
    }

    /// <summary>
    /// Published when a melee nail strike hits solid terrain or spike/block surfaces.
    /// </summary>
    public readonly struct TerrainThunkEvent
    {
        /// <summary>Root GameObject of the attacking entity.</summary>
        public readonly GameObject Attacker;

        /// <summary>World-space contact point on the struck surface.</summary>
        public readonly Vector2 HitPoint;

        /// <summary>Normalized melee strike direction vector.</summary>
        public readonly Vector2 HitDirection;

        /// <summary><c>true</c> for spike/block tink hits; <c>false</c> for solid terrain thunks.</summary>
        public readonly bool IsSpikeOrBlock;

        /// <summary>
        /// Initializes a <see cref="TerrainThunkEvent"/> payload.
        /// </summary>
        /// <param name="attacker">Root GameObject of the attacking entity.</param>
        /// <param name="hitPoint">World-space contact coordinate on the struck surface.</param>
        /// <param name="hitDirection">Normalized melee strike direction.</param>
        /// <param name="isSpikeOrBlock"><c>true</c> for metallic spike/block tinks; <c>false</c> for solid terrain thunks.</param>
        public TerrainThunkEvent(GameObject attacker, Vector2 hitPoint, Vector2 hitDirection, bool isSpikeOrBlock)
        {
            Attacker = attacker;
            HitPoint = hitPoint;
            HitDirection = hitDirection;
            IsSpikeOrBlock = isSpikeOrBlock;
        }
    }

    /// <summary>
    /// Controls continuous camera rumble trauma (such as long-fall rumble) independently from burst shakes.
    /// </summary>
    public readonly struct CameraRumbleEvent
    {
        /// <summary><c>true</c> to sustain continuous rumble; <c>false</c> to stop it.</summary>
        public readonly bool IsActive;

        /// <summary>Normalized rumble intensity clamped to [0, 1].</summary>
        public readonly float Intensity;

        /// <summary>
        /// Initializes a <see cref="CameraRumbleEvent"/> payload.
        /// </summary>
        /// <param name="isActive"><c>true</c> to activate continuous rumble; <c>false</c> to clear it.</param>
        /// <param name="intensity">Rumble trauma intensity in [0, 1].</param>
        public CameraRumbleEvent(bool isActive, float intensity)
        {
            IsActive = isActive;
            Intensity = isActive ? Mathf.Clamp01(intensity) : 0f;
        }
    }

    /// <summary>
    /// Requests the active scene intro sequence to reset and replay from the beginning (debug <c>F6</c>).
    /// </summary>
    public readonly struct OpeningIntroReplayRequestedEvent
    {
    }

    /// <summary>
    /// Published by <see cref="Lumenfall.UI.HUD.HealthHudController"/> once all intro health masks finish appearing.
    /// </summary>
    public readonly struct HudIntroFinishedEvent
    {
    }

    /// <summary>
    /// Requests all active persistent items in the current scene to save state into <see cref="SceneData"/> before unloading.
    /// </summary>
    public readonly struct SaveLevelStateRequestedEvent
    {
    }

    /// <summary>
    /// Requests active semi-persistent items to reset their state (on player death or bench rest).
    /// </summary>
    public readonly struct ResetSemiPersistentRequestedEvent
    {
    }

    /// <summary>
    /// Published after the player completes entering a room and regains control.
    /// </summary>
    public readonly struct RoomFinishedEnteringEvent
    {
        public readonly Scene TargetScene;
        public readonly string SceneName;

        public RoomFinishedEnteringEvent(Scene targetScene, string sceneName)
        {
            TargetScene = targetScene;
            SceneName = sceneName;
        }
    }

    /// <summary>
    /// Published by <see cref="Player_DeadState"/> when the player death animation finishes and respawn transition should begin.
    /// </summary>
    public readonly struct PlayerDeathRespawnRequestedEvent
    {
    }

    /// <summary>
    /// Published when an arena boss or mini-boss encounter starts and locks its gates.
    /// </summary>
    public readonly struct BossEncounterStartedEvent
    {
        public readonly string EncounterId;
        public readonly string DisplayName;
        public readonly bool IsBoss;
        public readonly bool DisplayRight;

        public BossEncounterStartedEvent(string encounterId, string displayName, bool isBoss, bool displayRight = false)
        {
            EncounterId = encounterId;
            DisplayName = displayName;
            IsBoss = isBoss;
            DisplayRight = displayRight;
        }
    }

    /// <summary>
    /// Published when a boss title banner should dismiss (<c>export_alt</c> <c>NPC TITLE DOWN</c>).
    /// </summary>
    public readonly struct BossTitleDismissRequestedEvent
    {
        public readonly string EncounterId;

        public BossTitleDismissRequestedEvent(string encounterId)
        {
            EncounterId = encounterId;
        }
    }

    /// <summary>
    /// Published when an arena boss, mini-boss, or ambush wave encounter is cleared.
    /// </summary>
    public readonly struct BossDefeatedEvent
    {
        public readonly string EncounterId;
        public readonly string DisplayName;
        public readonly Vector3 DefeatPosition;

        public BossDefeatedEvent(string encounterId, string displayName, Vector3 defeatPosition)
        {
            EncounterId = encounterId;
            DisplayName = displayName;
            DefeatPosition = defeatPosition;
        }
    }

    /// <summary>
    /// Published when a main boss begins an encounter roar so the player can enter roar lock
    /// and camera rumble / roar wave VFX can synchronize cleanly.
    /// </summary>
    public readonly struct BossRoarEvent
    {
        public readonly Vector3 SourcePosition;
        public readonly float Duration;
        public readonly bool LockPlayer;

        public BossRoarEvent(Vector3 sourcePosition, float duration, bool lockPlayer = true)
        {
            SourcePosition = sourcePosition;
            Duration = duration;
            LockPlayer = lockPlayer;
        }
    }

    /// <summary>
    /// Published when the player enters or exits Starfall Slam / Abyssal Cataclysm downward plunge
    /// so <see cref="BreakableFloor"/> instances can switch between Solid and Transient trigger mode.
    /// </summary>
    public readonly struct StarfallPlungeStateChangedEvent
    {
        public readonly bool IsPlunging;
        public readonly Player_Abilities.SpellTier ActiveTier;

        public StarfallPlungeStateChangedEvent(bool isPlunging, Player_Abilities.SpellTier activeTier)
        {
            IsPlunging = isPlunging;
            ActiveTier = activeTier;
        }
    }

    /// <summary>
    /// Published when any world breakable surface (wall, floor, ceiling) shatters.
    /// </summary>
    public readonly struct WorldBreakableBrokenEvent
    {
        public readonly GameObject BreakableObject;
        public readonly Vector2 HitPoint;
        public readonly Vector2 HitDirection;
        public readonly BreakAttackSource Source;

        public WorldBreakableBrokenEvent(
            GameObject breakableObject,
            Vector2 hitPoint,
            Vector2 hitDirection,
            BreakAttackSource source)
        {
            BreakableObject = breakableObject;
            HitPoint = hitPoint;
            HitDirection = hitDirection;
            Source = source;
        }
    }

    /// <summary>
    /// Published when the player completes the Rest Burst on a <see cref="RestBench"/>.
    /// </summary>
    public readonly struct BenchRestedEvent
    {
        public readonly RestBench Bench;
        public readonly Vector3 Position;

        public BenchRestedEvent(RestBench bench, Vector3 position)
        {
            Bench = bench;
            Position = position;
        }
    }

    /// <summary>
    /// Published when the player releases a charged Blade Art (Sunder Slash, Gale Rend, or Tempest Whirl).
    /// </summary>
    public readonly struct BladeArtReleasedEvent
    {
        public readonly BreakAttackSource ArtSource;
        public readonly Vector3 Position;

        public BladeArtReleasedEvent(BreakAttackSource artSource, Vector3 position)
        {
            ArtSource = artSource;
            Position = position;
        }
    }

    /// <summary>
    /// Published immediately when an ability or upgrade is unlocked on <see cref="Player_Abilities"/>.
    /// </summary>
    public readonly struct AbilityUnlockedEvent
    {
        public readonly AbilityId AbilityId;
        public readonly bool IsUpgrade;

        public AbilityUnlockedEvent(AbilityId abilityId, bool isUpgrade)
        {
            AbilityId = abilityId;
            IsUpgrade = isUpgrade;
        }
    }

    /// <summary>
    /// Published when the player finishes the orb absorption sequence and should view the unlock popup.
    /// </summary>
    public readonly struct AbilityAcquirePopupRequestedEvent
    {
        public readonly AbilityId AbilityId;
        public readonly AbilityDisplayData DisplayData;

        public AbilityAcquirePopupRequestedEvent(AbilityId abilityId, AbilityDisplayData displayData)
        {
            AbilityId = abilityId;
            DisplayData = displayData;
        }
    }

    /// <summary>
    /// Published when the player dismisses the ability acquire popup so <see cref="Player_AbilityAcquireState"/> can stand up.
    /// </summary>
    public readonly struct AbilityAcquirePopupClosedEvent
    {
        public readonly AbilityId AbilityId;

        public AbilityAcquirePopupClosedEvent(AbilityId abilityId)
        {
            AbilityId = abilityId;
        }
    }

    /// <summary>
    /// Published at the climax of an ability acquire sequence to trigger a full-screen flash overlay.
    /// </summary>
    public readonly struct AbilityAcquireFlashEvent
    {
        public readonly Color FlashColor;
        public readonly float PeakAlpha;
        public readonly float Duration;

        public AbilityAcquireFlashEvent(Color flashColor, float peakAlpha = 0.78f, float duration = 0.45f)
        {
            FlashColor = flashColor;
            PeakAlpha = peakAlpha;
            Duration = duration;
        }
    }

    /// <summary>
    /// Published when a <see cref="FountainLockSwitch"/> toggles between State A and State B.
    /// </summary>
    public readonly struct FountainLockStateChangedEvent
    {
        public readonly string LockFlagKey;
        public readonly bool IsStateB;

        public FountainLockStateChangedEvent(string lockFlagKey, bool isStateB)
        {
            LockFlagKey = lockFlagKey;
            IsStateB = isStateB;
        }
    }

    /// <summary>
    /// Published when a player melee slash clashes with a parryable <see cref="EnemyMeleeHitbox"/>
    /// (<c>export_alt</c> <c>nail_clash_tink</c> parity).
    /// </summary>
    public readonly struct NailParryEvent
    {
        public readonly GameObject Attacker;
        public readonly Vector2 ParryOrigin;
        public readonly Vector2 AttackDirection;
        public readonly EnemyMeleeHitbox ParriedHitbox;

        public NailParryEvent(GameObject attacker, Vector2 parryOrigin, Vector2 attackDirection, EnemyMeleeHitbox parriedHitbox)
        {
            Attacker = attacker;
            ParryOrigin = parryOrigin;
            AttackDirection = attackDirection;
            ParriedHitbox = parriedHitbox;
        }
    }
}
