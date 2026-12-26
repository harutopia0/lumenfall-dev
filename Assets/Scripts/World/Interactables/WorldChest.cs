using System.Collections;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Slash-opened world chest matching export_alt <c>Chest Control</c> FSM:
/// persists via <see cref="PersistentBoolItem"/>, swaps closed/opened visuals with a pop,
/// spawns pooled <see cref="LumenOrb_Pickup"/> orbs, optionally heals 1 mask, and can reveal an item pickup.
/// </summary>
public class WorldChest : MonoBehaviour, IBreakable
{
    [Header("Visuals")]
    [SerializeField] private GameObject closedVisual;
    [SerializeField] private GameObject openedVisual;
    [SerializeField] private Animator chestAnimator;
    [SerializeField] private GameObject openBurstVisual;
    [SerializeField] private GameObject idleGlowVisual;
    [SerializeField] private Collider2D chestCollider;

    [Header("Rewards (No Geo Currency)")]
    [SerializeField] private GameObject lumenOrbPrefab;
    [SerializeField] private int lumenOrbCount = 12;
    [SerializeField] private int lumenPerOrb = 5;
    [SerializeField] private float orbSpawnInterval = 0.03f;
    [SerializeField] private bool healOneMaskIfDamaged = true;
    [SerializeField] private GameObject optionalContainedPickup;

    [Header("Feedback")]
    [SerializeField] private SoundCue openSoundCue;
    [SerializeField] private CameraShakeCue openShake = CameraShakeCue.Small;

    [Header("Gizmos")]
    [SerializeField] private bool showGizmos = true;

#if UNITY_EDITOR
    private static GUIStyle cachedGizmoLabelStyle;
#endif

    private bool isOpened;
    private float popTimer;
    private float burstTimer;
    private Vector3 openedBaseScale = Vector3.one;
    private SpriteRenderer idleGlowRenderer;
    private float idleGlowBaseAlpha = 0.22f;

    public bool IsOpened => isOpened;
    public bool IsBroken => isOpened;

    private void Awake()
    {
        if (chestCollider == null) chestCollider = GetComponent<Collider2D>();
        if (openedVisual != null)
        {
            openedBaseScale = openedVisual.transform.localScale;
        }
        if (idleGlowVisual != null)
        {
            idleGlowRenderer = idleGlowVisual.GetComponent<SpriteRenderer>();
            if (idleGlowRenderer != null)
            {
                idleGlowBaseAlpha = idleGlowRenderer.color.a > 0.001f ? idleGlowRenderer.color.a : 0.22f;
            }
        }

        if (TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = isOpened;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                if (val) ApplyOpenedVisualsImmediate();
            };
        }

        if (!isOpened)
        {
            if (closedVisual != null) closedVisual.SetActive(true);
            if (openedVisual != null) openedVisual.SetActive(false);
            if (idleGlowVisual != null) idleGlowVisual.SetActive(true);
        }
    }

    private void Update()
    {
        if (!isOpened && idleGlowRenderer != null)
        {
            Color c = idleGlowRenderer.color;
            c.a = idleGlowBaseAlpha * (0.75f + 0.25f * Mathf.Sin(Time.time * 2.5f));
            idleGlowRenderer.color = c;
        }

        if (popTimer > 0f && openedVisual != null)
        {
            popTimer = Mathf.Max(0f, popTimer - Time.deltaTime);
            float t = 1f - (popTimer / 0.18f);
            float scaleMult = 1f + Mathf.Sin(t * Mathf.PI) * 0.14f;
            openedVisual.transform.localScale = openedBaseScale * scaleMult;
        }

        if (burstTimer > 0f && openBurstVisual != null)
        {
            burstTimer = Mathf.Max(0f, burstTimer - Time.deltaTime);
            if (burstTimer <= 0f)
            {
                openBurstVisual.SetActive(false);
            }
        }
    }

    public void Configure(GameObject orbPrefab, int orbCount = 12, bool healMask = true, GameObject containedPickup = null)
    {
        lumenOrbPrefab = orbPrefab;
        lumenOrbCount = orbCount;
        healOneMaskIfDamaged = healMask;
        optionalContainedPickup = containedPickup;
    }

    public BreakHitResult TryHit(in BreakHitInfo hit)
    {
        if (isOpened) return BreakHitResult.Ignored;
        if (!BreakRequirementUtility.IsNailSource(hit.Source)) return BreakHitResult.Rejected;

        Player attackerPlayer = hit.Attacker != null ? hit.Attacker.GetComponent<Player>() : null;
        OpenChest(attackerPlayer);
        return BreakHitResult.Broken;
    }

    public void Break(Vector2 hitPoint, Vector2 hitDirection)
    {
        TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, hitPoint, hitDirection));
    }

    private void OpenChest(Player player)
    {
        if (isOpened) return;
        isOpened = true;
        ApplyOpenedVisualsImmediate(playOpenAnimation: true);
        popTimer = 0.18f;
        if (openBurstVisual != null)
        {
            openBurstVisual.SetActive(true);
            burstTimer = 0.40f;
        }

        if (openSoundCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(openSoundCue, transform.position);
        }

        EventBus.Publish(new HitStopRequestedEvent(0.03f, 0f, 0.04f, 0.04f));
        if (openShake != CameraShakeCue.Custom)
        {
            EventBus.Publish(new CameraShakeEvent(openShake));
        }

        if (player == null)
        {
            player = FindAnyObjectByType<Player>(FindObjectsInactive.Exclude);
        }

        if (healOneMaskIfDamaged && player != null && player.health != null && player.health.CanHeal())
        {
            player.health.Heal(1);
        }

        SpawnRewardOrbs(player);

        if (optionalContainedPickup != null)
        {
            optionalContainedPickup.SetActive(true);
        }
    }

    private void SpawnRewardOrbs(Player targetPlayer)
    {
        if (lumenOrbPrefab == null || lumenOrbCount <= 0) return;

        if (Application.isPlaying && isActiveAndEnabled && orbSpawnInterval > 0.001f)
        {
            StartCoroutine(SpawnRewardOrbsCo(targetPlayer));
            return;
        }

        for (int i = 0; i < lumenOrbCount; i++)
        {
            SpawnSingleRewardOrb(targetPlayer);
        }
    }

    private IEnumerator SpawnRewardOrbsCo(Player targetPlayer)
    {
        WaitForSeconds wait = new WaitForSeconds(orbSpawnInterval);
        for (int i = 0; i < lumenOrbCount; i++)
        {
            SpawnSingleRewardOrb(targetPlayer);
            if (i + 1 < lumenOrbCount)
            {
                yield return wait;
            }
        }
    }

    private void SpawnSingleRewardOrb(Player targetPlayer)
    {
        Vector3 spawnPos = transform.position + new Vector3(Random.Range(-0.25f, 0.25f), 0.35f, 0f);
        GameObject go = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(lumenOrbPrefab, spawnPos, Quaternion.identity)
            : Instantiate(lumenOrbPrefab, spawnPos, Quaternion.identity);

        if (go != null && go.TryGetComponent(out LumenOrb_Pickup orb))
        {
            float angleDeg = Random.Range(55f, 125f);
            float speed = Random.Range(11f, 18f);
            Vector2 vel = new Vector2(Mathf.Cos(angleDeg * Mathf.Deg2Rad), Mathf.Sin(angleDeg * Mathf.Deg2Rad)) * speed;
            orb.Launch(vel, lumenPerOrb, targetPlayer);
        }
    }

    private void ApplyOpenedVisualsImmediate(bool playOpenAnimation = false)
    {
        isOpened = true;
        if (closedVisual != null) closedVisual.SetActive(false);
        if (idleGlowVisual != null) idleGlowVisual.SetActive(false);
        if (openedVisual != null) openedVisual.SetActive(true);
        if (chestCollider != null) chestCollider.enabled = false;
        if (chestAnimator != null)
        {
            chestAnimator.Play(playOpenAnimation ? "Open" : "Opened", 0, 0f);
        }
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;
        DrawChestGizmos(selected: false);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;
        DrawChestGizmos(selected: true);
    }

    private void DrawChestGizmos(bool selected)
    {
        Color baseColor = new Color(1f, 0.70f, 0.18f, 1f);
        Color wireColor = new Color(baseColor.r, baseColor.g, baseColor.b, selected ? 1f : 0.9f);
        Color fillColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0.16f);

        Collider2D col = chestCollider != null ? chestCollider : GetComponent<Collider2D>();
        Vector3 center = TriggerGizmoDrawer.DrawTriggerGizmo(transform, col, wireColor, fillColor, selected, null, wireColor);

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
            string labelText = optionalContainedPickup != null
                ? $"[CHEST] {gameObject.name}\n({lumenOrbCount} orbs + {optionalContainedPickup.name})"
                : $"[CHEST] {gameObject.name}\n({lumenOrbCount} orbs)";
            float halfHeight = col != null ? col.bounds.extents.y : 0.5f;
            Vector3 labelPos = center + Vector3.up * (halfHeight + 0.55f);
            UnityEditor.Handles.Label(labelPos, labelText, cachedGizmoLabelStyle);
        }
#endif
    }
}
