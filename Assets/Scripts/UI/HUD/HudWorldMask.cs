using UnityEngine;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Replicates Hollow Knight's ToJ/Mask behavior for URP 2D by feeding world-space mask bounds
    /// of a sub-sprite rect (soul_orb_shape) into the target Liquid renderer material.
    /// </summary>
    [ExecuteAlways]
    public class HudWorldMask : MonoBehaviour
    {
        private static readonly int AlphaTexId = Shader.PropertyToID("_AlphaTex");
        private static readonly int MaskSubRectId = Shader.PropertyToID("_MaskSubRect");
        private static readonly int MaskCenterId = Shader.PropertyToID("_MaskCenter");
        private static readonly int MaskInvSizeId = Shader.PropertyToID("_MaskInvSize");
        private static readonly int OuterFeatherId = Shader.PropertyToID("_OuterFeather");
        private static readonly int UseAlphaChannelId = Shader.PropertyToID("_UseAlphaChannel");

        [SerializeField] private HudAtlasQuadAnimator targetLiquid;
        [SerializeField] private Sprite maskSprite;
        [SerializeField] private Texture2D fallbackAlphaTexture;
        [SerializeField] private Rect fallbackPixelRect = new Rect(1448f, 1527f, 110f, 110f);
        [SerializeField] private float outerFeather = 0.115f;
        [SerializeField] private bool useMaskAlphaChannel = true;
        [SerializeField] private bool disableMeshRendererAtRuntime = true;

        private bool hasInitializedOnce;

        private void Start()
        {
            if (Application.isPlaying && disableMeshRendererAtRuntime)
            {
                MeshRenderer mr = GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }
            UpdateMaskUniforms();
        }

        private void OnEnable()
        {
            UpdateMaskUniforms();
        }

        private void LateUpdate()
        {
            if (transform.hasChanged || !hasInitializedOnce)
            {
                transform.hasChanged = false;
                UpdateMaskUniforms();
            }
        }

        /// <summary>
        /// Assigns target renderer, mask sprite sub-rect, and optional raw atlas fallback rect, then pushes updated uniforms immediately.
        /// </summary>
        public void Configure(HudAtlasQuadAnimator liquid, Sprite sprite, Texture2D fallbackTexture = null, Rect fallbackRect = default)
        {
            targetLiquid = liquid;
            maskSprite = sprite;
            fallbackAlphaTexture = fallbackTexture;
            if (fallbackRect.width > 0f && fallbackRect.height > 0f)
            {
                fallbackPixelRect = fallbackRect;
            }
            UpdateMaskUniforms();
        }

        /// <summary>
        /// Pushes world center, inverse world size, and normalized atlas UV sub-rect to the target liquid material.
        /// </summary>
        public void UpdateMaskUniforms()
        {
            if (targetLiquid == null) return;

            Texture2D tex = null;
            Rect r = default;
            if (maskSprite != null && maskSprite.texture != null)
            {
                tex = maskSprite.texture;
                r = maskSprite.rect;
            }
            else if (fallbackAlphaTexture != null && fallbackPixelRect.width > 0f && fallbackPixelRect.height > 0f)
            {
                tex = fallbackAlphaTexture;
                r = fallbackPixelRect;
            }

            if (tex == null || tex.width <= 0 || tex.height <= 0) return;

            Material mat = targetLiquid.TargetMaterial;
            if (mat == null) return;

            Vector4 subRect = new Vector4(
                r.x / tex.width,
                r.y / tex.height,
                r.width / tex.width,
                r.height / tex.height);

            Vector3 pos = transform.position;
            Vector3 lossy = transform.lossyScale;
            float invW = Mathf.Abs(lossy.x) > 0.0001f ? 1f / Mathf.Abs(lossy.x) : 1f;
            float invH = Mathf.Abs(lossy.y) > 0.0001f ? 1f / Mathf.Abs(lossy.y) : 1f;

            mat.SetTexture(AlphaTexId, tex);
            mat.SetVector(MaskSubRectId, subRect);
            mat.SetVector(MaskCenterId, new Vector4(pos.x, pos.y, 0f, 0f));
            mat.SetVector(MaskInvSizeId, new Vector4(invW, invH, 0f, 0f));
            mat.SetFloat(OuterFeatherId, outerFeather);
            mat.SetFloat(UseAlphaChannelId, useMaskAlphaChannel ? 1f : 0f);
            hasInitializedOnce = true;
        }
    }
}
