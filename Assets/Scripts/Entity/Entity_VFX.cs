using System.Collections;
using UnityEngine;

public class Entity_VFX : MonoBehaviour
{
    [Header("On Damage VFX")]
    [SerializeField] private Material onDamageMaterial;
    [SerializeField] private float onDamageVfxDuration = 0.15f;

    private SpriteRenderer sr;
    private Material originalMaterial;
    private Material runtimeDamageMaterial;
    private Coroutine onDamageVfxCoroutine;

    private void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            originalMaterial = sr.material;
        }

        if (onDamageMaterial != null)
        {
            runtimeDamageMaterial = new Material(onDamageMaterial);
        }
    }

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
