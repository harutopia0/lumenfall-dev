using System.Collections;
using UnityEngine;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Controls one individual Hollow Knight health mask slot: Backboard/Transition animations
    /// (Empty, Appear, Break, Refill, Max Up) and child Idle loop + Max Up particle bursts.
    /// </summary>
    public class HealthMaskController : MonoBehaviour
    {
        [SerializeField] private HudSpriteFrameAnimator frameAnimator;
        [SerializeField] private HudSpriteFrameAnimator idleAnimator;
        [SerializeField] private Sprite emptySprite;
        [SerializeField] private Vector2 emptyLocalOffset;
        [SerializeField] private GameObject maxUpBurstContainer;
        [SerializeField] private GameObject healBurstContainer;

        private Coroutine delayedRoutine;
        private Vector3 baseLocalPosition;
        private bool basePositionCaptured;
        private bool isFilled;

        /// <summary>Gets or sets the base local position anchored before Low Health FX shaking.</summary>
        public Vector3 BaseLocalPosition
        {
            get
            {
                if (!basePositionCaptured) CaptureBasePosition();
                return baseLocalPosition;
            }
            set
            {
                baseLocalPosition = value;
                basePositionCaptured = true;
                transform.localPosition = baseLocalPosition;
            }
        }

        private void Awake()
        {
            CaptureBasePosition();
            if (maxUpBurstContainer != null)
            {
                maxUpBurstContainer.SetActive(false);
            }
        }

        private void OnDisable()
        {
            StopDelayedRoutine();
            RestoreBasePosition();
        }

        /// <summary>
        /// Updates local position offset caused by Low Health Mask 1 shake, relative to BaseLocalPosition.
        /// </summary>
        public void SetShakeOffset(Vector2 offset)
        {
            if (!basePositionCaptured) CaptureBasePosition();
            transform.localPosition = new Vector3(
                baseLocalPosition.x + offset.x,
                baseLocalPosition.y + offset.y,
                baseLocalPosition.z);
        }

        /// <summary>
        /// Clears any active Low Health shake offset and snaps back to BaseLocalPosition.
        /// </summary>
        public void RestoreBasePosition()
        {
            if (!basePositionCaptured) return;
            transform.localPosition = baseLocalPosition;
        }

        /// <summary>
        /// Shows or hides renderers immediately in steady state without transition clips.
        /// </summary>
        public void SetImmediate(bool activeSlot, bool filled)
        {
            StopDelayedRoutine();
            gameObject.SetActive(activeSlot);
            if (!activeSlot) return;

            isFilled = filled;
            if (maxUpBurstContainer != null) maxUpBurstContainer.SetActive(false);
            if (healBurstContainer != null) healBurstContainer.SetActive(false);

            if (filled)
            {
                EnterIdle();
            }
            else
            {
                EnterEmpty();
            }
        }

        /// <summary>
        /// Plays Health Appear staggered by <paramref name="delaySeconds"/> then switches to Idle or Empty.
        /// </summary>
        public void PlayAppear(float delaySeconds, System.Func<bool> getCurrentShouldBeFilled)
        {
            StopDelayedRoutine();
            gameObject.SetActive(true);
            SetBothRenderersEnabled(false);

            if (!CanRunCoroutines)
            {
                SetImmediate(true, getCurrentShouldBeFilled());
                return;
            }

            delayedRoutine = StartCoroutine(AppearRoutine(delaySeconds, getCurrentShouldBeFilled));
        }

        /// <summary>
        /// Plays Health Break animation and leaves the mask in Empty state.
        /// </summary>
        public void PlayBreak()
        {
            StopDelayedRoutine();
            isFilled = false;
            gameObject.SetActive(true);
            if (idleAnimator != null) idleAnimator.SetRendererEnabled(false);
            if (frameAnimator == null) return;

            frameAnimator.SetRendererEnabled(true);
            frameAnimator.Play("Health Break", EnterEmpty);
        }

        /// <summary>
        /// Plays Health Refill (with optional stagger delay on multi-mask heals) and enters Idle loop.
        /// </summary>
        public void PlayRefill(float delaySeconds = 0f)
        {
            StopDelayedRoutine();
            isFilled = true;
            gameObject.SetActive(true);

            if (delaySeconds <= 0f || !CanRunCoroutines)
            {
                StartRefillNow();
            }
            else
            {
                delayedRoutine = StartCoroutine(DelayedRefillRoutine(delaySeconds));
            }
        }

        /// <summary>
        /// Plays Health Max Up animation with particle burst trigger at frame 11.
        /// </summary>
        public void PlayMaxUp(bool shouldEndFilled)
        {
            StopDelayedRoutine();
            isFilled = shouldEndFilled;
            gameObject.SetActive(true);
            if (idleAnimator != null) idleAnimator.SetRendererEnabled(false);
            if (maxUpBurstContainer != null) maxUpBurstContainer.SetActive(false);

            if (frameAnimator == null)
            {
                SetImmediate(true, shouldEndFilled);
                return;
            }

            frameAnimator.SetRendererEnabled(true);
            frameAnimator.Play(
                "Health Max Up",
                onComplete: () =>
                {
                    if (isFilled) EnterIdle();
                    else EnterEmpty();
                },
                onTrigger: () =>
                {
                    ReplayParticleContainer(maxUpBurstContainer);
                });
        }

        private bool CanRunCoroutines => Application.isPlaying && gameObject.activeInHierarchy;

        private IEnumerator AppearRoutine(float delaySeconds, System.Func<bool> getCurrentShouldBeFilled)
        {
            if (delaySeconds > 0f)
            {
                yield return new WaitForSeconds(delaySeconds);
            }

            if (frameAnimator != null)
            {
                frameAnimator.SetRendererEnabled(true);
                bool completed = false;
                frameAnimator.Play("Health Appear", () => completed = true);
                while (!completed) yield return null;
            }

            bool filledNow = getCurrentShouldBeFilled != null ? getCurrentShouldBeFilled() : true;
            isFilled = filledNow;
            if (filledNow) EnterIdle();
            else EnterEmpty();

            delayedRoutine = null;
        }

        private IEnumerator DelayedRefillRoutine(float delaySeconds)
        {
            yield return new WaitForSeconds(delaySeconds);
            StartRefillNow();
            delayedRoutine = null;
        }

        private void StartRefillNow()
        {
            if (idleAnimator != null) idleAnimator.SetRendererEnabled(false);
            if (frameAnimator == null)
            {
                EnterIdle();
                return;
            }

            frameAnimator.SetRendererEnabled(true);
            TriggerHealParticles();
            frameAnimator.Play("Health Refill", EnterIdle);
        }

        private void TriggerHealParticles()
        {
            ReplayParticleContainer(healBurstContainer);
        }

        private static void ReplayParticleContainer(GameObject container)
        {
            if (container == null) return;
            container.SetActive(true);
            ParticleSystem[] systems = container.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                systems[i].Play(true);
            }
        }

        private void EnterIdle()
        {
            isFilled = true;
            if (frameAnimator != null)
            {
                frameAnimator.Stop();
                frameAnimator.SetRendererEnabled(false);
            }
            if (idleAnimator != null)
            {
                idleAnimator.SetRendererEnabled(true);
                idleAnimator.Play("Health Idle");
            }
        }

        private void EnterEmpty()
        {
            isFilled = false;
            if (idleAnimator != null)
            {
                idleAnimator.Stop();
                idleAnimator.SetRendererEnabled(false);
            }
            if (frameAnimator != null)
            {
                frameAnimator.SetRendererEnabled(true);
                frameAnimator.ShowStatic(emptySprite, emptyLocalOffset);
            }
        }

        private void SetBothRenderersEnabled(bool visible)
        {
            if (frameAnimator != null) frameAnimator.SetRendererEnabled(visible);
            if (idleAnimator != null) idleAnimator.SetRendererEnabled(visible);
        }

        private void CaptureBasePosition()
        {
            baseLocalPosition = transform.localPosition;
            basePositionCaptured = true;
        }

        private void StopDelayedRoutine()
        {
            if (delayedRoutine != null)
            {
                StopCoroutine(delayedRoutine);
                delayedRoutine = null;
            }
        }
    }
}
