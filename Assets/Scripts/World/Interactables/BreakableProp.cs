using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Decorative breakable prop matching <c>export_alt</c> <c>Breakable.cs</c>:
/// becomes inert when placed outside <c>[inertForegroundThreshold, inertBackgroundThreshold]</c> on Z,
/// shatters cleanly on nail/spell hit without causing player recoil or pogo, reveals optional remnant art,
/// and spawns pooled debris via <see cref="PoolManager"/>.
/// </summary>
public class BreakableProp : MonoBehaviour, IBreakable
{
    [Header("Visuals & Remnant")]
    [SerializeField] private Renderer wholeRenderer;
    [SerializeField] private GameObject[] wholeParts;
    [SerializeField] private GameObject remnantObject;

    [Header("Z-Depth Inert Thresholds (export_alt Parity)")]
    [SerializeField] private float inertBackgroundThreshold = 1f;
    [SerializeField] private float inertForegroundThreshold = -1f;

    [Header("Debris & Audio")]
    [SerializeField] private GameObject debrisPrefab;
    [SerializeField] private Sprite[] debrisSprites;
    [SerializeField] private int debrisCount = 4;
    [SerializeField] private Vector2 debrisSpeedRange = new Vector2(5f, 11f);
    [SerializeField] private SoundCue breakSoundCue;

    private Collider2D[] colliders;
    private bool isBroken;

    public bool IsBroken => isBroken;
    public bool IsInert { get; private set; }
    public BreakRequirement Requirement => BreakRequirement.AnyNailOrSpell;

    private void Awake()
    {
        colliders = GetComponents<Collider2D>();
        if (wholeRenderer == null)
        {
            wholeRenderer = GetComponent<Renderer>();
        }
        if (remnantObject != null && !isBroken)
        {
            remnantObject.SetActive(false);
        }
    }

    private void Start()
    {
        float z = transform.position.z;
        if (z > inertBackgroundThreshold || z < inertForegroundThreshold)
        {
            IsInert = true;
            SetCollidersEnabled(false);
        }
    }

    public BreakHitResult TryHit(in BreakHitInfo hitInfo)
    {
        if (isBroken || IsInert)
        {
            return BreakHitResult.Ignored;
        }

        Break(hitInfo.HitPoint, hitInfo.HitDirection);
        return BreakHitResult.BrokenDecorative;
    }

    public void Break(Vector2 hitPoint, Vector2 hitDirection)
    {
        if (isBroken || IsInert) return;

        isBroken = true;
        SetCollidersEnabled(false);

        if (wholeRenderer != null)
        {
            wholeRenderer.enabled = false;
        }
        if (wholeParts != null)
        {
            for (int i = 0; i < wholeParts.Length; i++)
            {
                if (wholeParts[i] != null) wholeParts[i].SetActive(false);
            }
        }
        if (remnantObject != null)
        {
            remnantObject.SetActive(true);
        }

        SpawnDebris(hitDirection);

        if (breakSoundCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(breakSoundCue, transform.position);
        }
    }

    private void SpawnDebris(Vector2 hitDirection)
    {
        if (debrisPrefab == null || debrisCount <= 0) return;

        Vector2 baseDir = hitDirection.sqrMagnitude > 0.001f ? hitDirection.normalized : Vector2.up;
        float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;

        for (int i = 0; i < debrisCount; i++)
        {
            Vector3 spawnPos = new Vector3(
                transform.position.x + Random.Range(-0.25f, 0.25f),
                transform.position.y + Random.Range(-0.15f, 0.25f),
                transform.position.z - 0.02f);

            GameObject go = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(debrisPrefab, spawnPos, Quaternion.identity)
                : Instantiate(debrisPrefab, spawnPos, Quaternion.identity);

            if (go == null) continue;

            BreakablePropDebrisVFX vfx = go.GetComponent<BreakablePropDebrisVFX>();
            if (vfx != null)
            {
                float angle = baseAngle + Random.Range(-50f, 50f);
                if (Mathf.Sin(angle * Mathf.Deg2Rad) < 0.2f)
                {
                    angle = Random.Range(45f, 135f);
                }
                float speed = Random.Range(debrisSpeedRange.x, debrisSpeedRange.y);
                Vector2 vel = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * speed;
                Sprite spriteOverride = (debrisSprites != null && debrisSprites.Length > 0)
                    ? debrisSprites[Random.Range(0, debrisSprites.Length)]
                    : null;
                vfx.Launch(vel, Random.Range(-540f, 540f), spriteOverride);
            }
        }
    }

    private void SetCollidersEnabled(bool enabled)
    {
        if (colliders == null) return;
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null) colliders[i].enabled = enabled;
        }
    }
}
