using UnityEngine;

/// <summary>
/// 1:1 port of export_alt <c>WaveEffectControl.cs</c>:
/// expands a ring sprite from <see cref="scaleMultiplier"/> to <c>5x</c> while fading alpha <c>1 -> 0</c>,
/// then disables itself when <c>timer > 1</c>.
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
            Color c = blackWave ? Color.black : Color.white;
            c.a = 1f;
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
        timer += dt * accel;

        float s = (1f + timer * 4f) * scaleMultiplier;
        transform.localScale = new Vector3(s, s, s);

        if (spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = Mathf.Clamp01(1f - timer);
            spriteRenderer.color = c;
        }

        if (timer > 1f)
        {
            gameObject.SetActive(false);
        }
    }

    private void FixedUpdate()
    {
        accel *= 0.95f;
        if (accel < 0.5f)
        {
            accel = 0.5f;
        }
    }
}
