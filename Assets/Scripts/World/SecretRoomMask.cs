using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Lumenfall.Core;

/// <summary>
/// Controls secret-room darkness masks matching export_alt Unmasker, Remasker, and Inverse Remasker behaviors.
/// </summary>
public class SecretRoomMask : MonoBehaviour
{
    public enum SecretMaskMode
    {
        Unmasker = 0,
        Remasker = 1,
        InverseRemasker = 2
    }

    [Header("Mode & Visuals")]
    [SerializeField] private SecretMaskMode mode = SecretMaskMode.Unmasker;
    [SerializeField] private Transform maskVisualRoot;
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("Secret Discovery Audio")]
    [SerializeField] private bool playSecretSound = true;
    [SerializeField] private SoundCue secretDiscoveredCue;

    private struct SpriteEntry
    {
        public SpriteRenderer renderer;
        public float baseAlpha;
    }

    private struct TilemapEntry
    {
        public Tilemap tilemap;
        public float baseAlpha;
    }

    private readonly List<SpriteEntry> spriteEntries = new List<SpriteEntry>();
    private readonly List<TilemapEntry> tilemapEntries = new List<TilemapEntry>();

    private float currentAlpha = 1f;
    private float targetAlpha = 1f;
    private bool isUncovered;
    private int playerOverlapCount;
    private int playerLayer = -1;

    public SecretMaskMode Mode => mode;
    public float CurrentAlpha => currentAlpha;
    public float TargetAlpha => targetAlpha;
    public bool IsUncovered => isUncovered;

    private void Awake()
    {
        playerLayer = LayerMask.NameToLayer("Player");
        CacheVisuals();

        float initialAlpha = mode == SecretMaskMode.InverseRemasker ? 0f : 1f;
        currentAlpha = initialAlpha;
        targetAlpha = initialAlpha;
        isUncovered = mode == SecretMaskMode.InverseRemasker;
        ApplyAlpha(currentAlpha);

        if (mode == SecretMaskMode.Unmasker && TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = isUncovered;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                if (val)
                {
                    UncoverImmediate();
                }
            };
        }
    }

    private void OnDisable()
    {
        playerOverlapCount = 0;
    }

    private void Update()
    {
        if (Mathf.Approximately(currentAlpha, targetAlpha)) return;

        float step = Time.deltaTime / Mathf.Max(0.01f, fadeDuration);
        currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, step);
        ApplyAlpha(currentAlpha);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayerCollider(other)) return;

        playerOverlapCount++;
        if (playerOverlapCount == 1)
        {
            switch (mode)
            {
                case SecretMaskMode.Unmasker:
                    Uncover(playSecretSound);
                    break;
                case SecretMaskMode.Remasker:
                    targetAlpha = 0f;
                    isUncovered = true;
                    break;
                case SecretMaskMode.InverseRemasker:
                    targetAlpha = 1f;
                    isUncovered = false;
                    break;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayerCollider(other)) return;

        playerOverlapCount = Mathf.Max(0, playerOverlapCount - 1);
        if (playerOverlapCount == 0)
        {
            switch (mode)
            {
                case SecretMaskMode.Remasker:
                    Cover();
                    break;
                case SecretMaskMode.InverseRemasker:
                    targetAlpha = 0f;
                    isUncovered = true;
                    break;
            }
        }
    }

    /// <summary>
    /// Smoothly fades out the mask and optionally plays the secret discovery chime.
    /// </summary>
    public void Uncover(bool allowSound = true)
    {
        if (mode == SecretMaskMode.Unmasker && isUncovered && Mathf.Approximately(targetAlpha, 0f))
        {
            return;
        }

        bool wasUncovered = isUncovered;
        isUncovered = true;
        targetAlpha = 0f;

        if (!wasUncovered && allowSound && playSecretSound && secretDiscoveredCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(secretDiscoveredCue);
        }
    }

    /// <summary>
    /// Immediately sets the mask transparent without sound or fade (used when loading saved state).
    /// </summary>
    public void UncoverImmediate()
    {
        isUncovered = true;
        currentAlpha = 0f;
        targetAlpha = 0f;
        ApplyAlpha(0f);
    }

    /// <summary>
    /// Smoothly fades the mask back to opaque.
    /// </summary>
    public void Cover()
    {
        isUncovered = false;
        targetAlpha = 1f;
    }

    private void CacheVisuals()
    {
        spriteEntries.Clear();
        tilemapEntries.Clear();

        Transform root = maskVisualRoot != null ? maskVisualRoot : transform;

        SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (sr == null) continue;
            spriteEntries.Add(new SpriteEntry
            {
                renderer = sr,
                baseAlpha = sr.color.a > 0.001f ? sr.color.a : 1f
            });
        }

        Tilemap[] tilemaps = root.GetComponentsInChildren<Tilemap>(true);
        for (int i = 0; i < tilemaps.Length; i++)
        {
            Tilemap tm = tilemaps[i];
            if (tm == null) continue;
            tilemapEntries.Add(new TilemapEntry
            {
                tilemap = tm,
                baseAlpha = tm.color.a > 0.001f ? tm.color.a : 1f
            });
        }
    }

    private void ApplyAlpha(float normalizedAlpha)
    {
        float clamped = Mathf.Clamp01(normalizedAlpha);
        float smooth = clamped * clamped * (3f - 2f * clamped);

        for (int i = 0; i < spriteEntries.Count; i++)
        {
            SpriteRenderer sr = spriteEntries[i].renderer;
            if (sr == null) continue;
            Color c = sr.color;
            c.a = spriteEntries[i].baseAlpha * smooth;
            sr.color = c;
        }

        for (int i = 0; i < tilemapEntries.Count; i++)
        {
            Tilemap tm = tilemapEntries[i].tilemap;
            if (tm == null) continue;
            Color c = tm.color;
            c.a = tilemapEntries[i].baseAlpha * smooth;
            tm.color = c;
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
