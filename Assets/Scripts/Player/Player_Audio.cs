using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Coordinates 2D player movement, combat, spell, and hazard sound effects via <see cref="AudioManager"/>
/// and explicit serialized looping <see cref="AudioSource"/> components.
/// </summary>
public class Player_Audio : MonoBehaviour
{
    [Header("Looping AudioSources (Assigned in Prefab)")]
    [SerializeField] private AudioSource footstepsLoopSource;
    [SerializeField] private AudioSource wallSlideLoopSource;
    [SerializeField] private AudioSource fallingLoopSource;
    [SerializeField] private AudioSource focusChargeLoopSource;
    [SerializeField] private AudioSource superDashChargeLoopSource;
    [SerializeField] private AudioSource superDashFlightLoopSource;

    [Header("Falling Wind Loop Fade")]
    [SerializeField] private float fallingTargetVolume = 0.7f;
    [SerializeField] private float fallingFadeDuration = 0.7f;

    [Header("Movement & Damage Cues")]
    [SerializeField] private SoundCue jumpCue;
    [SerializeField] private SoundCue doubleJumpCue;
    [SerializeField] private SoundCue softLandCue;
    [SerializeField] private SoundCue hardLandCue;
    [SerializeField] private SoundCue dashCue;
    [SerializeField] private SoundCue wallJumpCue;
    [SerializeField] private SoundCue hurtCue;
    [SerializeField] private SoundCue deathCue;
    [SerializeField] private SoundCue deathTailCue;

    [Header("Combat Cues")]
    [SerializeField] private SoundCue slashSwingCue;
    [SerializeField] private SoundCue terrainThunkCue;
    [SerializeField] private SoundCue spikeTinkCue;

    [Header("Spell & Super Dash Cues")]
    [SerializeField] private SoundCue focusHealCue;
    [SerializeField] private SoundCue focusReadyCue;
    [SerializeField] private SoundCue fireballCastCue;
    [SerializeField] private SoundCue screamCastCue;
    [SerializeField] private SoundCue diveAnticCue;
    [SerializeField] private SoundCue diveFallCue;
    [SerializeField] private SoundCue diveImpactCue;
    [SerializeField] private SoundCue superDashReadyCue;
    [SerializeField] private SoundCue superDashBurstCue;
    [SerializeField] private SoundCue superDashAirBrakeCue;
    [SerializeField] private SoundCue superDashHitWallCue;

    private Player_Health playerHealth;
    private bool fallingLoopActive;
    private float fallingFadeTimer;
    private bool wasReadyForFocus;

    private void Awake()
    {
        playerHealth = GetComponent<Player_Health>();
    }

    private void OnEnable()
    {
        EventBus.Subscribe<TerrainThunkEvent>(HandleTerrainThunk);
        EventBus.Subscribe<PlayerDeathEvent>(HandlePlayerDeath);
        EventBus.Subscribe<PlayerSoulChangedEvent>(HandleSoulChanged);
        if (playerHealth != null)
        {
            playerHealth.OnDamaged += HandleDamaged;
        }
    }

    private void OnDisable()
    {
        StopAllLoops();
        EventBus.Unsubscribe<TerrainThunkEvent>(HandleTerrainThunk);
        EventBus.Unsubscribe<PlayerDeathEvent>(HandlePlayerDeath);
        EventBus.Unsubscribe<PlayerSoulChangedEvent>(HandleSoulChanged);
        if (playerHealth != null)
        {
            playerHealth.OnDamaged -= HandleDamaged;
        }
    }

    private void Update()
    {
        if (!fallingLoopActive || fallingLoopSource == null) return;

        if (fallingFadeTimer < fallingFadeDuration)
        {
            fallingFadeTimer += Time.deltaTime;
            float t = fallingFadeDuration > 0f ? Mathf.Clamp01(fallingFadeTimer / fallingFadeDuration) : 1f;
            fallingLoopSource.volume = fallingTargetVolume * t;
        }
    }

    public void SetFootstepsRunning(bool active) => SetLoop(footstepsLoopSource, active);
    public void SetWallSlideLoop(bool active) => SetLoop(wallSlideLoopSource, active);
    public void SetFocusChargingLoop(bool active) => SetLoop(focusChargeLoopSource, active);
    public void SetSuperDashChargeLoop(bool active) => SetLoop(superDashChargeLoopSource, active);
    public void SetSuperDashFlightLoop(bool active) => SetLoop(superDashFlightLoopSource, active);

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
    public void PlayDoubleJump() => Play2D(doubleJumpCue);
    public void PlaySoftLand() => Play2D(softLandCue);
    public void PlayHardLand() => Play2D(hardLandCue);
    public void PlayDash() => Play2D(dashCue);
    public void PlayWallJump() => Play2D(wallJumpCue);
    public void PlaySlashSwing() => Play2D(slashSwingCue);
    public void PlayFocusHeal() => Play2D(focusHealCue);
    public void PlayFireballCast() => Play2D(fireballCastCue);
    public void PlayScreamCast() => Play2D(screamCastCue);
    public void PlayDiveAntic() => Play2D(diveAnticCue);
    public void PlayDiveFall() => Play2D(diveFallCue);
    public void PlayDiveImpact() => Play2D(diveImpactCue);
    public void PlaySuperDashReady() => Play2D(superDashReadyCue);
    public void PlaySuperDashBurst() => Play2D(superDashBurstCue);
    public void PlaySuperDashAirBrake() => Play2D(superDashAirBrakeCue);
    public void PlaySuperDashHitWall() => Play2D(superDashHitWallCue);

    public void PlaySpikeHit()
    {
        StopAllLoops();
        Play2D(hurtCue);
    }

    public void StopAllLoops()
    {
        SetLoop(footstepsLoopSource, false);
        SetLoop(wallSlideLoopSource, false);
        SetLoop(focusChargeLoopSource, false);
        SetLoop(superDashChargeLoopSource, false);
        SetLoop(superDashFlightLoopSource, false);
        SetFallingLoop(false);
    }

    private void HandleTerrainThunk(TerrainThunkEvent evt)
    {
        if (evt.Attacker != gameObject) return;
        Play2D(evt.IsSpikeOrBlock ? spikeTinkCue : terrainThunkCue);
    }

    private void HandleDamaged()
    {
        Play2D(hurtCue);
    }

    private void HandlePlayerDeath(PlayerDeathEvent _)
    {
        StopAllLoops();
        Play2D(deathCue);
        Play2D(deathTailCue);
    }

    private void HandleSoulChanged(PlayerSoulChangedEvent evt)
    {
        bool readyNow = evt.HasCharge;
        if (evt.IsIncrease && readyNow && !wasReadyForFocus)
        {
            Play2D(focusReadyCue);
        }
        wasReadyForFocus = readyNow;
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
