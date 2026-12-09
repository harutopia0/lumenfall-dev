using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Interactive resting bench that heals the player to full,
/// records the bench as the active respawn point, and resets semi-persistent world items.
/// </summary>
public class RestBench : MonoBehaviour
{
    [Header("Bench Pose")]
    [SerializeField] private Transform sitAnchor;
    [SerializeField] private Vector2 sitOffset = new Vector2(0f, 0.78f);
    [SerializeField] private bool sitFacingRight = true;

    [Header("Optional Prompt UI")]
    [SerializeField] private PromptMarker promptMarker;
    [SerializeField] private string promptActionText = "REST";
    [SerializeField] private string promptKeyText = "";
    [SerializeField] private GameObject promptObject;

    [Header("Gizmos")]
    [Tooltip("Toggles always-visible bench wireframe, sit anchor preview, and label in the Scene view.")]
    [SerializeField] private bool showGizmos = true;

#if UNITY_EDITOR
    private static GUIStyle cachedGizmoLabelStyle;
#endif

    public PromptMarker PromptMarker => promptMarker;
    public Vector2 SitOffset => sitOffset;

    private void Start()
    {
        if (promptMarker != null)
        {
            promptMarker.SetActionLabel(promptActionText);
            promptMarker.SetKeyLabel(promptKeyText);
            promptMarker.HideImmediate();
        }

        if (promptObject != null)
        {
            promptObject.SetActive(false);
        }
    }

    /// <summary>
    /// Shows or hides the world-space bench interaction prompt.
    /// </summary>
    public void SetPromptVisible(bool visible)
    {
        if (promptMarker != null)
        {
            if (visible)
            {
                promptMarker.SetActionLabel(promptActionText);
                promptMarker.SetKeyLabel(promptKeyText);
                promptMarker.Show();
            }
            else
            {
                promptMarker.Hide();
            }
        }

        if (promptObject != null)
        {
            promptObject.SetActive(visible);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Player player = collision.GetComponent<Player>() ?? collision.GetComponentInParent<Player>();
        if (player == null) return;

        player.SetNearBench(true, this);
        if (!player.IsSittingOnBench && !player.IsInSceneTransition)
        {
            SetPromptVisible(true);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        Player player = collision.GetComponent<Player>() ?? collision.GetComponentInParent<Player>();
        if (player == null) return;

        player.SetNearBench(false, this);
        SetPromptVisible(false);
    }

    /// <summary>
    /// Sits the player on this bench, restores full masks, saves bench respawn, and resets semi-persistent objects.
    /// </summary>
    public bool TrySit(Player player)
    {
        if (player == null || player.IsInSceneTransition || player.IsSittingOnBench) return false;
        if (player.health == null || player.health.IsDead) return false;

        player.health.HealToFull();

        RoomSceneSettings settings = FindAnyObjectByType<RoomSceneSettings>(FindObjectsInactive.Exclude);
        MapZone zone = settings != null ? settings.mapZone : MapZone.GlowcapCaverns;

        RespawnMarker marker = GetComponent<RespawnMarker>();
        string markerName = marker != null ? marker.gameObject.name : gameObject.name;
        bool facingRight = marker != null ? marker.respawnFacingRight : sitFacingRight;

        SceneData.Instance.SetBenchRespawn(markerName, gameObject.scene.name, facingRight, zone);
        SceneData.Instance.ResetSemiPersistentItems();
        EventBus.Publish(new ResetSemiPersistentRequestedEvent());

        SetPromptVisible(false);
        player.EnterBench(this, respawnResting: false);
        return true;
    }

    /// <summary>
    /// Places the player directly into the bench resting pose when respawning after death.
    /// </summary>
    public void BeginRespawnAtBench(Player player)
    {
        if (player == null) return;
        player.EnterBench(this, respawnResting: true);
    }

    /// <summary>
    /// Returns the world-space anchor where the player's root is placed while sitting.
    /// </summary>
    public Vector3 GetSitPosition(Player player)
    {
        if (sitAnchor != null) return sitAnchor.position;
        return transform.position + (Vector3)sitOffset;
    }

    /// <summary>
    /// Returns the horizontal facing direction while seated on this bench.
    /// </summary>
    public FacingDirection GetSitFacingDirection()
    {
        return sitFacingRight ? FacingDirection.Right : FacingDirection.Left;
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;
        DrawBenchGizmos(selected: false);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;
        DrawBenchGizmos(selected: true);
    }

    private void DrawBenchGizmos(bool selected)
    {
        Color baseColor = new Color(0.25f, 0.85f, 1f, 1f);
        Color wireColor = new Color(baseColor.r, baseColor.g, baseColor.b, selected ? 1f : 0.9f);
        Color fillColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0.16f);

        Collider2D col = GetComponent<Collider2D>();
        Vector3 center = TriggerGizmoDrawer.DrawTriggerGizmo(
            transform,
            col,
            wireColor,
            fillColor,
            selected,
            null,
            wireColor);

        if (selected)
        {
            Vector3 sitPos = GetSitPosition(null);
            if ((sitPos - center).sqrMagnitude > 0.0001f)
            {
                Gizmos.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.65f);
                Gizmos.DrawLine(center, sitPos);
            }

            Gizmos.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.35f);
            Gizmos.DrawSphere(sitPos, 0.1f);
            Gizmos.color = wireColor;
            Gizmos.DrawWireSphere(sitPos, 0.14f);
        }

#if UNITY_EDITOR
        if (UnityEditor.SceneView.currentDrawingSceneView != null)
        {
            if (cachedGizmoLabelStyle == null)
            {
                cachedGizmoLabelStyle = new GUIStyle
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }

            cachedGizmoLabelStyle.normal.textColor = wireColor;

            bool hasPrompt = promptMarker != null || promptObject != null;
            string labelText = hasPrompt
                ? $"[BENCH] {gameObject.name}"
                : $"[BENCH] {gameObject.name}\n(no prompt)";

            float halfHeight = col != null ? col.bounds.extents.y : 0.5f;
            Vector3 labelPos = center + Vector3.up * (halfHeight + 0.55f);
            UnityEditor.Handles.Label(labelPos, labelText, cachedGizmoLabelStyle);
        }
#endif
    }
}
