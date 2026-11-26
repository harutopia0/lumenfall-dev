using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Lumenfall.Core;

public class Entity_VFX : MonoBehaviour
{
    private SpriteRenderer sr;
    private Entity entity;
    private Entity_Combat combat;

    [Header("On Damage VFX")]
    [SerializeField] private Material onDamageMaterial;
    [SerializeField] private float onDamageVfxDuration = 0.15f;
    private Material originalMaterial;
    private Coroutine onDamageVfxCoroutine;

    [Header("Movement VFX")]
    [SerializeField] private GameObject dashVfxPrefab;
    [SerializeField] private Vector3 dashVfxOffset = Vector3.zero;

    [Header("Slash VFX")]
    [SerializeField] private Animator slashVfxAnim;

    [Header("Focus VFX")]
    [SerializeField] private GameObject focusChargeObj;
    [SerializeField] private GameObject focusBurstPrefab;
    [SerializeField] private Vector3 focusBurstOffset = Vector3.zero;

    [Header("Fireball VFX")]
    [SerializeField] private GameObject fireballMuzzlePrefab;
    [SerializeField] private Vector3 fireballMuzzleOffset = Vector3.zero;

    [Header("Scream VFX")]
    [SerializeField] private GameObject screamPrefab;
    [SerializeField] private Vector3 screamOffset = Vector3.zero;
    [SerializeField] private Vector2 screamScale = Vector3.one;

    [Header("Desolate Dive VFX")]
    [SerializeField] private GameObject diveShockwavePrefab;
    [SerializeField] private Vector3 diveShockwaveOffset = Vector3.zero;

    [Header("Wall Jump VFX")]
    [SerializeField] private GameObject wallJumpPuffPrefab;
    [SerializeField] private Vector3 wallJumpPuffOffset = Vector3.zero;

    [Header("Double Jump VFX")]
    [SerializeField] private Animator doubleJumpWingsAnim;

    [Header("Super Dash VFX")]
    [SerializeField] private GameObject superDashTrailObj;
    [SerializeField] private GameObject superDashBurstPrefab;
    [SerializeField] private Vector3 superDashBurstOffset = Vector3.zero;
    [SerializeField] private GameObject superDashTrailEndPrefab;
    [SerializeField] private Vector3 superDashTrailEndOffset = Vector3.zero;
    [SerializeField] private GameObject superDashBreakPrefab;
    [SerializeField] private Vector3 superDashBreakOffset = Vector3.zero;
    [SerializeField] private GameObject superDashChargeObj; 
    [SerializeField] private Vector3 superDashChargeWallOffset = Vector3.zero;
    [SerializeField] private Animator superDashBlingAnim;
    private Vector3 initialChargeLocalPos;
    private Quaternion initialChargeLocalRot;

    private enum CornerType { DropCliff, ClimbWall }

    private struct CornerInfo
    {
        public CornerType type;
        public float distance;
        public float edgeCoordinate;
    }

    [Header("Super Dash Extreme Criss-Cross U-Arch")]
    [SerializeField] private GameObject crystalPrefab;
    [SerializeField] private Vector3 crystalOffset = Vector3.zero;
    [SerializeField] private int crystalCount = 20;
    [SerializeField] private float groundSpreadWidth = 5f;
    [SerializeField] private float wallSpreadHeight = 5f;
    [SerializeField] private float waveInterval = 0.018f;
    [SerializeField] private Vector2 centerScale = new Vector2(0.3f, 0.45f);
    [SerializeField] private Vector2 edgeScale = new Vector2(1.75f, 3.5f);
    [SerializeField] private LayerMask surfaceLayer;

    private List<Animator> crystalPool = new List<Animator>();
    private List<SpriteRenderer> crystalRenderers = new List<SpriteRenderer>();
    private Coroutine spawnWaveCoroutine;
    private Coroutine disableCrystalsCoroutine;
    private Transform vfxContainer;

    public void PlayDoubleJumpWingsVfx()
    {
        if (doubleJumpWingsAnim != null)
        {
            doubleJumpWingsAnim.Play("doubleJumpWings", 0, 0f);
        }
    }

    private GameObject SpawnVfx(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;
        if (PoolManager.HasInstance)
        {
            return PoolManager.Instance.Spawn(prefab, position, rotation);
        }
        return Instantiate(prefab, position, rotation);
    }

    public void PlayFireballMuzzleVfx()
    {
        if (fireballMuzzlePrefab == null) return;
        Vector3 spawnPos = transform.position + new Vector3(fireballMuzzleOffset.x * entity.facingDir, fireballMuzzleOffset.y, fireballMuzzleOffset.z);
        GameObject muzzle = SpawnVfx(fireballMuzzlePrefab, spawnPos, Quaternion.identity);
        if (muzzle != null)
        {
            muzzle.transform.localScale = new Vector3(entity.facingDir, 1f, 1f);
            if (entity is Player player)
            {
                muzzle.GetComponent<Fireball_Muzzle>()?.Setup(player);
            }
        }
    }

    public void PlayScreamVfx()
    {
        if (screamPrefab == null) return;

        Vector3 spawnPos = transform.position + new Vector3(screamOffset.x * entity.facingDir, screamOffset.y, screamOffset.z);

        GameObject screamObj = SpawnVfx(screamPrefab, spawnPos, Quaternion.identity);
        if (screamObj != null)
        {
            screamObj.transform.localScale = new Vector3(screamScale.x * entity.facingDir, screamScale.y, 1f);
        }
    }

    public GameObject PlayDiveShockwaveVfx()
    {
        if (diveShockwavePrefab == null) return null;

        Vector3 spawnPos = transform.position + diveShockwaveOffset;
        return SpawnVfx(diveShockwavePrefab, spawnPos, Quaternion.identity);
    }

    private void InitializeCrystalPool()
    {
        if (crystalPrefab == null) return;

        if (vfxContainer == null)
        {
            GameObject containerObj = new GameObject("_SuperDash_Crystal_Container");
            if (gameObject.scene.isLoaded)
            {
                SceneManager.MoveGameObjectToScene(containerObj, gameObject.scene);
            }
            vfxContainer = containerObj.transform;
        }

        for (int i = 0; i < crystalCount; i++)
        {
            GameObject obj = Instantiate(crystalPrefab, transform.position, Quaternion.identity, vfxContainer);
            obj.SetActive(false);
            crystalPool.Add(obj.GetComponent<Animator>());
            crystalRenderers.Add(obj.GetComponent<SpriteRenderer>());
        }
    }

    private void OnDestroy()
    {
        if (vfxContainer != null) Destroy(vfxContainer.gameObject);
    }

    private Animator focusChargeAnim;

    public void SetFocusCharging(bool isCharging, float normalizedStartTime = 0f)
    {
        if (focusChargeObj != null)
        {
            focusChargeObj.SetActive(isCharging);
            if (isCharging && focusChargeAnim != null)
            {
                focusChargeAnim.Play("focusChargeEffect", 0, normalizedStartTime);
            }
        }
    }
    public void PlayFocusBurstVfx(Vector3 position)
    {
        if (focusBurstPrefab == null) return;
        Vector3 spawnPos = position + new Vector3(focusBurstOffset.x * entity.facingDir, focusBurstOffset.y, focusBurstOffset.z);
        Quaternion vfxRot = Quaternion.Euler(0f, entity.facingDir == -1 ? 0f : 180f, 0f);
        SpawnVfx(focusBurstPrefab, spawnPos, vfxRot);
    }

    public void PlayWallJumpPuffVfx(Vector3 position, int jumpDirection)
    {
        if (wallJumpPuffPrefab == null) return;
        Vector3 spawnPos = position + new Vector3(wallJumpPuffOffset.x * jumpDirection, wallJumpPuffOffset.y, wallJumpPuffOffset.z);
        Quaternion rotation = jumpDirection > 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
        SpawnVfx(wallJumpPuffPrefab, spawnPos, rotation);
    }

    public void SetSuperDashCharging(bool charging, bool isWallCharge = false)
    {
        if (charging)
        {
            if (disableCrystalsCoroutine != null) StopCoroutine(disableCrystalsCoroutine);
            if (spawnWaveCoroutine != null) StopCoroutine(spawnWaveCoroutine);

            spawnWaveCoroutine = StartCoroutine(SpawnCrissCrossUArchWaveRoutine(isWallCharge));
        }
        else
        {
            if (spawnWaveCoroutine != null) StopCoroutine(spawnWaveCoroutine);

            foreach (var anim in crystalPool)
            {
                if (anim != null && anim.gameObject.activeSelf)
                {
                    anim.SetBool("charging", false);
                }
            }

            if (disableCrystalsCoroutine != null) StopCoroutine(disableCrystalsCoroutine);
            disableCrystalsCoroutine = StartCoroutine(DisableCrystalsAfterShrink(0.25f));
        }

        if (superDashChargeObj != null)
        {
            if (charging)
            {
                if (isWallCharge)
                {
                    superDashChargeObj.transform.localRotation = Quaternion.FromToRotation(Vector3.up, Vector3.right);
                    superDashChargeObj.transform.localPosition = superDashChargeWallOffset;
                }
                else
                {
                    superDashChargeObj.transform.localRotation = initialChargeLocalRot;
                    superDashChargeObj.transform.localPosition = initialChargeLocalPos;
                }
            }
            else
            {
                superDashChargeObj.transform.localRotation = initialChargeLocalRot;
                superDashChargeObj.transform.localPosition = initialChargeLocalPos;
            }

            superDashChargeObj.SetActive(charging);
        }
    }

    private IEnumerator DisableCrystalsAfterShrink(float delay)
    {
        yield return new WaitForSeconds(delay);
        foreach (var anim in crystalPool)
        {
            anim.gameObject.SetActive(false);
        }
    }

    private IEnumerator SpawnCrissCrossUArchWaveRoutine(bool isWallCharge)
    {
        if (crystalPool.Count == 0 || crystalPool[0] == null)
        {
            crystalPool.Clear();
            crystalRenderers.Clear();
            InitializeCrystalPool();
        }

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

        List<int> sortedIndices = new List<int>();
        for (int i = 0; i < crystalPool.Count; i++) sortedIndices.Add(i);

        int midIndex = crystalPool.Count / 2;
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

            float t = crystalPool.Count > 1 ? ((float)i / (crystalPool.Count - 1)) - 0.5f : 0f;

            if (i >= crystalPool.Count || crystalPool[i] == null) continue;
            Animator crystalAnim = crystalPool[i];
            SpriteRenderer crystalSr = crystalRenderers[i];
            crystalAnim.gameObject.SetActive(true);

            float normalizedDist = Mathf.Abs(t) * 2f;
            float arcCurve = Mathf.Pow(normalizedDist, 1.5f);

            float baseScaleY = Mathf.Lerp(centerScale.y, edgeScale.y, arcCurve);
            float baseScaleX = Mathf.Lerp(centerScale.x, edgeScale.x, arcCurve);

            float heightJitter = Random.Range(-0.25f, 0.25f);
            float widthJitter = Random.Range(-0.12f, 0.12f);

            float finalScaleY = Mathf.Max(0.35f, baseScaleY + heightJitter);
            float finalScaleX = Mathf.Max(0.4f, baseScaleX + widthJitter);

            bool randomFlip = Random.value > 0.5f;
            crystalAnim.transform.localScale = new Vector3(randomFlip ? -finalScaleX : finalScaleX, finalScaleY, 1f);

            float crossDirection = (i % 2 == 0) ? 1f : -1f;
            float crossAngle = crossDirection * Random.Range(12f, 24f);
            float finalAngle = (-t * 10f) + crossAngle;

            int depthTier = i % 4;
            float baseZ;
            Color tierColor;

            switch (depthTier)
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

            float zMicroJitter = ((i * 0.000017f) % 0.00004f) - 0.00002f;
            float finalZOffset = baseZ + zMicroJitter;

            if (crystalSr != null)
            {
                crystalSr.sortingOrder = 0;
                crystalSr.color = tierColor;
            }

            float zPos = transform.position.z + finalZOffset;
            Vector3 targetPos;
            Quaternion targetRot;

            float rootJitter = Random.Range(-0.04f, 0.04f);
            float totalTargetDist = Mathf.Abs(t) * (!isWallCharge ? groundSpreadWidth : wallSpreadHeight) + rootJitter;

            if (!isWallCharge)
            {
                float sign = Mathf.Sign(t);
                if (t == 0) sign = 0;

                bool hasCorner = (t < 0) ? hasLeftCorner : hasRightCorner;
                CornerInfo corner = (t < 0) ? leftCorner : rightCorner;
                float cornerBuffer = 0.08f;

                if (!hasCorner || totalTargetDist < corner.distance - cornerBuffer)
                {
                    targetPos = new Vector3(centerPoint.x + (sign * totalTargetDist), centerPoint.y, zPos);
                    targetRot = Quaternion.Euler(0, 0, finalAngle);
                }
                else if (totalTargetDist <= corner.distance + cornerBuffer)
                {
                    targetPos = new Vector3(corner.edgeCoordinate, centerPoint.y, zPos);
                    Vector2 cornerNormal = (corner.type == CornerType.DropCliff)
                        ? (Vector2.up + (Vector2.right * sign)).normalized
                        : (Vector2.up - (Vector2.right * sign)).normalized;
                    targetRot = Quaternion.FromToRotation(Vector2.up, cornerNormal) * Quaternion.Euler(0, 0, finalAngle);
                }
                else
                {
                    float overflow = totalTargetDist - corner.distance;

                    if (corner.type == CornerType.DropCliff)
                    {
                        targetPos = new Vector3(corner.edgeCoordinate, centerPoint.y - overflow, zPos);
                        Vector2 cliffNormal = Vector2.right * sign;
                        targetRot = Quaternion.FromToRotation(Vector2.up, cliffNormal) * Quaternion.Euler(0, 0, finalAngle);
                    }
                    else
                    {
                        targetPos = new Vector3(corner.edgeCoordinate, centerPoint.y + overflow, zPos);
                        Vector2 wallNormal = -Vector2.right * sign;
                        targetRot = Quaternion.FromToRotation(Vector2.up, wallNormal) * Quaternion.Euler(0, 0, finalAngle);
                    }
                }
            }
            else
            {
                float sign = Mathf.Sign(t);
                if (t == 0) sign = 0;
                Vector2 wallOutNormal = -Vector2.right * facingDir;
                float cornerBuffer = 0.08f;

                bool hasCorner = (t > 0) ? hasCornerUp : hasCornerDown;
                CornerInfo corner = (t > 0) ? cornerUp : cornerDown;

                if (!hasCorner || totalTargetDist < corner.distance - cornerBuffer)
                {
                    targetPos = new Vector3(centerPoint.x, centerPoint.y + (sign * totalTargetDist), zPos);
                    targetRot = Quaternion.FromToRotation(Vector2.up, wallOutNormal) * Quaternion.Euler(0, 0, finalAngle);
                }
                else if (totalTargetDist <= corner.distance + cornerBuffer)
                {
                    targetPos = new Vector3(centerPoint.x, corner.edgeCoordinate, zPos);
                    Vector2 cornerNormal = (wallOutNormal + Vector2.up).normalized;
                    targetRot = Quaternion.FromToRotation(Vector2.up, cornerNormal) * Quaternion.Euler(0, 0, finalAngle);
                }
                else
                {
                    float overflow = totalTargetDist - corner.distance;

                    if (t < 0)
                    {
                        targetPos = new Vector3(centerPoint.x - (facingDir * overflow), corner.edgeCoordinate, zPos);
                    }
                    else
                    {
                        targetPos = new Vector3(centerPoint.x + (facingDir * overflow), corner.edgeCoordinate, zPos);
                    }

                    targetRot = Quaternion.Euler(0, 0, finalAngle);
                }
            }

            targetPos += new Vector3(crystalOffset.x * facingDir, crystalOffset.y, crystalOffset.z);

            crystalAnim.transform.position = targetPos;
            crystalAnim.transform.rotation = targetRot;
            crystalAnim.SetBool("charging", true);
        }
    }

    private bool TryFindGroundCorner(Vector2 startPos, float dirX, float maxRange, LayerMask mask, out CornerInfo corner)
    {
        corner = default;
        float step = 0.08f;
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

        if (dirY < 0)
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
            float step = 0.08f;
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

    public void PlaySuperDashBlingVfx()
    {
        if (superDashBlingAnim != null)
        {
            superDashBlingAnim.Play("sdFxBling", 0, 0f);
        }
    }

    public void PlaySuperDashTrailEndVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        if (superDashTrailEndPrefab == null) return;
        Vector3 spawnPos = position + new Vector3(superDashTrailEndOffset.x * facingDir, superDashTrailEndOffset.y, superDashTrailEndOffset.z);
        Quaternion vfxRot = Quaternion.Euler(0f, facingDir == -1 ? 0f : 180f, rotation.eulerAngles.z);
        SpawnVfx(superDashTrailEndPrefab, spawnPos, vfxRot);
    }

    public void SetSuperDashTrail(bool active)
    {
        if (superDashTrailObj != null) superDashTrailObj.SetActive(active);
    }

    public void PlaySuperDashBurstVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        if (superDashBurstPrefab == null) return;

        Vector3 spawnPos = position + new Vector3(superDashBurstOffset.x * facingDir, superDashBurstOffset.y, superDashBurstOffset.z);
        Quaternion vfxRot = Quaternion.Euler(0f, facingDir == -1 ? 0f : 180f, rotation.eulerAngles.z);
        SpawnVfx(superDashBurstPrefab, spawnPos, vfxRot);
    }

    public void PlaySuperDashBreakVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        if (superDashBreakPrefab == null) return;
        Vector3 spawnPos = position + new Vector3(superDashBreakOffset.x * facingDir, superDashBreakOffset.y, superDashBreakOffset.z);
        Quaternion vfxRot = Quaternion.Euler(0f, facingDir == -1 ? 0f : 180f, rotation.eulerAngles.z);
        SpawnVfx(superDashBreakPrefab, spawnPos, vfxRot);
    }

    private void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        entity = GetComponent<Entity>();
        combat = GetComponent<Entity_Combat>();

        if (sr != null)
        {
            originalMaterial = sr.material;
        }

        if (superDashChargeObj != null)
        {
            initialChargeLocalPos = superDashChargeObj.transform.localPosition;
            initialChargeLocalRot = superDashChargeObj.transform.localRotation;
        }

        if (focusChargeObj != null)
        {
            focusChargeAnim = focusChargeObj.GetComponent<Animator>();
        }

        if (onDamageMaterial != null)
        {
            onDamageMaterial = new Material(onDamageMaterial);
        }
    }

    public void PlaySlashVfx(Entity_Combat.AttackDirection dir)
    {
        if (slashVfxAnim == null || combat == null) return;

        Transform currentCheck = combat.GetCurrentCheckTransform();
        if (currentCheck != null)
        {
            slashVfxAnim.transform.localPosition = currentCheck.localPosition;
        }

        switch (dir)
        {
            case Entity_Combat.AttackDirection.Side:
                slashVfxAnim.Play("slashEffect", 0, 0f);
                break;
            case Entity_Combat.AttackDirection.Up:
                slashVfxAnim.Play("upSlashEffect", 0, 0f);
                break;
            case Entity_Combat.AttackDirection.Down:
                slashVfxAnim.Play("downSlashEffect", 0, 0f);
                break;
        }
    }

    public void PlayDashVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        if (dashVfxPrefab == null) return;

        Vector3 spawnPos = position + new Vector3(dashVfxOffset.x * facingDir, dashVfxOffset.y, dashVfxOffset.z);
        Quaternion vfxRot = Quaternion.Euler(0f, facingDir == -1 ? 0f : 180f, rotation.eulerAngles.z);
        SpawnVfx(dashVfxPrefab, spawnPos, vfxRot);
    }

    public void PlayOnDamageVfx()
    {
        if (onDamageVfxCoroutine != null)
        {
            StopCoroutine(onDamageVfxCoroutine);
        }

        onDamageVfxCoroutine = StartCoroutine(OnDamageVfxCo());
    }

    private IEnumerator OnDamageVfxCo()
    {
        sr.material = onDamageMaterial;

        yield return new WaitForSeconds(onDamageVfxDuration);

        sr.material = originalMaterial;
    }
}
