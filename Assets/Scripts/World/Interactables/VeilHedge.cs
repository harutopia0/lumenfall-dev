using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Shadow thorn hedge (Trefoil Sanctum 18) placed on the <c>Enemy</c> layer with no HP:
/// rejects nail strikes (clinks), blocks movement and Tier-1 dashes, and allows passage only
/// while the player executes an <c>Umbral Veil</c> shadow dash.
/// </summary>
public class VeilHedge : MonoBehaviour, IBreakable
{
    [Header("Colliders")]
    [SerializeField] private Collider2D blockingCollider;
    [SerializeField] private Collider2D passDetectorTrigger;

    [Header("Feedback & Cross-Scene Flag")]
    [SerializeField] private SoundCue passThroughCue;
    [SerializeField] private SoundCue repelCue;
    [SerializeField] private float repelSpeed = 9f;
    [SerializeField] private float repelDuration = 0.14f;
    [SerializeField] private string onPassGlobalFlagKey = "";

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer coreTendrilRenderer;
    [SerializeField] private Transform topCapVisual;
    [SerializeField] private Transform bottomCapVisual;
    [SerializeField] private ParticleSystem ambientWisps;

    private Player cachedPlayer;
    private float repelCooldownTimer;
    private bool passAudioPlayedThisDash;

    public bool IsBroken => false;
    public bool IsBlockingColliderEnabled => blockingCollider != null && blockingCollider.enabled;

    private void Awake()
    {
        if (blockingCollider == null)
        {
            Collider2D[] cols = GetComponents<Collider2D>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && !cols[i].isTrigger)
                {
                    blockingCollider = cols[i];
                    break;
                }
            }
        }
        FitVisualsToCollider();
    }

    private void FitVisualsToCollider()
    {
        if (!(blockingCollider is BoxCollider2D box)) return;
        float height = Mathf.Max(1f, box.size.y);
        float halfH = height * 0.5f;
        float centerY = box.offset.y;

        if (coreTendrilRenderer != null)
        {
            if (coreTendrilRenderer.drawMode == SpriteDrawMode.Tiled || coreTendrilRenderer.drawMode == SpriteDrawMode.Sliced)
            {
                coreTendrilRenderer.size = new Vector2(coreTendrilRenderer.size.x, height);
            }
            coreTendrilRenderer.transform.localPosition = new Vector3(box.offset.x, centerY, 0f);
        }
        if (topCapVisual != null) topCapVisual.localPosition = new Vector3(box.offset.x, centerY + halfH, 0f);
        if (bottomCapVisual != null) bottomCapVisual.localPosition = new Vector3(box.offset.x, centerY - halfH, 0f);
        if (ambientWisps != null)
        {
            var shape = ambientWisps.shape;
            Vector3 sc = shape.scale;
            sc.y = height;
            shape.scale = sc;
            ambientWisps.transform.localPosition = new Vector3(box.offset.x, centerY, 0f);
        }
    }

    public void Configure(string passFlagKey)
    {
        onPassGlobalFlagKey = passFlagKey;
    }

    public BreakHitResult TryHit(in BreakHitInfo hit)
    {
        return BreakHitResult.Rejected;
    }

    public void Break(Vector2 hitPoint, Vector2 hitDirection)
    {
        // Indestructible shadow hedge: nail strikes clink off harmlessly.
    }

    private void FixedUpdate()
    {
        if (repelCooldownTimer > 0f)
        {
            repelCooldownTimer = Mathf.Max(0f, repelCooldownTimer - Time.fixedDeltaTime);
        }

        if (cachedPlayer == null || !cachedPlayer.isActiveAndEnabled)
        {
            cachedPlayer = FindAnyObjectByType<Player>(FindObjectsInactive.Exclude);
        }

        if (blockingCollider == null) return;

        bool umbralActive = cachedPlayer != null && cachedPlayer.IsUmbralVeilDashing;
        if (umbralActive && blockingCollider.enabled)
        {
            blockingCollider.enabled = false;
            passAudioPlayedThisDash = false;
        }
        else if (!umbralActive && !blockingCollider.enabled)
        {
            blockingCollider.enabled = true;
            passAudioPlayedThisDash = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D other) => HandlePassCheck(other);
    private void OnTriggerStay2D(Collider2D other) => HandlePassCheck(other);

    private void OnCollisionEnter2D(Collision2D collision)
    {
        Player p = collision.collider.GetComponent<Player>() ?? collision.collider.GetComponentInParent<Player>();
        if (p == null || p.IsUmbralVeilDashing || repelCooldownTimer > 0f) return;

        repelCooldownTimer = 0.25f;
        float pushDir = p.transform.position.x < transform.position.x ? -1f : 1f;
        p.ReceiveKnockback(new Vector2(pushDir * repelSpeed, 2f), repelDuration);

        if (repelCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(repelCue, transform.position);
        }
    }

    private void HandlePassCheck(Collider2D other)
    {
        Player p = other.GetComponent<Player>() ?? other.GetComponentInParent<Player>();
        if (p == null) return;
        cachedPlayer = p;
        if (!p.IsUmbralVeilDashing) return;

        if (!string.IsNullOrEmpty(onPassGlobalFlagKey))
        {
            SceneData.Instance.SetGlobalBool(onPassGlobalFlagKey, true);
        }

        if (!passAudioPlayedThisDash)
        {
            passAudioPlayedThisDash = true;
            if (passThroughCue.IsValid && AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayAtPosition(passThroughCue, transform.position);
            }
        }
    }
}
