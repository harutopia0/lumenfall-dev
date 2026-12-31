using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Global cross-scene persistence store tracking room object states, visited scenes, and player respawn targets.
/// </summary>
[Serializable]
public class SceneData
{
    private static SceneData instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticInstance()
    {
        instance = null;
    }

    /// <summary>
    /// Gets or sets the active global <see cref="SceneData"/> instance.
    /// </summary>
    public static SceneData Instance
    {
        get
        {
            if (instance == null)
            {
                instance = new SceneData();
            }
            return instance;
        }
        set => instance = value;
    }

    public List<PersistentBoolData> persistentBoolItems;
    public List<PersistentIntData> persistentIntItems;

    private readonly HashSet<string> scenesVisited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<MapZone> visitedMapZones = new HashSet<MapZone>();

    /// <summary>Gets or sets the active <see cref="MapZone"/> for area-title transition checks.</summary>
    public MapZone? CurrentMapZone { get; set; }

    /// <summary>Gets or sets the target room scene name for death respawn.</summary>
    public string RespawnScene { get; set; }

    /// <summary>Gets or sets the respawn marker or bench object name inside <see cref="RespawnScene"/>.</summary>
    public string RespawnMarkerName { get; set; }

    /// <summary>Gets or sets the respawn type (0 = SpawnPoint/RespawnMarker, 1 = Bench).</summary>
    public int RespawnType { get; set; }

    /// <summary>Gets or sets whether the player faces right after respawning.</summary>
    public bool RespawnFacingRight { get; set; }

    /// <summary>Gets or sets the map zone of the current respawn point.</summary>
    public MapZone RespawnMapZone { get; set; }

    /// <summary>Gets or sets bonus max health masks earned from boss rewards across the active run.</summary>
    public int BonusMaxMasks { get; set; }

    /// <summary>Gets the read-only set of visited gameplay scene names in the current session.</summary>
    public IReadOnlyCollection<string> ScenesVisited => scenesVisited;

    protected SceneData()
    {
        SetupNewSceneData();
    }

    /// <summary>
    /// Clears all persisted room items, visited scenes, and resets respawn settings to defaults.
    /// </summary>
    public void Reset()
    {
        SetupNewSceneData();
    }

    /// <summary>
    /// Saves or updates a <see cref="PersistentBoolData"/> entry by scene name and id.
    /// </summary>
    public void SaveMyState(PersistentBoolData data)
    {
        if (data == null) return;

        int index = FindBoolIndex(data);
        PersistentBoolData copy = new PersistentBoolData
        {
            id = data.id,
            sceneName = data.sceneName,
            activated = data.activated,
            semiPersistent = data.semiPersistent
        };

        if (index == -1)
        {
            persistentBoolItems.Add(copy);
        }
        else
        {
            persistentBoolItems[index] = copy;
        }
    }

    /// <summary>
    /// Saves or updates a <see cref="PersistentIntData"/> entry by scene name and id.
    /// </summary>
    public void SaveMyState(PersistentIntData data)
    {
        if (data == null) return;

        int index = FindIntIndex(data);
        PersistentIntData copy = new PersistentIntData
        {
            id = data.id,
            sceneName = data.sceneName,
            value = data.value,
            semiPersistent = data.semiPersistent
        };

        if (index == -1)
        {
            persistentIntItems.Add(copy);
        }
        else
        {
            persistentIntItems[index] = copy;
        }
    }

    /// <summary>
    /// Finds a previously saved <see cref="PersistentBoolData"/> matching <paramref name="query"/>.
    /// </summary>
    public PersistentBoolData FindMyState(PersistentBoolData query)
    {
        if (query == null) return null;
        int index = FindBoolIndex(query);
        return index == -1 ? null : persistentBoolItems[index];
    }

    /// <summary>
    /// Finds a previously saved <see cref="PersistentIntData"/> matching <paramref name="query"/>.
    /// </summary>
    public PersistentIntData FindMyState(PersistentIntData query)
    {
        if (query == null) return null;
        int index = FindIntIndex(query);
        return index == -1 ? null : persistentIntItems[index];
    }

    /// <summary>
    /// Resets all <c>semiPersistent</c> bool and int items back to their default state (used on death and bench rest).
    /// </summary>
    public void ResetSemiPersistentItems()
    {
        for (int i = 0; i < persistentBoolItems.Count; i++)
        {
            if (persistentBoolItems[i].semiPersistent)
            {
                persistentBoolItems[i].activated = false;
            }
        }

        for (int i = 0; i < persistentIntItems.Count; i++)
        {
            if (persistentIntItems[i].semiPersistent)
            {
                persistentIntItems[i].value = -1;
            }
        }
    }

    /// <summary>
    /// Records the active bench respawn target for subsequent death reloads.
    /// </summary>
    public void SetBenchRespawn(string markerName, string sceneName, bool facingRight, MapZone mapZone)
    {
        RespawnMarkerName = string.IsNullOrEmpty(markerName) ? "Spawn_Default" : markerName;
        RespawnScene = string.IsNullOrEmpty(sceneName) ? SceneNames.DefaultRoom : sceneName;
        RespawnType = 1;
        RespawnFacingRight = facingRight;
        RespawnMapZone = mapZone;
    }

    /// <summary>
    /// Records a non-bench spawn marker respawn target.
    /// </summary>
    public void SetSpawnRespawn(string markerName, string sceneName, bool facingRight, MapZone mapZone)
    {
        RespawnMarkerName = string.IsNullOrEmpty(markerName) ? "Spawn_Default" : markerName;
        RespawnScene = string.IsNullOrEmpty(sceneName) ? SceneNames.DefaultRoom : sceneName;
        RespawnType = 0;
        RespawnFacingRight = facingRight;
        RespawnMapZone = mapZone;
    }

    /// <summary>
    /// Marks <paramref name="sceneName"/> as visited in the current session.
    /// </summary>
    public void MarkSceneVisited(string sceneName)
    {
        if (!string.IsNullOrEmpty(sceneName))
        {
            scenesVisited.Add(sceneName);
        }
    }

    /// <summary>
    /// Returns whether <paramref name="sceneName"/> has been visited in the current session.
    /// </summary>
    public bool HasVisitedScene(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName) && scenesVisited.Contains(sceneName);
    }

    /// <summary>
    /// Marks <paramref name="zone"/> as visited in the current session.
    /// </summary>
    public void MarkMapZoneVisited(MapZone zone)
    {
        visitedMapZones.Add(zone);
    }

    /// <summary>
    /// Returns whether <paramref name="zone"/> has been visited in the current session.
    /// </summary>
    public bool HasVisitedMapZone(MapZone zone)
    {
        return visitedMapZones.Contains(zone);
    }

    /// <summary>
    /// Reads a cross-scene global boolean flag (e.g. shared shortcut hatch or veil-gate state).
    /// </summary>
    public bool GetGlobalBool(string flagId)
    {
        if (string.IsNullOrEmpty(flagId)) return false;
        PersistentBoolData saved = FindMyState(new PersistentBoolData
        {
            id = flagId,
            sceneName = "GLOBAL"
        });
        return saved != null && saved.activated;
    }

    /// <summary>
    /// Attempts to read a cross-scene global boolean flag, distinguishing unset flags from explicit <c>false</c>.
    /// </summary>
    public bool TryGetGlobalBool(string flagId, out bool value)
    {
        value = false;
        if (string.IsNullOrEmpty(flagId)) return false;
        PersistentBoolData saved = FindMyState(new PersistentBoolData
        {
            id = flagId,
            sceneName = "GLOBAL"
        });
        if (saved == null) return false;
        value = saved.activated;
        return true;
    }

    /// <summary>
    /// Writes a cross-scene global boolean flag into <see cref="SceneData"/>.
    /// </summary>
    public void SetGlobalBool(string flagId, bool value, bool semiPersistent = false)
    {
        if (string.IsNullOrEmpty(flagId)) return;
        SaveMyState(new PersistentBoolData
        {
            id = flagId,
            sceneName = "GLOBAL",
            activated = value,
            semiPersistent = semiPersistent
        });
    }

    private void SetupNewSceneData()
    {
        persistentBoolItems = new List<PersistentBoolData>();
        persistentIntItems = new List<PersistentIntData>();
        scenesVisited.Clear();
        visitedMapZones.Clear();
        CurrentMapZone = null;
        RespawnScene = SceneNames.DefaultRoom;
        RespawnMarkerName = "Spawn_Default";
        RespawnType = 0;
        RespawnFacingRight = false;
        RespawnMapZone = MapZone.GlowcapCaverns;
        BonusMaxMasks = 0;
    }

    private int FindBoolIndex(PersistentBoolData data)
    {
        for (int i = 0; i < persistentBoolItems.Count; i++)
        {
            if (string.Equals(persistentBoolItems[i].sceneName, data.sceneName, StringComparison.OrdinalIgnoreCase)
                && persistentBoolItems[i].id == data.id)
            {
                return i;
            }
        }
        return -1;
    }

    private int FindIntIndex(PersistentIntData data)
    {
        for (int i = 0; i < persistentIntItems.Count; i++)
        {
            if (string.Equals(persistentIntItems[i].sceneName, data.sceneName, StringComparison.OrdinalIgnoreCase)
                && persistentIntItems[i].id == data.id)
            {
                return i;
            }
        }
        return -1;
    }
}
