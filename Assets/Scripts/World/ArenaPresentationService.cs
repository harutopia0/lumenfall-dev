using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Persistent service providing <see cref="ArenaPresentationConfig"/> defaults to all
/// <see cref="ArenaGate"/> and <see cref="ArenaEncounterController"/> instances and prewarming shared arena VFX.
/// </summary>
public class ArenaPresentationService : PersistentSingleton<ArenaPresentationService>
{
    [SerializeField] private ArenaPresentationConfig config;

    /// <summary>Gets the active arena presentation defaults asset.</summary>
    public ArenaPresentationConfig Config => config;

    /// <summary>Convenience accessor returning the active config or <c>null</c> if not initialized.</summary>
    public static ArenaPresentationConfig Current => HasInstance ? Instance.config : null;

    private void Start()
    {
        if (config == null || !PoolManager.HasInstance) return;

        if (config.defaultGateDustVfxPrefab != null)
        {
            PoolManager.Instance.Prewarm(config.defaultGateDustVfxPrefab, 4);
        }
        if (config.defaultRoarWaveVfxPrefab != null)
        {
            PoolManager.Instance.Prewarm(config.defaultRoarWaveVfxPrefab, 2);
        }
        if (config.defaultRewardLightStreamPrefab != null)
        {
            PoolManager.Instance.Prewarm(config.defaultRewardLightStreamPrefab, Mathf.Max(1, config.defaultRewardStreamCount));
        }
        if (config.defaultRewardConvergeBurstPrefab != null)
        {
            PoolManager.Instance.Prewarm(config.defaultRewardConvergeBurstPrefab, 1);
        }
    }
}
