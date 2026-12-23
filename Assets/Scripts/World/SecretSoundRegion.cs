using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Invisible one-shot trigger region that plays the secret discovery chime once and persists via <see cref="PersistentBoolItem"/>.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class SecretSoundRegion : MonoBehaviour
{
    [SerializeField] private SoundCue secretDiscoveredCue;

    private bool hasTriggered;
    private int playerLayer = -1;

    public bool HasTriggered => hasTriggered;

    private void Awake()
    {
        playerLayer = LayerMask.NameToLayer("Player");

        if (TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = hasTriggered;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                if (val)
                {
                    hasTriggered = true;
                }
            };
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasTriggered || !IsPlayerCollider(other)) return;

        hasTriggered = true;
        if (secretDiscoveredCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(secretDiscoveredCue);
        }
    }

    private bool IsPlayerCollider(Collider2D other)
    {
        if (other == null) return false;
        if (other.GetComponentInParent<Player>() != null) return true;
        if (other.CompareTag("Player")) return true;
        return playerLayer >= 0 && other.gameObject.layer == playerLayer;
    }
}
