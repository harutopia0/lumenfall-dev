using System;
using UnityEngine;

namespace Lumenfall.Core
{
    /// <summary>
    /// Serializable SFX cue definition supporting clip variants, pitch jitter, 2D/3D routing, and anti-spam cooldown.
    /// </summary>
    [Serializable]
    public struct SoundCue
    {
        public AudioClip[] clips;
        [Range(0f, 1.5f)] public float volume;
        [Range(0.25f, 2f)] public float pitchMin;
        [Range(0.25f, 2f)] public float pitchMax;
        public bool spatial3D;
        [Min(0f)] public float cooldown;

        public bool IsValid => clips != null && clips.Length > 0 && volume > 0.0001f;

        public AudioClip PickClip()
        {
            if (clips == null || clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];

            int idx = UnityEngine.Random.Range(0, clips.Length);
            return clips[idx] != null ? clips[idx] : clips[0];
        }

        public float PickPitch()
        {
            float min = pitchMin > 0.01f ? pitchMin : 1f;
            float max = pitchMax > 0.01f ? pitchMax : 1f;
            if (Mathf.Approximately(min, max)) return max;
            return UnityEngine.Random.Range(Mathf.Min(min, max), Mathf.Max(min, max));
        }
    }
}
