using UnityEngine;

/// <summary>
/// Central ScriptableObject catalog mapping each <see cref="AbilityId"/> to its fantasy icon,
/// localization/display text, acquire animation style, VFX tint, and prerequisite.
/// </summary>
[CreateAssetMenu(fileName = "AbilityCatalog", menuName = "Lumenfall/Abilities/Ability Catalog")]
public class AbilityCatalogSO : ScriptableObject
{
    [SerializeField] private AbilityDisplayData[] entries = new AbilityDisplayData[0];

    /// <summary>Gets all configured entries in the catalog.</summary>
    public AbilityDisplayData[] Entries => entries;

    /// <summary>
    /// Looks up metadata for <paramref name="id"/>.
    /// </summary>
    public bool TryGetEntry(AbilityId id, out AbilityDisplayData data)
    {
        if (entries != null)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].id == id)
                {
                    data = entries[i];
                    return true;
                }
            }
        }

        data = default;
        return false;
    }

    /// <summary>
    /// Returns the configured entry for <paramref name="id"/> or a safe fallback struct if missing.
    /// </summary>
    public AbilityDisplayData GetEntryOrDefault(AbilityId id)
    {
        if (TryGetEntry(id, out AbilityDisplayData found))
        {
            return found;
        }

        return new AbilityDisplayData
        {
            id = id,
            displayName = id.ToString(),
            categoryLabel = "ABILITY",
            description = string.Empty,
            controlHint = string.Empty,
            acquireStyle = AbilityAcquireStyle.NormalItem,
            orbTintColor = Color.white,
            flashColor = Color.white,
            prerequisiteAbility = AbilityId.None
        };
    }

#if UNITY_EDITOR
    /// <summary>
    /// Replaces catalog entries from an Editor builder script.
    /// </summary>
    public void SetEntries(AbilityDisplayData[] newEntries)
    {
        entries = newEntries ?? new AbilityDisplayData[0];
    }
#endif
}
