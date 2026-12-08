using TMPro;
using UnityEngine;

/// <summary>
/// World-space interaction prompt marker that fades in/out ornate prompt sprites,
/// a key guide, and an action label above benches or doors.
/// </summary>
public class PromptMarker : MonoBehaviour
{
    private enum FadeState
    {
        Idle,
        FadingIn,
        FadingOut
    }

    [Header("Visual References")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private SpriteRenderer[] spriteRenderers;
    [SerializeField] private TMP_Text[] labelTexts;
    [SerializeField] private TMP_Text actionLabelText;
    [SerializeField] private TMP_Text keyLabelText;

    [Header("Timing & Motion")]
    [SerializeField] private float fadeInTime = 0.4f;
    [SerializeField] private float fadeOutTime = 0.233f;
    [SerializeField] private float riseOffset = 0.28f;
    [SerializeField] private float bobAmplitude = 0.045f;
    [SerializeField] private float bobSpeed = 2.6f;

    public bool IsVisible { get; private set; }
    public float CurrentAlpha { get; private set; }

    private FadeState fadeState = FadeState.Idle;
    private float fadeTimer;
    private float bobTimer;
    private Vector3 baseVisualLocalPos;
    private Color[] baseSpriteColors;
    private Color[] baseTextColors;
    private MeshRenderer[] textMeshRenderers;
    private bool initialized;

    private void Awake()
    {
        EnsureInitialized();
        HideImmediate();
    }

    /// <summary>
    /// Assigns visual references programmatically for prefab builders and automated tests.
    /// </summary>
    public void ConfigureReferences(
        Transform root,
        SpriteRenderer[] sprites,
        TMP_Text[] texts,
        TMP_Text actionText,
        TMP_Text keyText)
    {
        visualRoot = root;
        spriteRenderers = sprites;
        labelTexts = texts;
        actionLabelText = actionText;
        keyLabelText = keyText;
        initialized = false;
        EnsureInitialized();
    }

    /// <summary>
    /// Updates the action label text (e.g. REST, ENTER).
    /// </summary>
    public void SetActionLabel(string text)
    {
        if (actionLabelText != null)
        {
            actionLabelText.text = text ?? string.Empty;
        }
    }

    /// <summary>
    /// Updates the key guide label text (e.g. W).
    /// </summary>
    public void SetKeyLabel(string keyText)
    {
        if (keyLabelText != null)
        {
            keyLabelText.text = keyText ?? string.Empty;
        }
    }

    /// <summary>
    /// Smoothly fades the prompt marker in while rising into place.
    /// </summary>
    public void Show()
    {
        EnsureInitialized();
        if (IsVisible && fadeState != FadeState.FadingOut) return;

        IsVisible = true;
        fadeState = FadeState.FadingIn;
        fadeTimer = Mathf.Clamp01(CurrentAlpha) * Mathf.Max(0.01f, fadeInTime);
        if (CurrentAlpha <= 0f)
        {
            bobTimer = 0f;
        }

        SetRenderersEnabled(true);
        ApplyAlpha(CurrentAlpha);
        ApplyVisualOffset(CurrentAlpha);
    }

    /// <summary>
    /// Smoothly fades the prompt marker out and disables renderers once invisible.
    /// </summary>
    public void Hide()
    {
        EnsureInitialized();
        if (!IsVisible && CurrentAlpha <= 0f && fadeState == FadeState.Idle) return;

        IsVisible = false;
        if (CurrentAlpha <= 0f)
        {
            HideImmediate();
            return;
        }

        fadeState = FadeState.FadingOut;
        fadeTimer = Mathf.Clamp01(CurrentAlpha) * Mathf.Max(0.01f, fadeOutTime);
    }

    /// <summary>
    /// Immediately hides the prompt marker with zero alpha and disabled renderers.
    /// </summary>
    public void HideImmediate()
    {
        EnsureInitialized();
        IsVisible = false;
        fadeState = FadeState.Idle;
        fadeTimer = 0f;
        CurrentAlpha = 0f;

        if (visualRoot != null)
        {
            visualRoot.localPosition = baseVisualLocalPos;
        }

        ApplyAlpha(0f);
        SetRenderersEnabled(false);
    }

    private void Update()
    {
        if (!initialized) return;

        if (fadeState == FadeState.FadingIn)
        {
            float duration = Mathf.Max(0.01f, fadeInTime);
            fadeTimer += Time.deltaTime;
            float t = Mathf.Clamp01(fadeTimer / duration);
            CurrentAlpha = t;
            ApplyAlpha(CurrentAlpha);

            if (t >= 1f)
            {
                fadeState = FadeState.Idle;
            }
        }
        else if (fadeState == FadeState.FadingOut)
        {
            float duration = Mathf.Max(0.01f, fadeOutTime);
            fadeTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(fadeTimer / duration);
            CurrentAlpha = t;
            ApplyAlpha(CurrentAlpha);

            if (t <= 0f)
            {
                HideImmediate();
                return;
            }
        }

        if (IsVisible || CurrentAlpha > 0f)
        {
            bobTimer += Time.deltaTime;
            ApplyVisualOffset(CurrentAlpha);
        }
    }

    private void EnsureInitialized()
    {
        if (initialized) return;

        baseVisualLocalPos = visualRoot != null ? visualRoot.localPosition : Vector3.zero;

        if (spriteRenderers == null)
        {
            spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        if (labelTexts == null)
        {
            labelTexts = GetComponentsInChildren<TMP_Text>(true);
        }

        baseSpriteColors = new Color[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            baseSpriteColors[i] = spriteRenderers[i] != null ? spriteRenderers[i].color : Color.white;
        }

        baseTextColors = new Color[labelTexts.Length];
        textMeshRenderers = new MeshRenderer[labelTexts.Length];
        for (int i = 0; i < labelTexts.Length; i++)
        {
            if (labelTexts[i] != null)
            {
                baseTextColors[i] = labelTexts[i].color;
                textMeshRenderers[i] = labelTexts[i].GetComponent<MeshRenderer>();
            }
            else
            {
                baseTextColors[i] = Color.white;
            }
        }

        initialized = true;
    }

    private void SetRenderersEnabled(bool enabled)
    {
        if (spriteRenderers != null)
        {
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] != null)
                {
                    spriteRenderers[i].enabled = enabled;
                }
            }
        }

        if (labelTexts != null)
        {
            for (int i = 0; i < labelTexts.Length; i++)
            {
                if (labelTexts[i] != null)
                {
                    labelTexts[i].enabled = enabled;
                }

                if (textMeshRenderers != null && i < textMeshRenderers.Length && textMeshRenderers[i] != null)
                {
                    textMeshRenderers[i].enabled = enabled;
                }
            }
        }
    }

    private void ApplyAlpha(float alpha)
    {
        if (spriteRenderers != null && baseSpriteColors != null)
        {
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] == null) continue;
                Color c = baseSpriteColors[i];
                c.a *= alpha;
                spriteRenderers[i].color = c;
            }
        }

        if (labelTexts != null && baseTextColors != null)
        {
            for (int i = 0; i < labelTexts.Length; i++)
            {
                if (labelTexts[i] == null) continue;
                Color c = baseTextColors[i];
                c.a *= alpha;
                labelTexts[i].color = c;
            }
        }
    }

    private void ApplyVisualOffset(float alpha)
    {
        if (visualRoot == null) return;

        float smoothAlpha = alpha * alpha * (3f - 2f * alpha);
        float riseY = Mathf.Lerp(-riseOffset, 0f, smoothAlpha);
        float bobY = IsVisible ? Mathf.Sin(bobTimer * bobSpeed) * bobAmplitude * smoothAlpha : 0f;
        visualRoot.localPosition = new Vector3(
            baseVisualLocalPos.x,
            baseVisualLocalPos.y + riseY + bobY,
            baseVisualLocalPos.z);
    }
}
