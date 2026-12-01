using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.VFX;
using Lumenfall.Core;
using Lumenfall.UI;

public class UISoul : MonoBehaviour
{
    [SerializeField] SoulParticles soulParticles;
    [SerializeField] Material soulMaterial;
    [SerializeField] private Image soulImage;
    private Material soulMaterialInstance;
    [SerializeField] float newFill;
    [SerializeField] float currentFill;
    [SerializeField] VisualEffect bubbles;
    [SerializeField] VisualEffect soulIncrease;
    [SerializeField] float waveLength = 1f;
    [SerializeField] float glowStrenght = 0f;
    [SerializeField] float glowSpeed = 0.2f;
    [SerializeField] float glowPulsingSpeed = 0.3f;
    [SerializeField] float waveLenghtSpeed = 0.1f;
    [Range(0, 1)][SerializeField] float transparencyThreshold;

    [Header("Charge Aura (>= 33 Soul)")]
    [SerializeField] private Image chargeAura;
    [Range(0f, 1f)] [SerializeField] private float chargeAuraThreshold = 0.33f;
    [SerializeField] private float auraFadeDuration = 0.25f;
    [SerializeField] private float auraMinAlpha = 0.55f;
    [SerializeField] private float auraMaxAlpha = 0.92f;
    [SerializeField] private float auraBreathDuration = 1.15f;
    [SerializeField] private float auraBreathScale = 1.035f;

    Sequence waveAnimation;
    Sequence glowAnimation;
    Sequence pulseAnimation;
    Sequence auraSequence;
    Tween auraFadeTween;
    Tween fillTween;
    float maxSoul = 99f;
    float currentSoul = 0f;
    bool hasSoulCharge = false;
    bool isInitialized = false;
    bool isAuraActive = false;
    bool auraInitialized = false;

    [Header("Fill Mapping")]
    [Tooltip("Shader _fillAmount at low soul level (lifted to prevent soul from appearing too low).")]
    [SerializeField] private float minShaderFill = 0.05f;
    [Tooltip("Shader _fillAmount around 88% soul (keeps waves visible before max).")]
    [SerializeField] private float midShaderFill = 0.72f;
    [Tooltip("Shader _fillAmount when soul is 100% max (submerges vessel so waves completely disappear).")]
    [SerializeField] private float maxShaderFill = 1.02f;
    [Tooltip("Curvature exponent (< 1.0 lifts 33-soul / spell charges to match spherical volume).")]
    [SerializeField] private float fillCurvePower = 0.85f;

    [Header("Liquid Skin")]
    [SerializeField] private Texture2D liquidTexture;
    private readonly SoulFluidTextureGenerator fluidGenerator = new SoulFluidTextureGenerator();

    public float RemapSoulToShaderFill(float soulRatio)
    {
        if (soulRatio <= 0.001f) return minShaderFill - 0.10f;
        float r = Mathf.Clamp01(soulRatio);
        if (r < 0.88f)
        {
            float t = r / 0.88f;
            float curvedT = Mathf.Pow(t, fillCurvePower);
            return Mathf.Lerp(minShaderFill, midShaderFill, curvedT);
        }

        float s = (r - 0.88f) / 0.12f;
        float smoothS = s * s * (3f - 2f * s);
        return Mathf.Lerp(midShaderFill, maxShaderFill, smoothS);
    }

    private void Awake()
    {
        if (soulMaterial != null)
        {
            soulMaterialInstance = new Material(soulMaterial);
            soulMaterialInstance.name = soulMaterial.name + " (Instance)";
            soulMaterial = soulMaterialInstance;

            if (soulImage == null)
            {
                Image[] images = GetComponentsInChildren<Image>(true);
                foreach (var img in images)
                {
                    if (img != null && img != chargeAura && img.material != null &&
                        (img.material.shader == soulMaterialInstance.shader || img.name.Contains("Soul") || img.name == "Image"))
                    {
                        soulImage = img;
                        break;
                    }
                }
            }

            if (soulImage != null)
            {
                soulImage.material = soulMaterialInstance;
            }

            ResetSoulMaterialDefaults();
        }

        if (chargeAura != null)
        {
            ResetAuraImmediate();
        }
    }

    private void OnEnable()
    {
        EventBus.Subscribe<PlayerSoulChangedEvent>(OnSoulChanged);
    }

    private void Start()
    {
        if (!isInitialized)
        {
            UpdateFluidColor(0f);
            ResetSoulMaterialDefaults();

            if (pulseAnimation == null || !pulseAnimation.IsActive())
            {
                glowStrenght = 0f;
            }
        }
    }

    private void ResetSoulMaterialDefaults()
    {
        currentFill = 0f;
        newFill = 0f;
        if (soulMaterial == null) return;

        soulMaterial.SetFloat("_fillAmount", RemapSoulToShaderFill(0f));
        soulMaterial.SetFloat("_fillAlpha", 0f);
        soulMaterial.SetFloat("_glowMultiplier", 0f);
        soulMaterial.SetFloat("_waveMultiplier", 1f);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<PlayerSoulChangedEvent>(OnSoulChanged);

        DOTween.Kill("SoulPulse");
        fillTween?.Kill();
        waveAnimation?.Kill();
        glowAnimation?.Kill();
        pulseAnimation?.Kill();
        pulseAnimation = null;
        StopAuraTweens();
        ResetAuraImmediate();
    }

    private void OnSoulChanged(PlayerSoulChangedEvent evt)
    {
        UpdateSoulFill(evt.NormalizedCurrent, evt.NormalizedMax, evt.SoulModifier, evt.HasCharge, evt.IsFullSoul);
        LenghtenWaves(evt.WaveAffector);
    }

    private void Update()
    {
        if (soulMaterial != null)
        {
            UpdateMaterial("_waveMultiplier", waveLength, soulMaterial);
            UpdateMaterial("_glowMultiplier", glowStrenght, soulMaterial);
        }
    }

    void GlowPulsing()
    {
        DOTween.Kill("SoulPulse");
        pulseAnimation?.Kill();
        glowAnimation?.Kill();
        pulseAnimation = DOTween.Sequence();
        pulseAnimation.SetId("SoulPulse");
        pulseAnimation.SetLoops(-1);

        float start = 1f;
        float end = 0f;
        glowStrenght = 1f;

        pulseAnimation.Append(DOTween.To(() => glowStrenght, x => glowStrenght = x, end, glowPulsingSpeed));
        pulseAnimation.Append(DOTween.To(() => glowStrenght, x => glowStrenght = x, start, glowPulsingSpeed));
    }

    void UpdateMaterial(string _name, float _value, Material _material)
    {
        if (_material != null && !Mathf.Approximately(_material.GetFloat(_name), _value))
        {
            _material.SetFloat(_name, _value);
        }
    }

    private void UpdateSoulFill(float _currentSoul, float _maxSoul, float _soulModifier, bool? explicitHasCharge = null, bool? explicitIsFull = null)
    {
        float prevSoul = currentSoul;
        currentSoul = _currentSoul;
        maxSoul = _maxSoul;

        float threshold = _soulModifier > 0f ? _soulModifier : chargeAuraThreshold;
        bool chargeAvailable = explicitHasCharge.HasValue ? explicitHasCharge.Value : (_currentSoul >= (threshold - 0.001f));
        UpdateChargeAura(chargeAvailable);

        if (!isInitialized)
        {
            isInitialized = true;
            hasSoulCharge = chargeAvailable;
        }
        else
        {
            if (chargeAvailable && !hasSoulCharge)
            {
                hasSoulCharge = true;
                if (soulParticles != null)
                {
                    soulParticles.Spawn();
                }
                else if (soulIncrease != null)
                {
                    soulIncrease.Play();
                }
            }
            else if (!chargeAvailable)
            {
                hasSoulCharge = false;
            }
        }

        if (soulMaterial != null)
        {
            if (_currentSoul > 0.001f)
            {
                soulMaterial.SetFloat("_fillAlpha", 1f);
            }

            newFill = _maxSoul > 0 ? Mathf.Clamp01(_currentSoul / _maxSoul) : 0f;
            float startFill = currentFill;

            fillTween?.Kill();
            fillTween = DOTween.To(() => startFill, x =>
            {
                currentFill = x;
                if (soulMaterial != null)
                {
                    soulMaterial.SetFloat("_fillAmount", RemapSoulToShaderFill(currentFill));
                }
                UpdateFluidColor(currentFill);
            }, newFill, 0.2f).SetEase(Ease.OutSine).OnComplete(() =>
            {
                currentFill = newFill;
                if (soulMaterial != null)
                {
                    soulMaterial.SetFloat("_waveMultiplier", 1f);
                    soulMaterial.SetFloat("_fillAmount", RemapSoulToShaderFill(newFill));
                    if (_currentSoul <= 0.001f)
                    {
                        soulMaterial.SetFloat("_fillAlpha", 0f);
                    }
                }
                UpdateFluidColor(newFill);
            });
        }

        bool isFull = explicitIsFull.HasValue
            ? explicitIsFull.Value
            : (_maxSoul > 0 && (_currentSoul >= (_maxSoul - 0.001f)));

        if (isFull)
        {
            if (pulseAnimation == null || !pulseAnimation.IsActive() || !pulseAnimation.IsPlaying())
            {
                GlowPulsing();
            }
        }
        else
        {
            DOTween.Kill("SoulPulse");
            pulseAnimation?.Kill();
            pulseAnimation = null;
            glowAnimation?.Kill();
            glowAnimation = null;
            glowStrenght = 0f;
            if (soulMaterial != null)
            {
                UpdateMaterial("_glowMultiplier", 0f, soulMaterial);
            }
        }
    }

    private void GlowPulse(float _waveAffector)
    {
        if (_waveAffector > 1f && currentSoul != maxSoul)
        {
            glowAnimation?.Kill();
            glowAnimation = DOTween.Sequence();
            float start = 1f;
            float end = 0f;
            glowStrenght = 0f;

            glowAnimation.Append(DOTween.To(() => glowStrenght, x => glowStrenght = x, start, glowSpeed / 2f));
            glowAnimation.Append(DOTween.To(() => glowStrenght, x => glowStrenght = x, end, glowSpeed));
        }
    }

    private void LenghtenWaves(float _waveAffector)
    {
        waveAnimation?.Kill();
        waveAnimation = DOTween.Sequence();
        float start = 1f;
        waveLength = 1f;

        if (_waveAffector < 1f && currentSoul != 0)
        {
            if (bubbles != null)
            {
                bubbles.Play();
            }
        }

        waveAnimation.Append(DOTween.To(() => waveLength, x => waveLength = x, _waveAffector, waveLenghtSpeed / 2f));
        waveAnimation.Append(DOTween.To(() => waveLength, x => waveLength = x, start, waveLenghtSpeed));
    }

    public void UpdateFluidColor(float fillRatio = 1f)
    {
        fluidGenerator.UpdateFluidColor(soulMaterial, liquidTexture, fillRatio, RemapSoulToShaderFill);
    }

    private void UpdateChargeAura(bool active)
    {
        if (chargeAura == null) return;
        if (auraInitialized && isAuraActive == active) return;

        auraInitialized = true;
        isAuraActive = active;
        StopAuraTweens();

        if (active)
        {
            chargeAura.enabled = true;
            auraFadeTween = chargeAura.DOFade(auraMaxAlpha, auraFadeDuration).SetEase(Ease.OutSine);
            auraSequence = DOTween.Sequence();
            auraSequence.Append(chargeAura.rectTransform.DOScale(Vector3.one * auraBreathScale, auraFadeDuration).SetEase(Ease.OutSine));
            auraSequence.OnComplete(StartAuraBreathing);
        }
        else
        {
            auraFadeTween = chargeAura.DOFade(0f, auraFadeDuration).SetEase(Ease.OutSine);
            auraSequence = DOTween.Sequence();
            auraSequence.Append(chargeAura.rectTransform.DOScale(Vector3.one, auraFadeDuration).SetEase(Ease.OutSine));
        }
    }

    private void StartAuraBreathing()
    {
        if (chargeAura == null || !isAuraActive) return;

        StopAuraTweens();
        auraSequence = DOTween.Sequence();
        auraSequence.Append(chargeAura.DOFade(auraMinAlpha, auraBreathDuration).SetEase(Ease.InOutSine));
        auraSequence.Join(chargeAura.rectTransform.DOScale(Vector3.one, auraBreathDuration).SetEase(Ease.InOutSine));
        auraSequence.SetLoops(-1, LoopType.Yoyo);
    }

    private void StopAuraTweens()
    {
        auraFadeTween?.Kill();
        auraFadeTween = null;
        auraSequence?.Kill();
        auraSequence = null;
    }

    private void ResetAuraImmediate()
    {
        isAuraActive = false;
        auraInitialized = false;
        if (chargeAura == null) return;

        Color c = chargeAura.color;
        c.a = 0f;
        chargeAura.color = c;
        chargeAura.rectTransform.localScale = Vector3.one;
    }

    private void OnDestroy()
    {
        DOTween.Kill("SoulPulse");
        StopAuraTweens();
        fluidGenerator?.Cleanup();

        if (soulMaterialInstance != null)
        {
            SafeDestroy(soulMaterialInstance);
            soulMaterialInstance = null;
        }
    }

    private void SafeDestroy(UnityEngine.Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying)
        {
            Destroy(obj);
        }
        else
        {
            DestroyImmediate(obj);
        }
    }
}
