using UnityEngine;
using UnityEngine.Serialization;
using Lumenfall.Core;

/// <summary>
/// Coordinates 2D player movement, combat, spell, and hazard sound effects via <see cref="AudioManager"/>
/// and explicit serialized looping <see cref="AudioSource"/> components.
/// </summary>
public class Player_Audio : MonoBehaviour
{
    [Header("Looping AudioSources (Assigned in Prefab)")]
    [SerializeField] private AudioSource footstepsLoopSource;
    [FormerlySerializedAs("wallSlideLoopSource")]
    [SerializeField] private AudioSource briarClingLoopSource;
    [SerializeField] private AudioSource fallingLoopSource;
    [FormerlySerializedAs("focusChargeLoopSource")]
    [SerializeField] private AudioSource lumenMendChargeLoopSource;
    [FormerlySerializedAs("superDashChargeLoopSource")]
    [SerializeField] private AudioSource astralSurgeChargeLoopSource;
    [FormerlySerializedAs("superDashFlightLoopSource")]
    [SerializeField] private AudioSource astralSurgeFlightLoopSource;

    [Header("Falling Wind Loop Fade")]
    [SerializeField] private float fallingTargetVolume = 0.7f;
    [SerializeField] private float fallingFadeDuration = 0.7f;

    [Header("Movement & Damage Cues")]
    [SerializeField] private SoundCue jumpCue;
    [FormerlySerializedAs("doubleJumpCue")]
    [SerializeField] private SoundCue seraphJumpCue;
    [SerializeField] private SoundCue softLandCue;
    [SerializeField] private SoundCue hardLandCue;
    [FormerlySerializedAs("dashCue")]
    [SerializeField] private SoundCue galeStepCue;
    [SerializeField] private SoundCue umbralVeilCue;
    [SerializeField] private SoundCue umbralVeilRechargeStartCue;
    [SerializeField] private SoundCue umbralVeilRechargeCompleteCue;
    [FormerlySerializedAs("wallJumpCue")]
    [SerializeField] private SoundCue briarLeapCue;
    [SerializeField] private SoundCue hurtCue;
    [SerializeField] private SoundCue deathCue;
    [SerializeField] private SoundCue deathTailCue;

    [Header("Combat Cues")]
    [SerializeField] private SoundCue slashSwingCue;
    [SerializeField] private SoundCue terrainThunkCue;
    [SerializeField] private SoundCue spikeTinkCue;
    [SerializeField] private SoundCue parryCue;

    [Header("Spell & Astral Surge Cues")]
    [FormerlySerializedAs("focusHealCue")]
    [SerializeField] private SoundCue lumenMendHealCue;
    [FormerlySerializedAs("focusReadyCue")]
    [SerializeField] private SoundCue lumenMendReadyCue;
    [FormerlySerializedAs("fireballCastCue")]
    [SerializeField] private SoundCue lumenBoltCastCue;
    [FormerlySerializedAs("screamCastCue")]
    [SerializeField] private SoundCue astralWailCastCue;
    [SerializeField] private SoundCue voidTempestCastCue;
    [FormerlySerializedAs("diveAnticCue")]
    [SerializeField] private SoundCue starfallAnticCue;
    [FormerlySerializedAs("diveFallCue")]
    [SerializeField] private SoundCue starfallPlungeCue;
    [FormerlySerializedAs("diveImpactCue")]
    [SerializeField] private SoundCue starfallImpactCue;
    [SerializeField] private SoundCue cataclysmImpactCue;
    [FormerlySerializedAs("superDashReadyCue")]
    [SerializeField] private SoundCue astralSurgeReadyCue;
    [FormerlySerializedAs("superDashBurstCue")]
    [SerializeField] private SoundCue astralSurgeBurstCue;
    [FormerlySerializedAs("superDashAirBrakeCue")]
    [SerializeField] private SoundCue astralSurgeBrakeCue;
    [FormerlySerializedAs("superDashHitWallCue")]
    [SerializeField] private SoundCue astralSurgeImpactCue;

    [Header("World Interaction Cues")]
    [SerializeField] private SoundCue benchRestCue;

    [Header("Low Health Heartbeat")]
    [SerializeField] private SoundCue lowHealthHeartbeatCue;
    [SerializeField] private float lowHealthHeartbeatInterval = 1.15f;

    private Player_Health playerHealth;
    private bool fallingLoopActive;
    private float fallingFadeTimer;
    private bool wasReadyForMend;
    private bool isLowHealthActive;
    private float heartbeatTimer;

    public bool IsLowHealthHeartbeatActive => isLowHealthActive;

    private void Awake()
    {
        playerHealth = GetComponent<Player_Health>();
    }

    private void OnEnable()
    {
        EventBus.Subscribe<TerrainThunkEvent>(HandleTerrainThunk);
        EventBus.Subscribe<NailParryEvent>(HandleNailParry);
        EventBus.Subscribe<PlayerDeathEvent>(HandlePlayerDeath);
        EventBus.Subscribe<PlayerHealthChangedEvent>(HandlePlayerHealthChanged);
        EventBus.Subscribe<PlayerLumenChangedEvent>(HandleLumenChanged);
        if (playerHealth != null)
        {
            playerHealth.OnDamaged += HandleDamaged;
        }
    }

    private void OnDisable()
    {
        StopAllLoops();
        EventBus.Unsubscribe<TerrainThunkEvent>(HandleTerrainThunk);
        EventBus.Unsubscribe<NailParryEvent>(HandleNailParry);
        EventBus.Unsubscribe<PlayerDeathEvent>(HandlePlayerDeath);
        EventBus.Unsubscribe<PlayerHealthChangedEvent>(HandlePlayerHealthChanged);
        EventBus.Unsubscribe<PlayerLumenChangedEvent>(HandleLumenChanged);
        isLowHealthActive = false;
        if (playerHealth != null)
        {
            playerHealth.OnDamaged -= HandleDamaged;
        }
    }

    private void Update()
    {
        if (fallingLoopActive && fallingLoopSource != null && fallingFadeTimer < fallingFadeDuration)
        {
            fallingFadeTimer += Time.deltaTime;
            float t = fallingFadeDuration > 0f ? Mathf.Clamp01(fallingFadeTimer / fallingFadeDuration) : 1f;
            fallingLoopSource.volume = fallingTargetVolume * t;
        }

        if (isLowHealthActive && Time.timeScale > 0f)
        {
            heartbeatTimer -= Time.deltaTime;
            if (heartbeatTimer <= 0f)
            {
                Play2D(lowHealthHeartbeatCue);
                heartbeatTimer = Mathf.Max(0.25f, lowHealthHeartbeatInterval);
            }
        }
    }

    public void SetFootstepsRunning(bool active) => SetLoop(footstepsLoopSource, active);
    public void SetBriarClingLoop(bool active) => SetLoop(briarClingLoopSource, active);
    public void SetLumenMendChargingLoop(bool active) => SetLoop(lumenMendChargeLoopSource, active);
    public void SetAstralSurgeChargeLoop(bool active) => SetLoop(astralSurgeChargeLoopSource, active);
    public void SetAstralSurgeFlightLoop(bool active) => SetLoop(astralSurgeFlightLoopSource, active);

    public void SetFallingLoop(bool active)
    {
        if (fallingLoopSource == null) return;
        if (active == fallingLoopActive) return;

        fallingLoopActive = active;
        if (active)
        {
            fallingFadeTimer = 0f;
            fallingLoopSource.volume = 0f;
            if (!fallingLoopSource.isPlaying && fallingLoopSource.clip != null)
            {
                fallingLoopSource.Play();
            }
        }
        else
        {
            fallingLoopSource.Stop();
            fallingLoopSource.volume = 0f;
        }
    }

    public void PlayJump() => Play2D(jumpCue);
    public void PlaySeraphJump() => Play2D(seraphJumpCue);
    public void PlaySoftLand() => Play2D(softLandCue);
    public void PlayHardLand() => Play2D(hardLandCue);
    public void PlayGaleStep() => Play2D(galeStepCue);
    public void PlayUmbralVeil() => Play2D(umbralVeilCue.IsValid ? umbralVeilCue : galeStepCue);
    public void PlayUmbralVeilRechargeStart() => Play2D(umbralVeilRechargeStartCue);
    public void PlayUmbralVeilRechargeComplete() => Play2D(umbralVeilRechargeCompleteCue);
    public void PlayBriarLeap() => Play2D(briarLeapCue);
    public void PlaySlashSwing() => Play2D(slashSwingCue);
    public void PlayLumenMendHeal() => Play2D(lumenMendHealCue);
    public void PlayLumenBoltCast() => Play2D(lumenBoltCastCue);
    public void PlayAstralWailCast() => Play2D(astralWailCastCue);
    public void PlayVoidTempestCast() => Play2D(voidTempestCastCue.IsValid ? voidTempestCastCue : astralWailCastCue);
    public void PlayStarfallAntic() => Play2D(starfallAnticCue);
    public void PlayStarfallPlunge() => Play2D(starfallPlungeCue);
    public void PlayStarfallImpact() => Play2D(starfallImpactCue);
    public void PlayCataclysmImpact() => Play2D(cataclysmImpactCue.IsValid ? cataclysmImpactCue : starfallImpactCue);
    public void PlayAstralSurgeReady() => Play2D(astralSurgeReadyCue);
    public void PlayAstralSurgeBurst() => Play2D(astralSurgeBurstCue);
    public void PlayAstralSurgeBrake() => Play2D(astralSurgeBrakeCue);
    public void PlayAstralSurgeImpact() => Play2D(astralSurgeImpactCue);
    public void PlayBenchRest() => Play2D(benchRestCue);

    public void PlaySpikeHit()
    {
        StopAllLoops();
        Play2D(hurtCue);
    }

    public void StopAllLoops()
    {
        SetLoop(footstepsLoopSource, false);
        SetLoop(briarClingLoopSource, false);
        SetLoop(lumenMendChargeLoopSource, false);
        SetLoop(astralSurgeChargeLoopSource, false);
        SetLoop(astralSurgeFlightLoopSource, false);
        SetFallingLoop(false);
    }

    private void HandleTerrainThunk(TerrainThunkEvent evt)
    {
        if (evt.Attacker != gameObject) return;
        Play2D(evt.IsSpikeOrBlock ? spikeTinkCue : terrainThunkCue);
    }

    private void HandleNailParry(NailParryEvent evt)
    {
        if (evt.Attacker != gameObject) return;
        Play2D(parryCue);
    }

    private void HandleDamaged()
    {
        Play2D(hurtCue);
    }

    private void HandlePlayerDeath(PlayerDeathEvent _)
    {
        isLowHealthActive = false;
        StopAllLoops();
        Play2D(deathCue);
        Play2D(deathTailCue);
        Play2D(hurtCue);
    }

    private void HandlePlayerHealthChanged(PlayerHealthChangedEvent evt)
    {
        bool shouldBeActive = evt.CurrentHealth == 1;
        if (shouldBeActive && !isLowHealthActive)
        {
            heartbeatTimer = 0f;
        }
        isLowHealthActive = shouldBeActive;
    }

    private void HandleLumenChanged(PlayerLumenChangedEvent evt)
    {
        bool readyNow = evt.HasCharge;
        if (evt.IsIncrease && readyNow && !wasReadyForMend)
        {
            Play2D(lumenMendReadyCue);
        }
        wasReadyForMend = readyNow;
    }

    private static void Play2D(SoundCue cue)
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(cue);
        }
    }

    private static void SetLoop(AudioSource src, bool active)
    {
        if (src == null) return;
        if (active)
        {
            if (!src.isPlaying && src.clip != null)
            {
                src.Play();
            }
        }
        else if (src.isPlaying)
        {
            src.Stop();
        }
    }
}
