using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Perlin-noise trauma camera shake component decoupled from gameplay callers via <see cref="EventBus"/>.
/// </summary>
public class CameraShake : MonoBehaviour
{
    [Header("Trauma Shake Model")]
    [Tooltip("Maximum translational offset (X, Y) applied during maximum trauma shake.")]
    [SerializeField] private Vector2 maxShakeOffset = new Vector2(0.6f, 0.6f);

    [Tooltip("Maximum rotational angle (degrees Z) applied during maximum trauma shake.")]
    [SerializeField] private float maxShakeAngle = 1.8f;

    [Tooltip("Frequency of Perlin noise sampling for camera trauma shake.")]
    [SerializeField] private float shakeFrequency = 28f;

    [Tooltip("Rate at which trauma decays per second.")]
    [SerializeField] private float traumaDecay = 1.6f;

    private float trauma;
    private float continuousRumbleIntensity;

    private void OnEnable()
    {
        EventBus.Subscribe<CameraShakeEvent>(OnCameraShakeEvent);
        EventBus.Subscribe<CameraRumbleEvent>(OnCameraRumbleEvent);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<CameraShakeEvent>(OnCameraShakeEvent);
        EventBus.Unsubscribe<CameraRumbleEvent>(OnCameraRumbleEvent);
        continuousRumbleIntensity = 0f;
    }

    private void OnCameraShakeEvent(CameraShakeEvent evt)
    {
        AddTrauma(evt.Trauma);
    }

    private void OnCameraRumbleEvent(CameraRumbleEvent evt)
    {
        continuousRumbleIntensity = evt.IsActive ? evt.Intensity : 0f;
    }

    /// <summary>
    /// Adds trauma intensity clamped to [0, 1] to the active camera shake impulse.
    /// </summary>
    /// <param name="amount">Trauma intensity impulse to accumulate.</param>
    public void AddTrauma(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    /// <summary>
    /// Advances trauma decay and outputs translational and Z-rotational shake offsets for the current frame.
    /// </summary>
    /// <param name="deltaTime">Frame delta time in seconds.</param>
    /// <param name="posOffset">Resulting world-space XY shake offset.</param>
    /// <param name="angleZ">Resulting Z-axis roll angle in degrees.</param>
    public void EvaluateShake(float deltaTime, out Vector3 posOffset, out float angleZ)
    {
        posOffset = Vector3.zero;
        angleZ = 0f;

        float activeTrauma = Mathf.Max(trauma, continuousRumbleIntensity);
        if (activeTrauma <= 0f) return;

        float shake = activeTrauma * activeTrauma;
        float noiseTime = Time.unscaledTime * shakeFrequency;

        float offsetX = (Mathf.PerlinNoise(noiseTime, 1.5f) * 2f - 1f) * maxShakeOffset.x * shake;
        float offsetY = (Mathf.PerlinNoise(noiseTime, 2.5f) * 2f - 1f) * maxShakeOffset.y * shake;
        posOffset = new Vector3(offsetX, offsetY, 0f);

        angleZ = (Mathf.PerlinNoise(noiseTime, 3.5f) * 2f - 1f) * maxShakeAngle * shake;
        trauma = Mathf.Max(0f, trauma - traumaDecay * deltaTime);
    }
}
