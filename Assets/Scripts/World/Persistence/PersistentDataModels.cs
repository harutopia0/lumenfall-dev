using System;

/// <summary>
/// High-level world region used for zone-change asset unloading and respawn metadata.
/// </summary>
public enum MapZone
{
    None = 0,
    Menu = 1,
    GlowcapCaverns = 2,
    TrefoilSanctum = 3,
    Ribhaven = 4
}

/// <summary>
/// Contract for scene objects that save and reset persistent state across scene transitions.
/// </summary>
public interface IPersistentItem
{
    void SaveState();
    void ResetState();
    string GetId();
    string GetSceneName();
    bool GetIsSemiPersistent();
}

/// <summary>
/// Serializable boolean state entry stored in <see cref="SceneData"/> per scene and object identifier.
/// </summary>
[Serializable]
public class PersistentBoolData
{
    public string id;
    public string sceneName;
    public bool activated;
    public bool semiPersistent;
}

/// <summary>
/// Serializable integer state entry stored in <see cref="SceneData"/> per scene and object identifier.
/// </summary>
[Serializable]
public class PersistentIntData
{
    public string id;
    public string sceneName;
    public int value;
    public bool semiPersistent;
}
