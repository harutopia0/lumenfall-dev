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
        private const int DEFAULT_HEALTH_MASKS = 5;
        private const float FIRST_MASK_X = -10.32f;
        private const float MASK_SPACING_X = 0.94f;
        private const float MASK_POS_Y = 7.7f;
        private const float MASK_POS_Z = -2f;
        private const float MASK_SCALE = 0.71349716f;
        private const float APPEAR_BASE_DELAY = 2.5f;
        private const float APPEAR_STAGGER = 0.2f;
        private const float MULTI_HEAL_STAGGER = 0.2f;

        private const float VIGNETTE_INITIAL_SCALE = 5.9f;
        private const float VIGNETTE_UP_SCALE = 4.0f;
        private const float VIGNETTE_PULSE_SCALE = 5.5f;
        private const float VIGNETTE_DOWN_SCALE = 6.0f;
        private const float VIGNETTE_FADE_DURATION = 0.5f;
        private const float VIGNETTE_SCALE_DURATION = 1.0f;
        private const float VIGNETTE_PULSE_TOTAL_DURATION = 7.0f;
        private const float LOW_HEALTH_PARTICLES_RATE = 18f;
        private const float MASK1_SHAKE_AMPLITUDE = 0.075f;
        private const float MASK1_SHAKE_CYCLE_SECONDS = 1.0f;

        [Header("Health Masks")]
        [SerializeField] private HealthMaskController maskPrefab;
        [SerializeField] private List<HealthMaskController> masks = new List<HealthMaskController>();

        [Header("Low Health FX")]
        [SerializeField] private SpriteRenderer lowHealthVignetteRenderer;
        [SerializeField] private ParticleSystem lowHealthParticles;

        private int currentHealth = DEFAULT_HEALTH_MASKS;
        private int maxHealth = DEFAULT_HEALTH_MASKS;
        private bool hasInitialized;
        private bool isAwaitingIntro;
        private bool isPlayingIntro;
        private bool isLowHealthActive;
        private float lowHealthShakeTimer;
        private float introBaseDelay = APPEAR_BASE_DELAY;
        private float introElapsedTime;

        private Coroutine vignetteRoutine;
        private Coroutine finishIntroRoutine;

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
            StopCoroutineIfActive(ref finishIntroRoutine);
            if (isAwaitingIntro || isPlayingIntro)
            {
                hasInitialized = false;
            }
            isAwaitingIntro = false;
            isPlayingIntro = false;
            StopLowHealthEffects(immediate: true);
        }

        private void Update()
        {
            if (isPlayingIntro)
            {
                introElapsedTime += Time.deltaTime;
            }

            if (isLowHealthActive && masks.Count > 0 && masks[0] != null)
            {
                lowHealthShakeTimer += Time.deltaTime;
                // Mirrors iTween.ShakePosition(amount=(0.075,0.075,0), time=1.0, loopType=loop)
                float decay = 1f - Mathf.Repeat(lowHealthShakeTimer / MASK1_SHAKE_CYCLE_SECONDS, 1f);
                float range = MASK1_SHAKE_AMPLITUDE * decay;
                Vector2 jitter = new Vector2(
                    Random.Range(-range, range),
                    Random.Range(-range, range));
                masks[0].SetShakeOffset(jitter);
            }
        }

        /// <summary>
        /// Prepares mask slots for an upcoming intro appear sequence and hides all mask renderers before refresh.
        /// </summary>
        public void PrepareForIntro()
        {
            ResetIntroState(initialized: true, awaitingIntro: true, playingIntro: false);
        }

        /// <summary>
        /// Marks masks for an immediate silent resync on the next <see cref="PlayerHealthChangedEvent"/> when re-showing HUD.
        /// </summary>
        public void PrepareForSteadyResync()
        {
            StopCoroutineIfActive(ref finishIntroRoutine);
            StopLowHealthEffects(immediate: true);
            isAwaitingIntro = false;
            isPlayingIntro = false;
            ApplyImmediateAllMasks();
            EvaluateLowHealthState(currentHealth == 1);
            hasInitialized = false;
        }

        /// <summary>
        /// Triggers the staggered Hollow Knight Health Appear sequence (<paramref name="baseDelay"/> + maskNumber * 0.2s).
        /// </summary>
        /// <param name="baseDelay">Base pause in scaled seconds matching health_display's Appear Pause baseline.</param>
        public void PlayIntroAppear(float baseDelay = APPEAR_BASE_DELAY)
        {
            StopCoroutineIfActive(ref finishIntroRoutine);
            StopLowHealthEffects(immediate: true);
            EnsureMaskCapacity(maxHealth);
            introBaseDelay = baseDelay;
            introElapsedTime = 0f;
            isAwaitingIntro = false;
            isPlayingIntro = true;
            hasInitialized = true;

            ScheduleIntroMasks();

            if (CanRunCoroutines)
            {
                finishIntroRoutine = StartCoroutine(WaitForIntroCompletionRoutine());
            }
            else
            {
                isPlayingIntro = false;
                SyncCompletedMasksToCurrentHealth();
                EvaluateLowHealthState(currentHealth == 1);
                EventBus.Publish(new HudIntroFinishedEvent());
            }
        }

        /// <summary>
        /// Resets initialization state and stops active intro/FX coroutines cleanly.
        /// </summary>
        public void ResetInitialization()
        {
            ResetIntroState(initialized: false, awaitingIntro: false, playingIntro: false);
        }

        private void ResetIntroState(bool initialized, bool awaitingIntro, bool playingIntro)
        {
            StopCoroutineIfActive(ref finishIntroRoutine);
            StopLowHealthEffects(immediate: true);
            hasInitialized = initialized;
            isAwaitingIntro = awaitingIntro;
            isPlayingIntro = playingIntro;
            introBaseDelay = APPEAR_BASE_DELAY;
            introElapsedTime = 0f;
            if (!initialized)
            {
                currentHealth = DEFAULT_HEALTH_MASKS;
                maxHealth = DEFAULT_HEALTH_MASKS;
            }
            HideAllMasksImmediate();
        }

        private void ScheduleIntroMasks()
        {
            for (int i = 0; i < masks.Count; i++)
            {
                if (masks[i] == null) continue;
                if (i >= maxHealth)
                {
                    masks[i].SetImmediate(false, false);
                    continue;
                }

                int maskNumber = i + 1;
                float delay = introBaseDelay + maskNumber * APPEAR_STAGGER;
                masks[i].PlayAppear(delay, () => maskNumber <= currentHealth);
            }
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

            if (isAwaitingIntro)
            {
                return;
            }

            if (isPlayingIntro)
            {
                HandleMidIntroHealthChange(prevHp, prevMax);
                return;
            }

            ApplySteadyHealthTransitions(prevHp, prevMax);
            EvaluateLowHealthState(currentHealth == 1);
        }

        private void HandleMidIntroHealthChange(int prevHp, int prevMax)
        {
            SyncMidIntroMaxHealthSlots(prevMax);
            SyncMidIntroSharedMasks(prevHp, prevMax);

            if (masks.Count > 0 && masks[0] != null && !masks[0].IsPlayingAppear)
            {
                EvaluateLowHealthState(currentHealth == 1);
            }
        }

        private void SyncMidIntroMaxHealthSlots(int prevMax)
        {
            if (maxHealth > prevMax)
            {
                int limit = Mathf.Min(maxHealth, masks.Count);
                for (int i = prevMax; i < limit; i++)
                {
                    if (masks[i] == null) continue;
                    int maskNumber = i + 1;
                    float remainingDelay = Mathf.Max(0f, introBaseDelay + maskNumber * APPEAR_STAGGER - introElapsedTime);
                    masks[i].PlayAppear(remainingDelay, () => maskNumber <= currentHealth);
                }
                return;
            }

            if (maxHealth < prevMax)
            {
                int limit = Mathf.Min(prevMax, masks.Count);
                for (int i = maxHealth; i < limit; i++)
                {
                    if (masks[i] != null) masks[i].SetImmediate(false, false);
                }
            }
        }

        private void SyncMidIntroSharedMasks(int prevHp, int prevMax)
        {
            int sharedCount = Mathf.Min(Mathf.Min(prevMax, maxHealth), masks.Count);
            for (int i = 0; i < sharedCount; i++)
            {
                if (masks[i] == null || masks[i].IsPlayingAppear) continue;
                int maskNum = i + 1;
                bool isFilledNow = maskNum <= currentHealth;
                if (maskNum <= prevHp == isFilledNow) continue;

                if (isFilledNow) masks[i].PlayRefill(0f);
                else masks[i].PlayBreak();
            }
        }

        private void ApplySteadyHealthTransitions(int prevHp, int prevMax)
        {
            ApplyMaxHealthSlotChanges(prevMax);
            ApplySharedMaskTransitions(prevHp, prevMax);
        }

        private void ApplyMaxHealthSlotChanges(int prevMax)
        {
            int maxSlotCount = Mathf.Min(maxHealth, masks.Count);
            for (int i = prevMax; i < maxSlotCount; i++)
            {
                if (masks[i] != null) masks[i].PlayMaxUp(i + 1 <= currentHealth);
            }

            for (int i = maxHealth; i < masks.Count; i++)
            {
                if (masks[i] != null) masks[i].SetImmediate(false, false);
            }
        }

        private void ApplySharedMaskTransitions(int prevHp, int prevMax)
        {
            int sharedCount = Mathf.Min(Mathf.Min(prevMax, maxHealth), masks.Count);
            for (int i = 0; i < sharedCount; i++)
            {
                if (masks[i] == null) continue;
                int maskNum = i + 1;
                bool isFilledNow = maskNum <= currentHealth;
                if (maskNum <= prevHp == isFilledNow) continue;

                if (!isFilledNow)
                {
                    masks[i].PlayBreak();
                }
                else
                {
                    int deltaHealed = currentHealth - prevHp;
                    float delay = deltaHealed > 1 ? Mathf.Max(0, maskNum - prevHp - 1) * MULTI_HEAL_STAGGER : 0f;
                    masks[i].PlayRefill(delay);
                }
            }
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
                inst.transform.localScale = new Vector3(MASK_SCALE, MASK_SCALE, MASK_SCALE);
                inst.BaseLocalPosition = new Vector3(FIRST_MASK_X + idx * MASK_SPACING_X, MASK_POS_Y, MASK_POS_Z);
                inst.SetImmediate(false, false);
                masks.Add(inst);
            }

            for (int i = 0; i < masks.Count; i++)
            {
                if (masks[i] != null)
                {
                    masks[i].BaseLocalPosition = new Vector3(FIRST_MASK_X + i * MASK_SPACING_X, MASK_POS_Y, MASK_POS_Z);
                }
            }
        }

        private void ApplyImmediateAllMasks()
        {
            for (int i = 0; i < masks.Count; i++)
            {
                if (masks[i] == null) continue;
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
                em.rateOverTime = LOW_HEALTH_PARTICLES_RATE;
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
                    lowHealthVignetteRenderer.transform.localScale = Vector3.one * VIGNETTE_UP_SCALE;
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
                    lowHealthVignetteRenderer.transform.localScale = Vector3.one * VIGNETTE_DOWN_SCALE;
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
            lowHealthVignetteRenderer.transform.localScale = Vector3.one * VIGNETTE_INITIAL_SCALE;

            yield return VignetteUpRoutine();
            if (lowHealthVignetteRenderer == null)
            {
                vignetteRoutine = null;
                yield break;
            }

            yield return VignettePulseRoutine();
            if (lowHealthVignetteRenderer == null)
            {
                vignetteRoutine = null;
                yield break;
            }

            yield return VignetteDownRoutine();
        }

        private IEnumerator VignetteUpRoutine()
        {
            // UP: scale 5.9 -> 4.0 in 1.0s (Spring) & fade alpha -> 1.0 in 0.5s (Linear)
            float startAlpha = lowHealthVignetteRenderer.color.a;
            float elapsed = 0f;
            while (elapsed < VIGNETTE_SCALE_DURATION)
            {
                if (lowHealthVignetteRenderer == null) yield break;

                elapsed += Time.deltaTime;
                float ts = Mathf.Clamp01(elapsed / VIGNETTE_SCALE_DURATION);
                float ta = Mathf.Clamp01(elapsed / VIGNETTE_FADE_DURATION);
                float s = HudEaseUtility.LerpUnclamped(VIGNETTE_INITIAL_SCALE, VIGNETTE_UP_SCALE, HudEaseType.Spring, ts);
                lowHealthVignetteRenderer.transform.localScale = new Vector3(s, s, s);
                lowHealthVignetteRenderer.color = new Color(1f, 1f, 1f, Mathf.Lerp(startAlpha, 1f, ta));
                yield return null;
            }

            if (lowHealthVignetteRenderer == null) yield break;

            lowHealthVignetteRenderer.transform.localScale = Vector3.one * VIGNETTE_UP_SCALE;
            lowHealthVignetteRenderer.color = Color.white;
        }

        private IEnumerator VignettePulseRoutine()
        {
            // PULSING: ping-pong 4.0 <-> 5.5 every 1.0s (EaseInOutSine) for 7.0s total
            float pulseTimer = 0f;
            while (pulseTimer < VIGNETTE_PULSE_TOTAL_DURATION)
            {
                if (lowHealthVignetteRenderer == null) yield break;

                pulseTimer += Time.deltaTime;
                float cycle = Mathf.PingPong(pulseTimer, VIGNETTE_SCALE_DURATION) / VIGNETTE_SCALE_DURATION;
                float s = HudEaseUtility.LerpUnclamped(VIGNETTE_UP_SCALE, VIGNETTE_PULSE_SCALE, HudEaseType.EaseInOutSine, cycle);
                lowHealthVignetteRenderer.transform.localScale = new Vector3(s, s, s);
                yield return null;
            }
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

            while (elapsed < VIGNETTE_SCALE_DURATION)
            {
                if (lowHealthVignetteRenderer == null)
                {
                    vignetteRoutine = null;
                    yield break;
                }
                elapsed += Time.deltaTime;
                float ts = Mathf.Clamp01(elapsed / VIGNETTE_SCALE_DURATION);
                float ta = Mathf.Clamp01(elapsed / VIGNETTE_FADE_DURATION);
                float s = HudEaseUtility.LerpUnclamped(startScale, VIGNETTE_DOWN_SCALE, HudEaseType.EaseInSine, ts);
                lowHealthVignetteRenderer.transform.localScale = new Vector3(s, s, s);
                lowHealthVignetteRenderer.color = new Color(1f, 1f, 1f, Mathf.Lerp(startAlpha, 0f, ta));
                yield return null;
            }

            if (lowHealthVignetteRenderer == null)
            {
                vignetteRoutine = null;
                yield break;
            }

            lowHealthVignetteRenderer.transform.localScale = Vector3.one * VIGNETTE_DOWN_SCALE;
            lowHealthVignetteRenderer.color = new Color(1f, 1f, 1f, 0f);
            lowHealthVignetteRenderer.enabled = false;
            vignetteRoutine = null;
        }

        private IEnumerator WaitForIntroCompletionRoutine()
        {
            while (AreAnyActiveMasksPlayingAppear())
            {
                yield return null;
            }

            isPlayingIntro = false;
            finishIntroRoutine = null;
            SyncCompletedMasksToCurrentHealth();
            EvaluateLowHealthState(currentHealth == 1);
            EventBus.Publish(new HudIntroFinishedEvent());
        }

        private bool AreAnyActiveMasksPlayingAppear()
        {
            int limit = Mathf.Min(maxHealth, masks.Count);
            for (int i = 0; i < limit; i++)
            {
                if (masks[i] != null && masks[i].IsPlayingAppear)
                {
                    return true;
                }
            }
            return false;
        }

        private void HideAllMasksImmediate()
        {
            for (int i = 0; i < masks.Count; i++)
            {
                if (masks[i] != null)
                {
                    masks[i].HideRenderersImmediate();
                }
            }
        }

        private void SyncCompletedMasksToCurrentHealth()
        {
            for (int i = 0; i < masks.Count; i++)
            {
                if (masks[i] == null) continue;

                bool activeSlot = i < maxHealth;
                if (!activeSlot)
                {
                    masks[i].SetImmediate(false, false);
                    continue;
                }

                bool shouldBeFilled = (i + 1) <= currentHealth;
                if (!masks[i].gameObject.activeSelf || masks[i].IsFilled != shouldBeFilled)
                {
                    masks[i].SetImmediate(true, shouldBeFilled);
                }
            }
        }

        private void InitializeLowHealthVisualsOff()
        {
            if (lowHealthVignetteRenderer != null)
            {
                lowHealthVignetteRenderer.transform.localScale = Vector3.one * VIGNETTE_INITIAL_SCALE;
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
