using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Resets <see cref="Animator"/> and <see cref="SpriteRenderer"/> state when SD_Crystal_Prefab instances recycle through <see cref="PoolManager"/>.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class AstralCrystalPooledObject : MonoBehaviour, IPoolable
{
    private Animator anim;
    private SpriteRenderer sr;

    private void Awake()
    {
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
    }

    /// <summary>
    /// Rebinds animator parameters and clears tint overrides when activated from the pool.
    /// </summary>
    public void OnSpawnFromPool()
    {
        if (AnimatorResetUtility.TryRebindAndEvaluate(anim))
        {
            anim.SetBool("charging", false);
        }

        if (sr != null)
        {
            sr.color = Color.white;
        }
    }

    /// <summary>
    /// Resets charging animation parameter, scale, and rotation before returning to the pool.
    /// </summary>
    public void OnReturnToPool()
    {
        if (anim != null && anim.isActiveAndEnabled && anim.gameObject.activeInHierarchy)
        {
            anim.SetBool("charging", false);
        }

        transform.localScale = Vector3.one;
        transform.rotation = Quaternion.identity;
    }
}
