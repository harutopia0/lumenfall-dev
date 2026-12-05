using System.Collections;
using UnityEngine;

/// <summary>
/// Shared hit-flash VFX component used across <see cref="Player"/>, <see cref="Enemy"/>, and breakable props.
/// </summary>
public class Entity_VFX : MonoBehaviour
{
    [Header("On Damage VFX")]
    [SerializeField] private Material onDamageMaterial;
    [SerializeField] private float onDamageVfxDuration = 0.05f;

    private SpriteRenderer sr;
    private Material originalMaterial;
    private Material runtimeDamageMaterial;
    private Coroutine onDamageVfxCoroutine;

    private void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            originalMaterial = sr.sharedMaterial;
        }

        if (onDamageMaterial != null)
        {
            runtimeDamageMaterial = new Material(onDamageMaterial);
        }
    }

    /// <summary>
    /// Briefly swaps the entity sprite renderer material to the runtime damage flash material.
    /// </summary>
    public void PlayOnDamageVfx()
    {
        if (sr == null || runtimeDamageMaterial == null) return;

        if (onDamageVfxCoroutine != null)
        {
            StopCoroutine(onDamageVfxCoroutine);
        }

        onDamageVfxCoroutine = StartCoroutine(OnDamageVfxCo());
    }

    private IEnumerator OnDamageVfxCo()
    {
        sr.material = runtimeDamageMaterial;
        yield return new WaitForSeconds(onDamageVfxDuration);
        if (sr != null)
        {
            sr.material = originalMaterial;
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
