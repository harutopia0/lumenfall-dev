using UnityEngine;
using Lumenfall.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Manages debug slow-motion input and unscaled 3-phase <c>FreezeMoment</c> hit-stop pulses received via <see cref="EventBus"/>.
/// </summary>
public class TimeController : MonoBehaviour
{
    [Header("Slow Motion Settings")]
    [Range(0.01f, 1f)] [SerializeField] private float slowMotionScale = 0.1f;
    [SerializeField] private KeyCode slowMotionKey = KeyCode.T;

    private float originalFixedDeltaTime;
    private float freezeStartUnscaledTime;
    private float freezeRampDownDuration;
    private float freezeWaitDuration;
    private float freezeRampUpDuration;
    private float freezeTargetScale = 1f;
    private bool isFreezeActive;

    /// <summary>Gets whether a hit-stop / FreezeMoment pulse is currently active.</summary>
    public bool IsHitStopActive => isFreezeActive;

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
        float totalIncoming = evt.RampDownDuration + evt.Duration + evt.RampUpDuration;
        if (totalIncoming <= 0f) return;

        float now = Time.unscaledTime;
        if (isFreezeActive)
        {
            float currentTotal = freezeRampDownDuration + freezeWaitDuration + freezeRampUpDuration;
            float currentRemaining = (freezeStartUnscaledTime + currentTotal) - now;
            if (currentRemaining > totalIncoming && freezeTargetScale <= evt.TimeScale)
            {
                return;
            }
        }

        isFreezeActive = true;
        freezeStartUnscaledTime = now;
        freezeRampDownDuration = Mathf.Max(0f, evt.RampDownDuration);
        freezeWaitDuration = Mathf.Max(0f, evt.Duration);
        freezeRampUpDuration = Mathf.Max(0f, evt.RampUpDuration);
        freezeTargetScale = Mathf.Clamp01(evt.TimeScale);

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

        if (isFreezeActive)
        {
            float elapsed = Time.unscaledTime - freezeStartUnscaledTime;
            float total = freezeRampDownDuration + freezeWaitDuration + freezeRampUpDuration;
            if (elapsed < total)
            {
                Time.timeScale = EvaluateFreezeScale(elapsed);
                Time.fixedDeltaTime = originalFixedDeltaTime;
                return;
            }

            isFreezeActive = false;
        }

        Time.timeScale = 1f;
        Time.fixedDeltaTime = originalFixedDeltaTime;
    }

    private float EvaluateFreezeScale(float elapsed)
    {
        if (freezeRampDownDuration > 0f && elapsed < freezeRampDownDuration)
        {
            if (freezeRampDownDuration <= 0.005f)
            {
                return ClampFreezeScale(freezeTargetScale);
            }

            float t = Mathf.Clamp01(elapsed / freezeRampDownDuration);
            return ClampFreezeScale(Mathf.Lerp(1f, freezeTargetScale, t));
        }

        float afterDown = elapsed - freezeRampDownDuration;
        if (afterDown < freezeWaitDuration)
        {
            return ClampFreezeScale(freezeTargetScale);
        }

        float afterWait = afterDown - freezeWaitDuration;
        if (freezeRampUpDuration > 0f && afterWait < freezeRampUpDuration)
        {
            float t = Mathf.Clamp01(afterWait / freezeRampUpDuration);
            return ClampFreezeScale(Mathf.Lerp(freezeTargetScale, 1f, t));
        }

        return 1f;
    }

    private static float ClampFreezeScale(float scale) => scale < 0.01f ? 0f : scale;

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
        isFreezeActive = false;
        freezeStartUnscaledTime = 0f;
        freezeRampDownDuration = 0f;
        freezeWaitDuration = 0f;
        freezeRampUpDuration = 0f;
        freezeTargetScale = 1f;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = originalFixedDeltaTime > 0f ? originalFixedDeltaTime : 0.02f;
    }
}
