using UnityEngine;
using Lumenfall.Core;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Controls the Knight Damage Leak particle emitter on the Player matching Hollow Knight's Knight Damage Leak:
    /// emits only while alive at exactly 1 health mask.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class LowHealthLeakController : MonoBehaviour
    {
        [SerializeField] private float leakEmissionRate = 40f;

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
