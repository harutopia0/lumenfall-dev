using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Describes one packed tk2d-style frame inside a texture atlas, including upright mesh extents and transposed packing flag.
    /// </summary>
    [Serializable]
    public struct HudAtlasFrameSpec
    {
        public string name;
        public Rect pixelRect;
        public Vector2 meshMin;
        public Vector2 meshMax;
        public bool flipped;
    }

    /// <summary>
    /// Animation sequence referencing indices in <see cref="HudAtlasQuadAnimator"/>'s frame table.
    /// </summary>
    [Serializable]
    public class HudAtlasClipSpec
    {
        public string name;
        public int[] frameIndices;
        public float fps = 10f;
        public bool loop = true;
        public int loopStart;
    }

    /// <summary>
    /// Renders atlas frames using cached quad meshes that preserve tk2d flipped-UV packing without mutating source PNGs.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class HudAtlasQuadAnimator : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        [SerializeField] private Texture2D atlasTexture;
        [SerializeField] private HudAtlasFrameSpec[] frames = Array.Empty<HudAtlasFrameSpec>();
        [SerializeField] private HudAtlasClipSpec[] clips = Array.Empty<HudAtlasClipSpec>();
        [SerializeField] private string playOnEnableClip;
        [SerializeField] private bool useMaterialInstanceForMask = false;

        private readonly Dictionary<string, HudAtlasClipSpec> clipLookup = new Dictionary<string, HudAtlasClipSpec>(StringComparer.Ordinal);
        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private Mesh[] cachedMeshes;
        private Material runtimeMaterial;
        private MaterialPropertyBlock propBlock;

        private HudAtlasClipSpec activeClip;
        private int clipCursor;
        private float frameTimer;
        private bool isPlaying;
        private Color currentColor = Color.white;

        /// <summary>
        /// Gets the material driven by this renderer (instance when masking requires dedicated material state).
        /// </summary>
        public Material TargetMaterial
        {
            get
            {
                EnsureComponents();
                if (useMaterialInstanceForMask)
                {
                    if (runtimeMaterial == null && meshRenderer.sharedMaterial != null)
                    {
                        runtimeMaterial = new Material(meshRenderer.sharedMaterial);
                        meshRenderer.sharedMaterial = runtimeMaterial;
                    }
                    return runtimeMaterial;
                }
                return meshRenderer.sharedMaterial;
            }
        }

        private void Awake()
        {
            EnsureComponents();
            BuildMeshes();
            RebuildClipLookup();
            ApplyAtlasTexture();
        }

        private void OnEnable()
        {
            if (cachedMeshes == null || cachedMeshes.Length != (frames != null ? frames.Length : 0))
            {
                BuildMeshes();
            }
            if (!string.IsNullOrEmpty(playOnEnableClip))
            {
                Play(playOnEnableClip);
            }
            else if (cachedMeshes != null && cachedMeshes.Length > 0 && meshFilter.sharedMesh == null)
            {
                meshFilter.sharedMesh = cachedMeshes[0];
            }
        }

        private void OnDestroy()
        {
            if (cachedMeshes != null)
            {
                for (int i = 0; i < cachedMeshes.Length; i++)
                {
                    if (cachedMeshes[i] != null)
                    {
                        Destroy(cachedMeshes[i]);
                    }
                }
                cachedMeshes = null;
            }

            if (runtimeMaterial != null)
            {
                Destroy(runtimeMaterial);
                runtimeMaterial = null;
            }
        }

        private void Update()
        {
            if (!isPlaying || activeClip == null || activeClip.frameIndices == null || activeClip.frameIndices.Length == 0)
            {
                return;
            }

            float frameDuration = activeClip.fps > 0f ? 1f / activeClip.fps : 0.1f;
            frameTimer += Time.deltaTime;
            while (frameTimer >= frameDuration && isPlaying)
            {
                frameTimer -= frameDuration;
                AdvanceFrame();
            }
        }

        /// <summary>
        /// Assigns atlas texture, frames, and clips at setup time and rebuilds cached frame meshes.
        /// </summary>
        public void Configure(Texture2D texture, HudAtlasFrameSpec[] frameSpecs, HudAtlasClipSpec[] clipSpecs, bool cloneMaterialForMask = false)
        {
            atlasTexture = texture;
            frames = frameSpecs ?? Array.Empty<HudAtlasFrameSpec>();
            clips = clipSpecs ?? Array.Empty<HudAtlasClipSpec>();
            useMaterialInstanceForMask = cloneMaterialForMask;
            EnsureComponents();
            BuildMeshes();
            RebuildClipLookup();
            ApplyAtlasTexture();
        }

        /// <summary>
        /// Ensures the specified clip is playing without restarting its cursor if it is already active.
        /// </summary>
        public void EnsurePlaying(string clipName)
        {
            EnsureComponents();
            if (isPlaying && activeClip != null && string.Equals(activeClip.name, clipName, StringComparison.Ordinal))
            {
                return;
            }
            Play(clipName);
        }

        /// <summary>
        /// Plays the specified clip name from frame zero, optionally invoking <paramref name="onComplete"/> on non-looping clips.
        /// </summary>
        public void Play(string clipName)
        {
            EnsureComponents();
            if (cachedMeshes == null) BuildMeshes();
            if (!clipLookup.TryGetValue(clipName, out HudAtlasClipSpec clip) || clip.frameIndices == null || clip.frameIndices.Length == 0)
            {
                return;
            }

            activeClip = clip;
            clipCursor = 0;
            frameTimer = 0f;
            isPlaying = true;
            ApplyCurrentMesh();
        }

        /// <summary>
        /// Displays a single frame index without advancing animation frames.
        /// </summary>
        public void ShowFrame(int frameIndex)
        {
            EnsureComponents();
            if (cachedMeshes == null) BuildMeshes();
            isPlaying = false;
            activeClip = null;
            if (cachedMeshes != null && frameIndex >= 0 && frameIndex < cachedMeshes.Length)
            {
                meshFilter.sharedMesh = cachedMeshes[frameIndex];
            }
        }

        /// <summary>
        /// Toggles visibility of the underlying MeshRenderer.
        /// </summary>
        public void SetRendererEnabled(bool visible)
        {
            EnsureComponents();
            meshRenderer.enabled = visible;
        }

        /// <summary>
        /// Sets the current RGBA tint safely without clobbering texture/mask uniforms.
        /// </summary>
        public void SetColor(Color color)
        {
            EnsureComponents();
            currentColor = color;
            if (useMaterialInstanceForMask && TargetMaterial != null)
            {
                TargetMaterial.SetColor(ColorId, currentColor);
                return;
            }

            meshRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(ColorId, currentColor);
            if (atlasTexture != null)
            {
                propBlock.SetTexture(MainTexId, atlasTexture);
            }
            meshRenderer.SetPropertyBlock(propBlock);
        }

        /// <summary>
        /// Gets the active color currently applied to this quad renderer.
        /// </summary>
        public Color GetColor() => currentColor;

        private void AdvanceFrame()
        {
            clipCursor++;
            if (clipCursor >= activeClip.frameIndices.Length)
            {
                if (activeClip.loop)
                {
                    clipCursor = Mathf.Clamp(activeClip.loopStart, 0, activeClip.frameIndices.Length - 1);
                }
                else
                {
                    // Auto-chain Fill -> Idle when a non-looping clip finishes, matching HK tk2d wrapMode=Once + Idle follow-up
                    if (clipLookup.TryGetValue("Idle", out HudAtlasClipSpec idleClip) && idleClip != activeClip)
                    {
                        activeClip = idleClip;
                        clipCursor = 0;
                    }
                    else
                    {
                        clipCursor = activeClip.frameIndices.Length - 1;
                        isPlaying = false;
                    }
                }
            }

            ApplyCurrentMesh();
        }

        private void ApplyCurrentMesh()
        {
            if (cachedMeshes == null || activeClip == null) return;
            int idx = activeClip.frameIndices[clipCursor];
            if (idx >= 0 && idx < cachedMeshes.Length)
            {
                meshFilter.sharedMesh = cachedMeshes[idx];
            }
        }

        private void ApplyAtlasTexture()
        {
            if (atlasTexture == null) return;
            if (useMaterialInstanceForMask && TargetMaterial != null)
            {
                TargetMaterial.SetTexture(MainTexId, atlasTexture);
                return;
            }

            meshRenderer.GetPropertyBlock(propBlock);
            propBlock.SetTexture(MainTexId, atlasTexture);
            propBlock.SetColor(ColorId, currentColor);
            meshRenderer.SetPropertyBlock(propBlock);
        }

        private void BuildMeshes()
        {
            if (frames == null || frames.Length == 0 || atlasTexture == null) return;

            if (cachedMeshes != null)
            {
                for (int i = 0; i < cachedMeshes.Length; i++)
                {
                    if (cachedMeshes[i] != null) Destroy(cachedMeshes[i]);
                }
            }

            float invW = 1f / atlasTexture.width;
            float invH = 1f / atlasTexture.height;
            cachedMeshes = new Mesh[frames.Length];

            int[] tris = { 0, 3, 1, 2, 3, 0 };
            Color[] colors = { Color.white, Color.white, Color.white, Color.white };

            for (int i = 0; i < frames.Length; i++)
            {
                HudAtlasFrameSpec spec = frames[i];
                Mesh m = new Mesh { name = string.IsNullOrEmpty(spec.name) ? "HudQuadFrame" : spec.name };

                // Vertices: 0=BL, 1=BR, 2=TL, 3=TR
                m.vertices = new[]
                {
                    new Vector3(spec.meshMin.x, spec.meshMin.y, 0f),
                    new Vector3(spec.meshMax.x, spec.meshMin.y, 0f),
                    new Vector3(spec.meshMin.x, spec.meshMax.y, 0f),
                    new Vector3(spec.meshMax.x, spec.meshMax.y, 0f)
                };

                float uMin = spec.pixelRect.x * invW;
                float uMax = (spec.pixelRect.x + spec.pixelRect.width) * invW;
                float vMin = spec.pixelRect.y * invH;
                float vMax = (spec.pixelRect.y + spec.pixelRect.height) * invH;

                m.uv = spec.flipped
                    ? new[]
                    {
                        new Vector2(uMin, vMin),
                        new Vector2(uMin, vMax),
                        new Vector2(uMax, vMin),
                        new Vector2(uMax, vMax)
                    }
                    : new[]
                    {
                        new Vector2(uMin, vMin),
                        new Vector2(uMax, vMin),
                        new Vector2(uMin, vMax),
                        new Vector2(uMax, vMax)
                    };

                m.colors = colors;
                m.triangles = tris;
                m.RecalculateBounds();
                cachedMeshes[i] = m;
            }
        }

        private void EnsureComponents()
        {
            if (meshFilter == null) meshFilter = GetComponent<MeshFilter>();
            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
            if (propBlock == null) propBlock = new MaterialPropertyBlock();
            if (clipLookup.Count == 0 && clips != null && clips.Length > 0) RebuildClipLookup();
        }

        private void RebuildClipLookup()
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
