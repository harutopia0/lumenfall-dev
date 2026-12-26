using UnityEngine;

/// <summary>
/// 1:1 port of export_alt <c>WaveEffectControl.cs</c> with smooth framerate-independent Update deceleration:
/// expands a ring sprite from <see cref="scaleMultiplier"/> to <c>5x</c> while fading alpha <c>1 -&gt; 0</c>,
/// then disables itself when <c>timer &gt; 1</c>.
/// </summary>
public class WaveEffectControl : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private float accelStart = 3f;
    [SerializeField] private float scaleMultiplier = 0.3f;
    [SerializeField] private bool blackWave;
    [SerializeField] private bool isRealtime;

    private float accel;
    private float timer;
    private Color tintColor = Color.white;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        timer = 0f;
        accel = accelStart;
        transform.localScale = new Vector3(scaleMultiplier, scaleMultiplier, scaleMultiplier);

        if (spriteRenderer != null)
        {
            Color c = blackWave ? Color.black : tintColor;
            c.a = 1f;
            spriteRenderer.color = c;
        }
    }

    /// <summary>
    /// Sets the wave ring tint color (used for boss-themed Death Mask pickups).
    /// </summary>
    public void SetTintColor(Color tint)
    {
        tintColor = tint;
        tintColor.a = 1f;
        if (spriteRenderer != null && !blackWave)
        {
            Color c = tintColor;
            c.a = Mathf.Clamp01(1f - timer);
            spriteRenderer.color = c;
        }
    }

    /// <summary>
    /// Configures wave parameters and activates the expanding ring.
    /// </summary>
    public void TriggerWave(float startAccel, float scaleMult, bool isBlack = false)
    {
        accelStart = startAccel;
        scaleMultiplier = scaleMult;
        blackWave = isBlack;
        gameObject.SetActive(false);
        gameObject.SetActive(true);
    }

    private void Update()
    {
        float dt = isRealtime ? Time.unscaledDeltaTime : Time.deltaTime;
        accel = Mathf.Max(0.5f, accel * Mathf.Pow(0.95f, dt * 50f));
        timer += dt * accel;

        float s = (1f + timer * 4f) * scaleMultiplier;
        transform.localScale = new Vector3(s, s, s);

        if (spriteRenderer != null)
        {
            Color c = blackWave ? Color.black : tintColor;
            c.a = Mathf.Clamp01(1f - timer);
            spriteRenderer.color = c;
        }

        if (timer > 1f)
        {
            gameObject.SetActive(false);
        }
    }
}
