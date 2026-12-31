using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall.UI
{
    [Serializable]
    public struct AreaTitleEntry
    {
        public MapZone zone;
        public string upperTitle;
        public string mainTitle;
        public string subTitle;
    }

    [Serializable]
    public struct BossTitleEntry
    {
        public string encounterId;
        public bool showTitle;
        public string upperTitle;
        public string mainTitle;
        public string subTitle;
    }

    [CreateAssetMenu(fileName = "AreaTitleCatalog", menuName = "Lumenfall/UI/Area Title Catalog")]
    public class AreaTitleCatalogSO : ScriptableObject
    {
        [SerializeField] private List<AreaTitleEntry> areas = new();
        [SerializeField] private List<BossTitleEntry> bosses = new();

        public IReadOnlyList<AreaTitleEntry> Areas => areas;
        public IReadOnlyList<BossTitleEntry> Bosses => bosses;

        public void SetEntries(List<AreaTitleEntry> newAreas, List<BossTitleEntry> newBosses)
        {
            areas = newAreas ?? new List<AreaTitleEntry>();
            bosses = newBosses ?? new List<BossTitleEntry>();
        }

        public bool TryGetArea(MapZone zone, out AreaTitleEntry entry)
        {
            for (int i = 0; i < areas.Count; i++)
            {
                if (areas[i].zone == zone)
                {
                    entry = areas[i];
                    return true;
                }
            }

            entry = default;
            return false;
        }

        public bool TryGetBoss(string encounterId, out BossTitleEntry entry)
        {
            if (!string.IsNullOrEmpty(encounterId))
            {
                for (int i = 0; i < bosses.Count; i++)
                {
                    if (string.Equals(bosses[i].encounterId, encounterId, StringComparison.Ordinal))
                    {
                        entry = bosses[i];
                        return true;
                    }
                }
            }

            entry = default;
            return false;
        }
    }
}
