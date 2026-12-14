using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Plays layered infected enemy death wave/splat effects, flings orange droplets, and triggers camera shake.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class EnemyDeathVFX : MonoBehaviour, IPoolable
{
    [Header("Flung Droplets")]
    [SerializeField] private GameObject infectionGhostPrefab;
    [SerializeField] private int minGhosts = 4;
    [SerializeField] private int maxGhosts = 6;
    [SerializeField] private float minSpeed = 15f;
    [SerializeField] private float maxSpeed = 20f;
    [SerializeField] private Color ghostTint = new Color(1f, 0.58f, 0f, 1f);

    [Header("Camera Shake")]
    [SerializeField] private float cameraShakeTrauma = 0.28f;

    private Animator[] childAnimators;
    private SpriteRenderer[] childAnimRenderers;
    private ParticleSystem[] childParticles;
    private Vector3 defaultScale;

    private void Awake()
    {
        defaultScale = transform.localScale;
        childAnimators = GetComponentsInChildren<Animator>(true);
        if (childAnimators != null)
        {
            childAnimRenderers = new SpriteRenderer[childAnimators.Length];
            for (int i = 0; i < childAnimators.Length; i++)
            {
                if (childAnimators[i] != null)
                {
                    childAnimRenderers[i] = childAnimators[i].GetComponent<SpriteRenderer>();
                }
            }
        }
        childParticles = GetComponentsInChildren<ParticleSystem>(true);
    }

    /// <summary>
    /// Overrides the root scale multiplier for this pooled spawn (reset on return to pool).
    /// </summary>
    public void SetScaleMultiplier(float multiplier)
    {
        transform.localScale = defaultScale * Mathf.Max(0.01f, multiplier);
    }

    /// <summary>
    /// Restarts child layer animations and particles, flings droplets, and publishes kill camera shake.
    /// </summary>
    public void OnSpawnFromPool()
    {
        if (childAnimators != null)
        {
            for (int i = 0; i < childAnimators.Length; i++)
            {
                if (childAnimRenderers != null && i < childAnimRenderers.Length && childAnimRenderers[i] != null)
                {
                    childAnimRenderers[i].enabled = true;
                }

                Animator childAnim = childAnimators[i];
                if (childAnim != null && childAnim.gameObject.activeInHierarchy)
                {
                    childAnim.Rebind();
                    childAnim.Update(0f);
                    childAnim.Play(0, 0, 0f);
                }
            }
        }

        if (childParticles != null)
        {
            for (int i = 0; i < childParticles.Length; i++)
            {
                ParticleSystem ps = childParticles[i];
                if (ps == null) continue;
                ps.Clear();
                ps.Play();
            }
        }

        if (cameraShakeTrauma > 0f)
        {
            EventBus.Publish(new CameraShakeEvent(cameraShakeTrauma));
        }

        if (infectionGhostPrefab == null) return;

        int count = Random.Range(minGhosts, maxGhosts + 1);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, 360f);
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            float speed = Random.Range(minSpeed, maxSpeed);

            GameObject ghostObj = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(infectionGhostPrefab, transform.position, Quaternion.identity)
                : Instantiate(infectionGhostPrefab, transform.position, Quaternion.identity);

            if (ghostObj != null)
            {
                FlungGhostVFX ghost = ghostObj.GetComponent<FlungGhostVFX>();
                ghost?.Launch(dir, speed, ghostTint);
            }
        }
    }

    private void Update()
    {
        if (childAnimators == null || childAnimRenderers == null) return;

        for (int i = 0; i < childAnimators.Length; i++)
        {
            Animator childAnim = childAnimators[i];
            SpriteRenderer sr = i < childAnimRenderers.Length ? childAnimRenderers[i] : null;
            if (childAnim == null || sr == null || !sr.enabled || !childAnim.gameObject.activeInHierarchy) continue;
            if (childAnim.IsInTransition(0)) continue;

            AnimatorStateInfo st = childAnim.GetCurrentAnimatorStateInfo(0);
            if (!st.loop && st.normalizedTime >= 1f)
            {
                sr.enabled = false;
            }
        }
    }

    /// <inheritdoc/>
    public void OnReturnToPool()
    {
        transform.localScale = defaultScale;

        if (childParticles != null)
        {
            for (int i = 0; i < childParticles.Length; i++)
            {
                ParticleSystem ps = childParticles[i];
                if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}

