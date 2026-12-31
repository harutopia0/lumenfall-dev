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
    [SerializeField] private Transform inverseVisualRoot;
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
    private readonly List<SpriteEntry> inverseSpriteEntries = new List<SpriteEntry>();
    private readonly List<TilemapEntry> inverseTilemapEntries = new List<TilemapEntry>();
    private readonly HashSet<Collider2D> overlappingPlayerColliders = new HashSet<Collider2D>();

    private PersistentBoolItem persistentItem;
    private float currentAlpha = 1f;
    private float targetAlpha = 1f;
    private bool isUncovered;
    private bool heroLeftScene;
    private int playerLayer = -1;

    public SecretMaskMode Mode => mode;
    public float CurrentAlpha => currentAlpha;
    public float TargetAlpha => targetAlpha;
    public bool IsUncovered => isUncovered;
    public Transform InverseVisualRoot => inverseVisualRoot;

    private void Awake()
    {
        playerLayer = LayerMask.NameToLayer("Player");
        if (mode == SecretMaskMode.InverseRemasker && inverseVisualRoot == null)
        {
            Transform found = transform.Find("Inverse Mask");
            if (found != null) inverseVisualRoot = found;
        }
        CacheVisuals();

        float initialAlpha = mode == SecretMaskMode.InverseRemasker ? 0f : 1f;
        currentAlpha = initialAlpha;
        targetAlpha = initialAlpha;
        isUncovered = mode == SecretMaskMode.InverseRemasker;
        ApplyAlpha(currentAlpha);

        if (mode == SecretMaskMode.Unmasker && TryGetComponent<PersistentBoolItem>(out persistentItem))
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

    private void OnEnable()
    {
        heroLeftScene = false;
        EventBus.Subscribe<SceneTransitionEvent>(OnSceneTransition);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<SceneTransitionEvent>(OnSceneTransition);
        overlappingPlayerColliders.Clear();
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<SceneTransitionEvent>(OnSceneTransition);
    }

    private void OnSceneTransition(SceneTransitionEvent _)
    {
        if (mode == SecretMaskMode.Remasker || mode == SecretMaskMode.InverseRemasker)
        {
            heroLeftScene = true;
        }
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
        HandlePlayerOverlap(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandlePlayerOverlap(other);
    }

    private void HandlePlayerOverlap(Collider2D other)
    {
        if (heroLeftScene) return;
        if (!IsPlayerCollider(other)) return;
        if (IsPlayerInSceneTransition(other)) return;

        bool wasEmpty = overlappingPlayerColliders.Count == 0;
        if (overlappingPlayerColliders.Add(other) && wasEmpty)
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
        if (heroLeftScene) return;
        if (!IsPlayerCollider(other)) return;

        if (overlappingPlayerColliders.Remove(other) && overlappingPlayerColliders.Count == 0)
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

    private static bool IsPlayerInSceneTransition(Collider2D other)
    {
        Player player = other.GetComponentInParent<Player>();
        return player != null && player.IsInSceneTransition;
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

        if (mode == SecretMaskMode.Unmasker)
        {
            persistentItem?.SaveState();
        }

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
        inverseSpriteEntries.Clear();
        inverseTilemapEntries.Clear();

        Transform root = maskVisualRoot != null ? maskVisualRoot : transform;
        CacheVisualsUnder(root, spriteEntries, tilemapEntries, inverseVisualRoot);

        if (inverseVisualRoot != null)
        {
            CacheVisualsUnder(inverseVisualRoot, inverseSpriteEntries, inverseTilemapEntries, null);
        }
    }

    private static void CacheVisualsUnder(
        Transform root,
        List<SpriteEntry> sprites,
        List<TilemapEntry> tilemaps,
        Transform excludedRoot)
    {
        SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (sr == null) continue;
            if (excludedRoot != null && sr.transform.IsChildOf(excludedRoot)) continue;
            sprites.Add(new SpriteEntry
            {
                renderer = sr,
                baseAlpha = sr.color.a > 0.001f ? sr.color.a : 1f
            });
        }

        Tilemap[] foundTilemaps = root.GetComponentsInChildren<Tilemap>(true);
        for (int i = 0; i < foundTilemaps.Length; i++)
        {
            Tilemap tm = foundTilemaps[i];
            if (tm == null) continue;
            if (excludedRoot != null && tm.transform.IsChildOf(excludedRoot)) continue;
            tilemaps.Add(new TilemapEntry
            {
                tilemap = tm,
                baseAlpha = tm.color.a > 0.001f ? tm.color.a : 1f
            });
        }
    }

    private void ApplyAlpha(float normalizedAlpha)
    {
        float alpha = Mathf.Clamp01(normalizedAlpha);

        bool hasDualInverse = mode == SecretMaskMode.InverseRemasker && inverseVisualRoot != null;
        ApplyAlphaToList(spriteEntries, tilemapEntries, alpha);

        if (hasDualInverse)
        {
            ApplyAlphaToList(inverseSpriteEntries, inverseTilemapEntries, 1f - alpha);
        }
    }

    private static void ApplyAlphaToList(List<SpriteEntry> sprites, List<TilemapEntry> tilemaps, float alpha)
    {
        for (int i = 0; i < sprites.Count; i++)
        {
            SpriteRenderer sr = sprites[i].renderer;
            if (sr == null) continue;
            Color c = sr.color;
            c.a = sprites[i].baseAlpha * alpha;
            sr.color = c;
        }

        for (int i = 0; i < tilemaps.Count; i++)
        {
            Tilemap tm = tilemaps[i].tilemap;
            if (tm == null) continue;
            Color c = tm.color;
            c.a = tilemaps[i].baseAlpha * alpha;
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
