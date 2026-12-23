using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Trigger volume that closes or opens one or more linked <see cref="ShortcutGate"/>s when the player enters
/// (e.g. sealing the TS19 finale hatch behind the player upon dropping into the chamber).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ShortcutGateTrigger : MonoBehaviour
{
    public enum GateTriggerAction
    {
        Close = 0,
        Open = 1
    }

    [Header("Trigger Target")]
    [SerializeField] private GateTriggerAction action = GateTriggerAction.Close;
    [SerializeField] private ShortcutGate[] targetGates;
    [SerializeField] private bool triggerOnce = true;

    [Header("Cross-Scene Persistence (Optional)")]
    [SerializeField] private string setGlobalFlagKey = "";

    private bool hasTriggered;

    public GateTriggerAction Action => action;
    public bool HasTriggered => hasTriggered;

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null && !col.isTrigger)
        {
            col.isTrigger = true;
        }
    }

    /// <summary>
    /// Configures trigger behavior programmatically (for tests or runtime spawning).
    /// </summary>
    public void Configure(GateTriggerAction triggerAction, ShortcutGate[] gates, bool once = true, string globalFlagKey = "")
    {
        action = triggerAction;
        targetGates = gates;
        triggerOnce = once;
        setGlobalFlagKey = globalFlagKey;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggerOnce && hasTriggered) return;
        if (!IsPlayer(other)) return;

        hasTriggered = true;

        if (!string.IsNullOrEmpty(setGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(setGlobalFlagKey, true);
        }

        if (targetGates == null) return;
        for (int i = 0; i < targetGates.Length; i++)
        {
            ShortcutGate gate = targetGates[i];
            if (gate == null) continue;

            if (action == GateTriggerAction.Close)
            {
                gate.Close(immediate: false);
            }
            else
            {
                gate.Open(immediate: false);
            }
        }
    }

    private static bool IsPlayer(Collider2D other)
    {
        if (other == null) return false;
        if (other.CompareTag("Player")) return true;
        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player")) return true;
        return other.GetComponentInParent<Player>() != null;
    }

    private void OnDrawGizmos()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            Color c = action == GateTriggerAction.Close
                ? new Color(1f, 0.45f, 0.15f, 0.22f)
                : new Color(0.2f, 0.85f, 1f, 0.22f);
            Gizmos.color = c;
            Gizmos.DrawCube(box.bounds.center, box.bounds.size);
            Gizmos.color = new Color(c.r, c.g, c.b, 0.85f);
            Gizmos.DrawWireCube(box.bounds.center, box.bounds.size);
        }

        if (targetGates != null)
        {
            Gizmos.color = new Color(1f, 0.7f, 0.2f, 0.8f);
            for (int i = 0; i < targetGates.Length; i++)
            {
                if (targetGates[i] != null)
                {
                    Gizmos.DrawLine(transform.position, targetGates[i].transform.position);
                }
            }
        }
    }
}
