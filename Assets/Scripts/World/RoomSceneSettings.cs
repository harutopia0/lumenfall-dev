using UnityEngine;
using UnityEngine.Audio;
using Lumenfall.Core;

/// <summary>
/// Per-room configuration component for Lumenfall's URP 2D pipeline.
/// Tracks room visits, MapZone transitions, and optional AudioMixer snapshots.
/// </summary>
public class RoomSceneSettings : MonoBehaviour
{
    public enum RoomSceneType
    {
        Gameplay,
        Menu,
        Cutscene
    }

    [Header("Room Identity")]
    public RoomSceneType sceneType = RoomSceneType.Gameplay;
    public MapZone mapZone = MapZone.GlowcapCaverns;
    public bool manualMapTrigger;

    [Header("Audio Snapshots (Optional)")]
    public AudioMixerSnapshot atmosSnapshot;
    public AudioMixerSnapshot musicSnapshot;
    public float snapshotTransitionTime = 0.5f;

    [Header("Optional Room BGM / Ambient Overrides")]
    public AudioClip overrideBgmClip;
    public AudioClip overrideAmbientClip;

    private void OnEnable()
    {
        EventBus.Subscribe<RoomFinishedEnteringEvent>(OnRoomFinishedEntering);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<RoomFinishedEnteringEvent>(OnRoomFinishedEntering);
    }

    private void OnRoomFinishedEntering(RoomFinishedEnteringEvent evt)
    {
        if (evt.SceneName != gameObject.scene.name) return;

        if (sceneType == RoomSceneType.Gameplay && !manualMapTrigger)
        {
            SceneData.Instance.MarkSceneVisited(gameObject.scene.name);
        }

        if (atmosSnapshot != null)
        {
            atmosSnapshot.TransitionTo(snapshotTransitionTime);
        }

        if (musicSnapshot != null)
        {
            musicSnapshot.TransitionTo(snapshotTransitionTime);
        }
    }
}
