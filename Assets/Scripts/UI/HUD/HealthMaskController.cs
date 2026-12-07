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
        private ParticleSystem[] maxUpSystems;
        private ParticleSystem[] healSystems;
        private bool basePositionCaptured;
        private bool isFilled;
        private bool isPlayingAppear;

        /// <summary>Gets whether this mask slot is currently in the filled state.</summary>
        public bool IsFilled => isFilled;

        /// <summary>Gets whether this mask slot is currently waiting on or playing Health Appear.</summary>
        public bool IsPlayingAppear => isPlayingAppear;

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
            maxUpSystems = InitBurstContainer(maxUpBurstContainer);
            healSystems = InitBurstContainer(healBurstContainer);
        }

        private static ParticleSystem[] InitBurstContainer(GameObject container)
        {
            if (container == null) return System.Array.Empty<ParticleSystem>();
            container.SetActive(false);
            return container.GetComponentsInChildren<ParticleSystem>(true);
        }

        private void OnDisable()
        {
            isPlayingAppear = false;
            StopDelayedRoutine();
            RestoreBasePosition();
        }

        /// <summary>
        /// Updates local position offset caused by Low Health Mask 1 shake, relative to BaseLocalPosition.
        /// </summary>
        /// <param name="offset">Transient local X/Y displacement applied during low health shake.</param>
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
        /// <param name="activeSlot"><c>true</c> if this slot is within max masks; <c>false</c> to deactivate.</param>
        /// <param name="filled"><c>true</c> for full idle state; <c>false</c> for empty frame state.</param>
        public void SetImmediate(bool activeSlot, bool filled)
        {
            isPlayingAppear = false;
            StopDelayedRoutine();
            gameObject.SetActive(activeSlot);
            if (!activeSlot)
            {
                isFilled = false;
                return;
            }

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
        /// Stops any active mask transition and hides both renderers without deactivating the slot.
        /// </summary>
        public void HideRenderersImmediate()
        {
            isPlayingAppear = false;
            isFilled = false;
            StopDelayedRoutine();
            if (frameAnimator != null) frameAnimator.Stop();
            if (idleAnimator != null) idleAnimator.Stop();
            SetBothRenderersEnabled(false);
            if (maxUpBurstContainer != null) maxUpBurstContainer.SetActive(false);
            if (healBurstContainer != null) healBurstContainer.SetActive(false);
        }

        /// <summary>
        /// Plays Health Appear staggered by <paramref name="delaySeconds"/> then switches to Idle or Empty.
        /// </summary>
        /// <param name="delaySeconds">Scaled delay before revealing this mask and playing Health Appear.</param>
        /// <param name="getCurrentShouldBeFilled">Predicate evaluated after appear completes to pick Idle vs Empty.</param>
        public void PlayAppear(float delaySeconds, System.Func<bool> getCurrentShouldBeFilled)
        {
            StopDelayedRoutine();
            gameObject.SetActive(true);
            SetBothRenderersEnabled(false);

            if (!CanRunCoroutines)
            {
                SetImmediate(true, getCurrentShouldBeFilled == null || getCurrentShouldBeFilled());
                return;
            }

            isPlayingAppear = true;
            delayedRoutine = StartCoroutine(AppearRoutine(delaySeconds, getCurrentShouldBeFilled));
        }

        /// <summary>
        /// Plays Health Break animation and leaves the mask in Empty state.
        /// </summary>
        public void PlayBreak()
        {
            isPlayingAppear = false;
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
        /// <param name="delaySeconds">Optional scaled stagger delay when healing multiple masks at once.</param>
        public void PlayRefill(float delaySeconds = 0f)
        {
            isPlayingAppear = false;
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
        /// <param name="shouldEndFilled">Whether this newly added container should settle into Idle (<c>true</c>) or Empty (<c>false</c>).</param>
        public void PlayMaxUp(bool shouldEndFilled)
        {
            isPlayingAppear = false;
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
                    ReplayParticleContainer(maxUpBurstContainer, maxUpSystems);
                });
        }

        private bool CanRunCoroutines => Application.isPlaying && gameObject.activeInHierarchy;

        private IEnumerator AppearRoutine(float delaySeconds, System.Func<bool> getCurrentShouldBeFilled)
        {
            float elapsed = 0f;
            while (elapsed < delaySeconds)
            {
                elapsed += Time.deltaTime;
                yield return null;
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
            isPlayingAppear = false;
            if (filledNow) EnterIdle();
            else EnterEmpty();

            delayedRoutine = null;
        }

        private IEnumerator DelayedRefillRoutine(float delaySeconds)
        {
            float elapsed = 0f;
            while (elapsed < delaySeconds)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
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
            ReplayParticleContainer(healBurstContainer, healSystems);
        }

        private static void ReplayParticleContainer(GameObject container, ParticleSystem[] systems)
        {
            if (container == null) return;
            container.SetActive(true);
            if (systems == null) return;
            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] == null) continue;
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
