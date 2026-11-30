using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

public class SuperDashCrystalVFX : MonoBehaviour
{
    private const float ShrinkDespawnDelay = 0.25f;

    private enum CornerType { DropCliff, ClimbWall }

    private struct CornerInfo
    {
        public CornerType type;
        public float distance;
        public float edgeCoordinate;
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
    private readonly List<GameObject> activeCrystals = new List<GameObject>();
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

    public void SetCharging(bool charging, bool isWallCharge = false)
    {
        if (charging)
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

            DespawnAllActiveCrystals();
            spawnWaveCoroutine = StartCoroutine(SpawnCrissCrossUArchWaveRoutine(isWallCharge));
        }
        else
        {
            if (spawnWaveCoroutine != null)
            {
                StopCoroutine(spawnWaveCoroutine);
                spawnWaveCoroutine = null;
            }

            for (int i = 0; i < activeCrystals.Count; i++)
            {
                GameObject obj = activeCrystals[i];
                if (obj == null) continue;
                Animator anim = obj.GetComponent<Animator>();
                if (anim != null && obj.activeSelf)
                {
                    anim.SetBool("charging", false);
                }
            }

            if (disableCrystalsCoroutine != null)
            {
                StopCoroutine(disableCrystalsCoroutine);
            }
            disableCrystalsCoroutine = StartCoroutine(DespawnCrystalsAfterShrink(ShrinkDespawnDelay));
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
            GameObject obj = activeCrystals[i];
            if (obj == null) continue;

            if (PoolManager.HasInstance)
            {
                PoolManager.Instance.Despawn(obj);
            }
            else
            {
                Destroy(obj);
            }
        }
        activeCrystals.Clear();
    }

    private void OnDisable()
    {
        if (spawnWaveCoroutine != null)
        {
            StopCoroutine(spawnWaveCoroutine);
            spawnWaveCoroutine = null;
        }
        if (disableCrystalsCoroutine != null)
        {
            StopCoroutine(disableCrystalsCoroutine);
            disableCrystalsCoroutine = null;
        }
        DespawnAllActiveCrystals();
    }

    private IEnumerator SpawnCrissCrossUArchWaveRoutine(bool isWallCharge)
    {
        if (crystalPrefab == null || crystalCount <= 0) yield break;

        TryPrewarmPool();

        LayerMask mask = surfaceLayer.value != 0 ? surfaceLayer : LayerMask.GetMask("Ground");
        Vector2 origin = transform.position;
        int facingDir = entity != null ? entity.facingDir : (transform.localScale.x < 0f ? 1 : -1);

        Vector2 centerPoint;
        bool hasLeftCorner = false, hasRightCorner = false;
        CornerInfo leftCorner = default, rightCorner = default;

        bool hasCornerUp = false, hasCornerDown = false;
        CornerInfo cornerUp = default, cornerDown = default;

        if (!isWallCharge)
        {
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 2.5f, mask);
            if (hit.collider == null) yield break;
            centerPoint = hit.point;

            hasLeftCorner = TryFindGroundCorner(centerPoint, -1f, groundSpreadWidth * 0.5f, mask, out leftCorner);
            hasRightCorner = TryFindGroundCorner(centerPoint, 1f, groundSpreadWidth * 0.5f, mask, out rightCorner);
        }
        else
        {
            Vector2 wallDir = Vector2.right * facingDir;
            RaycastHit2D hit = Physics2D.Raycast(origin, wallDir, 2.0f, mask);
            if (hit.collider == null) yield break;
            centerPoint = hit.point;

            hasCornerUp = TryFindWallCorner(centerPoint, 1f, facingDir, wallSpreadHeight * 0.5f, mask, out cornerUp);
            hasCornerDown = TryFindWallCorner(centerPoint, -1f, facingDir, wallSpreadHeight * 0.5f, mask, out cornerDown);
        }

        List<int> sortedIndices = new List<int>(crystalCount);
        for (int i = 0; i < crystalCount; i++) sortedIndices.Add(i);

        int midIndex = crystalCount / 2;
        sortedIndices.Sort((a, b) => Mathf.Abs(a - midIndex).CompareTo(Mathf.Abs(b - midIndex)));

        int currentStep = 0;

        foreach (int i in sortedIndices)
        {
            int distFromCenter = Mathf.Abs(i - midIndex);

            if (distFromCenter > currentStep)
            {
                yield return new WaitForSeconds(waveInterval);
                currentStep = distFromCenter;
            }

            ComputeCrystalPlacement(
                i, isWallCharge, facingDir, centerPoint,
                hasLeftCorner, hasRightCorner, leftCorner, rightCorner,
                hasCornerUp, hasCornerDown, cornerUp, cornerDown,
                out Vector3 targetPos, out Quaternion targetRot, out Vector3 targetScale, out Color tierColor);

            GameObject crystalObj = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(crystalPrefab, targetPos, targetRot)
                : Instantiate(crystalPrefab, targetPos, targetRot);

            if (crystalObj == null) continue;
            activeCrystals.Add(crystalObj);

            crystalObj.transform.localScale = targetScale;

            SpriteRenderer crystalSr = crystalObj.GetComponent<SpriteRenderer>();
            if (crystalSr != null)
            {
                crystalSr.sortingOrder = 0;
                crystalSr.color = tierColor;
            }

            Animator crystalAnim = crystalObj.GetComponent<Animator>();
            if (crystalAnim != null)
            {
                crystalAnim.SetBool("charging", true);
            }
        }
    }

    private void ComputeCrystalPlacement(
        int i, bool isWallCharge, int facingDir, Vector2 centerPoint,
        bool hasLeftCorner, bool hasRightCorner, CornerInfo leftCorner, CornerInfo rightCorner,
        bool hasCornerUp, bool hasCornerDown, CornerInfo cornerUp, CornerInfo cornerDown,
        out Vector3 targetPos, out Quaternion targetRot, out Vector3 targetScale, out Color tierColor)
    {
        float t = crystalCount > 1 ? ((float)i / (crystalCount - 1)) - 0.5f : 0f;
        float normalizedDist = Mathf.Abs(t) * 2f;
        float arcCurve = Mathf.Pow(normalizedDist, 1.5f);

        float finalScaleY = Mathf.Max(0.35f, Mathf.Lerp(centerScale.y, edgeScale.y, arcCurve) + Random.Range(-0.25f, 0.25f));
        float finalScaleX = Mathf.Max(0.4f, Mathf.Lerp(centerScale.x, edgeScale.x, arcCurve) + Random.Range(-0.12f, 0.12f));
        bool randomFlip = Random.value > 0.5f;
        targetScale = new Vector3(randomFlip ? -finalScaleX : finalScaleX, finalScaleY, 1f);

        float crossDirection = (i % 2 == 0) ? 1f : -1f;
        float finalAngle = (-t * 10f) + crossDirection * Random.Range(12f, 24f);

        GetDepthTier(i, out float baseZ, out tierColor);
        float zMicroJitter = ((i * 0.000017f) % 0.00004f) - 0.00002f;
        float zPos = transform.position.z + baseZ + zMicroJitter;

        float totalTargetDist = Mathf.Abs(t) * (!isWallCharge ? groundSpreadWidth : wallSpreadHeight) + Random.Range(-0.04f, 0.04f);
        float sign = t == 0f ? 0f : Mathf.Sign(t);
        const float cornerBuffer = 0.08f;

        if (!isWallCharge)
        {
            bool hasCorner = (t < 0f) ? hasLeftCorner : hasRightCorner;
            CornerInfo corner = (t < 0f) ? leftCorner : rightCorner;

            if (!hasCorner || totalTargetDist < corner.distance - cornerBuffer)
            {
                targetPos = new Vector3(centerPoint.x + (sign * totalTargetDist), centerPoint.y, zPos);
                targetRot = Quaternion.Euler(0f, 0f, finalAngle);
            }
            else if (totalTargetDist <= corner.distance + cornerBuffer)
            {
                targetPos = new Vector3(corner.edgeCoordinate, centerPoint.y, zPos);
                Vector2 cornerNormal = (corner.type == CornerType.DropCliff)
                    ? (Vector2.up + (Vector2.right * sign)).normalized
                    : (Vector2.up - (Vector2.right * sign)).normalized;
                targetRot = Quaternion.FromToRotation(Vector2.up, cornerNormal) * Quaternion.Euler(0f, 0f, finalAngle);
            }
            else
            {
                float overflow = totalTargetDist - corner.distance;
                bool isDrop = corner.type == CornerType.DropCliff;
                targetPos = new Vector3(corner.edgeCoordinate, centerPoint.y + (isDrop ? -overflow : overflow), zPos);
                Vector2 sideNormal = isDrop ? (Vector2.right * sign) : (-Vector2.right * sign);
                targetRot = Quaternion.FromToRotation(Vector2.up, sideNormal) * Quaternion.Euler(0f, 0f, finalAngle);
            }
        }
        else
        {
            Vector2 wallOutNormal = -Vector2.right * facingDir;
            bool hasCorner = (t > 0f) ? hasCornerUp : hasCornerDown;
            CornerInfo corner = (t > 0f) ? cornerUp : cornerDown;

            if (!hasCorner || totalTargetDist < corner.distance - cornerBuffer)
            {
                targetPos = new Vector3(centerPoint.x, centerPoint.y + (sign * totalTargetDist), zPos);
                targetRot = Quaternion.FromToRotation(Vector2.up, wallOutNormal) * Quaternion.Euler(0f, 0f, finalAngle);
            }
            else if (totalTargetDist <= corner.distance + cornerBuffer)
            {
                targetPos = new Vector3(centerPoint.x, corner.edgeCoordinate, zPos);
                Vector2 cornerNormal = (wallOutNormal + Vector2.up).normalized;
                targetRot = Quaternion.FromToRotation(Vector2.up, cornerNormal) * Quaternion.Euler(0f, 0f, finalAngle);
            }
            else
            {
                float overflow = totalTargetDist - corner.distance;
                float xShift = (t < 0f) ? -(facingDir * overflow) : (facingDir * overflow);
                targetPos = new Vector3(centerPoint.x + xShift, corner.edgeCoordinate, zPos);
                targetRot = Quaternion.Euler(0f, 0f, finalAngle);
            }
        }

        targetPos += new Vector3(crystalOffset.x * facingDir, crystalOffset.y, crystalOffset.z);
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
        float currentDist = 0f;

        while (currentDist < maxRange)
        {
            float nextDist = currentDist + step;
            float checkX = startPos.x + (dirX * nextDist);

            RaycastHit2D wallCheck = Physics2D.Raycast(new Vector2(startPos.x + (dirX * currentDist), startPos.y + 0.2f), Vector2.right * dirX, step + 0.05f, mask);
            if (wallCheck.collider != null)
            {
                corner.type = CornerType.ClimbWall;
                corner.distance = currentDist;
                corner.edgeCoordinate = wallCheck.point.x;
                return true;
            }

            RaycastHit2D floorCheck = Physics2D.Raycast(new Vector2(checkX, startPos.y + 0.4f), Vector2.down, 0.8f, mask);
            if (floorCheck.collider == null || Mathf.Abs(floorCheck.point.y - startPos.y) > 0.35f)
            {
                corner.type = CornerType.DropCliff;
                corner.distance = currentDist;
                corner.edgeCoordinate = startPos.x + (dirX * currentDist);
                return true;
            }

            currentDist += step;
        }

        return false;
    }

    private bool TryFindWallCorner(Vector2 startPos, float dirY, int facingDir, float maxRange, LayerMask mask, out CornerInfo corner)
    {
        corner = default;
        Vector2 wallDir = Vector2.right * facingDir;

        if (dirY < 0f)
        {
            RaycastHit2D floorHit = Physics2D.Raycast(new Vector2(startPos.x - facingDir * 0.15f, startPos.y), Vector2.down, maxRange, mask);
            if (floorHit.collider != null)
            {
                corner.type = CornerType.ClimbWall;
                corner.distance = startPos.y - floorHit.point.y;
                corner.edgeCoordinate = floorHit.point.y;
                return true;
            }
        }
        else
        {
            const float step = 0.08f;
            float currentDist = 0f;
            while (currentDist < maxRange)
            {
                float checkY = startPos.y + (currentDist + step);
                RaycastHit2D wallCheck = Physics2D.Raycast(new Vector2(startPos.x - facingDir * 0.2f, checkY), wallDir, 0.5f, mask);
                if (wallCheck.collider == null)
                {
                    corner.type = CornerType.DropCliff;
                    corner.distance = currentDist;
                    corner.edgeCoordinate = checkY - step * 0.5f;
                    return true;
                }
                currentDist += step;
            }
        }

        return false;
    }
}
