using System;
using System.Collections;
using UnityEngine;
using Lumenfall.Core;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Coordinates the Soul Orb HUD hierarchy: HUD_frame animations, Liquid world-masked fluid level/tint,
    /// White Flash, Eyes (threshold >= 50), Orb Full cosmic glow + pulse, Burst Anim, and Can Heal Particles (threshold >= 33).
    /// </summary>
    public class LumenOrbController : MonoBehaviour
    {
        private const float LIQUID_BOTTOM_Y = -0.59f;
        private const float LIQUID_Y_PER_MP = 0.0171f;
        private const float LIQUID_HIDDEN_Y = -10f;
        private const float LIQUID_MOVE_DURATION = 0.5f;
        private const float LIQUID_COLOR_FADE_DURATION = 0.2f;
        private const float WHITE_FLASH_START_ALPHA = 180f / 255f;
        private const float WHITE_FLASH_DURATION = 0.15f;
        private const int EYES_OVER_THRESHOLD = 50;
        private const float EYES_OVER_ALPHA_DURATION = 0.8f;
        private const float EYES_OVER_SCALE_DURATION = 0.5f;
        private const float EYES_UNDER_ALPHA_DURATION = 0.2f;
        private const float EYES_UNDER_SCALE_DURATION = 0.2f;
        private const float EYES_UNDER_SCALE_Y = 0.4f;

        private static readonly Color CAN_HEAL_LIQUID_COLOR = Color.white;
        private static readonly Color CANT_HEAL_LIQUID_COLOR = new Color(0.431f, 0.431f, 0.431f, 1f);

        [Header("Frame & Burst Animators")]
        [SerializeField] private HudSpriteFrameAnimator hudFrameAnimator;
        [SerializeField] private HudSpriteFrameAnimator burstAnimator;
        [SerializeField] private Sprite idleFrameSprite;
        [SerializeField] private Vector2 idleFrameOffset;

        [Header("Liquid Fill & World Mask")]
        [SerializeField] private HudAtlasQuadAnimator liquidAnimator;
        [SerializeField] private HudWorldMask liquidWorldMask;

        [Header("Eyes & Flash")]
        [SerializeField] private HudAtlasQuadAnimator eyesAnimator;
        [SerializeField] private SpriteRenderer whiteFlashRenderer;

        [Header("Orb Full & Can Heal FX")]
        [SerializeField] private GameObject orbFullObject;
        [SerializeField] private SpriteRenderer pulseSpriteRenderer;
        [SerializeField] private float pulseDuration = 0.5f;
        [SerializeField] private float pulseLowAlpha = 0f;
        [SerializeField] private float pulseHighAlpha = 1f;
        [SerializeField] private ParticleSystem canHealParticles;

        private int currentSoul = -1;
        private int maxSoul = 99;
        private int focusCost = 33;
        private bool isInitialized;
        private bool isAwaitingIntroFrame;
        private bool isCanHeal;
        private bool isFullOrb;
        private bool isEyesOver;

        private float pulseLerpTime;
        private int pulseDirection = 1;

        private Coroutine introFrameRoutine;
        private Coroutine liquidMoveRoutine;
        private Coroutine liquidColorRoutine;
        private Coroutine whiteFlashRoutine;
        private Coroutine eyesRoutine;
        private Action onIntroFrameCompleted;

        private void Awake()
        {
            if (burstAnimator != null)
            {
                burstAnimator.gameObject.SetActive(false);
            }
            if (orbFullObject != null)
            {
                orbFullObject.SetActive(false);
            }
            if (whiteFlashRenderer != null)
            {
                whiteFlashRenderer.enabled = false;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerLumenChangedEvent>(OnLumenChanged);
            if (liquidWorldMask != null)
            {
                liquidWorldMask.UpdateMaskUniforms();
            }
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerLumenChangedEvent>(OnLumenChanged);
            StopCoroutineIfActive(ref introFrameRoutine);
            onIntroFrameCompleted = null;
            StopAllTweens();
            StopTransientFx();
            if (isAwaitingIntroFrame)
            {
                isInitialized = false;
            }
            isAwaitingIntroFrame = false;
        }

        private void Update()
        {
            if (isFullOrb && pulseSpriteRenderer != null && orbFullObject != null && orbFullObject.activeInHierarchy)
            {
                UpdateOrbPulse();
            }
        }

        /// <summary>
        /// Hides all Soul Orb and HUD frame visuals while waiting for the delayed frame reveal sequence.
        /// </summary>
        public void PrepareForIntro()
        {
            ResetVisualState(awaitIntroFrame: true, resetSoul: 0);
        }

        /// <summary>
        /// Marks Soul Orb for a clean silent sync on the next <see cref="PlayerSoulChangedEvent"/> and restores the frame.
        /// </summary>
        public void PrepareForSteadyResync()
        {
            StopCoroutineIfActive(ref introFrameRoutine);
            onIntroFrameCompleted = null;
            StopAllTweens();
            StopTransientFx();
            isAwaitingIntroFrame = false;
            ShowStaticIdleFrame();
            if (currentSoul >= 0)
            {
                ApplyImmediateState(currentSoul);
            }
            isInitialized = false;
        }

        /// <summary>
        /// Waits <paramref name="delaySeconds"/> before playing HUD Frame, then reveals Soul state and invokes <paramref name="onFrameComplete"/>.
        /// </summary>
        /// <param name="delaySeconds">Pause duration in scaled seconds before revealing HUD_frame.</param>
        /// <param name="onFrameComplete">Optional callback invoked after the HUD Frame appear clip finishes.</param>
        public void PlayIntroFrame(float delaySeconds = 0f, Action onFrameComplete = null)
        {
            StopCoroutineIfActive(ref introFrameRoutine);
            onIntroFrameCompleted = onFrameComplete;
            isAwaitingIntroFrame = true;
            HideAllIntroVisuals();

            if (delaySeconds > 0f && CanRunCoroutines)
            {
                introFrameRoutine = StartCoroutine(IntroFrameRoutine(delaySeconds));
            }
            else
            {
                RevealAndPlayFrame();
            }
        }

        /// <summary>
        /// Immediately displays the idle HUD frame without intro playback.
        /// </summary>
        public void ShowStaticIdleFrame()
        {
            if (hudFrameAnimator == null) return;

            hudFrameAnimator.SetRendererEnabled(true);
            if (idleFrameSprite != null)
            {
                hudFrameAnimator.ShowStatic(idleFrameSprite, idleFrameOffset);
            }
            else
            {
                hudFrameAnimator.Play("HUD Frame Idle");
            }
        }

        /// <summary>
        /// Resets intro readiness so next gameplay entry replays HUD Frame appear cleanly.
        /// </summary>
        public void ResetInitialization()
        {
            ResetVisualState(awaitIntroFrame: false, resetSoul: -1);
        }

        private void OnLumenChanged(PlayerLumenChangedEvent evt)
        {
            maxSoul = evt.MaxLumen > 0 ? evt.MaxLumen : 99;
            focusCost = evt.LumenCost > 0 ? evt.LumenCost : 33;
            int nextSoul = Mathf.Clamp(evt.CurrentLumen, 0, maxSoul);

            if (isAwaitingIntroFrame)
            {
                currentSoul = nextSoul;
                return;
            }

            if (!isInitialized)
            {
                ApplyImmediateState(nextSoul);
                isInitialized = true;
                return;
            }

            ApplyLumenDelta(in evt, nextSoul);
        }

        private void ApplyLumenDelta(in PlayerLumenChangedEvent evt, int nextSoul)
        {
            int prevSoul = currentSoul;
            currentSoul = nextSoul;
            bool wasFull = isFullOrb;
            bool wasCanHeal = isCanHeal;

            DispatchLumenTransition(in evt, prevSoul, nextSoul, wasFull);

            bool triggerCanHealBurst = !wasCanHeal && evt.IsIncrease && !evt.IsGradual;
            EvaluateCanHeal(nextSoul, triggerCanHealBurst);
            EvaluateEyes(nextSoul, instant: false);
        }

        private void DispatchLumenTransition(in PlayerLumenChangedEvent evt, int prevSoul, int nextSoul, bool wasFull)
        {
            if (evt.IsGradual)
            {
                if (evt.IsIncrease) HandleGradualRefund(nextSoul);
                else HandleGradualDrain(nextSoul);
                return;
            }

            if (evt.IsIncrease) HandleSoulGain(prevSoul, nextSoul, wasFull);
            else HandleSoulLose(nextSoul);
        }

        private void ApplyImmediateState(int soul)
        {
            currentSoul = soul;
            StopAllTweens();
            StopTransientFx();

            if (soul <= 0)
            {
                HideLiquid();
            }
            else
            {
                ShowLiquidAtY(ComputeLiquidY(soul));
                liquidAnimator?.EnsurePlaying("Idle");
            }

            bool full = soul >= maxSoul;
            SetOrbFullActive(full);
            EvaluateCanHeal(soul, triggerBurstFx: false, instant: true);
            EvaluateEyes(soul, instant: true);
        }

        private void HandleSoulGain(int prevSoul, int nextSoul, bool wasFull)
        {
            StopCoroutineIfActive(ref liquidMoveRoutine);

            if (nextSoul <= 0)
            {
                HideLiquid();
            }
            else
            {
                ShowLiquidAtY(ComputeLiquidY(nextSoul));
                liquidAnimator?.EnsurePlaying("Idle");
            }

            bool nowFull = nextSoul >= maxSoul;
            if (!wasFull && !nowFull && nextSoul > prevSoul)
            {
                PlayWhiteFlash();
            }

            if (nowFull && !wasFull)
            {
                SetOrbFullActive(true);
                PlayBurstAnim();
            }
            else if (!nowFull && wasFull)
            {
                SetOrbFullActive(false);
            }
        }

        private void HandleSoulLose(int nextSoul)
        {
            SetOrbFullActive(false);

            bool hideAfterLose = nextSoul <= 1;
            bool alreadyHidden = liquidAnimator != null && liquidAnimator.transform.localPosition.y <= LIQUID_HIDDEN_Y + 0.5f;
            if (hideAfterLose && alreadyHidden)
            {
                HideLiquid();
                return;
            }

            if (liquidAnimator != null)
            {
                liquidAnimator.SetRendererEnabled(true);
                liquidAnimator.Play("Shrink");
            }

            float targetY = hideAfterLose ? LIQUID_BOTTOM_Y : ComputeLiquidY(nextSoul);
            StopCoroutineIfActive(ref liquidMoveRoutine);
            if (CanRunCoroutines)
            {
                liquidMoveRoutine = StartCoroutine(TweenLiquidYRoutine(targetY, hideOnComplete: hideAfterLose));
            }
            else if (hideAfterLose)
            {
                HideLiquid();
            }
            else
            {
                ShowLiquidAtY(targetY);
            }
        }

        private void HandleGradualDrain(int nextSoul)
        {
            SetOrbFullActive(false);
            StopCoroutineIfActive(ref liquidMoveRoutine);

            if (nextSoul <= 1)
            {
                HideLiquid();
                return;
            }

            ShowLiquidAtY(ComputeLiquidY(nextSoul));
            liquidAnimator?.EnsurePlaying("Idle");
        }

        private void HandleGradualRefund(int nextSoul)
        {
            StopCoroutineIfActive(ref liquidMoveRoutine);

            if (nextSoul <= 0)
            {
                HideLiquid();
            }
            else
            {
                ShowLiquidAtY(ComputeLiquidY(nextSoul));
                liquidAnimator?.EnsurePlaying("Idle");
            }

            SetOrbFullActive(nextSoul >= maxSoul);
        }

        private void EvaluateCanHeal(int soul, bool triggerBurstFx, bool instant = false)
        {
            bool canHealNow = soul >= focusCost;
            isCanHeal = canHealNow;
            Color targetColor = canHealNow ? CAN_HEAL_LIQUID_COLOR : CANT_HEAL_LIQUID_COLOR;

            if (liquidAnimator != null)
            {
                StopCoroutineIfActive(ref liquidColorRoutine);
                if (instant || !CanRunCoroutines)
                {
                    liquidAnimator.SetColor(targetColor);
                }
                else
                {
                    liquidColorRoutine = StartCoroutine(EaseLiquidColorRoutine(targetColor));
                }
            }

            if (canHealNow && triggerBurstFx && canHealParticles != null)
            {
                canHealParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                canHealParticles.Play();
            }
        }

        private void EvaluateEyes(int soul, bool instant)
        {
            if (eyesAnimator == null) return;

            bool overNow = soul >= EYES_OVER_THRESHOLD;
            if (!instant && overNow == isEyesOver) return;
            isEyesOver = overNow;

            StopCoroutineIfActive(ref eyesRoutine);
            if (instant || !CanRunCoroutines)
            {
                eyesAnimator.SetRendererEnabled(true);
                eyesAnimator.SetColor(new Color(1f, 1f, 1f, overNow ? 1f : 0f));
                eyesAnimator.transform.localScale = new Vector3(1f, overNow ? 1f : EYES_UNDER_SCALE_Y, 1f);
                return;
            }

            eyesRoutine = StartCoroutine(EaseEyesRoutine(overNow));
        }

        private bool CanRunCoroutines => Application.isPlaying && gameObject.activeInHierarchy;

        private void PlayWhiteFlash()
        {
            if (whiteFlashRenderer == null) return;
            StopCoroutineIfActive(ref whiteFlashRoutine);
            if (CanRunCoroutines)
            {
                whiteFlashRoutine = StartCoroutine(WhiteFlashRoutine());
            }
        }

        private void PlayBurstAnim()
        {
            if (burstAnimator == null) return;
            burstAnimator.gameObject.SetActive(true);
            burstAnimator.Play("Soul Burst", () =>
            {
                burstAnimator.gameObject.SetActive(false);
            });
        }

        private void SetOrbFullActive(bool active)
        {
            isFullOrb = active;
            if (orbFullObject == null) return;

            if (active && !orbFullObject.activeSelf)
            {
                pulseLerpTime = 0f;
                pulseDirection = 1;
                if (pulseSpriteRenderer != null)
                {
                    Color c = pulseSpriteRenderer.color;
                    c.a = pulseLowAlpha;
                    pulseSpriteRenderer.color = c;
                }
            }

            orbFullObject.SetActive(active);
        }

        private void UpdateOrbPulse()
        {
            float duration = pulseDuration > 0.001f ? pulseDuration : 0.5f;
            float t = Mathf.Clamp01(pulseLerpTime / duration);
            float alpha = Mathf.Lerp(pulseLowAlpha, pulseHighAlpha, t);
            Color c = pulseSpriteRenderer.color;
            c.a = alpha;
            pulseSpriteRenderer.color = c;

            if (pulseDirection > 0)
            {
                pulseLerpTime += Time.deltaTime;
                if (pulseLerpTime > duration)
                {
                    pulseLerpTime = duration;
                    pulseDirection = -1;
                }
            }
            else
            {
                pulseLerpTime -= Time.deltaTime;
                if (pulseLerpTime < 0f)
                {
                    pulseLerpTime = 0f;
                    pulseDirection = 1;
                }
            }
        }

        private float ComputeLiquidY(int soul) => LIQUID_BOTTOM_Y + LIQUID_Y_PER_MP * soul;

        private void ShowLiquidAtY(float y)
        {
            if (liquidAnimator == null) return;
            liquidAnimator.SetRendererEnabled(true);
            Vector3 lp = liquidAnimator.transform.localPosition;
            lp.y = y;
            liquidAnimator.transform.localPosition = lp;
        }

        private void HideLiquid()
        {
            if (liquidAnimator == null) return;
            liquidAnimator.SetRendererEnabled(false);
            Vector3 lp = liquidAnimator.transform.localPosition;
            lp.y = LIQUID_HIDDEN_Y;
            liquidAnimator.transform.localPosition = lp;
        }

        private IEnumerator TweenLiquidYRoutine(float targetY, bool hideOnComplete)
        {
            if (liquidAnimator == null)
            {
                liquidMoveRoutine = null;
                yield break;
            }

            Vector3 startPos = liquidAnimator.transform.localPosition;
            float elapsed = 0f;
            while (elapsed < LIQUID_MOVE_DURATION)
            {
                if (liquidAnimator == null)
                {
                    liquidMoveRoutine = null;
                    yield break;
                }
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / LIQUID_MOVE_DURATION);
                float nextY = HudEaseUtility.LerpUnclamped(startPos.y, targetY, HudEaseType.EaseOutSine, t);
                Vector3 lp = liquidAnimator.transform.localPosition;
                lp.y = nextY;
                liquidAnimator.transform.localPosition = lp;
                yield return null;
            }

            if (hideOnComplete)
            {
                HideLiquid();
            }
            else
            {
                ShowLiquidAtY(targetY);
            }
            liquidMoveRoutine = null;
        }

        private IEnumerator EaseLiquidColorRoutine(Color targetColor)
        {
            if (liquidAnimator == null)
            {
                liquidColorRoutine = null;
                yield break;
            }

            Color fromColor = liquidAnimator.GetColor();
            float elapsed = 0f;
            while (elapsed < LIQUID_COLOR_FADE_DURATION)
            {
                if (liquidAnimator == null)
                {
                    liquidColorRoutine = null;
                    yield break;
                }
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / LIQUID_COLOR_FADE_DURATION);
                liquidAnimator.SetColor(HudEaseUtility.LerpColor(fromColor, targetColor, HudEaseType.Linear, t));
                yield return null;
            }

            liquidAnimator.SetColor(targetColor);
            liquidColorRoutine = null;
        }

        private IEnumerator WhiteFlashRoutine()
        {
            if (whiteFlashRenderer == null)
            {
                whiteFlashRoutine = null;
                yield break;
            }

            whiteFlashRenderer.enabled = true;
            float elapsed = 0f;
            while (elapsed < WHITE_FLASH_DURATION)
            {
                if (whiteFlashRenderer == null)
                {
                    whiteFlashRoutine = null;
                    yield break;
                }
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / WHITE_FLASH_DURATION);
                float a = HudEaseUtility.LerpUnclamped(WHITE_FLASH_START_ALPHA, 0f, HudEaseType.EaseOutSine, t);
                whiteFlashRenderer.color = new Color(1f, 1f, 1f, a);
                yield return null;
            }

            whiteFlashRenderer.color = new Color(1f, 1f, 1f, 0f);
            whiteFlashRenderer.enabled = false;
            whiteFlashRoutine = null;
        }

        private IEnumerator EaseEyesRoutine(bool over)
        {
            if (eyesAnimator == null)
            {
                eyesRoutine = null;
                yield break;
            }

            GetEyeTransitionParams(over, out Color endColor, out Vector3 endScale, out float alphaDuration, out float scaleDuration, out HudEaseType alphaEase);

            eyesAnimator.SetRendererEnabled(true);
            Color startColor = eyesAnimator.GetColor();
            Vector3 startScale = eyesAnimator.transform.localScale;
            float maxDuration = Mathf.Max(alphaDuration, scaleDuration);

            float elapsed = 0f;
            while (elapsed < maxDuration)
            {
                if (eyesAnimator == null)
                {
                    eyesRoutine = null;
                    yield break;
                }
                elapsed += Time.deltaTime;
                eyesAnimator.SetColor(HudEaseUtility.LerpColor(startColor, endColor, alphaEase, NormalizeDuration(elapsed, alphaDuration)));
                eyesAnimator.transform.localScale = HudEaseUtility.LerpUnclamped(startScale, endScale, HudEaseType.EaseOutSine, NormalizeDuration(elapsed, scaleDuration));
                yield return null;
            }

            eyesAnimator.SetColor(endColor);
            eyesAnimator.transform.localScale = endScale;
            eyesRoutine = null;
        }

        private static void GetEyeTransitionParams(
            bool over,
            out Color endColor,
            out Vector3 endScale,
            out float alphaDuration,
            out float scaleDuration,
            out HudEaseType alphaEase)
        {
            if (over)
            {
                endColor = new Color(1f, 1f, 1f, 1f);
                endScale = Vector3.one;
                alphaDuration = EYES_OVER_ALPHA_DURATION;
                scaleDuration = EYES_OVER_SCALE_DURATION;
                alphaEase = HudEaseType.Linear;
                return;
            }

            endColor = new Color(1f, 1f, 1f, 0f);
            endScale = new Vector3(1f, EYES_UNDER_SCALE_Y, 1f);
            alphaDuration = EYES_UNDER_ALPHA_DURATION;
            scaleDuration = EYES_UNDER_SCALE_DURATION;
            alphaEase = HudEaseType.EaseOutSine;
        }

        private static float NormalizeDuration(float elapsed, float duration)
        {
            return duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
        }

        private IEnumerator IntroFrameRoutine(float delaySeconds)
        {
            float elapsed = 0f;
            while (elapsed < delaySeconds)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            RevealAndPlayFrame();
            introFrameRoutine = null;
        }

        private void RevealAndPlayFrame()
        {
            isAwaitingIntroFrame = false;
            ApplyImmediateState(Mathf.Max(0, currentSoul));
            isInitialized = true;

            if (hudFrameAnimator != null)
            {
                hudFrameAnimator.SetRendererEnabled(true);
                hudFrameAnimator.Play("HUD Frame", OnIntroFrameClipCompleted);
            }
            else
            {
                OnIntroFrameClipCompleted();
            }
        }

        private void OnIntroFrameClipCompleted()
        {
            ShowStaticIdleFrame();
            Action callback = onIntroFrameCompleted;
            onIntroFrameCompleted = null;
            callback?.Invoke();
        }

        private void ResetVisualState(bool awaitIntroFrame, int resetSoul)
        {
            StopCoroutineIfActive(ref introFrameRoutine);
            onIntroFrameCompleted = null;
            StopAllTweens();
            isInitialized = false;
            isAwaitingIntroFrame = awaitIntroFrame;
            currentSoul = resetSoul;
            isCanHeal = false;
            isFullOrb = false;
            isEyesOver = false;
            HideAllIntroVisuals();
        }

        private void HideAllIntroVisuals()
        {
            if (hudFrameAnimator != null)
            {
                hudFrameAnimator.Stop();
                hudFrameAnimator.SetRendererEnabled(false);
            }

            HideLiquid();
            if (liquidAnimator != null) liquidAnimator.ShowFrame(0);

            SetOrbFullActive(false);
            StopTransientFx();

            if (eyesAnimator != null)
            {
                eyesAnimator.SetColor(new Color(1f, 1f, 1f, 0f));
                eyesAnimator.transform.localScale = new Vector3(1f, EYES_UNDER_SCALE_Y, 1f);
                eyesAnimator.SetRendererEnabled(false);
            }
        }

        private void StopTransientFx()
        {
            if (burstAnimator != null)
            {
                burstAnimator.Stop();
                burstAnimator.gameObject.SetActive(false);
            }

            if (whiteFlashRenderer != null)
            {
                whiteFlashRenderer.color = new Color(1f, 1f, 1f, 0f);
                whiteFlashRenderer.enabled = false;
            }

            if (canHealParticles != null)
            {
                canHealParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void StopAllTweens()
        {
            StopCoroutineIfActive(ref liquidMoveRoutine);
            StopCoroutineIfActive(ref liquidColorRoutine);
            StopCoroutineIfActive(ref whiteFlashRoutine);
            StopCoroutineIfActive(ref eyesRoutine);
        }

        private void StopCoroutineIfActive(ref Coroutine routine)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }
        }
    }
}
