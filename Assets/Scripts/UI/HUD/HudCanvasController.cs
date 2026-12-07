using System;
using System.Collections;
using UnityEngine;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Controls HUD root visibility, reduced scale/offset (HudGlobalHide), and slide-in/out transitions
    /// matching Hollow Knight's Hud Canvas Offset & HudCanvas_SlideOut.
    /// </summary>
    public class HudCanvasController : MonoBehaviour
    {
        private const float GLOBAL_HIDE_OFFSET_Y = -200f;

        [Header("Hud Canvas Offset (HudGlobalHide)")]
        [SerializeField] private Transform canvasOffsetTransform;
        [SerializeField] private Vector2 reducedPos = new Vector2(-2.1f, 1.2f);
        [SerializeField] private Vector2 reducedScale = new Vector2(0.85f, 0.85f);

        [Header("Hud Canvas (HudCanvas_SlideOut)")]
        [SerializeField] private Transform hudCanvasTransform;
        [SerializeField] private Vector3 startPosition = new Vector3(-8.71f, 6.6f, 38.1f);
        [SerializeField] private Vector3 offOffset = new Vector3(0f, 50f, 0f);
        [SerializeField] private float scaleTime = 0.15f;
        [SerializeField] private Vector3 shrinkScale = new Vector3(0.75f, 0.75f, 0.75f);

        private bool isHidden;
        private bool isReduced;
        private bool isSlidOut;
        private bool hasInitialized;
        private Coroutine slideRoutine;
        private Action onSlideOutComplete;

        /// <summary>Gets whether the HUD is currently slid out or globally hidden.</summary>
        public bool IsHudOut => isSlidOut || isHidden;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnDisable()
        {
            if (slideRoutine != null && isSlidOut)
            {
                Action completed = onSlideOutComplete;
                StopSlideRoutine();
                SnapCanvasOffScreenImmediate();
                completed?.Invoke();
                return;
            }

            if (slideRoutine != null)
            {
                StopSlideRoutine();
                SnapCanvasInPlaceImmediate();
                return;
            }

            StopSlideRoutine();
        }

        /// <summary>
        /// Globally hides or restores HUD via Hud Canvas Offset (matches HK HudGlobalHide).
        /// </summary>
        /// <param name="hidden"><c>true</c> to shift HUD off-screen; <c>false</c> to restore normal offset.</param>
        public void SetGlobalHidden(bool hidden)
        {
            EnsureInitialized();
            isHidden = hidden;
            UpdateOffsetLocation();
        }

        /// <summary>
        /// Toggles reduced corner positioning/scaling (matches HK HudGlobalHide.IsReduced).
        /// </summary>
        /// <param name="reduced"><c>true</c> to apply reduced corner scale/offset; <c>false</c> for default placement.</param>
        public void SetReduced(bool reduced)
        {
            EnsureInitialized();
            isReduced = reduced;
            UpdateOffsetLocation();
        }

        /// <summary>
        /// Immediately hides the HUD off-screen without animation (used on Main Menu).
        /// </summary>
        public void GoOutInstant()
        {
            EnsureInitialized();
            StopSlideRoutine();
            SnapCanvasOffScreenImmediate();
        }

        private void SnapCanvasOffScreenImmediate()
        {
            isSlidOut = true;
            if (hudCanvasTransform != null && hudCanvasTransform != transform)
            {
                hudCanvasTransform.localScale = shrinkScale;
                hudCanvasTransform.localPosition = startPosition + offOffset;
                hudCanvasTransform.gameObject.SetActive(false);
            }
        }

        private void SnapCanvasInPlaceImmediate()
        {
            isSlidOut = false;
            if (hudCanvasTransform != null && hudCanvasTransform != transform)
            {
                hudCanvasTransform.gameObject.SetActive(true);
                hudCanvasTransform.localPosition = startPosition;
                hudCanvasTransform.localScale = Vector3.one;
            }
        }

        /// <summary>
        /// Animates HUD scaling down and moving off-screen in 0.15s using EaseInSine.
        /// </summary>
        /// <param name="onComplete">Optional callback invoked when the slide-out completes cleanly.</param>
        public void GoOut(Action onComplete = null)
        {
            EnsureInitialized();
            if (hudCanvasTransform == null)
            {
                StopSlideRoutine();
                isSlidOut = true;
                onComplete?.Invoke();
                return;
            }
            if (!CanRunCoroutines)
            {
                GoOutInstant();
                onComplete?.Invoke();
                return;
            }
            StopSlideRoutine();
            isSlidOut = true;
            onSlideOutComplete = onComplete;
            slideRoutine = StartCoroutine(SlideOutRoutine());
        }

        /// <summary>
        /// Activates HUD canvas and animates scale back to (1,1,1) in 0.15s using EaseOutSine.
        /// </summary>
        /// <param name="instant"><c>true</c> to snap to full scale without tweening.</param>
        public void ComeIn(bool instant = false)
        {
            EnsureInitialized();
            if (hudCanvasTransform == null) return;
            StopSlideRoutine();

            bool alreadyVisibleInPlace = !isSlidOut && hudCanvasTransform.gameObject.activeSelf;
            isSlidOut = false;
            hudCanvasTransform.gameObject.SetActive(true);
            hudCanvasTransform.localPosition = startPosition;

            if (instant || !CanRunCoroutines || alreadyVisibleInPlace)
            {
                hudCanvasTransform.localScale = Vector3.one;
                return;
            }

            hudCanvasTransform.localScale = shrinkScale;
            slideRoutine = StartCoroutine(ComeInRoutine());
        }

        private void EnsureInitialized()
        {
            if (hasInitialized) return;
            hasInitialized = true;
            if (hudCanvasTransform != null && !isSlidOut)
            {
                startPosition = hudCanvasTransform.localPosition;
            }
            UpdateOffsetLocation();
        }

        private bool CanRunCoroutines => Application.isPlaying && gameObject.activeInHierarchy;

        private IEnumerator SlideOutRoutine()
        {
            Vector3 fromScale = hudCanvasTransform.localScale;
            float elapsed = 0f;
            while (elapsed < scaleTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = scaleTime > 0f ? Mathf.Clamp01(elapsed / scaleTime) : 1f;
                hudCanvasTransform.localScale = HudEaseUtility.LerpUnclamped(fromScale, shrinkScale, HudEaseType.EaseInSine, t);
                yield return null;
            }

            if (hudCanvasTransform != transform)
            {
                hudCanvasTransform.localScale = shrinkScale;
                hudCanvasTransform.localPosition = startPosition + offOffset;
                hudCanvasTransform.gameObject.SetActive(false);
            }
            slideRoutine = null;

            Action completed = onSlideOutComplete;
            onSlideOutComplete = null;
            completed?.Invoke();
        }

        private IEnumerator ComeInRoutine()
        {
            Vector3 fromScale = hudCanvasTransform.localScale;
            float elapsed = 0f;
            while (elapsed < scaleTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = scaleTime > 0f ? Mathf.Clamp01(elapsed / scaleTime) : 1f;
                hudCanvasTransform.localScale = HudEaseUtility.LerpUnclamped(fromScale, Vector3.one, HudEaseType.EaseOutSine, t);
                yield return null;
            }

            hudCanvasTransform.localScale = Vector3.one;
            slideRoutine = null;
        }

        private void UpdateOffsetLocation()
        {
            if (canvasOffsetTransform == null) return;

            if (isHidden)
            {
                canvasOffsetTransform.localPosition = new Vector3(0f, GLOBAL_HIDE_OFFSET_Y, 0f);
                canvasOffsetTransform.localScale = Vector3.one;
            }
            else if (isReduced)
            {
                canvasOffsetTransform.localPosition = new Vector3(reducedPos.x, reducedPos.y, 0f);
                canvasOffsetTransform.localScale = new Vector3(reducedScale.x, reducedScale.y, 1f);
            }
            else
            {
                canvasOffsetTransform.localPosition = Vector3.zero;
                canvasOffsetTransform.localScale = Vector3.one;
            }
        }

        private void StopSlideRoutine()
        {
            onSlideOutComplete = null;
            if (slideRoutine != null)
            {
                StopCoroutine(slideRoutine);
                slideRoutine = null;
            }
        }
    }
}
