using UnityEngine;
using Lumenfall.Core;

namespace Lumenfall.Enemies
{
    /// <summary>
    /// Pooled one-shot VFX player for enemy combat impacts, explosions, and teleports.
    /// Automatically returns to <see cref="PoolManager"/> after <see cref="duration"/>.
    /// </summary>
    [RequireComponent(typeof(PooledObject))]
    public class EnemyVfxOneShot : MonoBehaviour, IPoolable
    {
        [SerializeField] private float duration = 0.35f;

        private PooledObject pooledObject;
        private Animator anim;
        private SpriteRenderer animRenderer;
        private ParticleSystem[] particles;
        private float timer;
        private bool active;

        private void Awake()
        {
            pooledObject = GetComponent<PooledObject>();
            anim = GetComponentInChildren<Animator>();
            animRenderer = anim != null ? anim.GetComponent<SpriteRenderer>() : null;
            particles = GetComponentsInChildren<ParticleSystem>(true);
        }

        private void Update()
        {
            if (!active) return;

            if (anim != null && animRenderer != null && animRenderer.enabled && !anim.IsInTransition(0))
            {
                AnimatorStateInfo st = anim.GetCurrentAnimatorStateInfo(0);
                if (!st.loop && st.normalizedTime >= 1f)
                {
                    animRenderer.enabled = false;
                }
            }

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                active = false;
                if (pooledObject != null && PoolManager.HasInstance)
                {
                    pooledObject.ReturnToPool();
                }
                else
                {
                    Destroy(gameObject);
                }
            }
        }

        public void OnSpawnFromPool()
        {
            active = true;
            timer = duration;

            if (animRenderer != null)
            {
                animRenderer.enabled = true;
            }

            if (anim != null)
            {
                anim.Rebind();
                anim.Update(0f);
            }

            if (particles != null)
            {
                foreach (ParticleSystem ps in particles)
                {
                    if (ps == null) continue;
                    ps.Clear();
                    ps.Play();
                }
            }
        }

        public void OnReturnToPool()
        {
            active = false;
            if (particles != null)
            {
                foreach (ParticleSystem ps in particles)
                {
                    if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }
    }
}
