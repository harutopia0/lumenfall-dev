using System.Collections;
using UnityEngine;

/// <summary>
/// Shared hit-flash, heal/lumen <c>SpriteFlash</c>, <c>InvulnerablePulse</c>, and charged-ability flash VFX
/// component used across <see cref="Player"/>, <see cref="Enemy"/>, and breakable props.
/// </summary>
public class Entity_VFX : MonoBehaviour
{
    private const float SUPER_DASH_FLASH_AMOUNT = 0.7f;
    private const float SUPER_DASH_FLASH_UP = 0.1f;
    private const float SUPER_DASH_FLASH_STAY = 0.01f;
    private const float SUPER_DASH_FLASH_DOWN = 0.1f;

    private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
    private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

    [Header("On Damage VFX")]
    [SerializeField] private Material onDamageMaterial;
    [SerializeField] private float onDamageVfxDuration = 0.05f;

    private SpriteRenderer sr;
    private Material originalMaterial;
    private Material runtimeDamageMaterial;
    private MaterialPropertyBlock flashPropertyBlock;
    private Color originalSpriteColor = Color.white;
    private Coroutine onDamageVfxCoroutine;
    private Coroutine superDashFlashCoroutine;
    private bool supportsShaderFlash;
    private bool isSuperDashFlashing;
    private float currentFlashAmount;

    private bool invulnPulsing;
    private bool invulnReverse;
    private float invulnLerpTimer;
    private float invulnHalfCycleDuration = 0.1f;
    private Color invulnPulseColor = Color.white;
    private bool invulnUseShaderFlash;
    private float invulnMaxFlashAmount = 0.85f;

    /// <summary>Gets whether the continuous Astral Surge ready white pulse is currently active.</summary>
    public bool IsAstralSurgeFlashing => isSuperDashFlashing;

    /// <summary>Gets whether post-hit invulnerability color pulsing is currently active.</summary>
    public bool IsInvulnerablePulsing => invulnPulsing;

    /// <summary>Gets the current normalized white flash intensity [0, 1].</summary>
    public float CurrentFlashAmount => currentFlashAmount;

    private void Awake()
    {
        sr = GetComponentInChildren<Animator>()?.GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = GetComponentInChildren<SpriteRenderer>();
        }

        if (sr != null)
        {
            originalMaterial = sr.sharedMaterial;
            originalSpriteColor = sr.color;
            supportsShaderFlash = originalMaterial != null && originalMaterial.HasProperty(FlashAmountId);
            flashPropertyBlock = new MaterialPropertyBlock();
        }

        if (onDamageMaterial != null)
        {
            runtimeDamageMaterial = new Material(onDamageMaterial);
        }
    }

    private void Update()
    {
        if (!invulnPulsing || sr == null) return;

        float duration = Mathf.Max(0.01f, invulnHalfCycleDuration);
        if (!invulnReverse)
        {
            invulnLerpTimer += Time.deltaTime;
            if (invulnLerpTimer >= duration)
            {
                invulnLerpTimer = duration;
                invulnReverse = true;
            }
        }
        else
        {
            invulnLerpTimer -= Time.deltaTime;
            if (invulnLerpTimer <= 0f)
            {
                invulnLerpTimer = 0f;
                invulnReverse = false;
            }
        }

        float t = invulnLerpTimer / duration;
        if (invulnUseShaderFlash)
        {
            ApplyFlashAmount(t * invulnMaxFlashAmount, invulnPulseColor);
        }
        else
        {
            sr.color = Color.Lerp(originalSpriteColor, invulnPulseColor, t);
        }
    }

    private void OnDisable()
    {
        StopAstralSurgeFlash();
        StopInvulnerablePulse();
        StopActiveFlashCoroutine();
        ApplyFlashAmount(0f, Color.white);
    }

    /// <summary>
    /// Plays hit damage flash (<c>export_alt</c> <c>SpriteFlash.flashArmoured</c> curve on shader-flash sprites,
    /// or material-swap fallback on legacy sprites).
    /// </summary>
    public void PlayOnDamageVfx()
    {
        PlayFlash(Color.white, 0.9f, 0.01f, 0.01f, 0.25f);
    }

    /// <summary>
    /// Plays the white Focus heal flash (<c>export_alt</c> <c>SpriteFlash.flashFocusHeal</c>: 0.85, 0.01/0.01/0.35s).
    /// </summary>
    public void PlayHealFlash()
    {
        PlayFlash(Color.white, 0.85f, 0.01f, 0.01f, 0.35f);
    }

    /// <summary>
    /// Plays a brief white flash pulse when Umbral Veil cooldown finishes recharging.
    /// </summary>
    public void PlayUmbralVeilRechargeFlash()
    {
        if (sr == null || isSuperDashFlashing) return;
        PlayFlash(Color.white, 0.7f, 0.01f, 0.01f, 0.15f);
    }

    /// <summary>
    /// Plays a subtle white flash pulse when absorbing a Lumen orb (<c>export_alt</c> <c>SpriteFlash.flashSoulGet</c>).
    /// </summary>
    public void PlaySoulGetFlash()
    {
        if (sr == null || isSuperDashFlashing) return;
        PlayFlash(Color.white, 0.5f, 0.01f, 0.01f, 0.25f);
    }

    /// <summary>
    /// Plays a smooth 3-phase <c>SpriteFlash</c> pulse via <see cref="MaterialPropertyBlock"/>
    /// when <c>_FlashAmount</c> is supported, falling back to <see cref="onDamageMaterial"/> otherwise.
    /// </summary>
    public void PlayFlash(Color flashColor, float peakAmount, float timeUp, float stayTime, float timeDown)
    {
        if (sr == null || !isActiveAndEnabled) return;

        StopAstralSurgeFlash();
        StopActiveFlashCoroutine();

        if (supportsShaderFlash)
        {
            onDamageVfxCoroutine = StartCoroutine(ShaderFlashCo(flashColor, Mathf.Clamp01(peakAmount), timeUp, stayTime, timeDown));
            return;
        }

        if (runtimeDamageMaterial != null)
        {
            onDamageVfxCoroutine = StartCoroutine(OnDamageVfxCo());
        }
    }

    /// <summary>
    /// Starts post-damage invulnerability color pulsing (<c>export_alt</c> <c>InvulnerablePulse</c>: black @ 0.1s).
    /// </summary>
    public void StartInvulnerablePulse(Color pulseColor, float halfCycleDuration = 0.1f)
    {
        if (sr == null) return;
        if (!invulnPulsing)
        {
            originalSpriteColor = sr.color;
        }

        invulnPulseColor = pulseColor;
        invulnHalfCycleDuration = Mathf.Max(0.01f, halfCycleDuration);
        invulnUseShaderFlash = supportsShaderFlash && (pulseColor.r + pulseColor.g + pulseColor.b > 1.5f);
        if (invulnUseShaderFlash)
        {
            StopActiveFlashCoroutine();
        }
        invulnLerpTimer = 0f;
        invulnReverse = false;
        invulnPulsing = true;
    }

    /// <summary>
    /// Stops invulnerability pulsing and restores the original sprite color.
    /// </summary>
    public void StopInvulnerablePulse()
    {
        if (!invulnPulsing) return;

        invulnPulsing = false;
        invulnLerpTimer = 0f;
        invulnReverse = false;
        if (invulnUseShaderFlash)
        {
            invulnUseShaderFlash = false;
            ApplyFlashAmount(0f, Color.white);
        }
        if (sr != null)
        {
            sr.color = originalSpriteColor;
        }
    }

    /// <summary>
    /// Toggles the continuous Astral Surge charged flash
    /// (amount 0.7, 0.1s up, 0.01s stay, 0.1s down repeating).
    /// </summary>
    /// <param name="active"><c>true</c> while fully charged and awaiting launch; <c>false</c> to stop immediately.</param>
    public void SetAstralSurgeFlashing(bool active)
    {
        if (active == isSuperDashFlashing) return;

        if (!active)
        {
            StopAstralSurgeFlash();
            return;
        }

        if (sr == null) return;

        isSuperDashFlashing = true;
        if (superDashFlashCoroutine != null)
        {
            StopCoroutine(superDashFlashCoroutine);
        }
        superDashFlashCoroutine = StartCoroutine(SuperDashFlashCo());
    }

    private void StopActiveFlashCoroutine()
    {
        if (onDamageVfxCoroutine != null)
        {
            StopCoroutine(onDamageVfxCoroutine);
            onDamageVfxCoroutine = null;
        }
    }

    private void StopAstralSurgeFlash()
    {
        isSuperDashFlashing = false;
        if (superDashFlashCoroutine != null)
        {
            StopCoroutine(superDashFlashCoroutine);
            superDashFlashCoroutine = null;
        }

        ApplyFlashAmount(0f, Color.white);
        if (sr != null && originalMaterial != null && onDamageVfxCoroutine == null)
        {
            sr.sharedMaterial = originalMaterial;
        }
    }

    private IEnumerator ShaderFlashCo(Color flashColor, float peakAmount, float timeUp, float stayTime, float timeDown)
    {
        float elapsed = 0f;
        if (timeUp > 0f)
        {
            while (elapsed < timeUp)
            {
                elapsed += Time.deltaTime;
                ApplyFlashAmount(Mathf.Lerp(0f, peakAmount, Mathf.Clamp01(elapsed / timeUp)), flashColor);
                yield return null;
            }
        }

        ApplyFlashAmount(peakAmount, flashColor);
        if (stayTime > 0f)
        {
            yield return new WaitForSeconds(stayTime);
        }

        if (timeDown > 0f)
        {
            elapsed = 0f;
            while (elapsed < timeDown)
            {
                elapsed += Time.deltaTime;
                ApplyFlashAmount(Mathf.Lerp(peakAmount, 0f, Mathf.Clamp01(elapsed / timeDown)), flashColor);
                yield return null;
            }
        }

        ApplyFlashAmount(0f, Color.white);
        onDamageVfxCoroutine = null;
    }

    private IEnumerator SuperDashFlashCo()
    {
        while (isSuperDashFlashing && sr != null)
        {
            float elapsed = 0f;
            while (elapsed < SUPER_DASH_FLASH_UP && isSuperDashFlashing)
            {
                elapsed += Time.deltaTime;
                ApplyFlashAmount(Mathf.Lerp(0f, SUPER_DASH_FLASH_AMOUNT, Mathf.Clamp01(elapsed / SUPER_DASH_FLASH_UP)), Color.white);
                yield return null;
            }

            if (!isSuperDashFlashing) break;
            ApplyFlashAmount(SUPER_DASH_FLASH_AMOUNT, Color.white);
            yield return new WaitForSeconds(SUPER_DASH_FLASH_STAY);

            elapsed = 0f;
            while (elapsed < SUPER_DASH_FLASH_DOWN && isSuperDashFlashing)
            {
                elapsed += Time.deltaTime;
                ApplyFlashAmount(Mathf.Lerp(SUPER_DASH_FLASH_AMOUNT, 0f, Mathf.Clamp01(elapsed / SUPER_DASH_FLASH_DOWN)), Color.white);
                yield return null;
            }

            if (!isSuperDashFlashing) break;
            ApplyFlashAmount(0f, Color.white);
        }

        superDashFlashCoroutine = null;
    }

    private void ApplyFlashAmount(float amount, Color flashColor)
    {
        currentFlashAmount = amount;
        if (sr == null) return;

        if (supportsShaderFlash)
        {
            sr.GetPropertyBlock(flashPropertyBlock);
            flashPropertyBlock.SetColor(FlashColorId, flashColor);
            flashPropertyBlock.SetFloat(FlashAmountId, amount);
            sr.SetPropertyBlock(flashPropertyBlock);
            return;
        }

        if (onDamageVfxCoroutine != null) return;

        if (amount >= SUPER_DASH_FLASH_AMOUNT * 0.5f && runtimeDamageMaterial != null)
        {
            sr.material = runtimeDamageMaterial;
        }
        else if (originalMaterial != null)
        {
            sr.sharedMaterial = originalMaterial;
        }
    }

    private IEnumerator OnDamageVfxCo()
    {
        sr.material = runtimeDamageMaterial;
        yield return new WaitForSeconds(onDamageVfxDuration);
        if (sr != null)
        {
            sr.sharedMaterial = originalMaterial;
        }
        onDamageVfxCoroutine = null;
    }

    private void OnDestroy()
    {
        if (runtimeDamageMaterial != null)
        {
            Destroy(runtimeDamageMaterial);
        }
    }
}
