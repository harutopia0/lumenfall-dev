using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Lumenfall.Core
{
    /// <summary>
    /// Persistent audio service dispatching pooled 2D/3D SFX one-shots, controlling mixer bus volumes,
    /// and managing dual-source BGM crossfades (including boss music push/pop).
    /// </summary>
    public class AudioManager : PersistentSingleton<AudioManager>
    {
        [Header("Pooled Emitter")]
        [SerializeField] private GameObject pooledAudioSourcePrefab;
        [SerializeField] private int prewarmCount = 16;

        [Header("Mixer Routing")]
        [SerializeField] private AudioMixer mainMixer;
        [SerializeField] private AudioMixerGroup sfxMixerGroup;
        [SerializeField] private AudioMixerGroup musicMixerGroup;

        [Header("3D Spatial Settings")]
        [SerializeField] [Range(0f, 1f)] private float spatialBlend3D = 1f;
        [SerializeField] private float minDistance3D = 39f;
        [SerializeField] private float maxDistance3D = 50f;

        private readonly Dictionary<AudioClip, float> lastPlayedTimeByClip = new Dictionary<AudioClip, float>();

        private AudioSource musicSourceA;
        private AudioSource musicSourceB;
        private bool activeSourceIsA = true;
        private Coroutine musicFadeCoroutine;

        private AudioSource ambientSourceA;
        private AudioSource ambientSourceB;
        private bool activeAmbientIsA = true;
        private Coroutine ambientFadeCoroutine;

        private AudioClip pushedPreviousClip;
        private float pushedPreviousTime;
        private float pushedPreviousVolume = 1f;
        private bool hasPushedBossMusic;

        /// <summary>Gets the currently active background music clip, or <c>null</c> if silent.</summary>
        public AudioClip ActiveMusicClip => GetActiveMusicSource()?.clip;

        /// <summary>Gets the currently active ambient loop clip, or <c>null</c> if silent.</summary>
        public AudioClip ActiveAmbientClip => GetActiveAmbientSource()?.clip;

        protected override void Awake()
        {
            base.Awake();
            EnsureMusicSources();
            EnsureAmbientSources();
        }

        private void Start()
        {
            if (PoolManager.HasInstance && pooledAudioSourcePrefab != null && prewarmCount > 0)
            {
                PoolManager.Instance.Prewarm(pooledAudioSourcePrefab, prewarmCount);
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (musicFadeCoroutine != null)
            {
                StopCoroutine(musicFadeCoroutine);
                musicFadeCoroutine = null;
            }
            if (ambientFadeCoroutine != null)
            {
                StopCoroutine(ambientFadeCoroutine);
                ambientFadeCoroutine = null;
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

        /// <summary>Crossfades area background music to <paramref name="clip"/>.</summary>
        public void PlayMusic(AudioClip clip, float fadeDuration = 1.0f, float volume = 1f)
        {
            EnsureMusicSources();
            AudioSource current = GetActiveMusicSource();
            if (!hasPushedBossMusic && clip != null && current != null && current.clip == clip && current.isPlaying)
            {
                current.volume = Mathf.Clamp01(volume);
                return;
            }

            hasPushedBossMusic = false;
            CrossfadeTo(clip, fadeDuration, Mathf.Clamp01(volume), startTime: 0f);
        }

        /// <summary>Crossfades area ambient loop to <paramref name="clip"/>.</summary>
        public void PlayAmbient(AudioClip clip, float fadeDuration = 1.0f, float volume = 0.45f)
        {
            EnsureAmbientSources();
            AudioSource current = GetActiveAmbientSource();
            if (clip != null && current != null && current.clip == clip && current.isPlaying)
            {
                current.volume = Mathf.Clamp01(volume);
                return;
            }

            CrossfadeAmbientTo(clip, fadeDuration, Mathf.Clamp01(volume));
        }

        /// <summary>Fades out all active ambient loops.</summary>
        public void StopAmbient(float fadeDuration = 1.0f)
        {
            CrossfadeAmbientTo(null, fadeDuration, 0f);
        }

        /// <summary>Fades out all active background music.</summary>
        public void StopMusic(float fadeDuration = 1.0f)
        {
            hasPushedBossMusic = false;
            CrossfadeTo(null, fadeDuration, 0f, startTime: 0f);
        }

        /// <summary>
        /// Remembers current area BGM and crossfades to <paramref name="bossClip"/> for a boss encounter.
        /// </summary>
        public void PushBossMusic(AudioClip bossClip, float fadeInDuration = 0.6f, float volume = 1f)
        {
            if (bossClip == null) return;
            EnsureMusicSources();

            AudioSource current = GetActiveMusicSource();
            if (!hasPushedBossMusic)
            {
                pushedPreviousClip = current != null && current.isPlaying ? current.clip : null;
                pushedPreviousTime = current != null && current.isPlaying ? current.time : 0f;
                pushedPreviousVolume = current != null ? current.volume : 1f;
                hasPushedBossMusic = true;
            }

            CrossfadeTo(bossClip, fadeInDuration, Mathf.Clamp01(volume), startTime: 0f);
        }

        /// <summary>
        /// Restores the area BGM remembered by <see cref="PushBossMusic"/>, or fades to silence if none was active.
        /// </summary>
        public void PopBossMusic(float fadeOutDuration = 1.2f)
        {
            if (!hasPushedBossMusic)
            {
                CrossfadeTo(null, fadeOutDuration, 0f, startTime: 0f);
                return;
            }

            AudioClip prevClip = pushedPreviousClip;
            float prevTime = pushedPreviousTime;
            float prevVol = pushedPreviousVolume;
            pushedPreviousClip = null;
            hasPushedBossMusic = false;

            CrossfadeTo(prevClip, fadeOutDuration, prevVol, prevTime);
        }

        private void CrossfadeTo(AudioClip nextClip, float duration, float targetVolume, float startTime)
        {
            EnsureMusicSources();
            if (musicFadeCoroutine != null)
            {
                StopCoroutine(musicFadeCoroutine);
                musicFadeCoroutine = null;
            }
            if (ambientFadeCoroutine != null)
            {
                StopCoroutine(ambientFadeCoroutine);
                ambientFadeCoroutine = null;
            }

            AudioSource outgoing = GetActiveMusicSource();
            AudioSource incoming = activeSourceIsA ? musicSourceB : musicSourceA;
            activeSourceIsA = !activeSourceIsA;

            if (incoming == outgoing) return;

            if (nextClip != null)
            {
                incoming.clip = nextClip;
                incoming.time = Mathf.Clamp(startTime, 0f, Mathf.Max(0f, nextClip.length - 0.05f));
                incoming.volume = duration <= 0.01f ? targetVolume : 0f;
                incoming.Play();
            }
            else
            {
                incoming.Stop();
                incoming.clip = null;
                incoming.volume = 0f;
            }

            if (duration <= 0.01f || !gameObject.activeInHierarchy)
            {
                if (outgoing != null)
                {
                    outgoing.Stop();
                    outgoing.clip = null;
                    outgoing.volume = 0f;
                }
                return;
            }

            musicFadeCoroutine = StartCoroutine(CrossfadeRoutine(outgoing, incoming, targetVolume, duration));
        }

        private IEnumerator CrossfadeRoutine(AudioSource outgoing, AudioSource incoming, float targetVolume, float duration)
        {
            float outStartVol = outgoing != null ? outgoing.volume : 0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (outgoing != null && outgoing.isPlaying)
                {
                    outgoing.volume = Mathf.Lerp(outStartVol, 0f, t);
                }
                if (incoming != null && incoming.clip != null)
                {
                    incoming.volume = Mathf.Lerp(0f, targetVolume, t);
                }
                yield return null;
            }

            if (outgoing != null)
            {
                outgoing.Stop();
                outgoing.clip = null;
                outgoing.volume = 0f;
            }
            if (incoming != null && incoming.clip != null)
            {
                incoming.volume = targetVolume;
            }
            musicFadeCoroutine = null;
        }

        private void EnsureMusicSources()
        {
            if (musicSourceA == null) musicSourceA = CreateLoopSource("MusicSource_A", musicMixerGroup);
            if (musicSourceB == null) musicSourceB = CreateLoopSource("MusicSource_B", musicMixerGroup);
        }

        private void EnsureAmbientSources()
        {
            if (ambientSourceA == null) ambientSourceA = CreateLoopSource("AmbientSource_A", sfxMixerGroup);
            if (ambientSourceB == null) ambientSourceB = CreateLoopSource("AmbientSource_B", sfxMixerGroup);
        }

        private AudioSource CreateLoopSource(string childName, AudioMixerGroup mixerGroup)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            if (existing == null) go.transform.SetParent(transform, false);

            AudioSource src = go.GetComponent<AudioSource>();
            if (src == null) src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.outputAudioMixerGroup = mixerGroup;
            src.volume = 0f;
            return src;
        }

        private AudioSource GetActiveMusicSource() => activeSourceIsA ? musicSourceA : musicSourceB;
        private AudioSource GetActiveAmbientSource() => activeAmbientIsA ? ambientSourceA : ambientSourceB;

        private void CrossfadeAmbientTo(AudioClip nextClip, float duration, float targetVolume)
        {
            EnsureAmbientSources();
            if (ambientFadeCoroutine != null)
            {
                StopCoroutine(ambientFadeCoroutine);
                ambientFadeCoroutine = null;
            }

            AudioSource outgoing = GetActiveAmbientSource();
            AudioSource incoming = activeAmbientIsA ? ambientSourceB : ambientSourceA;
            activeAmbientIsA = !activeAmbientIsA;

            if (incoming == outgoing) return;

            if (nextClip != null)
            {
                incoming.clip = nextClip;
                incoming.time = 0f;
                incoming.volume = duration <= 0.01f ? targetVolume : 0f;
                incoming.Play();
            }
            else
            {
                incoming.Stop();
                incoming.clip = null;
                incoming.volume = 0f;
            }

            if (duration <= 0.01f || !gameObject.activeInHierarchy)
            {
                if (outgoing != null)
                {
                    outgoing.Stop();
                    outgoing.clip = null;
                    outgoing.volume = 0f;
                }
                return;
            }

            ambientFadeCoroutine = StartCoroutine(CrossfadeAmbientRoutine(outgoing, incoming, targetVolume, duration));
        }

        private IEnumerator CrossfadeAmbientRoutine(AudioSource outgoing, AudioSource incoming, float targetVolume, float duration)
        {
            float outStartVol = outgoing != null ? outgoing.volume : 0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (outgoing != null && outgoing.isPlaying)
                {
                    outgoing.volume = Mathf.Lerp(outStartVol, 0f, t);
                }
                if (incoming != null && incoming.clip != null)
                {
                    incoming.volume = Mathf.Lerp(0f, targetVolume, t);
                }
                yield return null;
            }

            if (outgoing != null)
            {
                outgoing.Stop();
                outgoing.clip = null;
                outgoing.volume = 0f;
            }
            if (incoming != null && incoming.clip != null)
            {
                incoming.volume = targetVolume;
            }
            ambientFadeCoroutine = null;
        }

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
