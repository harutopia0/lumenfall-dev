using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Shade Gate equivalent matching export_alt ShadowGateColliderControl:
/// solid barrier that disables its blocking collider only while the player performs an Umbral Veil (Lv2) shadow dash,
/// and repels normal movement or Lv1 dashes.
/// </summary>
public class VeilGate : MonoBehaviour
{
    [Header("Colliders")]
    [SerializeField] private Collider2D blockingCollider;
    [SerializeField] private Collider2D passDetectorTrigger;

    [Header("Audio & Feedback")]
    [SerializeField] private AudioSource ambientLoopSource;
    [SerializeField] private SoundCue passThroughCue;
    [SerializeField] private SoundCue repelCue;
    [SerializeField] private float repelSpeed = 9f;
    [SerializeField] private float repelDuration = 0.14f;

    [Header("Optional Cross-Scene Flag")]
    [Tooltip("Optional global flag set when the player passes through with Umbral Veil (e.g. ts18_veil_passed).")]
    [SerializeField] private string onPassGlobalFlagKey = "";

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer coreTendrilRenderer;
    [SerializeField] private Transform topCapVisual;
    [SerializeField] private Transform bottomCapVisual;
    [SerializeField] private ParticleSystem ambientWisps;

    private Player cachedPlayer;
    private float repelCooldownTimer;
    private bool passAudioPlayedThisDash;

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

        if (ambientLoopSource != null && ambientLoopSource.clip != null && !ambientLoopSource.isPlaying)
        {
            ambientLoopSource.Play();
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

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandlePassCheck(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandlePassCheck(other);
    }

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
