using UnityEngine;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Keeps the orthographic HUD camera and Anchor TL aligned across aspect ratios matching Hollow Knight's ForceCameraAspect.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class HudAspectAnchor : MonoBehaviour
    {
        private const float ReferenceAspect = 16f / 9f;
        private const float MinAspect = 1.0f;
        private const float MaxAspect = 2.3916667f;
        private const float BaseOrthoSize = 8.710664f;

        [SerializeField] private Transform anchorTopLeft;
        [SerializeField] private float baseOrthographicSize = BaseOrthoSize;

        private Camera hudCamera;
        private int lastWidth = -1;
        private int lastHeight = -1;

        private void Awake()
        {
            hudCamera = GetComponent<Camera>();
            ApplyAspect();
        }

        private void OnEnable()
        {
            ApplyAspect();
        }

        private void LateUpdate()
        {
            int w = hudCamera != null && hudCamera.pixelWidth > 0 ? hudCamera.pixelWidth : Screen.width;
            int h = hudCamera != null && hudCamera.pixelHeight > 0 ? hudCamera.pixelHeight : Screen.height;
            if (w != lastWidth || h != lastHeight)
            {
                ApplyAspect();
            }
        }

        /// <summary>
        /// Recomputes orthographic size and Anchor TL vertical compensation for the active screen dimensions.
        /// </summary>
        public void ApplyAspect()
        {
            if (hudCamera == null) hudCamera = GetComponent<Camera>();
            if (hudCamera == null) return;

            int w = hudCamera.pixelWidth > 0 ? hudCamera.pixelWidth : Screen.width;
            int h = hudCamera.pixelHeight > 0 ? hudCamera.pixelHeight : Screen.height;
            if (h <= 0) return;

            lastWidth = w;
            lastHeight = h;

            float aspect = (float)w / h;
            float clampedAspect = Mathf.Clamp(aspect, MinAspect, MaxAspect);
            float heightMult = clampedAspect < ReferenceAspect ? ReferenceAspect / clampedAspect : 1f;

            float targetSize = baseOrthographicSize * heightMult;
            hudCamera.orthographic = true;
            hudCamera.orthographicSize = targetSize;

            if (anchorTopLeft != null)
            {
                anchorTopLeft.localPosition = new Vector3(0f, targetSize - baseOrthographicSize, 0f);
            }
        }
    }
}
