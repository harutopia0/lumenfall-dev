using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Global camera shake intensity preset matching <c>export_alt</c> <c>ConfigManager.CameraShakeSettings</c>.
/// </summary>
public enum CameraShakeSetting
{
    Full = 0,
    Standard = 1,
    Reduced = 2,
    Off = 3
}

/// <summary>
/// <c>export_alt</c> <c>ShakePositionV2</c>-parity camera shake component:
/// crisp uniform XY random displacement sampled at 60 Hz with linear decay and zero Z rotation.
/// </summary>
public class CameraShake : MonoBehaviour
{
    /// <summary>Global shake setting (defaults to <see cref="CameraShakeSetting.Standard"/> = 0.45x).</summary>
    public static CameraShakeSetting GlobalShakeSetting { get; set; } = CameraShakeSetting.Standard;

    /// <summary>Multiplier applied to all shake/rumble extents based on <see cref="GlobalShakeSetting"/>.</summary>
    public static float GlobalShakeMultiplier
    {
        get
        {
            switch (GlobalShakeSetting)
            {
                case CameraShakeSetting.Full: return 1f;
                case CameraShakeSetting.Standard: return 0.45f;
                case CameraShakeSetting.Reduced: return 0.2f;
                case CameraShakeSetting.Off: return 0f;
                default: return 0.45f;
            }
        }
    }
    [Header("ShakePositionV2 Settings (export_alt Parity)")]
    [Tooltip("Maximum translational offset (X, Y) applied for Huge/max-trauma shakes.")]
    [SerializeField] private Vector2 maxShakeOffset = new Vector2(0.65f, 0.65f);

    [Tooltip("Rotational angle Z in degrees (0 matches export_alt pure XY shake).")]
    [SerializeField] private float maxShakeAngle = 0f;

    [Tooltip("Sampling rate limit in Hz (60 matches export_alt ShakePositionV2).")]
    [SerializeField] private float fpsLimit = 60f;

    private float burstExtent;
    private float burstDuration;
    private float burstElapsed;
    private float burstPriority;
    private float continuousRumbleExtent;
    private float nextSampleUnscaledTime;
    private Vector3 cachedSampleOffset;
    private bool hasActiveBurst;

    private void OnEnable()
    {
        EventBus.Subscribe<CameraShakeEvent>(OnCameraShakeEvent);
        EventBus.Subscribe<CameraRumbleEvent>(OnCameraRumbleEvent);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<CameraShakeEvent>(OnCameraShakeEvent);
        EventBus.Unsubscribe<CameraRumbleEvent>(OnCameraRumbleEvent);
        ClearAllShakes();
    }

    private void OnCameraShakeEvent(CameraShakeEvent evt)
    {
        if (evt.Cue != CameraShakeCue.Custom)
        {
            TriggerCue(evt.Cue);
            return;
        }

        AddTrauma(evt.Trauma);
    }

    private void OnCameraRumbleEvent(CameraRumbleEvent evt)
    {
        continuousRumbleExtent = evt.IsActive ? Mathf.Clamp(evt.Intensity, 0f, maxShakeOffset.x) : 0f;
        if (continuousRumbleExtent > 0f)
        {
            nextSampleUnscaledTime = 0f;
        }
    }

    /// <summary>
    /// Triggers a preset <see cref="CameraShakeCue"/> matching <c>export_alt</c> <c>_GameCameras</c> binary values and priorities.
    /// </summary>
    public void TriggerCue(CameraShakeCue cue)
    {
        switch (cue)
        {
            case CameraShakeCue.Small:
                StartBurst(0.08f, 0.30f, 3f);
                break;
            case CameraShakeCue.EnemyKill:
                StartBurst(0.105f, 0.35f, 6f);
                break;
            case CameraShakeCue.Average:
                StartBurst(0.15f, 0.45f, 7f);
                break;
            case CameraShakeCue.SuperDash:
                StartBurst(0.25f, 0.55f, 8f);
                break;
            case CameraShakeCue.Big:
                StartBurst(0.45f, 0.65f, 10f);
                break;
            case CameraShakeCue.Huge:
                StartBurst(0.60f, 0.80f, 12f);
                break;
        }
    }

    /// <summary>
    /// Maps a legacy normalized trauma value [0, 1] into a <c>ShakePositionV2</c> XY burst using the original quadratic curve (<c>t*t*0.6</c>).
    /// </summary>
    public void AddTrauma(float amount)
    {
        float t = Mathf.Clamp01(amount);
        if (t <= 0f) return;

        float extent = Mathf.Clamp(t * t * 0.6f, 0.04f, 0.65f);
        float duration = Mathf.Lerp(0.22f, 0.55f, t);
        float priority = t * 12f;
        StartBurst(extent, duration, priority);
    }

    /// <summary>
    /// Advances active burst decay and outputs crisp XY shake offset with zero Z tilt.
    /// </summary>
    public void EvaluateShake(float deltaTime, out Vector3 posOffset, out float angleZ)
    {
        posOffset = Vector3.zero;
        angleZ = 0f;

        float activeBurstExtent = 0f;
        if (hasActiveBurst)
        {
            burstElapsed += Mathf.Max(0f, deltaTime);
            float decay = burstDuration > 0f ? Mathf.Clamp01(1f - burstElapsed / burstDuration) : 0f;
            activeBurstExtent = burstExtent * decay;
            if (burstElapsed >= burstDuration)
            {
                hasActiveBurst = false;
                burstExtent = 0f;
                burstDuration = 0f;
                burstElapsed = 0f;
                burstPriority = 0f;
                activeBurstExtent = 0f;
            }
        }

        float currentExtent = Mathf.Max(activeBurstExtent, continuousRumbleExtent) * GlobalShakeMultiplier;
        if (currentExtent <= 0f)
        {
            cachedSampleOffset = Vector3.zero;
            return;
        }

        float clampedX = Mathf.Min(currentExtent, maxShakeOffset.x);
        float clampedY = Mathf.Min(currentExtent, maxShakeOffset.y);

        if (fpsLimit <= 0f || Time.unscaledTime >= nextSampleUnscaledTime)
        {
            if (fpsLimit > 0f)
            {
                nextSampleUnscaledTime = Time.unscaledTime + 1f / fpsLimit;
            }

            cachedSampleOffset = new Vector3(
                Random.Range(-1f, 1f) * clampedX,
                Random.Range(-1f, 1f) * clampedY,
                0f);
        }

        posOffset = cachedSampleOffset;
        angleZ = Mathf.Approximately(maxShakeAngle, 0f) ? 0f : Random.Range(-1f, 1f) * maxShakeAngle;
    }

    private void StartBurst(float extent, float duration, float priority)
    {
        if (hasActiveBurst && burstPriority > priority)
        {
            return;
        }

        hasActiveBurst = true;
        burstExtent = extent;
        burstDuration = Mathf.Max(0.01f, duration);
        burstElapsed = 0f;
        burstPriority = priority;
        nextSampleUnscaledTime = 0f;
    }

    private void ClearAllShakes()
    {
        hasActiveBurst = false;
        burstExtent = 0f;
        burstDuration = 0f;
        burstElapsed = 0f;
        burstPriority = 0f;
        continuousRumbleExtent = 0f;
        cachedSampleOffset = Vector3.zero;
        nextSampleUnscaledTime = 0f;
    }
}
