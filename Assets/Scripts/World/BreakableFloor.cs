using UnityEngine;
using Lumenfall.Core;

public class BreakableFloor : MonoBehaviour, IBreakable
{
    [Header("Break Effects")]
    [SerializeField] private GameObject breakVfxPrefab;
    [SerializeField] private SoundCue breakSoundCue;
    [SerializeField] private bool disableColliderOnBreak = true;
    [SerializeField] private bool destroyGameObjectOnBreak = false;

    private Collider2D col;
    private SpriteRenderer sr;
    private bool isBroken;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();

        if (TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = isBroken;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                if (!val) return;
                isBroken = true;
                ApplyBrokenVisualState();
            };
        }
    }

    private void ApplyBrokenVisualState()
    {
        if (disableColliderOnBreak && col != null)
        {
            col.enabled = false;
        }

        if (sr != null)
        {
            sr.enabled = false;
        }
    }

    public void Break(Vector2 hitPoint, Vector2 hitDirection)
    {
        if (isBroken) return;
        isBroken = true;

        if (breakSoundCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(breakSoundCue, transform.position);
        }

        if (breakVfxPrefab != null)
        {
            if (PoolManager.HasInstance)
            {
                PoolManager.Instance.Spawn(breakVfxPrefab, transform.position, Quaternion.identity);
            }
            else
            {
                Instantiate(breakVfxPrefab, transform.position, Quaternion.identity);
            }
        }

        if (disableColliderOnBreak && col != null)
        {
            col.enabled = false;
        }

        if (sr != null)
        {
            sr.enabled = false;
        }

        if (destroyGameObjectOnBreak)
        {
            Destroy(gameObject, 0.1f);
        }
    }
}
