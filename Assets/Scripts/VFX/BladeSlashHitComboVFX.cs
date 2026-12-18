using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Coordinates the multi-layer slash hit combo (impact arc A/B, core streak, and flung ghosts).
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class BladeSlashHitComboVFX : MonoBehaviour, IPoolable
{
    [Header("Impact Layers")]
    [SerializeField] private GameObject impactArcA;
    [SerializeField] private GameObject impactArcB;
    [SerializeField] private GameObject impactCore;

    [Header("Flung Ghosts")]
    [SerializeField] private GameObject slashGhostPrefab;
    [SerializeField] private int minGhosts = 2;
    [SerializeField] private int maxGhosts = 3;
    [SerializeField] private float coneHalfAngle = 40f;
    [SerializeField] private float minGhostSpeed = 20f;
    [SerializeField] private float maxGhostSpeed = 35f;
    [SerializeField] private Color ghostTint = Color.white;

    private Animator animArcA;
    private Animator animArcB;
    private Animator animCore;

    private void Awake()
    {
        if (impactArcA != null) animArcA = impactArcA.GetComponent<Animator>();
        if (impactArcB != null) animArcB = impactArcB.GetComponent<Animator>();
        if (impactCore != null) animCore = impactCore.GetComponent<Animator>();
    }

    /// <summary>
    /// Selects a random impact arc variant, restarts layer animators, and flings directional slash ghosts.
    /// </summary>
    public void OnSpawnFromPool()
    {
        bool useA = Random.value < 0.5f;
        if (impactArcA != null) impactArcA.SetActive(useA);
        if (impactArcB != null) impactArcB.SetActive(!useA);
        if (impactCore != null) impactCore.SetActive(true);

        if (useA && animArcA != null) animArcA.Play(0, 0, 0f);
        if (!useA && animArcB != null) animArcB.Play(0, 0, 0f);
        if (animCore != null) animCore.Play(0, 0, 0f);

        SpawnFlungGhosts();
    }

    /// <inheritdoc/>
    public void OnReturnToPool()
    {
    }

    private void SpawnFlungGhosts()
    {
        if (slashGhostPrefab == null) return;

        int count = Random.Range(minGhosts, maxGhosts + 1);
        Vector2 baseDir = transform.right;

        for (int i = 0; i < count; i++)
        {
            float angleOffset = Random.Range(-coneHalfAngle, coneHalfAngle);
            Vector2 dir = (Vector2)(Quaternion.Euler(0f, 0f, angleOffset) * baseDir);
            float speed = Random.Range(minGhostSpeed, maxGhostSpeed);

            GameObject ghostObj = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(slashGhostPrefab, transform.position, Quaternion.identity)
                : Instantiate(slashGhostPrefab, transform.position, Quaternion.identity);

            if (ghostObj != null)
            {
                FlungGhostVFX ghost = ghostObj.GetComponent<FlungGhostVFX>();
                ghost?.Launch(dir, speed, ghostTint);
            }
        }
    }
}

