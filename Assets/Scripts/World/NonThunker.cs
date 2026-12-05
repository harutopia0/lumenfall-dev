using UnityEngine;

/// <summary>
/// Marker component preventing melee nail terrain-thunk sparks and recoil on specific colliders.
/// </summary>
public class NonThunker : MonoBehaviour
{
    /// <summary>Whether terrain-thunk suppression is currently active.</summary>
    public bool active = true;
}

