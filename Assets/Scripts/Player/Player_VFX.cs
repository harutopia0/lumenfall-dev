using UnityEngine;
using UnityEngine.Serialization;
using Lumenfall.Core;
using Lumenfall.VFX;

/// <summary>
/// Coordinates player ability, spell, and movement visual effects via <see cref="PoolManager"/>.
/// </summary>
[RequireComponent(typeof(AstralSurgeCrystalVFX))]
public class Player_VFX : MonoBehaviour
{
    [System.Serializable]
    public struct ZDepthSettings
    {
        public float footDustZOffset;
        public float hardLandPlumeZOffset;
        public float slashHitZOffset;
        public float impactEffectZOffset;
    }

    private const float MinDiagonalTiltDegrees = 5f;

    [Header("Z-Depth Sorting (export_alt relative to source Z)")]
    [SerializeField] private ZDepthSettings zDepthSettings = new ZDepthSettings
    {
        footDustZOffset = 0.01f,
        hardLandPlumeZOffset = 0f,
        slashHitZOffset = -0.001f,
        impactEffectZOffset = -0.001f
    };

    private Entity entity;
    private Player player;
    private Entity_Combat combat;
    private Player_Spells spells;
    private Player_Health playerHealth;
    private AstralSurgeCrystalVFX crystalVfx;
    private GameObject activeAstralWailBurst;

    [Header("Movement VFX")]
    [FormerlySerializedAs("dashVfxPrefab")]
    [SerializeField] private GameObject galeStepVfxPrefab;
    [FormerlySerializedAs("dashVfxOffset")]
    [SerializeField] private Vector3 galeStepVfxOffset = new Vector3(-4.11f, -0.55f, -0.0001f);
    [FormerlySerializedAs("dashPuffVfxPrefab")]
    [SerializeField] private GameObject galeStepPuffVfxPrefab;
    [SerializeField] private GameObject jumpPuffVfxPrefab;
    [SerializeField] private GameObject hardLandVfxPrefab;

    [Header("Umbral Veil VFX")]
    [SerializeField] private GameObject umbralVeilBurstVfxPrefab;
    [SerializeField] private Vector3 umbralVeilBurstOffset = new Vector3(-1.10f, -0.58f, 0.00101f);
    [SerializeField] private ParticleSystem umbralVeilParticles;
    [SerializeField] private UmbralVeilRechargeVFX umbralVeilRechargeVfx;

    [Header("Glimmer Blade Slash VFX")]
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
    [SerializeField] private GameObject nailClashVfxPrefab;

    [Header("Damage & Hazard VFX")]
    [SerializeField] private GameObject hurtCrackVfxPrefab;
    [SerializeField] private Vector3 hurtCrackVfxOffset = new Vector3(0f, -0.5f, 0f);
    [SerializeField] private GameObject hurtGhostDarkVfxPrefab;
    [SerializeField] private GameObject deathCrackVfxPrefab;
    [SerializeField] private GameObject heroDeathHeadPrefab;
    [SerializeField] private GameObject heroDeathParticlesPrefab;
    [FormerlySerializedAs("superDashWallHitVfxPrefab")]
    [SerializeField] private GameObject astralSurgeWallHitVfxPrefab;

    [Header("Lumen Mend VFX")]
    [FormerlySerializedAs("focusChargeObj")]
    [SerializeField] private GameObject lumenMendChargeObj;
    [FormerlySerializedAs("focusBurstPrefab")]
    [SerializeField] private GameObject lumenMendBurstPrefab;
    [FormerlySerializedAs("focusBurstOffset")]
    [SerializeField] private Vector3 lumenMendBurstOffset = Vector3.zero;

    [Header("Lumen Bolt & Eclipse Lance VFX")]
    [FormerlySerializedAs("fireballMuzzlePrefab")]
    [SerializeField] private GameObject lumenBoltMuzzlePrefab;
    [SerializeField] private GameObject eclipseLanceMuzzlePrefab;
    [FormerlySerializedAs("fireballMuzzleOffset")]
    [SerializeField] private Vector3 lumenBoltMuzzleOffset = new Vector3(1.13f, 0f, -0.001f);
    [SerializeField] private Vector3 eclipseLanceMuzzleOffset = new Vector3(1.31f, -0.03f, -0.001f);

    [Header("Astral Wail & Void Tempest VFX")]
    [FormerlySerializedAs("screamPrefab")]
    [SerializeField] private GameObject astralWailPrefab;
    [SerializeField] private GameObject voidTempestPrefab;
    [FormerlySerializedAs("screamOffset")]
    [SerializeField] private Vector3 astralWailOffset = new Vector3(0f, 3.25f, 0.001f);
    [SerializeField] private Vector3 voidTempestOffset = new Vector3(0f, 4.74f, 0.001f);

    [Header("Starfall Slam & Abyssal Cataclysm VFX")]
    [FormerlySerializedAs("diveChargeObj")]
    [SerializeField] private GameObject starfallChargeObj;
    [FormerlySerializedAs("diveTrailObj")]
    [SerializeField] private GameObject starfallTrailObj;
    [SerializeField] private GameObject cataclysmTrailObj;
    [FormerlySerializedAs("diveShockwavePrefab")]
    [SerializeField] private GameObject starfallShockwavePrefab;
    [SerializeField] private GameObject cataclysmShockwavePrefab;
    [SerializeField] private GameObject cataclysmMegaWavePrefab;
    [FormerlySerializedAs("diveShockwaveOffset")]
    [SerializeField] private Vector3 starfallShockwaveOffset = Vector3.zero;

    [Header("Briar Leap VFX")]
    [FormerlySerializedAs("wallJumpPuffPrefab")]
    [SerializeField] private GameObject briarLeapPuffPrefab;
    [FormerlySerializedAs("wallJumpPuffOffset")]
    [SerializeField] private Vector3 briarLeapPuffOffset = Vector3.zero;

    [Header("Seraph Wings VFX")]
    [FormerlySerializedAs("doubleJumpWingsAnim")]
    [SerializeField] private Animator seraphWingsAnim;
    [FormerlySerializedAs("doubleJumpFeathersParticles")]
    [SerializeField] private ParticleSystem seraphFeathersParticles;

    [Header("Astral Surge VFX")]
    [FormerlySerializedAs("superDashTrailObj")]
    [SerializeField] private GameObject astralSurgeTrailObj;
    [FormerlySerializedAs("superDashBurstPrefab")]
    [SerializeField] private GameObject astralSurgeBurstPrefab;
    [FormerlySerializedAs("superDashBurstOffset")]
    [SerializeField] private Vector3 astralSurgeBurstOffset = Vector3.zero;
    [FormerlySerializedAs("superDashTrailEndPrefab")]
    [SerializeField] private GameObject astralSurgeTrailEndPrefab;
    [FormerlySerializedAs("superDashTrailEndOffset")]
    [SerializeField] private Vector3 astralSurgeTrailEndOffset = Vector3.zero;
    [FormerlySerializedAs("superDashBreakPrefab")]
    [SerializeField] private GameObject astralSurgeBreakPrefab;
    [FormerlySerializedAs("superDashBreakOffset")]
    [SerializeField] private Vector3 astralSurgeBreakOffset = Vector3.zero;
    [FormerlySerializedAs("superDashChargeObj")]
    [SerializeField] private GameObject astralSurgeChargeObj;
    [FormerlySerializedAs("superDashChargeWallOffset")]
    [SerializeField] private Vector3 astralSurgeChargeWallOffset = Vector3.zero;

    private Vector3 initialChargeLocalPos;
    private Quaternion initialChargeLocalRot;
    private Vector3 initialSlashVfxLocalScale = Vector3.one;
    private Animator lumenMendChargeAnim;
    private Animator starfallChargeAnim;
    private Animator starfallTrailAnim;
    private Animator cataclysmTrailAnim;

    private void Awake()
    {
        entity = GetComponent<Entity>();
        player = GetComponent<Player>();
        combat = GetComponent<Entity_Combat>();
        spells = GetComponent<Player_Spells>();
        playerHealth = GetComponent<Player_Health>();
        crystalVfx = GetComponent<AstralSurgeCrystalVFX>();

        if (astralSurgeChargeObj != null)
        {
            initialChargeLocalPos = astralSurgeChargeObj.transform.localPosition;
            initialChargeLocalRot = astralSurgeChargeObj.transform.localRotation;
        }

        if (slashVfxAnim != null)
        {
            initialSlashVfxLocalScale = slashVfxAnim.transform.localScale;
        }

        if (lumenMendChargeObj != null)
        {
            lumenMendChargeAnim = lumenMendChargeObj.GetComponent<Animator>();
        }

        if (starfallChargeObj != null)
        {
            starfallChargeAnim = starfallChargeObj.GetComponent<Animator>();
        }

        if (starfallTrailObj != null)
        {
            starfallTrailAnim = starfallTrailObj.GetComponent<Animator>();
        }

        if (cataclysmTrailObj != null)
        {
            cataclysmTrailAnim = cataclysmTrailObj.GetComponent<Animator>();
        }
    }

    private void Start()
    {
        if (PoolManager.HasInstance && slashHitVfxPrefab != null && slashHitVfxPrewarmCount > 0)
        {
            PoolManager.Instance.Prewarm(slashHitVfxPrefab, slashHitVfxPrewarmCount);
        }

        if (PoolManager.HasInstance && hurtCrackVfxPrefab != null)
        {
            PoolManager.Instance.Prewarm(hurtCrackVfxPrefab, 2);
        }

        if (PoolManager.HasInstance && hurtGhostDarkVfxPrefab != null)
        {
            PoolManager.Instance.Prewarm(hurtGhostDarkVfxPrefab, 12);
        }

        if (PoolManager.HasInstance && nailClashVfxPrefab != null)
        {
            PoolManager.Instance.Prewarm(nailClashVfxPrefab, 2);
        }

        if (PoolManager.HasInstance && heroDeathHeadPrefab != null)
        {
            PoolManager.Instance.Prewarm(heroDeathHeadPrefab, 1);
        }

        if (PoolManager.HasInstance && heroDeathParticlesPrefab != null)
        {
            PoolManager.Instance.Prewarm(heroDeathParticlesPrefab, 1);
        }
    }

    private void OnEnable()
    {
        EventBus.Subscribe<CombatHitEvent>(HandleCombatHit);
        EventBus.Subscribe<TerrainThunkEvent>(HandleTerrainThunk);
        EventBus.Subscribe<NailParryEvent>(HandleNailParry);
        EventBus.Subscribe<PlayerDeathEvent>(HandlePlayerDeath);
        if (playerHealth != null)
        {
            playerHealth.OnDamaged += HandlePlayerDamaged;
        }
    }

    private void OnDisable()
    {
        activeAstralWailBurst = null;
        EventBus.Unsubscribe<CombatHitEvent>(HandleCombatHit);
        EventBus.Unsubscribe<TerrainThunkEvent>(HandleTerrainThunk);
        EventBus.Unsubscribe<NailParryEvent>(HandleNailParry);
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

        Vector3 spawnPos = new Vector3(evt.HitPoint.x, evt.HitPoint.y, transform.position.z + zDepthSettings.impactEffectZOffset);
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

    private void HandleNailParry(NailParryEvent evt)
    {
        if (evt.Attacker != gameObject || nailClashVfxPrefab == null) return;
        Vector3 spawnPos = new Vector3(evt.ParryOrigin.x, evt.ParryOrigin.y, transform.position.z + zDepthSettings.impactEffectZOffset);
        SpawnPooledVfx(nailClashVfxPrefab, spawnPos, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
    }

    private void HandlePlayerDamaged()
    {
        CancelActiveAstralWailBurst();
        if (hurtCrackVfxPrefab != null)
        {
            Vector3 pos = transform.position + new Vector3(hurtCrackVfxOffset.x, hurtCrackVfxOffset.y, zDepthSettings.impactEffectZOffset);
            Quaternion rot = Quaternion.Euler(0f, 0f, Random.Range(-15f, 15f));
            SpawnPooledVfx(hurtCrackVfxPrefab, pos, rot);
        }

        if (hurtGhostDarkVfxPrefab != null)
        {
            SpawnHurtDarkGhostCone(140f, 220f, 0);
            SpawnHurtDarkGhostCone(140f, 220f, 1);
            SpawnHurtDarkGhostCone(-40f, 40f, 0);
            SpawnHurtDarkGhostCone(-40f, 40f, 1);
        }
    }

    private void SpawnHurtDarkGhostCone(float angleMinDeg, float angleMaxDeg, int variantIndex)
    {
        int count = Random.Range(2, 4);
        Vector3 spawnPos = new Vector3(transform.position.x, transform.position.y, transform.position.z + zDepthSettings.impactEffectZOffset);
        for (int i = 0; i < count; i++)
        {
            float rad = Random.Range(angleMinDeg, angleMaxDeg) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            float speed = Random.Range(20f, 35f);
            GameObject ghostObj = SpawnPooledVfx(hurtGhostDarkVfxPrefab, spawnPos, Quaternion.identity);
            if (ghostObj != null)
            {
                ghostObj.GetComponent<FlungGhostVFX>()?.Launch(dir, speed, Color.black, variantIndex);
            }
        }
    }

    private void CancelActiveAstralWailBurst()
    {
        if (activeAstralWailBurst == null) return;

        if (activeAstralWailBurst.activeInHierarchy)
        {
            PooledObject pooled = activeAstralWailBurst.GetComponent<PooledObject>();
            if (pooled != null && PoolManager.HasInstance)
            {
                pooled.ReturnToPool();
            }
            else
            {
                Destroy(activeAstralWailBurst);
            }
        }

        activeAstralWailBurst = null;
    }

    private void HandlePlayerDeath(PlayerDeathEvent evt)
    {
        // 4-phase death VFX (crack, ash spew, shatter burst + head pop) is driven by Player_DeadState.
    }

    /// <summary>Spawns the pooled DeathCrack VFX pair at <paramref name="position"/> (2.5 primary + 3.0 rotated secondary).</summary>
    public void PlayDeathCrackVfx(Vector3 position)
    {
        if (deathCrackVfxPrefab == null) return;
        Vector3 pos = new Vector3(position.x, position.y, position.z + zDepthSettings.impactEffectZOffset);
        GameObject primary = SpawnPooledVfx(deathCrackVfxPrefab, pos, Quaternion.identity);
        if (primary != null) primary.transform.localScale = new Vector3(2.5f, 2.5f, 1f);

        Quaternion rot2 = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        GameObject secondary = SpawnPooledVfx(deathCrackVfxPrefab, pos, rot2);
        if (secondary != null)
        {
            float flipX = Random.value < 0.5f ? -3.0f : 3.0f;
            secondary.transform.localScale = new Vector3(flipX, 3.0f, 1f);
        }
    }

    /// <summary>Spawns the 16 radial GhostDark droplets on death initiation (<c>export_alt</c> <c>Initiate</c>).</summary>
    public void PlayDeathInitialGhostBurst(Vector3 position)
    {
        if (hurtGhostDarkVfxPrefab == null) return;
        Vector3 spawnPos = new Vector3(position.x, position.y, position.z + zDepthSettings.impactEffectZOffset);
        for (int i = 0; i < 16; i++)
        {
            float rad = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            float speed = Random.Range(20f, 35f);
            GameObject ghostObj = SpawnPooledVfx(hurtGhostDarkVfxPrefab, spawnPos, Quaternion.identity);
            if (ghostObj != null)
            {
                ghostObj.GetComponent<FlungGhostVFX>()?.Launch(dir, speed, Color.black, i % 2);
            }
        }
    }

    /// <summary>Spawns the pooled <see cref="HeroDeathParticlesVFX"/> emitter group (<c>Particle Wave</c>, <c>Shade Particles</c>, <c>Ash L/R</c>).</summary>
    public HeroDeathParticlesVFX SpawnDeathParticles(Vector3 position)
    {
        if (heroDeathParticlesPrefab == null) return null;
        Vector3 spawnPos = new Vector3(position.x, position.y, position.z + zDepthSettings.impactEffectZOffset);
        GameObject obj = SpawnPooledVfx(heroDeathParticlesPrefab, spawnPos, Quaternion.identity);
        if (obj == null) return null;
        HeroDeathParticlesVFX particles = obj.GetComponent<HeroDeathParticlesVFX>();
        particles?.BeginDeathSequence(3.5f);
        return particles;
    }

    /// <summary>Spawns and launches the pooled <see cref="HeroDeathHeadVFX"/> (<c>export_alt</c> <c>Corpse Head</c>).</summary>
    public GameObject SpawnDeathHead(Vector3 position, int facingDir)
    {
        if (heroDeathHeadPrefab == null) return null;
        Vector3 headPos = position + new Vector3(facingDir < 0 ? -0.2f : 0.2f, -0.02f, zDepthSettings.impactEffectZOffset);
        GameObject headObj = SpawnPooledVfx(heroDeathHeadPrefab, headPos, Quaternion.identity);
        if (headObj != null)
        {
            headObj.GetComponent<HeroDeathHeadVFX>()?.Launch(facingDir);
        }
        return headObj;
    }

    /// <summary>Spawns the ground jump puff VFX at the player's feet and attaches fall tracking.</summary>
    public void PlayJumpPuffVfx(Rigidbody2D playerRb)
    {
        if (jumpPuffVfxPrefab == null) return;

        Vector3 baseFeet = player != null ? player.GetFeetPosition() : transform.position;
        Vector3 feet = new Vector3(baseFeet.x, baseFeet.y, baseFeet.z + zDepthSettings.footDustZOffset);

        GameObject obj = SpawnPooledVfx(jumpPuffVfxPrefab, feet, Quaternion.identity);
        obj?.GetComponent<JumpPuffVFX>()?.Init(playerRb);
    }

    /// <summary>Spawns the grounded Gale Step puff VFX behind the player's feet.</summary>
    public void PlayGaleStepPuffVfx(Vector3 feetPos, int facingDir)
    {
        if (galeStepPuffVfxPrefab == null) return;

        Vector3 pos = new Vector3(feetPos.x, feetPos.y, feetPos.z + zDepthSettings.footDustZOffset);
        GameObject obj = SpawnPooledVfx(galeStepPuffVfxPrefab, pos, Quaternion.identity);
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
        Vector3 pos = new Vector3(feetPos.x, feetPos.y, feetPos.z + zDepthSettings.hardLandPlumeZOffset);
        SpawnPooledVfx(hardLandVfxPrefab, pos, Quaternion.identity);
    }

    /// <summary>Spawns hazard damage crack VFX on spike impact.</summary>
    public void PlaySpikeDeathVfx(Vector3 position)
    {
        if (hurtCrackVfxPrefab == null) return;
        Vector3 crackPos = new Vector3(position.x, position.y, position.z + zDepthSettings.impactEffectZOffset);
        SpawnPooledVfx(hurtCrackVfxPrefab, crackPos, Quaternion.identity);
    }

    /// <summary>Spawns the Astral Surge wall-impact burst VFX facing into the struck wall.</summary>
    public void PlayAstralSurgeWallHitVfx(Vector3 position, int facingDir)
    {
        if (astralSurgeWallHitVfxPrefab == null) return;
        Vector3 pos = new Vector3(position.x + facingDir * 0.5f, position.y, position.z + zDepthSettings.impactEffectZOffset);
        GameObject obj = SpawnPooledVfx(astralSurgeWallHitVfxPrefab, pos, Quaternion.identity);
        if (obj != null)
        {
            Vector3 s = obj.transform.localScale;
            obj.transform.localScale = new Vector3(-facingDir * Mathf.Abs(s.x), s.y, s.z);
        }
    }

    /// <summary>
    /// Spawns a pooled slash-hit impact burst at <paramref name="hitPosition"/> oriented along <paramref name="hitDirection"/>.
    /// </summary>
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

        Vector3 spawnPos = new Vector3(hitPosition.x, hitPosition.y, hitPosition.z + zDepthSettings.slashHitZOffset);
        Quaternion rotation = Quaternion.Euler(0f, 0f, baseAngle + tilt);
        SpawnPooledVfx(slashHitVfxPrefab, spawnPos, rotation);
    }

    /// <summary>
    /// Plays the Seraph Wings double-jump VFX animation and feather particle burst if assigned.
    /// </summary>
    public void PlaySeraphWingsVfx()
    {
        if (seraphWingsAnim != null)
        {
            seraphWingsAnim.Play("seraphWings", 0, 0f);
        }

        PlayChildParticleSystem(seraphFeathersParticles);
    }

    /// <summary>
    /// Positions and orients the Glimmer Blade slash VFX animator from a data-driven <see cref="BladeSlashProfile"/>.
    /// </summary>
    public void PlaySlashVfx(in BladeSlashProfile profile, Transform anchor)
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
    public void PlaySlashVfx(Entity_Combat.AttackDirection dir)
    {
        if (slashVfxAnim == null || combat == null) return;

        BladeSlashType fallbackType;
        switch (dir)
        {
            case Entity_Combat.AttackDirection.Up:
                fallbackType = BladeSlashType.UpSlash;
                break;
            case Entity_Combat.AttackDirection.Down:
                fallbackType = BladeSlashType.DownSlash;
                break;
            case Entity_Combat.AttackDirection.Side:
            default:
                fallbackType = BladeSlashType.Slash;
                break;
        }

        PlaySlashVfx(BladeSlashConfig.CreateDefaultProfile(fallbackType), combat.GetCurrentCheckTransform(dir));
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
    /// Spawns the directional Gale Step trail VFX oriented to <paramref name="facingDir"/>.
    /// </summary>
    public void PlayGaleStepVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        SpawnDirectionalVfx(galeStepVfxPrefab, position, galeStepVfxOffset, rotation, facingDir);
    }

    /// <summary>
    /// Spawns the Umbral Veil burst VFX oriented to <paramref name="facingDir"/>.
    /// </summary>
    public void PlayUmbralVeilVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        SpawnDirectionalVfx(umbralVeilBurstVfxPrefab, position, umbralVeilBurstOffset, rotation, facingDir);
    }

    /// <summary>
    /// Enables or stops the Umbral Veil shadow blob particle emitter.
    /// </summary>
    public void SetUmbralVeilParticles(bool active)
    {
        if (umbralVeilParticles == null) return;

        if (active)
        {
            PlayChildParticleSystem(umbralVeilParticles);
        }
        else if (umbralVeilParticles.isPlaying)
        {
            umbralVeilParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    /// <summary>
    /// Starts the delayed Umbral Veil recharge animation sequence.
    /// </summary>
    public void StartUmbralVeilRechargeVfx(float totalCooldown)
    {
        umbralVeilRechargeVfx?.BeginRecharge(totalCooldown);
    }

    /// <summary>
    /// Stops any active Umbral Veil recharge sequence.
    /// </summary>
    public void StopUmbralVeilRechargeVfx()
    {
        umbralVeilRechargeVfx?.StopRecharge();
    }

    /// <summary>
    /// Spawns the Briar Leap dust puff VFX oriented away from the wall in <paramref name="jumpDirection"/>.
    /// </summary>
    public void PlayBriarLeapPuffVfx(Vector3 position, int jumpDirection)
    {
        if (briarLeapPuffPrefab == null) return;

        Vector3 spawnPos = position + new Vector3(briarLeapPuffOffset.x * jumpDirection, briarLeapPuffOffset.y, briarLeapPuffOffset.z);
        Quaternion rotation = jumpDirection > 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
        SpawnPooledVfx(briarLeapPuffPrefab, spawnPos, rotation);
    }

    /// <summary>
    /// Toggles the Lumen Mend charging overlay and seeks its clip to <paramref name="normalizedStartTime"/>.
    /// </summary>
    public void SetLumenMendCharging(bool isCharging, float normalizedStartTime = 0f)
    {
        if (lumenMendChargeObj == null) return;

        lumenMendChargeObj.SetActive(isCharging);
        if (isCharging && lumenMendChargeAnim != null)
        {
            lumenMendChargeAnim.Play("lumenMendChargeEffect", 0, normalizedStartTime);
        }
    }

    /// <summary>
    /// Spawns the Lumen Mend heal completion burst VFX at <paramref name="position"/>.
    /// </summary>
    public void PlayLumenMendBurstVfx(Vector3 position)
    {
        if (lumenMendBurstPrefab == null || entity == null) return;

        Vector3 spawnPos = position + new Vector3(lumenMendBurstOffset.x * entity.facingDir, lumenMendBurstOffset.y, lumenMendBurstOffset.z);
        Quaternion vfxRot = Quaternion.Euler(0f, entity.facingDir == -1 ? 0f : 180f, 0f);
        SpawnPooledVfx(lumenMendBurstPrefab, spawnPos, vfxRot);
    }

    /// <summary>
    /// Spawns the Lumen Bolt or Eclipse Lance muzzle flash VFX at its configured tier offset.
    /// </summary>
    public void PlayLumenBoltMuzzleVfx(Player_Abilities.SpellTier tier = Player_Abilities.SpellTier.Base)
    {
        bool upgraded = tier == Player_Abilities.SpellTier.Upgraded && eclipseLanceMuzzlePrefab != null;
        GameObject prefab = upgraded ? eclipseLanceMuzzlePrefab : lumenBoltMuzzlePrefab;
        if (prefab == null || entity == null) return;

        Vector3 offset = upgraded ? eclipseLanceMuzzleOffset : lumenBoltMuzzleOffset;
        Vector3 spawnPos = transform.position + new Vector3(offset.x * entity.facingDir, offset.y, offset.z);
        GameObject muzzle = SpawnPooledVfx(prefab, spawnPos, Quaternion.identity);
        if (muzzle == null) return;

        Vector3 prefabScale = prefab.transform.localScale;
        muzzle.transform.localScale = new Vector3(entity.facingDir * Mathf.Abs(prefabScale.x), prefabScale.y, prefabScale.z);
    }

    /// <summary>
    /// Spawns the upward Astral Wail (Lv1) or Void Tempest (Lv2) burst VFX scaled to the entity facing direction.
    /// </summary>
    public void PlayAstralWailVfx(Player_Abilities.SpellTier tier = Player_Abilities.SpellTier.Base)
    {
        bool upgraded = tier == Player_Abilities.SpellTier.Upgraded && voidTempestPrefab != null;
        GameObject prefab = upgraded ? voidTempestPrefab : astralWailPrefab;
        if (prefab == null || entity == null) return;

        Vector3 offset = upgraded ? voidTempestOffset : astralWailOffset;
        Vector3 spawnPos = transform.position + new Vector3(offset.x * entity.facingDir, offset.y, offset.z);
        GameObject burstObj = SpawnPooledVfx(prefab, spawnPos, Quaternion.identity);
        activeAstralWailBurst = burstObj;
        if (burstObj != null)
        {
            Vector3 prefabScale = prefab.transform.localScale;
            burstObj.transform.localScale = new Vector3(
                entity.facingDir * Mathf.Abs(prefabScale.x),
                prefabScale.y,
                prefabScale.z);
        }
    }

    /// <summary>Enables or disables the Starfall Slam anticipation charge VFX.</summary>
    public void SetStarfallChargeVfx(bool active)
    {
        if (starfallChargeObj == null) return;
        starfallChargeObj.SetActive(active);
        if (active)
        {
            AnimatorResetUtility.TryRebindAndEvaluate(starfallChargeAnim);
        }
    }

    /// <summary>Enables or disables the Starfall Slam (Lv1) or Abyssal Cataclysm (Lv2) downward trail VFX.</summary>
    public void SetStarfallTrailVfx(bool active, Player_Abilities.SpellTier tier = Player_Abilities.SpellTier.Base)
    {
        if (!active)
        {
            if (starfallTrailObj != null) starfallTrailObj.SetActive(false);
            if (cataclysmTrailObj != null) cataclysmTrailObj.SetActive(false);
            return;
        }

        bool useCataclysm = tier == Player_Abilities.SpellTier.Upgraded && cataclysmTrailObj != null;
        if (starfallTrailObj != null)
        {
            starfallTrailObj.SetActive(!useCataclysm);
            if (!useCataclysm) AnimatorResetUtility.TryRebindAndEvaluate(starfallTrailAnim);
        }

        if (cataclysmTrailObj != null)
        {
            cataclysmTrailObj.SetActive(useCataclysm);
            if (useCataclysm) AnimatorResetUtility.TryRebindAndEvaluate(cataclysmTrailAnim);
        }
    }

    /// <summary>
    /// Spawns and returns the pooled Starfall Slam (Lv1) or Abyssal Cataclysm Wave 1 (Lv2) shockwave anchored at the player's feet.
    /// </summary>
    public GameObject PlayStarfallShockwaveVfx(Player_Abilities.SpellTier tier = Player_Abilities.SpellTier.Base, float? groundSurfaceY = null)
    {
        GameObject prefab = (tier == Player_Abilities.SpellTier.Upgraded && cataclysmShockwavePrefab != null)
            ? cataclysmShockwavePrefab
            : starfallShockwavePrefab;
        if (prefab == null) return null;

        Vector3 baseFeetPos = player != null ? player.GetFeetPosition() : transform.position;
        if (groundSurfaceY.HasValue)
        {
            baseFeetPos.y = groundSurfaceY.Value;
        }

        Vector3 spawnPos = baseFeetPos + starfallShockwaveOffset;
        return SpawnPooledVfx(prefab, spawnPos, Quaternion.identity);
    }

    /// <summary>
    /// Spawns the pooled Abyssal Cataclysm Wave 2 Mega Pillar shockwave at Frame 7 of <c>playerCataclysmLand</c>.
    /// </summary>
    public GameObject PlayCataclysmMegaWaveVfx(float? groundSurfaceY = null)
    {
        if (cataclysmMegaWavePrefab == null) return null;

        Vector3 baseFeetPos = player != null ? player.GetFeetPosition() : transform.position;
        if (groundSurfaceY.HasValue)
        {
            baseFeetPos.y = groundSurfaceY.Value;
        }

        Vector3 spawnPos = baseFeetPos + starfallShockwaveOffset;
        return SpawnPooledVfx(cataclysmMegaWavePrefab, spawnPos, Quaternion.identity);
    }

    /// <summary>
    /// Updates both the Astral Surge charge overlay orientation and crystal arch wave VFX.
    /// </summary>
    public void SetAstralSurgeCharging(bool charging, bool isWallCharge = false)
    {
        crystalVfx.SetCharging(charging, isWallCharge);

        if (astralSurgeChargeObj == null) return;

        if (charging && isWallCharge)
        {
            astralSurgeChargeObj.transform.localRotation = Quaternion.FromToRotation(Vector3.up, Vector3.right);
            astralSurgeChargeObj.transform.localPosition = astralSurgeChargeWallOffset;
        }
        else
        {
            astralSurgeChargeObj.transform.localRotation = initialChargeLocalRot;
            astralSurgeChargeObj.transform.localPosition = initialChargeLocalPos;
        }

        astralSurgeChargeObj.SetActive(charging);
    }

    /// <summary>Enables or disables the active Astral Surge speed trail child object.</summary>
    public void SetAstralSurgeTrail(bool active)
    {
        if (astralSurgeTrailObj != null)
        {
            astralSurgeTrailObj.SetActive(active);
        }
    }

    /// <summary>Spawns the Astral Surge launch burst VFX oriented to <paramref name="facingDir"/>.</summary>
    public void PlayAstralSurgeBurstVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        SpawnDirectionalVfx(astralSurgeBurstPrefab, position, astralSurgeBurstOffset, rotation, facingDir);
    }

    /// <summary>Spawns the Astral Surge air-brake trail dissipation VFX oriented to <paramref name="facingDir"/>.</summary>
    public void PlayAstralSurgeTrailEndVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        SpawnDirectionalVfx(astralSurgeTrailEndPrefab, position, astralSurgeTrailEndOffset, rotation, facingDir);
    }

    /// <summary>Spawns the Astral Surge wall-impact crystal break VFX oriented to <paramref name="facingDir"/>.</summary>
    public void PlayAstralSurgeBreakVfx(Vector3 position, Quaternion rotation, int facingDir)
    {
        SpawnDirectionalVfx(astralSurgeBreakPrefab, position, astralSurgeBreakOffset, rotation, facingDir);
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
