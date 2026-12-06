using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Lumenfall.Core
{
    /// <summary>
    /// Persistent audio service dispatching pooled 2D/3D SFX one-shots and controlling mixer bus volumes.
    /// </summary>
    public class AudioManager : PersistentSingleton<AudioManager>
    {
        [Header("Pooled Emitter")]
        [SerializeField] private GameObject pooledAudioSourcePrefab;
        [SerializeField] private int prewarmCount = 16;

        [Header("Mixer Routing")]
        [SerializeField] private AudioMixer mainMixer;
        [SerializeField] private AudioMixerGroup sfxMixerGroup;

        [Header("3D Spatial Settings")]
        [SerializeField] [Range(0f, 1f)] private float spatialBlend3D = 0.85f;
        [SerializeField] private float minDistance3D = 12f;
        [SerializeField] private float maxDistance3D = 28f;

        private readonly Dictionary<AudioClip, float> lastPlayedTimeByClip = new Dictionary<AudioClip, float>();

        private void Start()
        {
            if (PoolManager.HasInstance && pooledAudioSourcePrefab != null && prewarmCount > 0)
            {
                PoolManager.Instance.Prewarm(pooledAudioSourcePrefab, prewarmCount);
            }
        }

        public void Play2D(SoundCue cue)
        {
            PlayInternal(cue, Vector3.zero, force2D: true);
        }

        public void PlayAtPosition(SoundCue cue, Vector3 worldPosition)
        {
            PlayInternal(cue, worldPosition, force2D: !cue.spatial3D);
        }

        public void SetMasterVolume(float normalized01) => SetMixerVolume("MasterVolume", normalized01);
        public void SetSfxVolume(float normalized01) => SetMixerVolume("SFXVolume", normalized01);
        public void SetMusicVolume(float normalized01) => SetMixerVolume("MusicVolume", normalized01);

        private void SetMixerVolume(string exposedParam, float normalized01)
        {
            if (mainMixer == null) return;
            float clamped = Mathf.Clamp(normalized01, 0.0001f, 1f);
            mainMixer.SetFloat(exposedParam, Mathf.Log10(clamped) * 20f);
        }

        private void PlayInternal(SoundCue cue, Vector3 worldPosition, bool force2D)
        {
            if (!cue.IsValid || pooledAudioSourcePrefab == null) return;

            AudioClip clip = cue.PickClip();
            if (clip == null) return;

            if (cue.cooldown > 0f && lastPlayedTimeByClip.TryGetValue(clip, out float lastTime))
            {
                if (Time.unscaledTime < lastTime + cue.cooldown) return;
            }
            lastPlayedTimeByClip[clip] = Time.unscaledTime;

            GameObject emitterObj = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(pooledAudioSourcePrefab, worldPosition, Quaternion.identity)
                : Instantiate(pooledAudioSourcePrefab, worldPosition, Quaternion.identity);

            if (emitterObj == null) return;

            PooledAudioSource pooledSource = emitterObj.GetComponent<PooledAudioSource>();
            if (pooledSource == null) return;

            float spatial = force2D ? 0f : spatialBlend3D;
            pooledSource.Play(clip, cue.volume, cue.PickPitch(), spatial, minDistance3D, maxDistance3D, sfxMixerGroup);
        }
    }
}
