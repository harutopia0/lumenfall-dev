using System.Collections;
using UnityEngine;

/// <summary>
/// Shared hit-flash and charged-ability flash VFX component used across <see cref="Player"/>, <see cref="Enemy"/>, and breakable props.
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
    private Coroutine onDamageVfxCoroutine;
    private Coroutine superDashFlashCoroutine;
    private bool supportsShaderFlash;
    private bool isSuperDashFlashing;
    private float currentFlashAmount;

    /// <summary>Gets whether the continuous Astral Surge ready white pulse is currently active.</summary>
    public bool IsAstralSurgeFlashing => isSuperDashFlashing;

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
            supportsShaderFlash = originalMaterial != null && originalMaterial.HasProperty(FlashAmountId);
            flashPropertyBlock = new MaterialPropertyBlock();
        }

        if (onDamageMaterial != null)
        {
            runtimeDamageMaterial = new Material(onDamageMaterial);
        }
    }

    private void OnDisable()
    {
        StopAstralSurgeFlash();
    }

    /// <summary>
    /// Briefly swaps the entity sprite renderer material to the runtime damage flash material.
    /// </summary>
    public void PlayOnDamageVfx()
    {
        if (sr == null || runtimeDamageMaterial == null) return;

        StopAstralSurgeFlash();
        if (onDamageVfxCoroutine != null)
        {
            StopCoroutine(onDamageVfxCoroutine);
        }

        onDamageVfxCoroutine = StartCoroutine(OnDamageVfxCo());
    }

    /// <summary>
    /// Plays a brief white flash pulse when Umbral Veil cooldown finishes recharging.
    /// </summary>
    public void PlayUmbralVeilRechargeFlash()
    {
        if (sr == null || isSuperDashFlashing) return;
        if (onDamageVfxCoroutine != null)
        {
            StopCoroutine(onDamageVfxCoroutine);
        }

        if (runtimeDamageMaterial != null)
        {
            onDamageVfxCoroutine = StartCoroutine(OnDamageVfxCo());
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

    private void StopAstralSurgeFlash()
    {
        isSuperDashFlashing = false;
        if (superDashFlashCoroutine != null)
        {
            StopCoroutine(superDashFlashCoroutine);
            superDashFlashCoroutine = null;
        }

        ApplyFlashAmount(0f);
        if (sr != null && originalMaterial != null && onDamageVfxCoroutine == null)
        {
            sr.sharedMaterial = originalMaterial;
        }
    }

    private IEnumerator SuperDashFlashCo()
    {
        while (isSuperDashFlashing && sr != null)
        {
            float elapsed = 0f;
            while (elapsed < SUPER_DASH_FLASH_UP && isSuperDashFlashing)
            {
                elapsed += Time.deltaTime;
                ApplyFlashAmount(Mathf.Lerp(0f, SUPER_DASH_FLASH_AMOUNT, Mathf.Clamp01(elapsed / SUPER_DASH_FLASH_UP)));
                yield return null;
            }

            if (!isSuperDashFlashing) break;
            ApplyFlashAmount(SUPER_DASH_FLASH_AMOUNT);
            yield return new WaitForSeconds(SUPER_DASH_FLASH_STAY);

            elapsed = 0f;
            while (elapsed < SUPER_DASH_FLASH_DOWN && isSuperDashFlashing)
            {
                elapsed += Time.deltaTime;
                ApplyFlashAmount(Mathf.Lerp(SUPER_DASH_FLASH_AMOUNT, 0f, Mathf.Clamp01(elapsed / SUPER_DASH_FLASH_DOWN)));
                yield return null;
            }

            if (!isSuperDashFlashing) break;
            ApplyFlashAmount(0f);
        }

        superDashFlashCoroutine = null;
    }

    private void ApplyFlashAmount(float amount)
    {
        currentFlashAmount = amount;
        if (sr == null) return;

        if (supportsShaderFlash)
        {
            sr.GetPropertyBlock(flashPropertyBlock);
            flashPropertyBlock.SetColor(FlashColorId, Color.white);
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
