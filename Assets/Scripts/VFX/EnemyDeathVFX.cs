using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Plays layered infected enemy death wave/splat effects, flings orange droplets, and triggers camera shake.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class EnemyDeathVFX : MonoBehaviour, IPoolable
{
    [Header("Flung Droplets")]
    [SerializeField] private GameObject infectionGhostPrefab;
    [SerializeField] private int minGhosts = 4;
    [SerializeField] private int maxGhosts = 6;
    [SerializeField] private float minSpeed = 15f;
    [SerializeField] private float maxSpeed = 20f;
    [SerializeField] private Color ghostTint = new Color(1f, 0.58f, 0f, 1f);

    [Header("Camera Shake")]
    [SerializeField] private float cameraShakeTrauma = 0.28f;

    private Animator[] childAnimators;

    private void Awake()
    {
        childAnimators = GetComponentsInChildren<Animator>(true);
    }

    /// <summary>
    /// Restarts child layer animations, flings orange droplets, and publishes kill camera shake.
    /// </summary>
    public void OnSpawnFromPool()
    {
        if (childAnimators != null)
        {
            for (int i = 0; i < childAnimators.Length; i++)
            {
                Animator childAnim = childAnimators[i];
                if (childAnim != null && childAnim.gameObject.activeInHierarchy)
                {
                    childAnim.Play(0, 0, 0f);
                }
            }
        }

        if (cameraShakeTrauma > 0f)
        {
            EventBus.Publish(new CameraShakeEvent(cameraShakeTrauma));
        }

        if (infectionGhostPrefab == null) return;

        int count = Random.Range(minGhosts, maxGhosts + 1);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, 360f);
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            float speed = Random.Range(minSpeed, maxSpeed);

            GameObject ghostObj = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(infectionGhostPrefab, transform.position, Quaternion.identity)
                : Instantiate(infectionGhostPrefab, transform.position, Quaternion.identity);

            if (ghostObj != null)
            {
                FlungGhostVFX ghost = ghostObj.GetComponent<FlungGhostVFX>();
                ghost?.Launch(dir, speed, ghostTint);
            }
        }
    }

    /// <inheritdoc/>
    public void OnReturnToPool()
    {
    }
}

