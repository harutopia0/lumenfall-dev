using UnityEngine;
using Lumenfall.Core;

public class Player_VFX : MonoBehaviour
{
    private Entity entity;
    private Entity_Combat combat;
    private SuperDashCrystalVFX crystalVfx;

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
    [SerializeField] private Vector2 screamScale = Vector2.one;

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

    private Vector3 initialChargeLocalPos;
    private Quaternion initialChargeLocalRot;
    private Animator focusChargeAnim;

    private void Awake()
    {
        entity = GetComponent<Entity>();
        combat = GetComponent<Entity_Combat>();
        crystalVfx = GetComponent<SuperDashCrystalVFX>();

        if (superDashChargeObj != null)
        {
            initialChargeLocalPos = superDashChargeObj.transform.localPosition;
            initialChargeLocalRot = superDashChargeObj.transform.localRotation;
        }

        if (focusChargeObj != null)
        {
            focusChargeAnim = focusChargeObj.GetComponent<Animator>();
        }
    }

    public void PlayDoubleJumpWingsVfx()
    {
        if (doubleJumpWingsAnim != null)
        {
            doubleJumpWingsAnim.Play("doubleJumpWings", 0, 0f);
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
        SpawnDirectionalVfx(dashVfxPrefab, position, dashVfxOffset, rotation, facingDir);
    }

    public void PlayWallJumpPuffVfx(Vector3 position, int jumpDirection)
    {
        if (wallJumpPuffPrefab == null) return;

        Vector3 spawnPos = position + new Vector3(wallJumpPuffOffset.x * jumpDirection, wallJumpPuffOffset.y, wallJumpPuffOffset.z);
        Quaternion rotation = jumpDirection > 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
        SpawnPooledVfx(wallJumpPuffPrefab, spawnPos, rotation);
    }

    public void SetFocusCharging(bool isCharging, float normalizedStartTime = 0f)
    {
        if (focusChargeObj == null) return;

        focusChargeObj.SetActive(isCharging);
        if (isCharging && focusChargeAnim != null)
        {
            focusChargeAnim.Play("focusChargeEffect", 0, normalizedStartTime);
        }
    }

    public void PlayFocusBurstVfx(Vector3 position)
    {
        if (focusBurstPrefab == null || entity == null) return;

        Vector3 spawnPos = position + new Vector3(focusBurstOffset.x * entity.facingDir, focusBurstOffset.y, focusBurstOffset.z);
        Quaternion vfxRot = Quaternion.Euler(0f, entity.facingDir == -1 ? 0f : 180f, 0f);
        SpawnPooledVfx(focusBurstPrefab, spawnPos, vfxRot);
    }

    public void PlayFireballMuzzleVfx()
    {
        if (fireballMuzzlePrefab == null || entity == null) return;

        Vector3 spawnPos = transform.position + new Vector3(fireballMuzzleOffset.x * entity.facingDir, fireballMuzzleOffset.y, fireballMuzzleOffset.z);
        GameObject muzzle = SpawnPooledVfx(fireballMuzzlePrefab, spawnPos, Quaternion.identity);
        if (muzzle == null) return;

        muzzle.transform.localScale = new Vector3(entity.facingDir, 1f, 1f);
        if (entity is Player player)
        {
            muzzle.GetComponent<Fireball_Muzzle>()?.Setup(player);
        }
    }

    public void PlayScreamVfx()
    {
        if (screamPrefab == null || entity == null) return;

        Vector3 spawnPos = transform.position + new Vector3(screamOffset.x * entity.facingDir, screamOffset.y, screamOffset.z);
        GameObject screamObj = SpawnPooledVfx(screamPrefab, spawnPos, Quaternion.identity);
        if (screamObj != null)
        {
            screamObj.transform.localScale = new Vector3(screamScale.x * entity.facingDir, screamScale.y, 1f);
        }
    }

    public GameObject PlayDiveShockwaveVfx()
    {
        if (diveShockwavePrefab == null) return null;

        Vector3 spawnPos = transform.position + diveShockwaveOffset;
        return SpawnPooledVfx(diveShockwavePrefab, spawnPos, Quaternion.identity);
    }

    public void SetSuperDashCharging(bool charging, bool isWallCharge = false)
    {
        crystalVfx?.SetCharging(charging, isWallCharge);

        if (superDashChargeObj == null) return;

        if (charging && isWallCharge)
        {
            superDashChargeObj.transform.localRotation = Quaternion.FromToRotation(Vector3.up, Vector3.right);
            superDashChargeObj.transform.localPosition = superDashChargeWallOffset;
        }
        else
        {
            superDashChargeObj.transform.localRotation = initialChargeLocalRot;
            superDashChargeObj.transform.localPosition = initialChargeLocalPos;
        }

        superDashChargeObj.SetActive(charging);
    }

    public void SetSuperDashTrail(bool active)
    {
        if (superDashTrailObj != null)
        {
            superDashTrailObj.SetActive(active);
        }
    }

    public void PlaySuperDashBurstVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        SpawnDirectionalVfx(superDashBurstPrefab, position, superDashBurstOffset, rotation, facingDir);
    }

    public void PlaySuperDashTrailEndVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        SpawnDirectionalVfx(superDashTrailEndPrefab, position, superDashTrailEndOffset, rotation, facingDir);
    }

    public void PlaySuperDashBreakVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        SpawnDirectionalVfx(superDashBreakPrefab, position, superDashBreakOffset, rotation, facingDir);
    }

    private void SpawnDirectionalVfx(GameObject prefab, Vector3 position, Vector3 offset, Quaternion rotation, int facingDir)
    {
        if (prefab == null) return;

        Vector3 spawnPos = position + new Vector3(offset.x * facingDir, offset.y, offset.z);
        Quaternion vfxRot = Quaternion.Euler(0f, facingDir == -1 ? 0f : 180f, rotation.eulerAngles.z);
        SpawnPooledVfx(prefab, spawnPos, vfxRot);
    }

    private static GameObject SpawnPooledVfx(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;
        if (PoolManager.HasInstance)
        {
            return PoolManager.Instance.Spawn(prefab, position, rotation);
        }
        return Instantiate(prefab, position, rotation);
    }
}
