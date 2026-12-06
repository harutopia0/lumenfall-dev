using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Serializable sprite sequence clip with Hollow Knight tk2d playback semantics.
    /// </summary>
    [Serializable]
    public class HudSpriteClip
    {
        public string name;
        public Sprite[] frames;
        public float fps = 20f;
        public bool loop;
        public int loopStart;
        [Tooltip("Frame index that fires an optional mid-clip trigger event (-1 = none).")]
        public int triggerFrame = -1;
        [Tooltip("Optional local X/Y offset applied while this clip is displayed.")]
        public Vector2 localOffset;
    }

    /// <summary>
    /// Lightweight frame-by-frame sprite animator for 2D HUD SpriteRenderers with optional unscaled time and tint control.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class HudSpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private HudSpriteClip[] clips = Array.Empty<HudSpriteClip>();
        [SerializeField] private bool useUnscaledTime = false;
        [SerializeField] private string playOnEnableClip;

        private readonly Dictionary<string, HudSpriteClip> clipLookup = new Dictionary<string, HudSpriteClip>(StringComparer.Ordinal);
        private SpriteRenderer spriteRenderer;
        private HudSpriteClip activeClip;
        private int currentFrameIndex;
        private float frameTimer;
        private bool isPlaying;
        private bool hasFiredTrigger;
        private Action onCompleteCallback;
        private Action onTriggerCallback;
        private Vector3 baseLocalPosition;
        private bool basePositionCaptured;
        private Color tintColor = Color.white;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            CaptureBasePosition();
            RebuildLookup();
        }

        private void OnEnable()
        {
            if (!basePositionCaptured) CaptureBasePosition();
            if (!string.IsNullOrEmpty(playOnEnableClip))
            {
                Play(playOnEnableClip);
            }
        }

        private void Update()
        {
            if (!isPlaying || activeClip == null || activeClip.frames == null || activeClip.frames.Length == 0)
            {
                return;
            }

            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            float frameDuration = activeClip.fps > 0f ? 1f / activeClip.fps : 0.05f;
            frameTimer += dt;

            while (frameTimer >= frameDuration && isPlaying)
            {
                frameTimer -= frameDuration;
                AdvanceFrame();
            }
        }

        /// <summary>
        /// Replaces clip definitions dynamically (used by editor builders or dynamic skin setups).
        /// </summary>
        public void SetClips(HudSpriteClip[] newClips)
        {
            clips = newClips ?? Array.Empty<HudSpriteClip>();
            RebuildLookup();
        }

        /// <summary>
        /// Caches the neutral local position used as origin for per-clip offsets.
        /// </summary>
        public void SetBaseLocalPosition(Vector3 localPos)
        {
            baseLocalPosition = localPos;
            basePositionCaptured = true;
            if (activeClip != null)
            {
                ApplyClipOffset(activeClip.localOffset);
            }
            else
            {
                transform.localPosition = baseLocalPosition;
            }
        }

        /// <summary>
        /// Displays a single static sprite with an optional local alignment offset and stops clip playback.
        /// </summary>
        public void ShowStatic(Sprite sprite, Vector2 localOffset = default)
        {
            EnsureInit();
            isPlaying = false;
            activeClip = null;
            onCompleteCallback = null;
            onTriggerCallback = null;

            spriteRenderer.sprite = sprite;
            ApplyClipOffset(localOffset);
        }

        /// <summary>
        /// Starts playing the named clip from frame zero.
        /// </summary>
        public void Play(string clipName, Action onComplete = null, Action onTrigger = null)
        {
            EnsureInit();
            if (!clipLookup.TryGetValue(clipName, out HudSpriteClip clip) || clip.frames == null || clip.frames.Length == 0)
            {
                onComplete?.Invoke();
                return;
            }

            activeClip = clip;
            currentFrameIndex = 0;
            frameTimer = 0f;
            isPlaying = true;
            hasFiredTrigger = false;
            onCompleteCallback = onComplete;
            onTriggerCallback = onTrigger;

            ApplyClipOffset(clip.localOffset);
            ApplyCurrentFrame();
        }

        /// <summary>
        /// Stops playback while preserving the currently assigned sprite.
        /// </summary>
        public void Stop()
        {
            isPlaying = false;
            activeClip = null;
            onCompleteCallback = null;
            onTriggerCallback = null;
            if (basePositionCaptured)
            {
                transform.localPosition = baseLocalPosition;
            }
        }

        /// <summary>
        /// Sets visibility of the underlying SpriteRenderer.
        /// </summary>
        public void SetRendererEnabled(bool visible)
        {
            EnsureInit();
            spriteRenderer.enabled = visible;
        }

        /// <summary>
        /// Applies RGBA tint via SpriteRenderer.color cleanly with URP 2D SRP Batcher.
        /// </summary>
        public void SetColor(Color color)
        {
            EnsureInit();
            tintColor = color;
            spriteRenderer.color = tintColor;
        }

        private void AdvanceFrame()
        {
            int next = currentFrameIndex + 1;
            if (next >= activeClip.frames.Length)
            {
                if (activeClip.loop)
                {
                    currentFrameIndex = Mathf.Clamp(activeClip.loopStart, 0, activeClip.frames.Length - 1);
                    hasFiredTrigger = false;
                    ApplyCurrentFrame();
                }
                else
                {
                    isPlaying = false;
                    Action cb = onCompleteCallback;
                    onCompleteCallback = null;
                    onTriggerCallback = null;
                    cb?.Invoke();
                }
                return;
            }

            currentFrameIndex = next;
            ApplyCurrentFrame();
        }

        private void ApplyCurrentFrame()
        {
            spriteRenderer.sprite = activeClip.frames[currentFrameIndex];
            if (!hasFiredTrigger && activeClip.triggerFrame >= 0 && currentFrameIndex >= activeClip.triggerFrame)
            {
                hasFiredTrigger = true;
                onTriggerCallback?.Invoke();
            }
        }

        private void ApplyClipOffset(Vector2 offset)
        {
            if (!basePositionCaptured) CaptureBasePosition();
            transform.localPosition = new Vector3(
                baseLocalPosition.x + offset.x,
                baseLocalPosition.y + offset.y,
                baseLocalPosition.z);
        }

        private void CaptureBasePosition()
        {
            baseLocalPosition = transform.localPosition;
            basePositionCaptured = true;
        }

        private void EnsureInit()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (clipLookup.Count == 0 && clips != null && clips.Length > 0) RebuildLookup();
        }

        private void RebuildLookup()
        {
            clipLookup.Clear();
            if (clips == null) return;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null && !string.IsNullOrEmpty(clips[i].name))
                {
                    clipLookup[clips[i].name] = clips[i];
                }
            }
        }
    }
}
