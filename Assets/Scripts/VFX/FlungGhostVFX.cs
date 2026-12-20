using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Controls a pooled directional flung ghost/droplet VFX sprite that decelerates along its launch vector.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class FlungGhostVFX : MonoBehaviour, IPoolable
{
    [SerializeField] private GameObject ghostVariantA;
    [SerializeField] private GameObject ghostVariantB;
    [SerializeField] private float deceleration = 22f;

    private Vector2 velocity;
    private SpriteRenderer[] childRenderers;
    private Animator[] childAnimators;
    private bool launched;

    private void Awake()
    {
        childRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        childAnimators = GetComponentsInChildren<Animator>(true);
    }

    /// <summary>
    /// Launches the ghost along <paramref name="direction"/> at <paramref name="speed"/> with <paramref name="tint"/>.
    /// </summary>
    public void Launch(Vector2 direction, float speed, Color tint)
    {
        Launch(direction, speed, tint, Random.value < 0.5f ? 0 : 1);
    }

    /// <summary>
    /// Launches the ghost along <paramref name="direction"/> at <paramref name="speed"/> with <paramref name="tint"/>
    /// and an explicit variant index (<c>0</c> = A, <c>1</c> = B).
    /// </summary>
    public void Launch(Vector2 direction, float speed, Color tint, int variantIndex)
    {
        Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        velocity = dir * speed;
        launched = true;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        bool pickA = variantIndex == 0;
        if (ghostVariantA != null) ghostVariantA.SetActive(pickA);
        if (ghostVariantB != null) ghostVariantB.SetActive(!pickA);

        if (childRenderers != null)
        {
            for (int i = 0; i < childRenderers.Length; i++)
            {
                if (childRenderers[i] != null)
                {
                    childRenderers[i].color = tint;
                }
            }
        }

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
    }

    private void Update()
    {
        if (!launched) return;

        transform.position += (Vector3)(velocity * Time.deltaTime);
        if (deceleration > 0f)
        {
            velocity = Vector2.MoveTowards(velocity, Vector2.zero, deceleration * Time.deltaTime);
        }
    }

    /// <inheritdoc/>
    public void OnSpawnFromPool()
    {
        velocity = Vector2.zero;
        launched = false;
    }

    /// <inheritdoc/>
    public void OnReturnToPool()
    {
        velocity = Vector2.zero;
        launched = false;
    }
}

