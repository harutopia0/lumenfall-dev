using UnityEngine;
using Lumenfall.Core;

public enum LumenDoubleBladeArt
{
    None,
    DashSlash,
    CycloneSlash,
    GreatSlash
}

[CreateAssetMenu(fileName = "LumenDoubleProfile", menuName = "Lumenfall/Bosses/Lumen Double Profile")]
public class LumenDoubleProfileSO : ScriptableObject
{
    [Header("Identity & Encounter")]
    public string bossId = "lumen_double";
    public string displayName = "Lumen Double";
    public float maxHp = 150f;
    public bool isEchoChallenge = false;
    public float contactDamage = 0f;

    [Header("Movement & Physics")]
    public float runSpeed = 8.5f;
    public float jumpVelocity = 18f;
    public float doubleJumpVelocity = 16.5f;
    public float dashSpeed = 22f;
    public float dashDuration = 0.22f;
    public float dashCooldown = 2.6f;
    public float shadowDashCooldown = 2.6f;
    public float wallSlideSpeed = 5f;
    public Vector2 wallJumpVelocity = new Vector2(10f, 17f);
    public float superDashChargeTime = 0.65f;
    public float superDashSpeed = 28f;

    [Header("Combat & Decision")]
    public float preferredMinRange = 2.8f;
    public float preferredMaxRange = 7.5f;
    public float decisionIntervalMin = 0.65f;
    public float decisionIntervalMax = 1.15f;
    public float slashDamage = 1f;
    public float bladeArtDamage = 1f;
    public float fireballDamage = 1f;
    public float diveDamage = 1f;
    public float wailDamage = 1f;
    public float superDashDamage = 1f;

    [Header("Ability Unlocks")]
    public bool allowWallCling = false;
    public bool allowShadowDash = false;
    public bool allowSuperDash = false;
    public bool allowDashSlash = false;
    public bool allowCycloneSlash = false;
    public bool allowGreatSlash = false;
    public bool allowFireball = true;
    public Player_Abilities.SpellTier fireballTier = Player_Abilities.SpellTier.Base;
    public bool allowDive = false;
    public Player_Abilities.SpellTier diveTier = Player_Abilities.SpellTier.Base;
    public bool allowWail = false;
    public Player_Abilities.SpellTier wailTier = Player_Abilities.SpellTier.Base;

    [Header("Focus Healing")]
    public int maxFocusHeals = 1;
    public float focusHealAmount = 25f;
    public float focusChargeDuration = 1.15f;
    [Range(0.1f, 0.9f)] public float focusHpThresholdRatio = 0.6f;

    [Header("Phase 2 Escalation")]
    public bool enablePhase2 = false;
    [Range(0.2f, 0.8f)] public float phase2HpThresholdRatio = 0.5f;
    public float phase2DecisionSpeedMultiplier = 0.78f;
    [Range(0f, 1f)] public float phase2ComboChance = 0.55f;

    [Header("Death Mask Reward Visual")]
    public Sprite deathMaskSprite;
    public Vector2 deathMaskVisualOffset = Vector2.zero;
    public Color deathMaskCoreColor = new Color(1f, 0.99f, 0.94f, 1f);
    public Color deathMaskPrimaryColor = new Color(0.58f, 0.95f, 1f, 1f);
    public Color deathMaskAccentColor = new Color(0.26f, 0.58f, 0.92f, 1f);

    [Header("Pooled VFX & Projectiles (Per-Skin)")]
    public GameObject fireballProjectilePrefab;
    public GameObject fireballMuzzlePrefab;
    public GameObject dashEffectPrefab;
    public GameObject dashPuffPrefab;
    public GameObject shadowDashEffectPrefab;
    public GameObject diveShockwavePrefab;
    public GameObject diveMegaWavePrefab;
    public GameObject wailBurstPrefab;
    public GameObject focusBurstPrefab;
    public GameObject superDashBurstPrefab;
    public GameObject superDashTrailEndPrefab;

    [Header("Audio Cues")]
    public SoundCue slashCue;
    public SoundCue dashCue;
    public SoundCue shadowDashCue;
    public SoundCue jumpCue;
    public SoundCue doubleJumpCue;
    public SoundCue fireballCue;
    public SoundCue diveAnticCue;
    public SoundCue diveImpactCue;
    public SoundCue wailCue;
    public SoundCue bladeArtChargeCue;
    public SoundCue bladeArtReleaseCue;
    public SoundCue focusCue;
    public SoundCue superDashChargeCue;
    public SoundCue superDashBurstCue;
}
