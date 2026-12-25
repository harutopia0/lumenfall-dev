using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Centralized default presentation settings for <see cref="ArenaGate"/> and
/// <see cref="ArenaEncounterController"/> (export_alt Battle Gate / Battle Control parity),
/// allowing all boss/mini-boss rooms to inherit full audio, VFX, and timing defaults without per-scene edits.
/// </summary>
[CreateAssetMenu(fileName = "ArenaPresentationConfig", menuName = "Lumenfall/World/Arena Presentation Config")]
public class ArenaPresentationConfig : ScriptableObject
{
    [Header("Arena Gate Defaults")]
    public SoundCue defaultGateSlamCue;
    public SoundCue defaultGateOpenCue;
    public GameObject defaultGateDustVfxPrefab;
    public float defaultGateCloseDuration = 0.22f;
    public float defaultGateOpenDuration = 0.55f;
    public float defaultGateSlamShake = 0.35f;

    [Header("Boss Encounter Timing & Roar")]
    public GameObject defaultRoarWaveVfxPrefab;
    public float defaultBossEndWaitDuration = 2.3f;
    public float defaultMiniBossEndWaitDuration = 1.3f;
    public float defaultRoarLockDuration = 1.0f;
    public float defaultRoarRumbleIntensity = 0.15f;
    public float defaultVictoryHitStopDuration = 0.12f;
    public float defaultVictoryShake = 0.55f;

    [Header("Boss Arena Camera Zoom")]
    public float defaultArenaCameraDistanceZ = -12.85f;

    [Header("Boss Skill Orb Reveal (Shared)")]
    public GameObject defaultRewardLightStreamPrefab;
    public GameObject defaultRewardConvergeBurstPrefab;
    public SoundCue defaultRewardConvergeCue;
    public int defaultRewardStreamCount = 10;
    public float defaultRewardStreamDuration = 0.75f;

    [Header("Boss Death Mask & Soul Rewards")]
    public GameObject defaultMaxMaskPickupPrefab;
    public GameObject defaultDeathMaskDissolveVfxPrefab;
    public GameObject defaultSoulRewardOrbPrefab;
    public int defaultSoulRewardOrbCount = 12;
    public int defaultSoulRewardLumenPerOrb = 5;
    public bool defaultSoulRewardHealOneMask = true;
    public SoundCue defaultHeartPieceCollectCue;
    public SoundCue defaultFinalHeartPieceCue;
    public SoundCue defaultHudMoverCue;
}
