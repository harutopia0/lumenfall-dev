using UnityEngine;
using Lumenfall.Core;

// Resets Animator and SpriteRenderer state when SD_Crystal_Prefab instances are recycled through PoolManager.
[RequireComponent(typeof(PooledObject))]
public class CrystalPooledObject : MonoBehaviour, IPoolable
{
    private Animator anim;
    private SpriteRenderer sr;

    private void Awake()
    {
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
    }

    public void OnSpawnFromPool()
    {
        if (anim != null)
        {
            anim.Rebind();
            anim.Update(0f);
            anim.SetBool("charging", false);
        }

        if (sr != null)
        {
            sr.color = Color.white;
        }
    }

    public void OnReturnToPool()
    {
        if (anim != null)
        {
            anim.SetBool("charging", false);
        }

        transform.localScale = Vector3.one;
        transform.rotation = Quaternion.identity;
    }
}
