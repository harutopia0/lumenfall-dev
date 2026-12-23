using UnityEngine;

/// <summary>
/// Resets all player abilities to locked on test-scene entry so players can pick up
/// every skill pedestal from scratch without changing <c>Player.prefab</c> defaults.
/// </summary>
[DefaultExecutionOrder(-50)]
public class TestSceneAbilityResetter : MonoBehaviour
{
    private bool hasReset;

    private void Awake()
    {
        TryResetPlayerAbilities();
    }

    private void Start()
    {
        TryResetPlayerAbilities();
    }

    private void Update()
    {
        if (hasReset)
        {
            enabled = false;
            return;
        }
        TryResetPlayerAbilities();
    }

    private void TryResetPlayerAbilities()
    {
        if (hasReset) return;
        Player p = FindAnyObjectByType<Player>(FindObjectsInactive.Exclude);
        if (p == null || p.abilities == null) return;

        p.abilities.ResetAllAbilities();
        hasReset = true;
        enabled = false;
    }
}
