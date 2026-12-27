using System;
using UnityEngine;

namespace Lumenfall.Core
{
    /// <summary>
    /// Maps each <see cref="MapZone"/>, MainMenu, and Boss tier to exploration BGM and ambient loops.
    /// </summary>
    [CreateAssetMenu(menuName = "Lumenfall/Audio/Biome Audio Catalog", fileName = "BiomeAudioCatalog")]
    public class BiomeAudioCatalogSO : ScriptableObject
    {
        [Serializable]
        public struct BiomeAudioEntry
        {
            public MapZone zone;
            public AudioClip explorationBgm;
            [Range(0f, 1f)] public float bgmVolume;
            public AudioClip ambientLoop;
            [Range(0f, 1f)] public float ambientVolume;
        }

        [Header("Main Menu")]
        public AudioClip mainMenuBgm;
        [Range(0f, 1f)] public float mainMenuBgmVolume = 0.65f;

        [Header("Boss Music")]
        public AudioClip bossStandardBgm;
        public AudioClip bossEchoBgm;
        public AudioClip bossFinaleBgm;
        [Range(0f, 1f)] public float bossBgmVolume = 0.75f;

        [Header("Biome Exploration & Ambient")]
        public BiomeAudioEntry[] biomes = Array.Empty<BiomeAudioEntry>();

        public bool TryGetBiome(MapZone zone, out BiomeAudioEntry entry)
        {
            if (biomes != null)
            {
                for (int i = 0; i < biomes.Length; i++)
                {
                    if (biomes[i].zone == zone)
                    {
                        entry = biomes[i];
                        return true;
                    }
                }
            }

            entry = default;
            return false;
        }

        public AudioClip ResolveBossBgm(string sceneName)
        {
            if (!string.IsNullOrEmpty(sceneName))
            {
                if (sceneName.IndexOf("Trefoil_Sanctum_19_Boss", StringComparison.OrdinalIgnoreCase) >= 0
                    && bossFinaleBgm != null)
                {
                    return bossFinaleBgm;
                }

                if ((sceneName.IndexOf("Echo", StringComparison.OrdinalIgnoreCase) >= 0
                    || sceneName.IndexOf("Ribhaven_04_Boss", StringComparison.OrdinalIgnoreCase) >= 0
                    || sceneName.IndexOf("Ribhaven_08_Boss", StringComparison.OrdinalIgnoreCase) >= 0
                    || sceneName.IndexOf("Trefoil_Sanctum_02_Boss", StringComparison.OrdinalIgnoreCase) >= 0
                    || sceneName.IndexOf("Trefoil_Sanctum_14_Boss", StringComparison.OrdinalIgnoreCase) >= 0)
                    && bossEchoBgm != null)
                {
                    return bossEchoBgm;
                }
            }

            return bossStandardBgm != null ? bossStandardBgm : (bossEchoBgm != null ? bossEchoBgm : bossFinaleBgm);
        }
    }
}
