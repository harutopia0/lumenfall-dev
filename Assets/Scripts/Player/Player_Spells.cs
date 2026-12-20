using UnityEngine;
using UnityEngine.Serialization;
using Lumenfall.Core;

/// <summary>
/// Owns player spell configuration, Lumen consumption, tier resolution, and spell projectile/VFX triggers.
/// </summary>
public class Player_Spells : MonoBehaviour
{
    /// <summary>
    /// Supported directional cast spells selected by vertical movement input.
    /// </summary>
    public enum SpellCastType
    {
        LumenBolt,
        AstralWail,
        StarfallSlam
    }

    [System.Serializable]
    public struct LumenBoltSettings
    {
        public float anticDuration;
        public float castDuration;
        public float castRecoilSpeed;
        public Vector3 lv1SpawnOffset;
        public Vector3 lv2SpawnOffset;
        public float castCameraTrauma;
    }

    [System.Serializable]
    public struct StarfallSlamSettings
    {
        public float hopForce;
        public float airLiftForce;
        public float anticDeceleration;
        public float anticDuration;
        public float plungeSpeed;
        public float plungeDamage;
        public Vector2 plungeHitboxOffset;
        public Vector2 plungeHitboxSize;
        public float lv1LandDuration;
        public float lv2LandDuration;
        public float cataclysmMegaWaveDelay;
        public float postLandInvulnDuration;
        public float anticTrauma;
        public float lv1LandTrauma;
        public float lv2LandTrauma;
        public Vector2 breakFloorBoxSize;
        public Vector2 breakFloorOffset;
    }

    [System.Serializable]
    public struct AstralWailSettings
    {
        public float anticDuration;
        public float burstDuration;
        public float endRoarDuration;
        public float endDuration;
        public float lv1CameraTrauma;
        public float lv2CameraTrauma;
    }

    [Header("Spell Details")]
    [Tooltip("Lumen required and consumed when casting a spell.")]
    [FormerlySerializedAs("spellSoulCost")]
    [SerializeField] private int spellLumenCost = 33;

    [FormerlySerializedAs("fireballPrefab")]
    [SerializeField] private GameObject lumenBoltPrefab;
    [SerializeField] private GameObject eclipseLancePrefab;
    [SerializeField] private LayerMask whatIsEnemy;
    [SerializeField] private LayerMask whatIsBreakable;

    [SerializeField] private LumenBoltSettings lumenBoltSettings = new LumenBoltSettings
    {
        anticDuration = 0.10f,
        castDuration = 0.30f,
        castRecoilSpeed = 2.0f,
        lv1SpawnOffset = new Vector3(1.13f, -0.15f, -0.0005f),
        lv2SpawnOffset = new Vector3(1.31f, -0.15f, -0.0005f),
        castCameraTrauma = 0.25f
    };

    [SerializeField] private StarfallSlamSettings starfallSlamSettings = new StarfallSlamSettings
    {
        hopForce = 11f,
        airLiftForce = 0f,
        anticDeceleration = 0.95f,
        anticDuration = 0.25f,
        plungeSpeed = -50f,
        plungeDamage = 15f,
        plungeHitboxOffset = new Vector2(0f, -0.46f),
        plungeHitboxSize = new Vector2(1.0f, 2.17f),
        lv1LandDuration = 0.75f,
        lv2LandDuration = 0.70f,
        cataclysmMegaWaveDelay = 0.35f,
        postLandInvulnDuration = 0.40f,
        anticTrauma = 0.18f,
        lv1LandTrauma = 0.75f,
        lv2LandTrauma = 0.85f,
        breakFloorBoxSize = new Vector2(1.5f, 0.8f),
        breakFloorOffset = new Vector2(0f, -0.35f)
    };

    [SerializeField] private AstralWailSettings astralWailSettings = new AstralWailSettings
    {
        anticDuration = 0.10f,
        burstDuration = 0.30f,
        endRoarDuration = 0.15f,
        endDuration = 0.05f,
        lv1CameraTrauma = 0.45f,
        lv2CameraTrauma = 0.65f
    };

    public int SpellLumenCost => spellLumenCost;
    public LumenBoltSettings LumenBolt => lumenBoltSettings;
    public StarfallSlamSettings StarfallSlam => starfallSlamSettings;
    public AstralWailSettings AstralWail => astralWailSettings;
    public float StarfallHopForce => starfallSlamSettings.hopForce;
    public float StarfallAirLiftForce => starfallSlamSettings.airLiftForce;
    public float StarfallAnticDeceleration => starfallSlamSettings.anticDeceleration;
    public float StarfallAnticDuration => starfallSlamSettings.anticDuration;
    public float StarfallPlungeSpeed => starfallSlamSettings.plungeSpeed;
    public float StarfallPlungeDamage => starfallSlamSettings.plungeDamage;
    public Vector2 StarfallPlungeHitboxOffset => starfallSlamSettings.plungeHitboxOffset;
    public Vector2 StarfallPlungeHitboxSize => starfallSlamSettings.plungeHitboxSize;
    public float StarfallPostLandInvulnDuration => starfallSlamSettings.postLandInvulnDuration;
    public LayerMask WhatIsEnemy => whatIsEnemy;
    public LayerMask WhatIsBreakable => whatIsBreakable;

    /// <summary>Gets the tier (Base Lv1 or Upgraded Lv2) of the currently executing spell cast.</summary>
    public Player_Abilities.SpellTier ActiveSpellTier { get; private set; } = Player_Abilities.SpellTier.Base;

    private Entity entity;
    private Player player;
    private Player_Lumen lumen;
    private Player_Abilities abilities;
    private Player_VFX playerVfx;
    private Player_Audio playerAudio;
    private Rigidbody2D rb;
    private readonly Collider2D[] breakFloorBuffer = new Collider2D[8];

    private void Awake()
    {
        entity = GetComponent<Entity>();
        player = GetComponent<Player>();
        lumen = GetComponent<Player_Lumen>();
        abilities = GetComponent<Player_Abilities>();
        playerVfx = GetComponent<Player_VFX>();
        playerAudio = GetComponent<Player_Audio>();
        rb = GetComponent<Rigidbody2D>();
    }

    /// <summary>
    /// Resolves directional spell selection, applies <c>export_alt</c> locked-spell fallback to Lumen Bolt,
    /// validates and deducts Lumen cost, and records <see cref="ActiveSpellTier"/>.
    /// </summary>
    public bool TryConsumeSpell(Vector2 moveInput, out SpellCastType spellType, out Player_Abilities.SpellTier tier)
    {
        spellType = SpellCastType.LumenBolt;
        tier = ResolveDesiredSpell(moveInput, out spellType);

        if (tier == Player_Abilities.SpellTier.Locked)
        {
            return false;
        }

        if (lumen != null && !lumen.HasEnoughLumen(spellLumenCost))
        {
            return false;
        }

        lumen?.ConsumeLumen(spellLumenCost);
        ActiveSpellTier = tier;
        return true;
    }

    private Player_Abilities.SpellTier ResolveDesiredSpell(Vector2 moveInput, out SpellCastType resolvedType)
    {
        Player_Abilities.SpellTier boltTier = abilities != null ? abilities.LumenBoltTier : Player_Abilities.SpellTier.Base;
        Player_Abilities.SpellTier wailTier = abilities != null ? abilities.AstralWailTier : Player_Abilities.SpellTier.Base;
        Player_Abilities.SpellTier starfallTier = abilities != null ? abilities.StarfallSlamTier : Player_Abilities.SpellTier.Base;

        if (moveInput.y > 0.5f)
        {
            if (wailTier != Player_Abilities.SpellTier.Locked)
            {
                resolvedType = SpellCastType.AstralWail;
                return wailTier;
            }
        }
        else if (moveInput.y < -0.5f)
        {
            if (starfallTier != Player_Abilities.SpellTier.Locked)
            {
                resolvedType = SpellCastType.StarfallSlam;
                return starfallTier;
            }
        }

        resolvedType = SpellCastType.LumenBolt;
        return boltTier;
    }

    /// <summary>
    /// Spawns the upward Astral Wail (Lv1) or Void Tempest (Lv2) burst VFX.
    /// </summary>
    public void TriggerAstralWailCast(Player_Abilities.SpellTier tier = Player_Abilities.SpellTier.Base)
    {
        playerVfx.PlayAstralWailVfx(tier);
    }

    /// <summary>
    /// Spawns the Starfall Slam (Lv1) or Abyssal Cataclysm Wave 1 (Lv2) shockwave instance.
    /// </summary>
    public GameObject TriggerStarfallShockwave(Player_Abilities.SpellTier tier = Player_Abilities.SpellTier.Base, float? groundSurfaceY = null)
    {
        return playerVfx.PlayStarfallShockwaveVfx(tier, groundSurfaceY);
    }

    /// <summary>
    /// Spawns the Abyssal Cataclysm Wave 2 Mega Pillar shockwave instance.
    /// </summary>
    public GameObject TriggerCataclysmMegaWave(float? groundSurfaceY = null)
    {
        return playerVfx.PlayCataclysmMegaWaveVfx(groundSurfaceY);
    }

    /// <summary>
    /// Checks an overlap box directly beneath the player's feet and breaks matching breakable floor colliders.
    /// </summary>
    public void CheckAndBreakFloor()
    {
        if (whatIsBreakable == 0) return;

        Vector2 feetBase = player != null ? (Vector2)player.GetFeetPosition() : (Vector2)transform.position;
        Vector2 checkCenter = feetBase + starfallSlamSettings.breakFloorOffset;
        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = Physics2D.queriesHitTriggers,
            useLayerMask = true
        };
        filter.SetLayerMask(whatIsBreakable);

        int count = Physics2D.OverlapBox(checkCenter, starfallSlamSettings.breakFloorBoxSize, 0f, filter, breakFloorBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D col = breakFloorBuffer[i];
            if (col == null) continue;

            IBreakable breakable = col.GetComponentInParent<IBreakable>();
            breakable?.TryHit(new BreakHitInfo(
                BreakAttackSource.StarfallShockwave,
                ActiveSpellTier,
                starfallSlamSettings.plungeDamage,
                col.bounds.center,
                Vector2.down,
                gameObject));
        }
    }

    /// <summary>
    /// Spawns the Lumen Bolt or Eclipse Lance muzzle VFX and projectile immediately, returning the horizontal cast recoil velocity.
    /// </summary>
    public float ExecuteLumenBoltCast(Player_Abilities.SpellTier tier = Player_Abilities.SpellTier.Base)
    {
        ActiveSpellTier = tier;
        playerVfx.PlayLumenBoltMuzzleVfx(tier);
        playerAudio?.PlayLumenBoltCast();
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Average));
        SpawnLumenBoltProjectile();
        return entity != null ? -entity.facingDir * lumenBoltSettings.castRecoilSpeed : 0f;
    }

    /// <summary>
    /// Spawns a pooled Lumen Bolt (Lv1) or Eclipse Lance (Lv2) projectile at the configured tier offset.
    /// </summary>
    public void SpawnLumenBoltProjectile()
    {
        bool upgraded = ActiveSpellTier == Player_Abilities.SpellTier.Upgraded && eclipseLancePrefab != null;
        GameObject prefab = upgraded ? eclipseLancePrefab : lumenBoltPrefab;
        if (prefab == null || entity == null) return;

        Vector3 offset = upgraded ? lumenBoltSettings.lv2SpawnOffset : lumenBoltSettings.lv1SpawnOffset;
        Vector3 spawnPos = transform.position + new Vector3(offset.x * entity.facingDir, offset.y, offset.z);
        GameObject bolt = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(prefab, spawnPos, Quaternion.identity)
            : Instantiate(prefab, spawnPos, Quaternion.identity);

        LumenBolt_Projectile proj = bolt.GetComponent<LumenBolt_Projectile>();
        proj?.Initialize(entity.facingDir);
    }

    private void OnDrawGizmosSelected()
    {
        Entity targetEntity = entity != null ? entity : GetComponent<Entity>();
        int dir = targetEntity != null && targetEntity.facingDir != 0 ? targetEntity.facingDir : -1;

        Gizmos.color = Color.cyan;
        Vector3 boltPos = transform.position + new Vector3(lumenBoltSettings.lv1SpawnOffset.x * dir, lumenBoltSettings.lv1SpawnOffset.y, lumenBoltSettings.lv1SpawnOffset.z);
        Gizmos.DrawWireSphere(boltPos, 0.15f);

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube((Vector2)transform.position + starfallSlamSettings.plungeHitboxOffset, starfallSlamSettings.plungeHitboxSize);
    }
}
