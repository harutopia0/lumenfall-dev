using UnityEngine;
using Lumenfall.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Manages debug slow-motion input and unscaled hit-stop pulses received via <see cref="EventBus"/>.
/// </summary>
public class TimeController : MonoBehaviour
{
    [Header("Slow Motion Settings")]
    [Range(0.01f, 1f)] [SerializeField] private float slowMotionScale = 0.1f;
    [SerializeField] private KeyCode slowMotionKey = KeyCode.T;

    private float originalFixedDeltaTime;
    private float hitStopEndUnscaledTime;
    private float hitStopScale = 0f;

    private void Awake()
    {
        originalFixedDeltaTime = Time.fixedDeltaTime > 0f ? Time.fixedDeltaTime : 0.02f;
    }

    private void OnEnable()
    {
        EventBus.Subscribe<HitStopRequestedEvent>(OnHitStopRequested);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<HitStopRequestedEvent>(OnHitStopRequested);
        ResetTimeScale();
    }

    private void OnDestroy()
    {
        ResetTimeScale();
    }

    private void Update()
    {
        ApplyActiveTimeScale();
    }

    private void OnHitStopRequested(HitStopRequestedEvent evt)
    {
        if (evt.Duration <= 0f) return;

        float candidateEnd = Time.unscaledTime + evt.Duration;
        if (candidateEnd > hitStopEndUnscaledTime)
        {
            hitStopEndUnscaledTime = candidateEnd;
            hitStopScale = Mathf.Clamp01(evt.TimeScale);
        }

        ApplyActiveTimeScale();
    }

    private void ApplyActiveTimeScale()
    {
        if (IsSlowMotionKeyHeld())
        {
            Time.timeScale = slowMotionScale;
            Time.fixedDeltaTime = originalFixedDeltaTime * Time.timeScale;
            return;
        }

        if (Time.unscaledTime < hitStopEndUnscaledTime)
        {
            Time.timeScale = hitStopScale;
            Time.fixedDeltaTime = originalFixedDeltaTime;
            return;
        }

        hitStopEndUnscaledTime = 0f;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = originalFixedDeltaTime;
    }

    private bool IsSlowMotionKeyHeld()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            return Keyboard.current.tKey.isPressed;
        }
#endif
        return Input.GetKey(slowMotionKey);
    }

    private void ResetTimeScale()
    {
        hitStopEndUnscaledTime = 0f;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = originalFixedDeltaTime > 0f ? originalFixedDeltaTime : 0.02f;
    }
}
