using System.Collections;
using UnityEngine;
using Lumenfall.Core;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Coordinates Hollow Knight's Soul Orb HUD hierarchy: HUD_frame animations, Liquid world-masked fluid level/tint,
    /// White Flash, Eyes (threshold >= 50), Orb Full cosmic glow + pulse, Burst Anim, and Can Heal Particles (threshold >= 33).
    /// </summary>
    public class SoulOrbController : MonoBehaviour
    {
        private const float LiquidBottomY = -0.59f;
        private const float LiquidYPerMp = 0.0171f;
        private const float LiquidHiddenY = -10f;
        private const float LiquidMoveDuration = 0.5f;
        private const float LiquidColorFadeDuration = 0.2f;
        private const float WhiteFlashStartAlpha = 180f / 255f;
        private const float WhiteFlashDuration = 0.15f;
        private const int EyesOverThreshold = 50;
        private const float EyesOverAlphaDuration = 0.8f;
        private const float EyesOverScaleDuration = 0.5f;
        private const float EyesUnderAlphaDuration = 0.2f;
        private const float EyesUnderScaleDuration = 0.2f;
        private const float EyesUnderScaleY = 0.4f;

        private static readonly Color CanHealLiquidColor = Color.white;
        private static readonly Color CantHealLiquidColor = new Color(0.431f, 0.431f, 0.431f, 1f);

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
        private bool isCanHeal;
        private bool isFullOrb;
        private bool isEyesOver;

        private float pulseLerpTime;
        private int pulseDirection = 1;

        private Coroutine liquidMoveRoutine;
        private Coroutine liquidColorRoutine;
        private Coroutine whiteFlashRoutine;
        private Coroutine eyesRoutine;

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
            EventBus.Subscribe<PlayerSoulChangedEvent>(OnSoulChanged);
            if (liquidWorldMask != null)
            {
                liquidWorldMask.UpdateMaskUniforms();
            }
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerSoulChangedEvent>(OnSoulChanged);
            StopAllTweens();
        }

        private void Update()
        {
            if (isFullOrb && pulseSpriteRenderer != null && orbFullObject != null && orbFullObject.activeInHierarchy)
            {
                UpdateOrbPulse();
            }
        }

        /// <summary>
        /// Plays the Hollow Knight HUD Frame appear animation (6 frames at 15 fps) then transitions to idle frame.
        /// </summary>
        public void PlayIntroFrame()
        {
            if (hudFrameAnimator == null) return;

            hudFrameAnimator.SetRendererEnabled(true);
            hudFrameAnimator.Play("HUD Frame", () =>
            {
                ShowStaticIdleFrame();
            });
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
            isInitialized = false;
        }

        private void OnSoulChanged(PlayerSoulChangedEvent evt)
        {
            maxSoul = evt.MaxSoul > 0 ? evt.MaxSoul : 99;
            focusCost = evt.SoulCost > 0 ? evt.SoulCost : 33;
            int nextSoul = Mathf.Clamp(evt.CurrentSoul, 0, maxSoul);

            if (!isInitialized)
            {
                ApplyImmediateState(nextSoul);
                isInitialized = true;
                return;
            }

            int prevSoul = currentSoul;
            currentSoul = nextSoul;
            bool wasFull = isFullOrb;
            bool wasCanHeal = isCanHeal;

            if (evt.IsGradual && !evt.IsIncrease)
            {
                HandleGradualDrain(nextSoul);
            }
            else if (evt.IsIncrease && evt.IsGradual)
            {
                HandleGradualRefund(nextSoul);
            }
            else if (evt.IsIncrease)
            {
                HandleSoulGain(prevSoul, nextSoul, wasFull);
            }
            else
            {
                HandleSoulLose(nextSoul);
            }

            EvaluateCanHeal(nextSoul, triggerBurstFx: !wasCanHeal && evt.IsIncrease && !evt.IsGradual);
            EvaluateEyes(nextSoul, instant: false);
        }

        private void ApplyImmediateState(int soul)
        {
            currentSoul = soul;
            StopAllTweens();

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

            if (liquidAnimator != null)
            {
                liquidAnimator.SetRendererEnabled(true);
                liquidAnimator.Play("Shrink");
            }

            bool hideAfterLose = nextSoul <= 1;
            float targetY = hideAfterLose ? LiquidBottomY : ComputeLiquidY(nextSoul);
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
            Color targetColor = canHealNow ? CanHealLiquidColor : CantHealLiquidColor;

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

            bool overNow = soul >= EyesOverThreshold;
            if (!instant && overNow == isEyesOver) return;
            isEyesOver = overNow;

            StopCoroutineIfActive(ref eyesRoutine);
            if (instant || !CanRunCoroutines)
            {
                eyesAnimator.SetRendererEnabled(true);
                eyesAnimator.SetColor(new Color(1f, 1f, 1f, overNow ? 1f : 0f));
                eyesAnimator.transform.localScale = new Vector3(1f, overNow ? 1f : EyesUnderScaleY, 1f);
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

        private float ComputeLiquidY(int soul) => LiquidBottomY + LiquidYPerMp * soul;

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
            lp.y = LiquidHiddenY;
            liquidAnimator.transform.localPosition = lp;
        }

        private IEnumerator TweenLiquidYRoutine(float targetY, bool hideOnComplete)
        {
            Vector3 startPos = liquidAnimator.transform.localPosition;
            float elapsed = 0f;
            while (elapsed < LiquidMoveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / LiquidMoveDuration);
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
            Color fromColor = liquidAnimator.GetColor();
            float elapsed = 0f;
            while (elapsed < LiquidColorFadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / LiquidColorFadeDuration);
                liquidAnimator.SetColor(HudEaseUtility.LerpColor(fromColor, targetColor, HudEaseType.Linear, t));
                yield return null;
            }

            liquidAnimator.SetColor(targetColor);
            liquidColorRoutine = null;
        }

        private IEnumerator WhiteFlashRoutine()
        {
            whiteFlashRenderer.enabled = true;
            float elapsed = 0f;
            while (elapsed < WhiteFlashDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / WhiteFlashDuration);
                float a = HudEaseUtility.LerpUnclamped(WhiteFlashStartAlpha, 0f, HudEaseType.EaseOutSine, t);
                whiteFlashRenderer.color = new Color(1f, 1f, 1f, a);
                yield return null;
            }

            whiteFlashRenderer.color = new Color(1f, 1f, 1f, 0f);
            whiteFlashRenderer.enabled = false;
            whiteFlashRoutine = null;
        }

        private IEnumerator EaseEyesRoutine(bool over)
        {
            eyesAnimator.SetRendererEnabled(true);
            Color startColor = eyesAnimator.GetColor();
            Color endColor = new Color(1f, 1f, 1f, over ? 1f : 0f);
            Vector3 startScale = eyesAnimator.transform.localScale;
            Vector3 endScale = new Vector3(1f, over ? 1f : EyesUnderScaleY, 1f);

            float alphaDuration = over ? EyesOverAlphaDuration : EyesUnderAlphaDuration;
            float scaleDuration = over ? EyesOverScaleDuration : EyesUnderScaleDuration;
            HudEaseType alphaEase = over ? HudEaseType.Linear : HudEaseType.EaseOutSine;
            float maxDuration = Mathf.Max(alphaDuration, scaleDuration);

            float elapsed = 0f;
            while (elapsed < maxDuration)
            {
                elapsed += Time.deltaTime;
                float ta = alphaDuration > 0f ? Mathf.Clamp01(elapsed / alphaDuration) : 1f;
                float ts = scaleDuration > 0f ? Mathf.Clamp01(elapsed / scaleDuration) : 1f;
                eyesAnimator.SetColor(HudEaseUtility.LerpColor(startColor, endColor, alphaEase, ta));
                eyesAnimator.transform.localScale = HudEaseUtility.LerpUnclamped(startScale, endScale, HudEaseType.EaseOutSine, ts);
                yield return null;
            }

            eyesAnimator.SetColor(endColor);
            eyesAnimator.transform.localScale = endScale;
            eyesRoutine = null;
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
