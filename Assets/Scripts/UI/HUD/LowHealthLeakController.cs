using UnityEngine;
using Lumenfall.Core;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Controls the Player Low Health Leak particle emitter on the Player:
    /// emits only while alive at exactly 1 health mask.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class LowHealthLeakController : MonoBehaviour
    {
        [SerializeField] private float leakEmissionRate = 18f;

        private ParticleSystem leakParticles;
        private int lastHealth = -1;
        private bool isDead;

        private void Awake()
        {
            leakParticles = GetComponent<ParticleSystem>();
            ApplyEmission(false);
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
            ApplyEmission(false);
        }

        private void LateUpdate()
        {
            Transform parent = transform.parent;
            if (parent == null) return;
            float parentX = parent.localScale.x;
            Vector3 ls = transform.localScale;
            if ((parentX < 0f && ls.x > 0f) || (parentX > 0f && ls.x < 0f))
            {
                transform.localScale = new Vector3(-ls.x, ls.y, ls.z);
            }
        }

        private void OnHealthChanged(PlayerHealthChangedEvent evt)
        {
            lastHealth = evt.CurrentHealth;
            if (evt.CurrentHealth > 0)
            {
                isDead = false;
            }
            ApplyEmission(!isDead && lastHealth == 1);
        }

        private void OnPlayerDeath(PlayerDeathEvent _)
        {
            isDead = true;
            ApplyEmission(false);
        }

        private void ApplyEmission(bool active)
        {
            if (leakParticles == null) leakParticles = GetComponent<ParticleSystem>();
            if (leakParticles == null) return;

            ParticleSystem.EmissionModule emission = leakParticles.emission;
            emission.enabled = active;
            emission.rateOverTime = active ? leakEmissionRate : 0f;

            if (active)
            {
                if (!leakParticles.isPlaying)
                {
                    leakParticles.Play();
                }
            }
            else if (leakParticles.isPlaying)
            {
                leakParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
