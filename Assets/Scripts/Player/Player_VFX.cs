using UnityEngine;
using Lumenfall.Core;
using Lumenfall.VFX;

/// <summary>
/// Coordinates player ability, spell, and movement visual effects via <see cref="PoolManager"/>.
/// </summary>
[RequireComponent(typeof(SuperDashCrystalVFX))]
public class Player_VFX : MonoBehaviour
{
    private const float SlashHitZOffset = -0.02f;
    private const float MinDiagonalTiltDegrees = 5f;

    private Entity entity;
    private Player player;
    private Entity_Combat combat;
    private Player_Spells spells;
    private Player_Health playerHealth;
    private SuperDashCrystalVFX crystalVfx;

    [Header("Movement VFX")]
    [SerializeField] private GameObject dashVfxPrefab;
    [SerializeField] private Vector3 dashVfxOffset = Vector3.zero;
    [SerializeField] private GameObject dashPuffVfxPrefab;
    [SerializeField] private GameObject jumpPuffVfxPrefab;
    [SerializeField] private GameObject hardLandVfxPrefab;

    [Header("Slash VFX")]
    [SerializeField] private Animator slashVfxAnim;

    [Header("Combat Hit VFX")]
    [Tooltip("Pooled slash hit burst prefab spawned when hitting living targets.")]
    [SerializeField] private GameObject slashHitVfxPrefab;
    [Tooltip("Random angular variation in degrees around strike direction for SlashHit VFX.")]
    [SerializeField] private float slashHitAngleJitter = 15f;
    [Tooltip("Number of SlashHit VFX instances prewarmed in PoolManager at startup.")]
    [SerializeField] private int slashHitVfxPrewarmCount = 6;
    [SerializeField] private GameObject terrainThunkVfxPrefab;
    [SerializeField] private GameObject blockHitVfxPrefab;

    [Header("Damage & Hazard VFX")]
    [SerializeField] private GameObject hurtCrackVfxPrefab;
    [SerializeField] private GameObject deathCrackVfxPrefab;
    [SerializeField] private GameObject superDashWallHitVfxPrefab;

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
    [SerializeField] private GameObject diveChargeObj;
    [SerializeField] private GameObject diveTrailObj;
    [SerializeField] private GameObject diveShockwavePrefab;
    [SerializeField] private Vector3 diveShockwaveOffset = Vector3.zero;

    [Header("Wall Jump VFX")]
    [SerializeField] private GameObject wallJumpPuffPrefab;
    [SerializeField] private Vector3 wallJumpPuffOffset = Vector3.zero;

    [Header("Double Jump VFX")]
    [SerializeField] private Animator doubleJumpWingsAnim;
    [SerializeField] private ParticleSystem doubleJumpFeathersParticles;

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
    private Vector3 initialSlashVfxLocalScale = Vector3.one;
    private Animator focusChargeAnim;
    private Animator diveChargeAnim;
    private Animator diveTrailAnim;

    private void Awake()
    {
        entity = GetComponent<Entity>();
        player = GetComponent<Player>();
        combat = GetComponent<Entity_Combat>();
        spells = GetComponent<Player_Spells>();
        playerHealth = GetComponent<Player_Health>();
        crystalVfx = GetComponent<SuperDashCrystalVFX>();

        if (superDashChargeObj != null)
        {
            initialChargeLocalPos = superDashChargeObj.transform.localPosition;
            initialChargeLocalRot = superDashChargeObj.transform.localRotation;
        }

        if (slashVfxAnim != null)
        {
            initialSlashVfxLocalScale = slashVfxAnim.transform.localScale;
        }

        if (focusChargeObj != null)
        {
            focusChargeAnim = focusChargeObj.GetComponent<Animator>();
        }

        if (diveChargeObj != null)
        {
            diveChargeAnim = diveChargeObj.GetComponent<Animator>();
        }

        if (diveTrailObj != null)
        {
            diveTrailAnim = diveTrailObj.GetComponent<Animator>();
        }
    }

    private void Start()
    {
        if (PoolManager.HasInstance && slashHitVfxPrefab != null && slashHitVfxPrewarmCount > 0)
        {
            PoolManager.Instance.Prewarm(slashHitVfxPrefab, slashHitVfxPrewarmCount);
        }
    }

    private void OnEnable()
    {
        EventBus.Subscribe<CombatHitEvent>(HandleCombatHit);
        EventBus.Subscribe<TerrainThunkEvent>(HandleTerrainThunk);
        EventBus.Subscribe<PlayerDeathEvent>(HandlePlayerDeath);
        if (playerHealth != null)
        {
            playerHealth.OnDamaged += HandlePlayerDamaged;
        }
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<CombatHitEvent>(HandleCombatHit);
        EventBus.Unsubscribe<TerrainThunkEvent>(HandleTerrainThunk);
        EventBus.Unsubscribe<PlayerDeathEvent>(HandlePlayerDeath);
        if (playerHealth != null)
        {
            playerHealth.OnDamaged -= HandlePlayerDamaged;
        }
    }

    private void HandleCombatHit(CombatHitEvent evt)
    {
        if (evt.Attacker != gameObject) return;
        PlaySlashHitVfx(evt.HitPoint, evt.HitDirection);
    }

    private void HandleTerrainThunk(TerrainThunkEvent evt)
    {
        if (evt.Attacker != gameObject) return;

        Vector3 spawnPos = new Vector3(evt.HitPoint.x, evt.HitPoint.y, SlashHitZOffset);
        if (evt.IsSpikeOrBlock)
        {
            if (blockHitVfxPrefab == null) return;
            Vector2 dir = evt.HitDirection.sqrMagnitude > 0.001f ? evt.HitDirection.normalized : Vector2.right;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            SpawnPooledVfx(blockHitVfxPrefab, spawnPos, Quaternion.Euler(0f, 0f, angle));
        }
        else
        {
            if (terrainThunkVfxPrefab == null) return;
            SpawnPooledVfx(terrainThunkVfxPrefab, spawnPos, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
        }
    }

    private void HandlePlayerDamaged()
    {
        if (hurtCrackVfxPrefab == null) return;
        Vector3 pos = new Vector3(transform.position.x, transform.position.y, SlashHitZOffset);
        SpawnPooledVfx(hurtCrackVfxPrefab, pos, Quaternion.identity);
    }

    private void HandlePlayerDeath(PlayerDeathEvent evt)
    {
        if (deathCrackVfxPrefab == null) return;
        Vector3 pos = new Vector3(evt.Position.x, evt.Position.y, SlashHitZOffset);
        SpawnPooledVfx(deathCrackVfxPrefab, pos, Quaternion.identity);
    }

    /// <summary>Spawns the ground jump puff VFX at the player's feet and attaches fall tracking.</summary>
    public void PlayJumpPuffVfx(Rigidbody2D playerRb)
    {
        if (jumpPuffVfxPrefab == null) return;

        Vector3 baseFeet = player != null ? player.GetFeetPosition() : transform.position;
        Vector3 feet = new Vector3(baseFeet.x, baseFeet.y, SlashHitZOffset);

        GameObject obj = SpawnPooledVfx(jumpPuffVfxPrefab, feet, Quaternion.identity);
        obj?.GetComponent<JumpPuffVFX>()?.Init(playerRb);
    }

    /// <summary>Spawns the grounded dash puff VFX behind the player's feet.</summary>
    public void PlayDashPuffVfx(Vector3 feetPos, int facingDir)
    {
        if (dashPuffVfxPrefab == null) return;

        Vector3 pos = new Vector3(feetPos.x, feetPos.y, SlashHitZOffset);
        GameObject obj = SpawnPooledVfx(dashPuffVfxPrefab, pos, Quaternion.identity);
        if (obj != null)
        {
            Vector3 s = obj.transform.localScale;
            obj.transform.localScale = new Vector3(-facingDir * Mathf.Abs(s.x), s.y, s.z);
        }
    }

    /// <summary>Spawns the radial hard-landing impact lines VFX at the player's feet.</summary>
    public void PlayHardLandVfx(Vector3 feetPos)
    {
        if (hardLandVfxPrefab == null) return;
        Vector3 pos = new Vector3(feetPos.x, feetPos.y, SlashHitZOffset);
        SpawnPooledVfx(hardLandVfxPrefab, pos, Quaternion.identity);
    }

    /// <summary>Spawns hazard damage crack VFX on spike impact (matching enemy collision feedback).</summary>
    public void PlaySpikeDeathVfx(Vector3 position)
    {
        if (hurtCrackVfxPrefab == null) return;
        Vector3 crackPos = new Vector3(position.x, position.y, SlashHitZOffset);
        SpawnPooledVfx(hurtCrackVfxPrefab, crackPos, Quaternion.identity);
    }

    /// <summary>Spawns the Super Dash wall-impact burst VFX facing into the struck wall.</summary>
    public void PlaySuperDashWallHitVfx(Vector3 position, int facingDir)
    {
        if (superDashWallHitVfxPrefab == null) return;
        Vector3 pos = new Vector3(position.x + facingDir * 0.5f, position.y, SlashHitZOffset);
        GameObject obj = SpawnPooledVfx(superDashWallHitVfxPrefab, pos, Quaternion.identity);
        if (obj != null)
        {
            Vector3 s = obj.transform.localScale;
            obj.transform.localScale = new Vector3(-facingDir * Mathf.Abs(s.x), s.y, s.z);
        }
    }

    /// <summary>
    /// Spawns a pooled slash-hit impact burst at <paramref name="hitPosition"/> oriented along <paramref name="hitDirection"/>.
    /// </summary>
    /// <param name="hitPosition">World-space contact point on the struck target.</param>
    /// <param name="hitDirection">Strike direction vector used to orient flash and sparks.</param>
    public void PlaySlashHitVfx(Vector3 hitPosition, Vector2 hitDirection)
    {
        if (slashHitVfxPrefab == null) return;

        Vector2 dir = hitDirection.sqrMagnitude > 0.001f ? hitDirection.normalized : Vector2.right;
        float baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        float tilt = 0f;
        if (slashHitAngleJitter > 0f)
        {
            float minTilt = Mathf.Min(MinDiagonalTiltDegrees, slashHitAngleJitter);
            float randomSign = Random.value < 0.5f ? -1f : 1f;
            tilt = randomSign * Random.Range(minTilt, slashHitAngleJitter);
        }

        Vector3 spawnPos = new Vector3(hitPosition.x, hitPosition.y, SlashHitZOffset);
        Quaternion rotation = Quaternion.Euler(0f, 0f, baseAngle + tilt);
        SpawnPooledVfx(slashHitVfxPrefab, spawnPos, rotation);
    }

    /// <summary>
    /// Plays the Monarch Wings double-jump VFX animation and feather particle burst if assigned.
    /// </summary>
    public void PlayDoubleJumpWingsVfx()
    {
        if (doubleJumpWingsAnim != null)
        {
            doubleJumpWingsAnim.Play("doubleJumpWings", 0, 0f);
        }

        PlayChildParticleSystem(doubleJumpFeathersParticles);
    }

    /// <summary>
    /// Positions and orients the slash VFX animator from a data-driven <see cref="NailSlashProfile"/>.
    /// </summary>
    public void PlaySlashVfx(in NailSlashProfile profile, Transform anchor)
    {
        if (slashVfxAnim == null) return;

        if (anchor != null)
        {
            Vector3 localPos = anchor.localPosition;
            if (profile.mirrorHorizontal)
            {
                localPos.x = -localPos.x;
            }
            slashVfxAnim.transform.localPosition = localPos;
        }

        float scaleMult = profile.vfxScaleMultiplier > 0f ? profile.vfxScaleMultiplier : 1f;
        Vector3 targetScale = initialSlashVfxLocalScale * scaleMult;
        targetScale.x = profile.mirrorHorizontal ? -Mathf.Abs(targetScale.x) : Mathf.Abs(targetScale.x);
        slashVfxAnim.transform.localScale = targetScale;

        string stateName = string.IsNullOrEmpty(profile.vfxStateName) ? "slashEffect" : profile.vfxStateName;
        slashVfxAnim.Play(stateName, 0, 0f);
    }

    /// <summary>
    /// Positions the slash VFX animator at the active attack check and plays the clip for <paramref name="dir"/>.
    /// </summary>
    /// <param name="dir">Active directional melee orientation.</param>
    public void PlaySlashVfx(Entity_Combat.AttackDirection dir)
    {
        if (slashVfxAnim == null || combat == null) return;

        NailSlashType fallbackType;
        switch (dir)
        {
            case Entity_Combat.AttackDirection.Up:
                fallbackType = NailSlashType.UpSlash;
                break;
            case Entity_Combat.AttackDirection.Down:
                fallbackType = NailSlashType.DownSlash;
                break;
            case Entity_Combat.AttackDirection.Side:
            default:
                fallbackType = NailSlashType.Slash;
                break;
        }

        PlaySlashVfx(NailSlashConfig.CreateDefaultProfile(fallbackType), combat.GetCurrentCheckTransform(dir));
    }

    /// <summary>
    /// Stops any active slash VFX clip immediately and restores default local scale.
    /// </summary>
    public void StopSlashVfx()
    {
        if (slashVfxAnim == null) return;
        slashVfxAnim.transform.localScale = initialSlashVfxLocalScale;
        slashVfxAnim.Play("empty", 0, 0f);
    }

    /// <summary>
    /// Spawns the directional dash trail VFX oriented to <paramref name="facingDir"/>.
    /// </summary>
    /// <param name="position">Base player world position.</param>
    /// <param name="rotation">Base player world rotation.</param>
    /// <param name="facingDir">Signed facing direction (+1 right, -1 left).</param>
    public void PlayDashVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        SpawnDirectionalVfx(dashVfxPrefab, position, dashVfxOffset, rotation, facingDir);
    }

    /// <summary>
    /// Spawns the wall-jump dust puff VFX oriented away from the wall in <paramref name="jumpDirection"/>.
    /// </summary>
    /// <param name="position">Base player world position.</param>
    /// <param name="jumpDirection">Signed push-off horizontal direction (+1 right, -1 left).</param>
    public void PlayWallJumpPuffVfx(Vector3 position, int jumpDirection)
    {
        if (wallJumpPuffPrefab == null) return;

        Vector3 spawnPos = position + new Vector3(wallJumpPuffOffset.x * jumpDirection, wallJumpPuffOffset.y, wallJumpPuffOffset.z);
        Quaternion rotation = jumpDirection > 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
        SpawnPooledVfx(wallJumpPuffPrefab, spawnPos, rotation);
    }

    /// <summary>
    /// Toggles the Focus charging overlay and seeks its clip to <paramref name="normalizedStartTime"/>.
    /// </summary>
    /// <param name="isCharging"><c>true</c> to activate the aura; <c>false</c> to hide it.</param>
    /// <param name="normalizedStartTime">Normalized clip time in [0, 1] used when entering looping charges.</param>
    public void SetFocusCharging(bool isCharging, float normalizedStartTime = 0f)
    {
        if (focusChargeObj == null) return;

        focusChargeObj.SetActive(isCharging);
        if (isCharging && focusChargeAnim != null)
        {
            focusChargeAnim.Play("focusChargeEffect", 0, normalizedStartTime);
        }
    }

    /// <summary>
    /// Spawns the Focus heal completion burst VFX at <paramref name="position"/>.
    /// </summary>
    /// <param name="position">Base player world position.</param>
    public void PlayFocusBurstVfx(Vector3 position)
    {
        if (focusBurstPrefab == null || entity == null) return;

        Vector3 spawnPos = position + new Vector3(focusBurstOffset.x * entity.facingDir, focusBurstOffset.y, focusBurstOffset.z);
        Quaternion vfxRot = Quaternion.Euler(0f, entity.facingDir == -1 ? 0f : 180f, 0f);
        SpawnPooledVfx(focusBurstPrefab, spawnPos, vfxRot);
    }

    /// <summary>
    /// Spawns the fireball muzzle flash VFX and binds <see cref="Player_Spells"/> to spawn the projectile at peak frame.
    /// </summary>
    public void PlayFireballMuzzleVfx()
    {
        if (fireballMuzzlePrefab == null || entity == null) return;

        Vector3 spawnPos = transform.position + new Vector3(fireballMuzzleOffset.x * entity.facingDir, fireballMuzzleOffset.y, fireballMuzzleOffset.z);
        GameObject muzzle = SpawnPooledVfx(fireballMuzzlePrefab, spawnPos, Quaternion.identity);
        if (muzzle == null) return;

        muzzle.transform.localScale = new Vector3(entity.facingDir, 1f, 1f);
        Fireball_Muzzle muzzleBridge = muzzle.GetComponent<Fireball_Muzzle>();
        if (muzzleBridge != null && spells != null)
        {
            muzzleBridge.Setup(spells);
        }
    }

    /// <summary>
    /// Spawns the upward Howling Wraiths / Scream burst VFX scaled to the entity facing direction.
    /// </summary>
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

    /// <summary>Enables or disables the Desolate Dive anticipation charge VFX.</summary>
    public void SetDiveChargeVfx(bool active)
    {
        if (diveChargeObj == null) return;
        diveChargeObj.SetActive(active);
        if (active)
        {
            AnimatorResetUtility.TryRebindAndEvaluate(diveChargeAnim);
        }
    }

    /// <summary>Enables or disables the Desolate Dive downward trail VFX.</summary>
    public void SetDiveTrailVfx(bool active)
    {
        if (diveTrailObj == null) return;
        diveTrailObj.SetActive(active);
        if (active)
        {
            AnimatorResetUtility.TryRebindAndEvaluate(diveTrailAnim);
        }
    }

    /// <summary>
    /// Spawns and returns the pooled Desolate Dive landing shockwave instance anchored at the player's feet.
    /// </summary>
    /// <param name="groundSurfaceY">Optional exact ground surface Y to anchor the shockwave flush with the floor.</param>
    /// <returns>Spawned shockwave GameObject, or <c>null</c> when the prefab is unassigned.</returns>
    public GameObject PlayDiveShockwaveVfx(float? groundSurfaceY = null)
    {
        if (diveShockwavePrefab == null) return null;

        Vector3 baseFeetPos = player != null ? player.GetFeetPosition() : transform.position;
        if (groundSurfaceY.HasValue)
        {
            baseFeetPos.y = groundSurfaceY.Value;
        }

        Vector3 spawnPos = baseFeetPos + diveShockwaveOffset;
        return SpawnPooledVfx(diveShockwavePrefab, spawnPos, Quaternion.identity);
    }

    /// <summary>
    /// Updates both the Super Dash charge overlay orientation and crystal arch wave VFX.
    /// </summary>
    /// <param name="charging"><c>true</c> while charging Super Dash; <c>false</c> to stop/shrink.</param>
    /// <param name="isWallCharge"><c>true</c> when charging while clinging to a wall.</param>
    public void SetSuperDashCharging(bool charging, bool isWallCharge = false)
    {
        crystalVfx.SetCharging(charging, isWallCharge);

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

    /// <summary>
    /// Enables or disables the active Super Dash speed trail child object.
    /// </summary>
    /// <param name="active"><c>true</c> while flying in Super Dash; <c>false</c> on exit.</param>
    public void SetSuperDashTrail(bool active)
    {
        if (superDashTrailObj != null)
        {
            superDashTrailObj.SetActive(active);
        }
    }

    /// <summary>
    /// Spawns the Super Dash launch burst VFX oriented to <paramref name="facingDir"/>.
    /// </summary>
    /// <param name="position">Base player world position.</param>
    /// <param name="rotation">Base player world rotation.</param>
    /// <param name="facingDir">Launch horizontal direction (+1 right, -1 left).</param>
    public void PlaySuperDashBurstVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        SpawnDirectionalVfx(superDashBurstPrefab, position, superDashBurstOffset, rotation, facingDir);
    }

    /// <summary>
    /// Spawns the Super Dash air-brake trail dissipation VFX oriented to <paramref name="facingDir"/>.
    /// </summary>
    /// <param name="position">Base player world position.</param>
    /// <param name="rotation">Base player world rotation.</param>
    /// <param name="facingDir">Current horizontal facing direction.</param>
    public void PlaySuperDashTrailEndVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        SpawnDirectionalVfx(superDashTrailEndPrefab, position, superDashTrailEndOffset, rotation, facingDir);
    }

    /// <summary>
    /// Spawns the Super Dash wall-impact crystal break VFX oriented to <paramref name="facingDir"/>.
    /// </summary>
    /// <param name="position">Base player world position.</param>
    /// <param name="rotation">Base player world rotation.</param>
    /// <param name="facingDir">Impact horizontal facing direction.</param>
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

    private static void PlayChildParticleSystem(ParticleSystem ps)
    {
        if (ps == null) return;

        KeepWorldScalePositive scaleGuard = ps.GetComponentInParent<KeepWorldScalePositive>();
        if (scaleGuard != null)
        {
            scaleGuard.EnsurePositiveScale();
        }

        if (ps.isPlaying)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        ps.Play(true);
    }
}
