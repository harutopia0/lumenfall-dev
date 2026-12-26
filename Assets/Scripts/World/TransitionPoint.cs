using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using Lumenfall.Core;

/// <summary>
/// Scene transition trigger replacing <c>LumenGate</c>, supporting
/// directional pushback guards, pit-entry offsets, door interaction, and per-gate audio/respawn metadata.
/// </summary>
public class TransitionPoint : MonoBehaviour
{
    public static readonly List<TransitionPoint> TransitionPoints = new List<TransitionPoint>();
    public static TransitionPoint LastEntered { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticRegistry()
    {
        TransitionPoints.Clear();
        LastEntered = null;
    }

    [Header("Door Settings")]
    [Tooltip("When true, requires pressing Up while overlapping instead of auto-triggering on touch.")]
    public bool isADoor;
    [Tooltip("When true, keeps the player stationary instead of stepping out of a Door transition.")]
    public bool dontWalkOutOfDoor;

    [Header("Optional Door Prompt UI")]
    [SerializeField] private PromptMarker doorPromptMarker;
    [SerializeField] private string doorPromptActionText = "ENTER";

    [Header("Gate Entry")]
    [Tooltip("Extra delay in seconds after fade-in starts before player entry movement begins.")]
    public float entryDelay;
    [Tooltip("Forces right-facing entry (e.g. leaping out of bottom pit rims).")]
    public bool alwaysEnterRight;
    [Tooltip("Forces left-facing entry.")]
    public bool alwaysEnterLeft;
    [Tooltip("Forces hard-landing recovery when entering from a Top pit gate.")]
    public bool hardLandOnExit;

    [Header("Destination")]
    public string targetScene;
    public string entryPoint;
    public Vector2 entryOffset;
    public bool alwaysUnloadUnusedAssets;
    public bool nonHazardGate;

    [Header("Respawn & Audio")]
    public Transform respawnMarker;
    public AudioMixerSnapshot atmosSnapshot;
    public AudioMixerSnapshot enviroSnapshot;
    public AudioMixerSnapshot actorSnapshot;
    public AudioMixerSnapshot musicSnapshot;
    public bool customFade;

    [Header("Gizmos")]
    [Tooltip("Toggles always-visible gate wireframe, respawn link, and destination label in the Scene view.")]
    [SerializeField] private bool showGizmos = true;

    private bool isTransitioning;

#if UNITY_EDITOR
    private static GUIStyle cachedGizmoLabelStyle;
#endif

    private void OnValidate()
    {
#if UNITY_EDITOR
        if (isADoor && doorPromptMarker != null)
        {
            doorPromptMarker.SetActionLabel(doorPromptActionText);
        }
#endif
    }

    private void Start()
    {
        if (doorPromptMarker != null)
        {
            doorPromptMarker.SetActionLabel(doorPromptActionText);
            doorPromptMarker.HideImmediate();
        }
    }

    private void OnEnable()
    {
        if (!TransitionPoints.Contains(this))
        {
            TransitionPoints.Add(this);
        }
    }

    private void OnDisable()
    {
        TransitionPoints.Remove(this);
        isTransitioning = false;
    }

    /// <summary>
    /// Infers the <see cref="GatePosition"/> from <see cref="isADoor"/> or the GameObject name (<c>left1</c>, <c>right1</c>, <c>top1</c>, <c>bot1</c>).
    /// </summary>
    public GatePosition GetGatePosition()
    {
        if (isADoor) return GatePosition.Door;

        string lowerName = gameObject.name.ToLowerInvariant();
        if (lowerName.Contains("top")) return GatePosition.Top;
        if (lowerName.Contains("bot")) return GatePosition.Bottom;
        if (lowerName.Contains("left")) return GatePosition.Left;
        if (lowerName.Contains("right")) return GatePosition.Right;
        return GatePosition.Unknown;
    }

    /// <summary>
    /// Attempts to activate a <see cref="isADoor"/> transition when the player presses Up inside its trigger.
    /// </summary>
    public bool TryTriggerDoor(Player player)
    {
        if (!isADoor || isTransitioning || player == null) return false;
        if (SceneTransitionManager.HasInstance && SceneTransitionManager.Instance.IsTransitioning) return false;
        if (player.IsInSceneTransition || player.health == null || player.health.IsDead) return false;
        if (player.IsHurt || player.IsKnocked) return false;
        if (string.IsNullOrEmpty(targetScene)) return false;

        if (doorPromptMarker != null)
        {
            doorPromptMarker.Hide();
        }

        BeginTransition(player);
        return true;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Player player = collision.GetComponent<Player>() ?? collision.GetComponentInParent<Player>();
        if (player == null) return;

        if (isADoor)
        {
            player.SetNearDoor(true, this);
            if (doorPromptMarker != null && !player.IsInSceneTransition)
            {
                doorPromptMarker.SetActionLabel(doorPromptActionText);
                doorPromptMarker.Show();
            }
            return;
        }

        TryDoTransition(player);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (isADoor) return;

        Player player = collision.GetComponent<Player>() ?? collision.GetComponentInParent<Player>();
        if (player != null)
        {
            TryDoTransition(player);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!isADoor) return;

        Player player = collision.GetComponent<Player>() ?? collision.GetComponentInParent<Player>();
        if (player != null)
        {
            player.SetNearDoor(false, this);
            if (doorPromptMarker != null)
            {
                doorPromptMarker.Hide();
            }
        }
    }

    private void TryDoTransition(Player player)
    {
        if (isTransitioning || player == null || player.IsInSceneTransition) return;
        if (SceneTransitionManager.HasInstance && SceneTransitionManager.Instance.IsTransitioning) return;
        if (player.health == null || player.health.IsDead) return;
        if (string.IsNullOrEmpty(targetScene)) return;

        GatePosition gatePos = GetGatePosition();

        if (player.IsHurt || player.IsKnocked)
        {
            ApplyPushback(player, gatePos);
            return;
        }

        if (gatePos == GatePosition.Left &&
            player.facingDirection == FacingDirection.Right &&
            (player.rb == null || player.rb.linearVelocity.x >= -0.05f))
        {
            ApplyPushback(player, gatePos);
            return;
        }

        if (gatePos == GatePosition.Right &&
            player.facingDirection == FacingDirection.Left &&
            (player.rb == null || player.rb.linearVelocity.x <= 0.05f))
        {
            ApplyPushback(player, gatePos);
            return;
        }

        if (gatePos == GatePosition.Top && player.rb != null && player.rb.linearVelocity.y < -0.05f)
        {
            return;
        }

        if (gatePos == GatePosition.Bottom && player.rb != null && player.rb.linearVelocity.y > 0.05f)
        {
            return;
        }

        BeginTransition(player);
    }

    private void ApplyPushback(Player player, GatePosition gatePos)
    {
        Collider2D gateCollider = GetComponent<Collider2D>();
        Collider2D heroCollider = player.GetComponent<Collider2D>();

        if (gateCollider != null && heroCollider != null)
        {
            Bounds gateBounds = gateCollider.bounds;
            Bounds heroBounds = heroCollider.bounds;
            Vector3 shift = Vector3.zero;

            if (gatePos == GatePosition.Left || gatePos == GatePosition.Right)
            {
                if (player.rb != null)
                {
                    player.rb.linearVelocity = new Vector2(0f, player.rb.linearVelocity.y);
                }

                float dx = gatePos == GatePosition.Right
                    ? gateBounds.min.x - heroBounds.max.x
                    : gateBounds.max.x - heroBounds.min.x;
                shift = new Vector3(dx, 0f, 0f);
            }
            else if (gatePos == GatePosition.Top || gatePos == GatePosition.Bottom)
            {
                if (player.rb != null)
                {
                    player.rb.linearVelocity = new Vector2(player.rb.linearVelocity.x, 0f);
                }

                float dy = gatePos == GatePosition.Top
                    ? gateBounds.min.y - heroBounds.max.y
                    : gateBounds.max.y - heroBounds.min.y;
                shift = new Vector3(0f, dy, 0f);
            }

            player.transform.Translate(shift, Space.World);
            if (player.rb != null)
            {
                player.rb.position = player.transform.position;
            }
            Physics2D.SyncTransforms();
            return;
        }

        Vector3 pos = player.transform.position;
        const float horizontalNudge = 0.25f;
        const float verticalNudge = 0.25f;

        switch (gatePos)
        {
            case GatePosition.Left:
                pos.x += horizontalNudge;
                break;
            case GatePosition.Right:
                pos.x -= horizontalNudge;
                break;
            case GatePosition.Top:
                pos.y -= verticalNudge;
                break;
            case GatePosition.Bottom:
                pos.y += verticalNudge;
                break;
        }

        player.transform.position = pos;
        if (player.rb != null)
        {
            player.rb.position = pos;
        }
        Physics2D.SyncTransforms();
    }

    private void BeginTransition(Player player)
    {
        isTransitioning = true;
        LastEntered = this;

        if (!nonHazardGate && respawnMarker != null)
        {
            player.SetHazardRespawn(respawnMarker.position);
        }

        EventBus.Publish(new SceneTransitionEvent(
            targetScene,
            entryPoint,
            GetGatePosition(),
            entryDelay,
            customFade,
            alwaysUnloadUnusedAssets,
            atmosSnapshot,
            musicSnapshot));
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;
        DrawGateGizmos(selected: false);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;
        DrawGateGizmos(selected: true);
    }

    private void DrawGateGizmos(bool selected)
    {
        Color baseColor = isADoor
            ? new Color(0.85f, 0.35f, 1f, 1f)
            : new Color(1f, 0.55f, 0.1f, 1f);

        Color wireColor = new Color(baseColor.r, baseColor.g, baseColor.b, selected ? 1f : 0.9f);
        Color fillColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0.16f);
        Color lineColor = new Color(baseColor.r, baseColor.g, baseColor.b, selected ? 0.95f : 0.7f);

        Collider2D col = GetComponent<Collider2D>();
        Vector3 center = TriggerGizmoDrawer.DrawTriggerGizmo(
            transform,
            col,
            wireColor,
            fillColor,
            selected,
            respawnMarker,
            lineColor);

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

            string prefix = isADoor ? $"[DOOR] {gameObject.name}" : gameObject.name;
            string labelText;
            if (!string.IsNullOrEmpty(targetScene))
            {
                string dest = string.IsNullOrEmpty(entryPoint) ? targetScene : $"{targetScene} -> {entryPoint}";
                labelText = $"{prefix}\n-> {dest}";
            }
            else
            {
                labelText = $"{prefix}\n(unlinked)";
            }

            float halfHeight = col != null ? col.bounds.extents.y : 0.5f;
            Vector3 labelPos = center + Vector3.up * (halfHeight + 0.55f);
            UnityEditor.Handles.Label(labelPos, labelText, cachedGizmoLabelStyle);
        }
#endif
    }
}
