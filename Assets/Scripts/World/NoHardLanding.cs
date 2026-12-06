using UnityEngine;

/// <summary>
/// Marker component preventing hard-landing stagger when landing on specific surfaces.
/// </summary>
public class NoHardLanding : MonoBehaviour
{
    /// <summary>Whether hard-landing suppression is currently active.</summary>
    public bool active = true;
}

