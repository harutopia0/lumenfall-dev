using UnityEngine;
using UnityEngine.Audio;

namespace Lumenfall.Core
{
    /// <summary>
    /// Pooled one-shot <see cref="AudioSource"/> wrapper that automatically recycles itself using unscaled time.
    /// </summary>
    [RequireComponent(typeof(PooledObject), typeof(AudioSource))]
    public class PooledAudioSource : MonoBehaviour, IPoolable
    {
        private AudioSource source;
        private PooledObject pooledObject;
        private float remainingSeconds;
        private bool activePlayback;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            pooledObject = GetComponent<PooledObject>();
        }

        public void Play(
            AudioClip clip,
            float volume,
            float pitch,
            float spatialBlend,
            float minDistance,
            float maxDistance,
            AudioMixerGroup mixerGroup)
        {
            if (clip == null || source == null) return;

            source.Stop();
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.spatialBlend = spatialBlend;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.dopplerLevel = 0f;
            source.loop = false;
            if (mixerGroup != null)
            {
                source.outputAudioMixerGroup = mixerGroup;
            }

            source.Play();
            remainingSeconds = (clip.length / Mathf.Max(0.1f, Mathf.Abs(pitch))) + 0.05f;
            activePlayback = true;
        }

        private void Update()
        {
            if (!activePlayback) return;

            remainingSeconds -= Time.unscaledDeltaTime;
            if (remainingSeconds <= 0f && (source == null || !source.isPlaying))
            {
                activePlayback = false;
                if (pooledObject != null)
                {
                    pooledObject.ReturnToPool();
                }
            }
        }

        public void OnSpawnFromPool()
        {
            activePlayback = false;
            remainingSeconds = 0f;
        }

        public void OnReturnToPool()
        {
            activePlayback = false;
            remainingSeconds = 0f;
            if (source != null)
            {
                source.Stop();
                source.clip = null;
            }
        }
    }
}
