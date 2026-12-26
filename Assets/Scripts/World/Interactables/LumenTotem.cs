using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Soul Totem equivalent matching export_alt soul_totem & soul_totem_infinite:
/// proximity glow wake/sleep (6u/7u), nail-hit orb bursts, 5-hit depletion with bench reset, or infinite mode.
/// </summary>
public class LumenTotem : MonoBehaviour, IBreakable
{
    [Header("Totem Capacity")]
    [SerializeField] private bool isInfinite = false;
    [SerializeField] private int maxHits = 5;
    [SerializeField] private int lumenPerHit = 11;
    [SerializeField] private int orbsMin = 6;
    [SerializeField] private int orbsMax = 8;
    [SerializeField] private float hitCooldown = 0.25f;

    [Header("Visuals & Sprites")]
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite depletedSprite;

    [Header("Proximity Glow (export_alt 6u / 7u)")]
    [SerializeField] private float wakeDistance = 6f;
    [SerializeField] private float sleepDistance = 7f;
    [SerializeField] private float glowFadeDuration = 1f;
    [SerializeField] private SpriteRenderer glowerRenderer;
    [SerializeField] private ParticleSystem ambientParticles;

    [Header("Pooled Orb & Audio")]
    [SerializeField] private GameObject lumenOrbPrefab;
    [SerializeField] private SoundCue awakeCue;
    [SerializeField] private SoundCue slashCue;

    [Header("Gizmos")]
    [SerializeField] private bool showGizmos = true;

#if UNITY_EDITOR
    private static GUIStyle cachedGizmoLabelStyle;
#endif

    private Player cachedPlayer;
    private int remainingHits;
    private float hitCooldownTimer;
    private float glowAlpha;
    private float targetGlowAlpha;
    private float hitFlashTimer;
    private Color bodyBaseColor = Color.white;
    private bool isAwake;
    private bool isDepleted;

    public bool IsInfinite => isInfinite;
    public int RemainingHits => remainingHits;
    public bool IsDepleted => isDepleted;
    public bool IsBroken => isDepleted;

    private void Awake()
    {
        if (bodyRenderer == null) bodyRenderer = GetComponent<SpriteRenderer>();
        if (bodyRenderer != null)
        {
            bodyBaseColor = bodyRenderer.color;
            if (idleSprite != null) bodyRenderer.sprite = idleSprite;
        }
        remainingHits = Mathf.Max(1, maxHits);
        glowAlpha = 0f;
        targetGlowAlpha = 0f;
        ApplyGlowAlpha(0f);
        SetParticlesEnabled(false);

        if (!isInfinite && TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.semiPersistent = true;
            persistentItem.OnGetSaveState += (ref bool val) => val = isDepleted;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                if (val)
                {
                    SetDepletedState(true);
                }
                else
                {
                    ResetTotem();
                }
            };
        }
    }

    private void OnEnable()
    {
        EventBus.Subscribe<ResetSemiPersistentRequestedEvent>(OnResetSemiPersistent);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<ResetSemiPersistentRequestedEvent>(OnResetSemiPersistent);
    }

    private void Update()
    {
        if (hitCooldownTimer > 0f)
        {
            hitCooldownTimer = Mathf.Max(0f, hitCooldownTimer - Time.deltaTime);
        }

        if (hitFlashTimer > 0f && bodyRenderer != null)
        {
            hitFlashTimer = Mathf.Max(0f, hitFlashTimer - Time.deltaTime);
            float t = hitFlashTimer / 0.08f;
            bodyRenderer.color = Color.Lerp(bodyBaseColor, new Color(1.5f, 1.5f, 1.5f, 1f), t);
        }

        if (!isDepleted)
        {
            if (cachedPlayer == null)
            {
                cachedPlayer = FindAnyObjectByType<Player>(FindObjectsInactive.Exclude);
            }

            if (cachedPlayer != null)
            {
                float dist = Vector2.Distance(transform.position, cachedPlayer.transform.position);
                if (!isAwake && dist <= wakeDistance)
                {
                    isAwake = true;
                    targetGlowAlpha = 1f;
                    SetParticlesEnabled(true);
                    if (awakeCue.IsValid && AudioManager.HasInstance)
                    {
                        AudioManager.Instance.PlayAtPosition(awakeCue, transform.position);
                    }
                }
                else if (isAwake && dist >= sleepDistance)
                {
                    isAwake = false;
                    targetGlowAlpha = 0f;
                    SetParticlesEnabled(false);
                }
            }
        }

        if (!Mathf.Approximately(glowAlpha, targetGlowAlpha))
        {
            float step = Time.deltaTime / Mathf.Max(0.05f, glowFadeDuration);
            glowAlpha = Mathf.MoveTowards(glowAlpha, targetGlowAlpha, step);
            ApplyGlowAlpha(glowAlpha);
        }
    }

    public BreakHitResult TryHit(in BreakHitInfo hit)
    {
        if (isDepleted) return BreakHitResult.Ignored;
        if (!BreakRequirementUtility.IsNailSource(hit.Source)) return BreakHitResult.Rejected;
        if (hitCooldownTimer > 0f) return BreakHitResult.Ignored;

        hitCooldownTimer = hitCooldown;

        if (slashCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(slashCue, transform.position);
        }

        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Small));
        hitFlashTimer = 0.08f;
        SpawnLumenOrbs(hit.Attacker != null ? hit.Attacker.GetComponent<Player>() : cachedPlayer);

        if (!isInfinite)
        {
            remainingHits = Mathf.Max(0, remainingHits - 1);
            if (remainingHits <= 0)
            {
                SetDepletedState(true);
                return BreakHitResult.Damaged;
            }
        }

        return BreakHitResult.Damaged;
    }

    public void Break(Vector2 hitPoint, Vector2 hitDirection)
    {
        TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, hitPoint, hitDirection));
    }

    /// <summary>
    /// Refills finite totem charges when resting at a bench or resetting semi-persistent items.
    /// </summary>
    public void ResetTotem()
    {
        isDepleted = false;
        remainingHits = Mathf.Max(1, maxHits);
        hitCooldownTimer = 0f;
        isAwake = false;
        if (bodyRenderer != null && idleSprite != null)
        {
            bodyRenderer.sprite = idleSprite;
        }
    }

    private void OnResetSemiPersistent(ResetSemiPersistentRequestedEvent _)
    {
        if (!isInfinite)
        {
            ResetTotem();
        }
    }

    private void SetDepletedState(bool depleted)
    {
        isDepleted = depleted;
        if (bodyRenderer != null)
        {
            Sprite target = depleted ? (depletedSprite != null ? depletedSprite : bodyRenderer.sprite)
                                     : (idleSprite != null ? idleSprite : bodyRenderer.sprite);
            bodyRenderer.sprite = target;
        }
        if (depleted)
        {
            isAwake = false;
            targetGlowAlpha = 0f;
            SetParticlesEnabled(false);
        }
    }

    private void SpawnLumenOrbs(Player targetPlayer)
    {
        int count = Random.Range(Mathf.Min(orbsMin, orbsMax), Mathf.Max(orbsMin, orbsMax) + 1);
        count = Mathf.Max(1, count);

        if (lumenOrbPrefab == null)
        {
            targetPlayer?.lumen?.GainLumen(lumenPerHit);
            return;
        }

        int perOrb = lumenPerHit / count;
        int remainder = lumenPerHit % count;

        for (int i = 0; i < count; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0f);
            Vector3 spawnPos = transform.position + offset;
            GameObject orbGo = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(lumenOrbPrefab, spawnPos, Quaternion.identity)
                : Instantiate(lumenOrbPrefab, spawnPos, Quaternion.identity);

            if (orbGo != null && orbGo.TryGetComponent<LumenOrb_Pickup>(out var orb))
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float speed = Random.Range(10f, 20f);
                Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                int amt = perOrb + (i < remainder ? 1 : 0);
                orb.Launch(vel, amt, targetPlayer);
            }
        }
    }

    private void ApplyGlowAlpha(float alpha)
    {
        if (glowerRenderer == null) return;
        Color c = glowerRenderer.color;
        c.a = Mathf.Clamp01(alpha);
        glowerRenderer.color = c;
    }

    private void SetParticlesEnabled(bool enabled)
    {
        if (ambientParticles == null) return;
        var emission = ambientParticles.emission;
        emission.enabled = enabled;
        if (enabled && !ambientParticles.isPlaying)
        {
            ambientParticles.Play();
        }
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;
        DrawTotemGizmos(selected: false);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;
        DrawTotemGizmos(selected: true);
    }

    private void DrawTotemGizmos(bool selected)
    {
        Color baseColor = new Color(0.45f, 0.92f, 1f, 1f);
        Color wireColor = new Color(baseColor.r, baseColor.g, baseColor.b, selected ? 1f : 0.9f);
        Color fillColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0.16f);

        Collider2D col = GetComponent<Collider2D>();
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
            string labelText = isInfinite
                ? $"[TOTEM:INF] {gameObject.name}"
                : $"[TOTEM:{maxHits}] {gameObject.name}";
            float halfHeight = col != null ? col.bounds.extents.y : 0.5f;
            Vector3 labelPos = center + Vector3.up * (halfHeight + 0.55f);
            UnityEditor.Handles.Label(labelPos, labelText, cachedGizmoLabelStyle);
        }
#endif
    }
}
