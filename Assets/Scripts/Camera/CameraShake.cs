using UnityEngine;
using Lumenfall.Core;

public class CameraShake : MonoBehaviour
{
    [Header("Trauma Shake Model")]
    [SerializeField] private Vector2 maxShakeOffset = new Vector2(0.6f, 0.6f);

    [SerializeField] private float maxShakeAngle = 1.8f;

    [SerializeField] private float shakeFrequency = 28f;

    [SerializeField] private float traumaDecay = 1.6f;

    private float trauma;

    private void OnEnable()
    {
        EventBus.Subscribe<CameraShakeEvent>(OnCameraShakeEvent);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<CameraShakeEvent>(OnCameraShakeEvent);
    }

    private void OnCameraShakeEvent(CameraShakeEvent evt)
    {
        AddTrauma(evt.Trauma);
    }

    public void AddTrauma(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    public void EvaluateShake(float deltaTime, out Vector3 posOffset, out float angleZ)
    {
        posOffset = Vector3.zero;
        angleZ = 0f;

        if (trauma <= 0f) return;

        float shake = trauma * trauma;
        float noiseTime = Time.time * shakeFrequency;

        float offsetX = (Mathf.PerlinNoise(noiseTime, 1.5f) * 2f - 1f) * maxShakeOffset.x * shake;
        float offsetY = (Mathf.PerlinNoise(noiseTime, 2.5f) * 2f - 1f) * maxShakeOffset.y * shake;
        posOffset = new Vector3(offsetX, offsetY, 0f);

        angleZ = (Mathf.PerlinNoise(noiseTime, 3.5f) * 2f - 1f) * maxShakeAngle * shake;
        trauma = Mathf.Max(0f, trauma - traumaDecay * deltaTime);
    }
}
