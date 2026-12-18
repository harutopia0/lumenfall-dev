using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Spawns and animates the Super Dash criss-cross crystal arch along nearby ground or wall corners.
/// Reuses active shrinking crystals when re-charged within the shrink window and recycles instances via <see cref="PoolManager"/>.
/// </summary>
public class AstralSurgeCrystalVFX : MonoBehaviour
{
    private const float ShrinkDespawnDelay = 0.25f;

    private enum CornerType { DropCliff, ClimbWall }

    private struct CornerInfo
    {
        public CornerType type;
        public float distance;
        public float edgeCoordinate;
    }

    private struct SurfaceContext
    {
        public bool isWallCharge;
        public int facingDir;
        public Vector2 centerPoint;
        public bool hasNegativeCorner;
        public bool hasPositiveCorner;
        public CornerInfo negativeCorner;
        public CornerInfo positiveCorner;
    }

    private struct CrystalHandle
    {
        public GameObject Obj;
        public SpriteRenderer Sr;
        public Animator Anim;
    }

    [Header("Super Dash Crystal Arch")]
    [SerializeField] private GameObject crystalPrefab;
    [SerializeField] private Vector3 crystalOffset = Vector3.zero;
    [SerializeField] private int crystalCount = 20;
    [SerializeField] private float groundSpreadWidth = 5f;
    [SerializeField] private float wallSpreadHeight = 5f;
    [SerializeField] private float waveInterval = 0.018f;
    [SerializeField] private Vector2 centerScale = new Vector2(0.3f, 0.45f);
    [SerializeField] private Vector2 edgeScale = new Vector2(1.75f, 3.5f);
    [SerializeField] private LayerMask surfaceLayer;

    private Entity entity;
    private readonly List<CrystalHandle> activeCrystals = new List<CrystalHandle>();
    private readonly List<int> sortedIndicesBuffer = new List<int>();
    private Coroutine spawnWaveCoroutine;
    private Coroutine disableCrystalsCoroutine;
    private bool hasPrewarmed;

    private void Awake()
    {
        entity = GetComponent<Entity>();
    }

    private void Start()
    {
        TryPrewarmPool();
    }

    /// <summary>
    /// Starts the center-out crystal arch wave when charging begins, or shrinks and schedules despawn on release.
    /// </summary>
    /// <param name="charging"><c>true</c> to grow crystals; <c>false</c> to shrink and pool active crystals.</param>
    /// <param name="isWallCharge"><c>true</c> when charging while clinging to a vertical wall.</param>
    public void SetCharging(bool charging, bool isWallCharge = false)
    {
        StopRunningCoroutines();

        if (charging)
        {
            spawnWaveCoroutine = StartCoroutine(SpawnCrissCrossUArchWaveRoutine(isWallCharge));
            return;
        }

        ShrinkActiveCrystals();
        disableCrystalsCoroutine = StartCoroutine(DespawnCrystalsAfterShrink(ShrinkDespawnDelay));
    }

    private void StopRunningCoroutines()
    {
        if (disableCrystalsCoroutine != null)
        {
            StopCoroutine(disableCrystalsCoroutine);
            disableCrystalsCoroutine = null;
        }
        if (spawnWaveCoroutine != null)
        {
            StopCoroutine(spawnWaveCoroutine);
            spawnWaveCoroutine = null;
        }
    }

    private void ShrinkActiveCrystals()
    {
        for (int i = 0; i < activeCrystals.Count; i++)
        {
            CrystalHandle handle = activeCrystals[i];
            if (handle.Obj != null && handle.Obj.activeSelf && handle.Anim != null)
            {
                handle.Anim.SetBool("charging", false);
            }
        }
    }

    private void TryPrewarmPool()
    {
        if (hasPrewarmed || crystalPrefab == null || crystalCount <= 0 || !PoolManager.HasInstance) return;
        PoolManager.Instance.Prewarm(crystalPrefab, crystalCount);
        hasPrewarmed = true;
    }

    private IEnumerator DespawnCrystalsAfterShrink(float delay)
    {
        yield return new WaitForSeconds(delay);
        DespawnAllActiveCrystals();
        disableCrystalsCoroutine = null;
    }

    private void DespawnAllActiveCrystals()
    {
        for (int i = activeCrystals.Count - 1; i >= 0; i--)
        {
            GameObject obj = activeCrystals[i].Obj;
            if (obj == null) continue;

            if (PoolManager.HasInstance) PoolManager.Instance.Despawn(obj);
            else Destroy(obj);
        }
        activeCrystals.Clear();
    }

    private void OnDisable()
    {
        StopRunningCoroutines();
        DespawnAllActiveCrystals();
    }

    private IEnumerator SpawnCrissCrossUArchWaveRoutine(bool isWallCharge)
    {
        if (crystalPrefab == null || crystalCount <= 0) yield break;

        TryPrewarmPool();
        if (!TryResolveSurfaceContext(isWallCharge, out SurfaceContext context)) yield break;

        BuildSortedIndices();
        int midIndex = crystalCount / 2;
        int currentStep = 0;

        for (int slot = 0; slot < sortedIndicesBuffer.Count; slot++)
        {
            int index = sortedIndicesBuffer[slot];
            int distFromCenter = Mathf.Abs(index - midIndex);

            if (distFromCenter > currentStep)
            {
                yield return new WaitForSeconds(waveInterval);
                currentStep = distFromCenter;
            }

            PlaceAndActivateCrystal(index, in context);
        }
    }

    private void BuildSortedIndices()
    {
        sortedIndicesBuffer.Clear();
        for (int i = 0; i < crystalCount; i++) sortedIndicesBuffer.Add(i);

        int midIndex = crystalCount / 2;
        sortedIndicesBuffer.Sort((a, b) => Mathf.Abs(a - midIndex).CompareTo(Mathf.Abs(b - midIndex)));
    }

    private bool TryResolveSurfaceContext(bool isWallCharge, out SurfaceContext context)
    {
        context = default;
        LayerMask mask = surfaceLayer.value != 0 ? surfaceLayer : LayerMask.GetMask("Ground");
        Vector2 origin = transform.position;
        int facingDir = entity != null ? entity.facingDir : (transform.localScale.x < 0f ? 1 : -1);

        context.isWallCharge = isWallCharge;
        context.facingDir = facingDir;

        if (!isWallCharge)
        {
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 2.5f, mask);
            if (hit.collider == null) return false;

            context.centerPoint = hit.point;
            context.hasNegativeCorner = TryFindGroundCorner(hit.point, -1f, groundSpreadWidth * 0.5f, mask, out context.negativeCorner);
            context.hasPositiveCorner = TryFindGroundCorner(hit.point, 1f, groundSpreadWidth * 0.5f, mask, out context.positiveCorner);
            return true;
        }

        RaycastHit2D wallHit = Physics2D.Raycast(origin, Vector2.right * facingDir, 2.0f, mask);
        if (wallHit.collider == null) return false;

        context.centerPoint = wallHit.point;
        context.hasNegativeCorner = TryFindWallCorner(wallHit.point, -1f, facingDir, wallSpreadHeight * 0.5f, mask, out context.negativeCorner);
        context.hasPositiveCorner = TryFindWallCorner(wallHit.point, 1f, facingDir, wallSpreadHeight * 0.5f, mask, out context.positiveCorner);
        return true;
    }

    private void PlaceAndActivateCrystal(int index, in SurfaceContext context)
    {
        ComputeCrystalPose(index, in context, out Vector3 targetPos, out Quaternion targetRot, out Vector3 targetScale, out Color tierColor);

        CrystalHandle handle = GetOrReuseCrystalHandle(index, targetPos, targetRot);
        if (handle.Obj == null) return;

        handle.Obj.transform.SetPositionAndRotation(targetPos, targetRot);
        handle.Obj.transform.localScale = targetScale;

        if (handle.Sr != null)
        {
            handle.Sr.sortingOrder = 0;
            handle.Sr.color = tierColor;
        }

        if (handle.Anim != null)
        {
            handle.Anim.SetBool("charging", true);
        }
    }

    private CrystalHandle GetOrReuseCrystalHandle(int index, Vector3 targetPos, Quaternion targetRot)
    {
        while (activeCrystals.Count <= index)
        {
            activeCrystals.Add(default);
        }

        CrystalHandle existing = activeCrystals[index];
        if (existing.Obj != null)
        {
            existing.Obj.SetActive(true);
            return existing;
        }

        GameObject obj = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(crystalPrefab, targetPos, targetRot)
            : Instantiate(crystalPrefab, targetPos, targetRot);

        if (obj == null) return default;

        CrystalHandle handle = new CrystalHandle
        {
            Obj = obj,
            Sr = obj.GetComponent<SpriteRenderer>(),
            Anim = obj.GetComponent<Animator>()
        };
        activeCrystals[index] = handle;
        return handle;
    }

    private void ComputeCrystalPose(int index, in SurfaceContext context, out Vector3 targetPos, out Quaternion targetRot, out Vector3 targetScale, out Color tierColor)
    {
        float t = crystalCount > 1 ? ((float)index / (crystalCount - 1)) - 0.5f : 0f;
        targetScale = EvaluateArcScale(t);

        float crossDir = (index % 2 == 0) ? 1f : -1f;
        float finalAngle = (-t * 10f) + crossDir * Random.Range(12f, 24f);

        GetDepthTier(index, out float baseZ, out tierColor);
        float zJitter = ((index * 0.000017f) % 0.00004f) - 0.00002f;
        float zPos = transform.position.z + baseZ + zJitter;

        float spread = !context.isWallCharge ? groundSpreadWidth : wallSpreadHeight;
        float totalDist = Mathf.Abs(t) * spread + Random.Range(-0.04f, 0.04f);

        if (!context.isWallCharge)
        {
            ComputeGroundPlacement(t, totalDist, finalAngle, zPos, in context, out targetPos, out targetRot);
        }
        else
        {
            ComputeWallPlacement(t, totalDist, finalAngle, zPos, in context, out targetPos, out targetRot);
        }

        targetPos += new Vector3(crystalOffset.x * context.facingDir, crystalOffset.y, crystalOffset.z);
    }

    private Vector3 EvaluateArcScale(float t)
    {
        float arcCurve = Mathf.Pow(Mathf.Abs(t) * 2f, 1.5f);
        float scaleY = Mathf.Max(0.35f, Mathf.Lerp(centerScale.y, edgeScale.y, arcCurve) + Random.Range(-0.25f, 0.25f));
        float scaleX = Mathf.Max(0.4f, Mathf.Lerp(centerScale.x, edgeScale.x, arcCurve) + Random.Range(-0.12f, 0.12f));
        return new Vector3(Random.value > 0.5f ? -scaleX : scaleX, scaleY, 1f);
    }

    private static void ComputeGroundPlacement(float t, float totalDist, float finalAngle, float zPos, in SurfaceContext context, out Vector3 targetPos, out Quaternion targetRot)
    {
        const float cornerBuffer = 0.08f;
        float sign = t == 0f ? 0f : Mathf.Sign(t);
        bool hasCorner = t < 0f ? context.hasNegativeCorner : context.hasPositiveCorner;
        CornerInfo corner = t < 0f ? context.negativeCorner : context.positiveCorner;
        Vector2 center = context.centerPoint;

        if (!hasCorner || totalDist < corner.distance - cornerBuffer)
        {
            targetPos = new Vector3(center.x + (sign * totalDist), center.y, zPos);
            targetRot = Quaternion.Euler(0f, 0f, finalAngle);
            return;
        }

        if (totalDist <= corner.distance + cornerBuffer)
        {
            targetPos = ComputeGroundCornerPose(corner, center.y, zPos, sign, finalAngle, out targetRot);
            return;
        }

        targetPos = ComputeGroundOverflowPose(corner, center.y, totalDist - corner.distance, zPos, sign, finalAngle, out targetRot);
    }

    private static Vector3 ComputeGroundCornerPose(CornerInfo corner, float centerY, float zPos, float sign, float finalAngle, out Quaternion targetRot)
    {
        Vector2 normal = (corner.type == CornerType.DropCliff)
            ? (Vector2.up + Vector2.right * sign).normalized
            : (Vector2.up - Vector2.right * sign).normalized;
        targetRot = Quaternion.FromToRotation(Vector2.up, normal) * Quaternion.Euler(0f, 0f, finalAngle);
        return new Vector3(corner.edgeCoordinate, centerY, zPos);
    }

    private static Vector3 ComputeGroundOverflowPose(CornerInfo corner, float centerY, float overflow, float zPos, float sign, float finalAngle, out Quaternion targetRot)
    {
        bool isDrop = corner.type == CornerType.DropCliff;
        Vector2 sideNormal = isDrop ? (Vector2.right * sign) : (-Vector2.right * sign);
        targetRot = Quaternion.FromToRotation(Vector2.up, sideNormal) * Quaternion.Euler(0f, 0f, finalAngle);
        return new Vector3(corner.edgeCoordinate, centerY + (isDrop ? -overflow : overflow), zPos);
    }

    private static void ComputeWallPlacement(float t, float totalDist, float finalAngle, float zPos, in SurfaceContext context, out Vector3 targetPos, out Quaternion targetRot)
    {
        const float cornerBuffer = 0.08f;
        float sign = t == 0f ? 0f : Mathf.Sign(t);
        Vector2 wallOutNormal = -Vector2.right * context.facingDir;
        bool hasCorner = t > 0f ? context.hasPositiveCorner : context.hasNegativeCorner;
        CornerInfo corner = t > 0f ? context.positiveCorner : context.negativeCorner;
        Vector2 center = context.centerPoint;

        if (!hasCorner || totalDist < corner.distance - cornerBuffer)
        {
            targetPos = new Vector3(center.x, center.y + (sign * totalDist), zPos);
            targetRot = Quaternion.FromToRotation(Vector2.up, wallOutNormal) * Quaternion.Euler(0f, 0f, finalAngle);
            return;
        }

        if (totalDist <= corner.distance + cornerBuffer)
        {
            targetPos = new Vector3(center.x, corner.edgeCoordinate, zPos);
            Vector2 cornerNormal = (wallOutNormal + Vector2.up).normalized;
            targetRot = Quaternion.FromToRotation(Vector2.up, cornerNormal) * Quaternion.Euler(0f, 0f, finalAngle);
            return;
        }

        float overflow = totalDist - corner.distance;
        float xShift = (t < 0f) ? -(context.facingDir * overflow) : (context.facingDir * overflow);
        targetPos = new Vector3(center.x + xShift, corner.edgeCoordinate, zPos);
        targetRot = Quaternion.Euler(0f, 0f, finalAngle);
    }

    private static void GetDepthTier(int index, out float baseZ, out Color tierColor)
    {
        switch (index % 4)
        {
            case 0:
                baseZ = 0.0004f;
                tierColor = new Color(0.85f, 0.87f, 0.95f, 1f);
                break;
            case 1:
                baseZ = 0.0006f;
                tierColor = Color.white;
                break;
            case 2:
                baseZ = 0.00045f;
                tierColor = new Color(0.90f, 0.92f, 0.98f, 1f);
                break;
            default:
                baseZ = 0.00055f;
                tierColor = new Color(0.95f, 0.97f, 1f, 1f);
                break;
        }
    }

    private bool TryFindGroundCorner(Vector2 startPos, float dirX, float maxRange, LayerMask mask, out CornerInfo corner)
    {
        corner = default;
        const float step = 0.08f;

        for (float currentDist = 0f; currentDist < maxRange; currentDist += step)
        {
            RaycastHit2D wallCheck = Physics2D.Raycast(new Vector2(startPos.x + (dirX * currentDist), startPos.y + 0.2f), Vector2.right * dirX, step + 0.05f, mask);
            if (wallCheck.collider != null)
            {
                corner = new CornerInfo { type = CornerType.ClimbWall, distance = currentDist, edgeCoordinate = wallCheck.point.x };
                return true;
            }

            float checkX = startPos.x + (dirX * (currentDist + step));
            RaycastHit2D floorCheck = Physics2D.Raycast(new Vector2(checkX, startPos.y + 0.4f), Vector2.down, 0.8f, mask);
            if (floorCheck.collider == null || Mathf.Abs(floorCheck.point.y - startPos.y) > 0.35f)
            {
                corner = new CornerInfo { type = CornerType.DropCliff, distance = currentDist, edgeCoordinate = startPos.x + (dirX * currentDist) };
                return true;
            }
        }

        return false;
    }

    private bool TryFindWallCorner(Vector2 startPos, float dirY, int facingDir, float maxRange, LayerMask mask, out CornerInfo corner)
    {
        corner = default;
        if (dirY < 0f)
        {
            RaycastHit2D floorHit = Physics2D.Raycast(new Vector2(startPos.x - facingDir * 0.15f, startPos.y), Vector2.down, maxRange, mask);
            if (floorHit.collider != null)
            {
                corner = new CornerInfo { type = CornerType.ClimbWall, distance = startPos.y - floorHit.point.y, edgeCoordinate = floorHit.point.y };
                return true;
            }
            return false;
        }

        Vector2 wallDir = Vector2.right * facingDir;
        const float step = 0.08f;
        for (float currentDist = 0f; currentDist < maxRange; currentDist += step)
        {
            float checkY = startPos.y + currentDist + step;
            RaycastHit2D wallCheck = Physics2D.Raycast(new Vector2(startPos.x - facingDir * 0.2f, checkY), wallDir, 0.5f, mask);
            if (wallCheck.collider == null)
            {
                corner = new CornerInfo { type = CornerType.DropCliff, distance = currentDist, edgeCoordinate = checkY - step * 0.5f };
                return true;
            }
        }

        return false;
    }
}
