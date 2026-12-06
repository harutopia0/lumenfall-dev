using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Coordinates Health Mask 1..N transitions (Appear, Break, Refill, Max Up) and Hollow Knight's Low Health FX
    /// (Vignette scale/pulse 7s, ambient particles rate 18, and Mask 1 shake) via EventBus.
    /// </summary>
    public class HealthHudController : MonoBehaviour
    {
        private const float FirstMaskX = -10.32f;
        private const float MaskSpacingX = 0.94f;
        private const float MaskPosY = 7.7f;
        private const float MaskPosZ = -2f;
        private const float MaskScale = 0.71349716f;
        private const float AppearStagger = 0.2f;
        private const float MultiHealStagger = 0.2f;

        private const float VignetteInitialScale = 5.9f;
        private const float VignetteUpScale = 4.0f;
        private const float VignettePulseScale = 5.5f;
        private const float VignetteDownScale = 6.0f;
        private const float VignetteFadeDuration = 0.5f;
        private const float VignetteScaleDuration = 1.0f;
        private const float VignettePulseTotalDuration = 7.0f;
        private const float LowHealthParticlesRate = 18f;
        private const float Mask1ShakeAmplitude = 0.075f;
        private const float Mask1ShakeCycleSeconds = 1.0f;

        [Header("Health Masks")]
        [SerializeField] private HealthMaskController maskPrefab;
        [SerializeField] private List<HealthMaskController> masks = new List<HealthMaskController>();

        [Header("Low Health FX")]
        [SerializeField] private SpriteRenderer lowHealthVignetteRenderer;
        [SerializeField] private ParticleSystem lowHealthParticles;

        private int currentHealth = 5;
        private int maxHealth = 5;
        private bool hasInitialized;
        private bool isPlayingIntro;
        private bool isLowHealthActive;
        private float lowHealthShakeTimer;

        private Coroutine vignetteRoutine;

        private void Awake()
        {
            InitializeLowHealthVisualsOff();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerHealthChangedEvent>(OnHealthChanged);
            EventBus.Subscribe<PlayerDeathEvent>(OnPlayerDeath);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerHealthChangedEvent>(OnHealthChanged);
            EventBus.Unsubscribe<PlayerDeathEvent>(OnPlayerDeath);
            StopLowHealthEffects(immediate: true);
        }

        private void Update()
        {
            if (isLowHealthActive && masks.Count > 0 && masks[0] != null)
            {
                lowHealthShakeTimer += Time.deltaTime;
                // Mirrors iTween.ShakePosition(amount=(0.075,0.075,0), time=1.0, loopType=loop)
                float decay = 1f - Mathf.Repeat(lowHealthShakeTimer / Mask1ShakeCycleSeconds, 1f);
                float range = Mask1ShakeAmplitude * decay;
                Vector2 jitter = new Vector2(
                    Random.Range(-range, range),
                    Random.Range(-range, range));
                masks[0].SetShakeOffset(jitter);
            }
        }

        /// <summary>
        /// Triggers the staggered Hollow Knight Health Appear sequence for the first gameplay entry.
        /// </summary>
        public void PlayIntroAppear()
        {
            EnsureMaskCapacity(maxHealth);
            isPlayingIntro = true;
            hasInitialized = true;

            for (int i = 0; i < masks.Count; i++)
            {
                if (i >= maxHealth)
                {
                    masks[i].SetImmediate(false, false);
                    continue;
                }

                int maskNumber = i + 1;
                masks[i].PlayAppear(i * AppearStagger, () => maskNumber <= currentHealth);
            }

            if (CanRunCoroutines)
            {
                StartCoroutine(FinishIntroFlagAfterDelay(maxHealth * AppearStagger + 0.3f));
            }
            else
            {
                isPlayingIntro = false;
            }

            EvaluateLowHealthState(currentHealth == 1);
        }

        /// <summary>
        /// Resets initialization flag so the next scene entry can play intro appear cleanly.
        /// </summary>
        public void ResetInitialization()
        {
            hasInitialized = false;
            isPlayingIntro = false;
        }

        private void OnHealthChanged(PlayerHealthChangedEvent evt)
        {
            int nextMax = Mathf.Max(1, evt.MaxHealth);
            int nextHp = Mathf.Clamp(evt.CurrentHealth, 0, nextMax);

            if (!hasInitialized)
            {
                currentHealth = nextHp;
                maxHealth = nextMax;
                EnsureMaskCapacity(maxHealth);
                ApplyImmediateAllMasks();
                hasInitialized = true;
                EvaluateLowHealthState(currentHealth == 1);
                return;
            }

            int prevHp = currentHealth;
            int prevMax = maxHealth;
            currentHealth = nextHp;
            maxHealth = nextMax;

            EnsureMaskCapacity(maxHealth);

            if (isPlayingIntro)
            {
                EvaluateLowHealthState(currentHealth == 1);
                return;
            }

            if (maxHealth > prevMax)
            {
                for (int i = prevMax; i < maxHealth; i++)
                {
                    masks[i].PlayMaxUp(i + 1 <= currentHealth);
                }
            }

            for (int i = 0; i < Mathf.Min(prevMax, maxHealth); i++)
            {
                int maskNum = i + 1;
                bool wasFilled = maskNum <= prevHp;
                bool isFilledNow = maskNum <= currentHealth;

                if (wasFilled == isFilledNow) continue;

                if (!isFilledNow)
                {
                    masks[i].PlayBreak();
                }
                else
                {
                    int deltaHealed = currentHealth - prevHp;
                    float delay = deltaHealed > 1 ? Mathf.Max(0, maskNum - prevHp - 1) * MultiHealStagger : 0f;
                    masks[i].PlayRefill(delay);
                }
            }

            EvaluateLowHealthState(currentHealth == 1);
        }

        private void OnPlayerDeath(PlayerDeathEvent _)
        {
            StopLowHealthEffects(immediate: false);
        }

        private void EnsureMaskCapacity(int targetMax)
        {
            while (masks.Count < targetMax && maskPrefab != null)
            {
                int idx = masks.Count;
                HealthMaskController inst = Instantiate(maskPrefab, transform);
                inst.name = "Health " + (idx + 1);
                inst.transform.localScale = new Vector3(MaskScale, MaskScale, MaskScale);
                inst.BaseLocalPosition = new Vector3(FirstMaskX + idx * MaskSpacingX, MaskPosY, MaskPosZ);
                inst.SetImmediate(false, false);
                masks.Add(inst);
            }

            for (int i = 0; i < masks.Count; i++)
            {
                if (masks[i] != null)
                {
                    masks[i].BaseLocalPosition = new Vector3(FirstMaskX + i * MaskSpacingX, MaskPosY, MaskPosZ);
                }
            }
        }

        private void ApplyImmediateAllMasks()
        {
            for (int i = 0; i < masks.Count; i++)
            {
                bool activeSlot = i < maxHealth;
                masks[i].SetImmediate(activeSlot, activeSlot && (i + 1) <= currentHealth);
            }
        }

        private void EvaluateLowHealthState(bool shouldBeLow)
        {
            if (shouldBeLow == isLowHealthActive) return;

            if (shouldBeLow)
            {
                StartLowHealthEffects();
            }
            else
            {
                StopLowHealthEffects(immediate: false);
            }
        }

        private void StartLowHealthEffects()
        {
            isLowHealthActive = true;
            lowHealthShakeTimer = 0f;

            if (lowHealthParticles != null)
            {
                ParticleSystem.EmissionModule em = lowHealthParticles.emission;
                em.enabled = true;
                em.rateOverTime = LowHealthParticlesRate;
                if (!lowHealthParticles.isPlaying) lowHealthParticles.Play();
            }

            StopCoroutineIfActive(ref vignetteRoutine);
            if (lowHealthVignetteRenderer != null)
            {
                if (CanRunCoroutines)
                {
                    vignetteRoutine = StartCoroutine(VignetteLowHealthRoutine());
                }
                else
                {
                    lowHealthVignetteRenderer.enabled = true;
                    lowHealthVignetteRenderer.transform.localScale = Vector3.one * VignetteUpScale;
                    lowHealthVignetteRenderer.color = Color.white;
                }
            }
        }

        private void StopLowHealthEffects(bool immediate)
        {
            isLowHealthActive = false;
            lowHealthShakeTimer = 0f;

            if (masks.Count > 0 && masks[0] != null)
            {
                masks[0].RestoreBasePosition();
            }

            if (lowHealthParticles != null)
            {
                ParticleSystem.EmissionModule em = lowHealthParticles.emission;
                em.rateOverTime = 0f;
                em.enabled = false;
                if (immediate)
                {
                    lowHealthParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            StopCoroutineIfActive(ref vignetteRoutine);
            if (lowHealthVignetteRenderer != null)
            {
                if (immediate || !CanRunCoroutines)
                {
                    lowHealthVignetteRenderer.transform.localScale = Vector3.one * VignetteDownScale;
                    lowHealthVignetteRenderer.color = new Color(1f, 1f, 1f, 0f);
                    lowHealthVignetteRenderer.enabled = false;
                }
                else
                {
                    vignetteRoutine = StartCoroutine(VignetteDownRoutine());
                }
            }
        }

        private bool CanRunCoroutines => Application.isPlaying && gameObject.activeInHierarchy;

        private IEnumerator VignetteLowHealthRoutine()
        {
            lowHealthVignetteRenderer.enabled = true;
            lowHealthVignetteRenderer.transform.localScale = Vector3.one * VignetteInitialScale;
            float startAlpha = lowHealthVignetteRenderer.color.a;

            // UP: scale 5.9 -> 4.0 in 1.0s (Spring) & fade alpha -> 1.0 in 0.5s (Linear)
            float elapsed = 0f;
            while (elapsed < VignetteScaleDuration)
            {
                elapsed += Time.deltaTime;
                float ts = Mathf.Clamp01(elapsed / VignetteScaleDuration);
                float ta = Mathf.Clamp01(elapsed / VignetteFadeDuration);
                float s = HudEaseUtility.LerpUnclamped(VignetteInitialScale, VignetteUpScale, HudEaseType.Spring, ts);
                lowHealthVignetteRenderer.transform.localScale = new Vector3(s, s, s);
                lowHealthVignetteRenderer.color = new Color(1f, 1f, 1f, Mathf.Lerp(startAlpha, 1f, ta));
                yield return null;
            }

            lowHealthVignetteRenderer.transform.localScale = Vector3.one * VignetteUpScale;
            lowHealthVignetteRenderer.color = Color.white;

            // PULSING: ping-pong 4.0 <-> 5.5 every 1.0s (EaseInOutSine) for 7.0s total
            float pulseTimer = 0f;
            while (pulseTimer < VignettePulseTotalDuration)
            {
                pulseTimer += Time.deltaTime;
                float cycle = Mathf.PingPong(pulseTimer, VignetteScaleDuration) / VignetteScaleDuration;
                float s = HudEaseUtility.LerpUnclamped(VignetteUpScale, VignettePulseScale, HudEaseType.EaseInOutSine, cycle);
                lowHealthVignetteRenderer.transform.localScale = new Vector3(s, s, s);
                yield return null;
            }

            yield return StartCoroutine(VignetteDownRoutine());
        }

        private IEnumerator VignetteDownRoutine()
        {
            if (lowHealthVignetteRenderer == null || !lowHealthVignetteRenderer.enabled)
            {
                vignetteRoutine = null;
                yield break;
            }

            float startScale = lowHealthVignetteRenderer.transform.localScale.x;
            float startAlpha = lowHealthVignetteRenderer.color.a;
            float elapsed = 0f;

            while (elapsed < VignetteScaleDuration)
            {
                elapsed += Time.deltaTime;
                float ts = Mathf.Clamp01(elapsed / VignetteScaleDuration);
                float ta = Mathf.Clamp01(elapsed / VignetteFadeDuration);
                float s = HudEaseUtility.LerpUnclamped(startScale, VignetteDownScale, HudEaseType.EaseInSine, ts);
                lowHealthVignetteRenderer.transform.localScale = new Vector3(s, s, s);
                lowHealthVignetteRenderer.color = new Color(1f, 1f, 1f, Mathf.Lerp(startAlpha, 0f, ta));
                yield return null;
            }

            lowHealthVignetteRenderer.transform.localScale = Vector3.one * VignetteDownScale;
            lowHealthVignetteRenderer.color = new Color(1f, 1f, 1f, 0f);
            lowHealthVignetteRenderer.enabled = false;
            vignetteRoutine = null;
        }

        private IEnumerator FinishIntroFlagAfterDelay(float duration)
        {
            yield return new WaitForSeconds(duration);
            isPlayingIntro = false;
        }

        private void InitializeLowHealthVisualsOff()
        {
            if (lowHealthVignetteRenderer != null)
            {
                lowHealthVignetteRenderer.transform.localScale = Vector3.one * VignetteInitialScale;
                lowHealthVignetteRenderer.color = new Color(1f, 1f, 1f, 0f);
                lowHealthVignetteRenderer.enabled = false;
            }

            if (lowHealthParticles != null)
            {
                ParticleSystem.EmissionModule em = lowHealthParticles.emission;
                em.enabled = false;
                em.rateOverTime = 0f;
            }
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
