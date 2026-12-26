using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Lumenfall.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class LumenDoubleAssetBuilder
{
    private const string PlayerGraphicsRoot = "Assets/Graphics/Player";
    private const string GraphicsRoot = "Assets/Graphics/Bosses/LumenDouble";
    private const string AnimRoot = "Assets/Animations/Bosses/LumenDouble";
    private const string ControllerPath = "Assets/Animations/AnimatorControllers/Boss_LumenDouble.controller";
    private const string SlashVfxControllerPath = "Assets/Animations/AnimatorControllers/Boss_LumenDouble_SlashVFX.controller";
    private const string VfxPrefabRoot = "Assets/Prefabs/VFX/LumenDouble";
    private const string ProfileRoot = "Assets/Data/Bosses/LumenDouble";
    private const string EnemyPrefabRoot = "Assets/Prefabs/Enemies";

    private const string SpriteLitMatGuid = "a97c105638bdf8b4a8650670310a4cd3";
    private const string PlayerFlashMatPath = "Assets/Materials/VFX/Player_SpriteLitFlash_Mat.mat";
    private const string WhiteFlashMatPath = "Assets/Materials/VFX/WhiteFlash.mat";
    private const string SpellAdditiveMatPath = "Assets/Materials/VFX/Spell_Additive_Mat.mat";
    private const string SpellScreenMatPath = "Assets/Materials/VFX/Spell_Screen_Mat.mat";
    private const string SpellUnlitAlphaMatPath = "Assets/Materials/VFX/Spell_UnlitAlpha_Mat.mat";

    private struct ClipMap
    {
        public string stateName;
        public string playerAnimPath;
        public string finaleAnimPath;

        public ClipMap(string stateName, string playerAnimPath, string finaleAnimPath = null)
        {
            this.stateName = stateName;
            this.playerAnimPath = playerAnimPath;
            this.finaleAnimPath = finaleAnimPath ?? playerAnimPath;
        }
    }

    private static readonly ClipMap[] BodyClips =
    {
        new ClipMap("idle", "Assets/Animations/Player/playerIdle.anim"),
        new ClipMap("run", "Assets/Animations/Player/playerRunLoop.anim"),
        new ClipMap("jump", "Assets/Animations/Player/playerJump.anim"),
        new ClipMap("fall", "Assets/Animations/Player/playerFall.anim"),
        new ClipMap("land", "Assets/Animations/Player/playerLand.anim"),
        new ClipMap("dash", "Assets/Animations/Player/playerGaleStep.anim"),
        new ClipMap("dashToIdle", "Assets/Animations/Player/playerGaleStepToIdle.anim"),
        new ClipMap("shadowDash", "Assets/Animations/Player/playerUmbralVeil.anim"),
        new ClipMap("wallSlide", "Assets/Animations/Player/playerBriarCling.anim"),
        new ClipMap("wallJump", "Assets/Animations/Player/playerBriarLeap.anim"),
        new ClipMap("doubleJump", "Assets/Animations/Player/playerSeraphJump.anim"),
        new ClipMap("slashSide", "Assets/Animations/Player/playerBladeSlash.anim"),
        new ClipMap("slashAlt", "Assets/Animations/Player/playerBladeSlashAlt.anim"),
        new ClipMap("slashUp", "Assets/Animations/Player/playerBladeUpSlash.anim"),
        new ClipMap("slashDown", "Assets/Animations/Player/playerBladeDownSlash.anim"),
        new ClipMap("wallSlash", "Assets/Animations/Player/playerBriarWallSlash.anim"),
        new ClipMap("nailArtCharge", "Assets/Animations/Player/playerIdle.anim"),
        new ClipMap("greatSlash", "Assets/Animations/Player/playerSunderSlash.anim"),
        new ClipMap("dashSlash", "Assets/Animations/Player/playerGaleRend.anim"),
        new ClipMap("cycloneStart", "Assets/Animations/Player/playerTempestWhirlStart.anim"),
        new ClipMap("cycloneSlash", "Assets/Animations/Player/playerTempestWhirlLoop.anim"),
        new ClipMap("cycloneEnd", "Assets/Animations/Player/playerTempestWhirlEnd.anim"),
        new ClipMap("fireballAntic", "Assets/Animations/Player/playerLumenBoltAntic.anim"),
        new ClipMap("fireballCast", "Assets/Animations/Player/playerLumenBoltCast.anim", "Assets/Animations/Player/playerEclipseLanceCast.anim"),
        new ClipMap("diveAntic", "Assets/Animations/Player/playerStarfallAntic.anim"),
        new ClipMap("diveFall", "Assets/Animations/Player/playerStarfallPlunge.anim", "Assets/Animations/Player/playerCataclysmPlunge.anim"),
        new ClipMap("diveLand", "Assets/Animations/Player/playerStarfallLand.anim", "Assets/Animations/Player/playerCataclysmLand.anim"),
        new ClipMap("wailAntic", "Assets/Animations/Player/playerAstralWailAntic.anim"),
        new ClipMap("wail", "Assets/Animations/Player/playerAstralWailCast.anim", "Assets/Animations/Player/playerVoidTempestCast.anim"),
        new ClipMap("wailEnd", "Assets/Animations/Player/playerAstralWailEnd.anim", "Assets/Animations/Player/playerVoidTempestEnd.anim"),
        new ClipMap("superDashCharge", "Assets/Animations/Player/playerAstralSurgeChargeGround.anim"),
        new ClipMap("superDash", "Assets/Animations/Player/playerAstralSurge.anim"),
        new ClipMap("superDashEnd", "Assets/Animations/Player/playerAstralSurgeBrake.anim"),
        new ClipMap("focus", "Assets/Animations/Player/playerLumenMend.anim"),
        new ClipMap("focusGet", "Assets/Animations/Player/playerLumenMendGet.anim"),
        new ClipMap("focusEnd", "Assets/Animations/Player/playerLumenMendEnd.anim"),
        new ClipMap("death", "Assets/Animations/Player/playerDead.anim"),
    };

    private static readonly ClipMap[] SlashVfxClips =
    {
        new ClipMap("slashSide", "Assets/Animations/VFX/slashEffect.anim"),
        new ClipMap("slashAlt", "Assets/Animations/VFX/slashEffectAlt.anim"),
        new ClipMap("slashUp", "Assets/Animations/VFX/upSlashEffect.anim"),
        new ClipMap("slashDown", "Assets/Animations/VFX/downSlashEffect.anim"),
        new ClipMap("wallSlash", "Assets/Animations/VFX/slashEffect.anim"),
    };

    private static readonly Vector2[] DiveT1Points =
    {
        new Vector2(-8.01f, 0f), new Vector2(-6.29f, 1.16f), new Vector2(-2.87f, 2.73f),
        new Vector2(0f, 3.34f), new Vector2(2.87f, 2.73f), new Vector2(6.29f, 1.16f), new Vector2(8.01f, 0f)
    };

    private static readonly Vector2[] DiveT2Wave1Points =
    {
        new Vector2(-10.12f, 0f), new Vector2(-7.95f, 1.47f), new Vector2(-3.63f, 3.45f),
        new Vector2(0f, 4.23f), new Vector2(3.63f, 3.45f), new Vector2(7.95f, 1.47f), new Vector2(10.12f, 0f)
    };

    private static readonly Vector2[] DiveT2MegaPoints =
    {
        new Vector2(-3.66f, 0f), new Vector2(-4.22f, 4.88f), new Vector2(-3.00f, 8.71f),
        new Vector2(0f, 10.08f), new Vector2(3.00f, 8.71f), new Vector2(4.22f, 4.88f), new Vector2(3.66f, 0f)
    };

    private static readonly Vector2[] ScreamT1Points =
    {
        new Vector2(0f, -1.76f), new Vector2(-3.62f, 1.76f), new Vector2(-3.57f, 2.62f),
        new Vector2(-3.44f, 4.59f), new Vector2(-1.61f, 5.46f), new Vector2(0f, 6.21f),
        new Vector2(1.61f, 5.46f), new Vector2(3.44f, 4.59f), new Vector2(3.57f, 2.62f), new Vector2(3.62f, 1.76f)
    };

    private static readonly Vector2[] ScreamT2Points =
    {
        new Vector2(0f, -1.51f), new Vector2(-3.63f, 2.20f), new Vector2(-4.64f, 5.88f),
        new Vector2(-2.27f, 7.11f), new Vector2(0f, 8.04f), new Vector2(2.27f, 7.11f),
        new Vector2(4.64f, 5.88f), new Vector2(3.63f, 2.20f)
    };

    private static Dictionary<string, string> playerGuidToRelPath;

    [MenuItem("Lumenfall/Bosses/Build All Lumen Double Assets")]
    public static void BuildAll()
    {
        EnsureDirectories();
        BuildPlayerGuidMap();

        Material spriteLitMat = LoadMaterialOrFallback(AssetDatabase.GUIDToAssetPath(SpriteLitMatGuid));
        Material playerFlashMat = LoadMaterialOrFallback(PlayerFlashMatPath, spriteLitMat);
        Material whiteFlashMat = LoadMaterialOrFallback(WhiteFlashMatPath, spriteLitMat);
        Material spellAdditiveMat = LoadMaterialOrFallback(SpellAdditiveMatPath, spriteLitMat);
        Material spellScreenMat = LoadMaterialOrFallback(SpellScreenMatPath, spellAdditiveMat);
        Material spellUnlitMat = LoadMaterialOrFallback(SpellUnlitAlphaMatPath, spriteLitMat);

        AnimatorController baseCtrl = BuildBaseBodyController();
        AnimatorController slashVfxCtrl = BuildSlashVfxController();
        GameObject lightStreamPrefab = BuildSharedLightStreamPrefab(spellAdditiveMat);
        GameObject deathMaskDissolvePrefab = BuildDeathMaskDissolvePrefab(spellScreenMat, spellAdditiveMat, spellUnlitMat, lightStreamPrefab);
        GameObject maxMaskPickupPrefab = BuildMaxMaskPickupPrefab(spellUnlitMat, spellAdditiveMat);
        WireArenaPresentationConfig(lightStreamPrefab, deathMaskDissolvePrefab, maxMaskPickupPrefab);
        DeathAssetsBundle deathAssets = BuildDeathHeadAssets(playerFlashMat, spellUnlitMat);
        UpdatePlayerSpellPolygonHitboxes();

        string[] skins = { "LittleRadiance", "PrayingRabbit", "GoldenKnight", "ZSmallBriquette", "WindElfWendy" };
        var bodyOverrides = new Dictionary<string, AnimatorOverrideController>();
        var slashOverrides = new Dictionary<string, AnimatorOverrideController>();
        var vfxBundles = new Dictionary<string, SkinVfxBundle>();

        foreach (string skin in skins)
        {
            Dictionary<string, string> skinGuidMap = BuildSkinRelPathToGuidMap(skin);
            bodyOverrides[skin] = BuildSkinBodyClipsAndOverride(skin, baseCtrl, skinGuidMap);
            slashOverrides[skin] = BuildSkinSlashVfxClipsAndOverride(skin, slashVfxCtrl, skinGuidMap);
            vfxBundles[skin] = BuildSkinVfxPrefabs(skin, spellScreenMat, spellAdditiveMat, spellUnlitMat, playerFlashMat, deathAssets, skinGuidMap);
        }

        var profileEchoDash = BuildProfile("Profile_EchoDash", "echo_dash", "Echo of Swift Step", 150f, true, false, false, false,
            allowDashSlash: true, allowCyclone: false, allowGreat: false,
            fireballTier: Player_Abilities.SpellTier.Base, allowDive: false, diveTier: Player_Abilities.SpellTier.Base,
            allowWail: false, wailTier: Player_Abilities.SpellTier.Base, maxFocus: 1, enablePhase2: false, vfxBundles["LittleRadiance"], "LittleRadiance");

        var profileGuardian = BuildProfile("Profile_Guardian", "lumen_double_guardian", "Lumen Double", 380f, false, false, false, false,
            allowDashSlash: true, allowCyclone: false, allowGreat: false,
            fireballTier: Player_Abilities.SpellTier.Base, allowDive: false, diveTier: Player_Abilities.SpellTier.Base,
            allowWail: false, wailTier: Player_Abilities.SpellTier.Base, maxFocus: 2, enablePhase2: true, vfxBundles["PrayingRabbit"], "PrayingRabbit");

        var profileEchoCyclone = BuildProfile("Profile_EchoCyclone", "echo_cyclone", "Echo of Tempest", 220f, true, false, false, false,
            allowDashSlash: false, allowCyclone: true, allowGreat: false,
            fireballTier: Player_Abilities.SpellTier.Base, allowDive: true, diveTier: Player_Abilities.SpellTier.Base,
            allowWail: true, wailTier: Player_Abilities.SpellTier.Base, maxFocus: 1, enablePhase2: false, vfxBundles["ZSmallBriquette"], "ZSmallBriquette");

        var profileEchoGreat = BuildProfile("Profile_EchoGreat", "echo_great", "Echo of Sunder", 300f, true, true, false, false,
            allowDashSlash: false, allowCyclone: false, allowGreat: true,
            fireballTier: Player_Abilities.SpellTier.Base, allowDive: true, diveTier: Player_Abilities.SpellTier.Base,
            allowWail: true, wailTier: Player_Abilities.SpellTier.Base, maxFocus: 1, enablePhase2: false, vfxBundles["GoldenKnight"], "GoldenKnight");

        var profileFinale = BuildProfile("Profile_Finale", "lumen_double_finale", "Lumen Double (Awakened)", 700f, false, true, true, true,
            allowDashSlash: true, allowCyclone: true, allowGreat: true,
            fireballTier: Player_Abilities.SpellTier.Upgraded, allowDive: true, diveTier: Player_Abilities.SpellTier.Upgraded,
            allowWail: true, wailTier: Player_Abilities.SpellTier.Upgraded, maxFocus: 2, enablePhase2: true, vfxBundles["WindElfWendy"], "WindElfWendy");

        BuildBossPrefab("Boss_LumenDouble_EchoDash", "LittleRadiance", profileEchoDash, bodyOverrides["LittleRadiance"], slashOverrides["LittleRadiance"], playerFlashMat, whiteFlashMat, spellScreenMat, spellAdditiveMat, spellUnlitMat, vfxBundles["LittleRadiance"].deathHead, deathAssets.particlesPrefab, isEcho: true);
        BuildBossPrefab("Boss_LumenDouble_Guardian", "PrayingRabbit", profileGuardian, bodyOverrides["PrayingRabbit"], slashOverrides["PrayingRabbit"], playerFlashMat, whiteFlashMat, spellScreenMat, spellAdditiveMat, spellUnlitMat, vfxBundles["PrayingRabbit"].deathHead, deathAssets.particlesPrefab, isEcho: false);
        BuildBossPrefab("Boss_LumenDouble_EchoCyclone", "ZSmallBriquette", profileEchoCyclone, bodyOverrides["ZSmallBriquette"], slashOverrides["ZSmallBriquette"], playerFlashMat, whiteFlashMat, spellScreenMat, spellAdditiveMat, spellUnlitMat, vfxBundles["ZSmallBriquette"].deathHead, deathAssets.particlesPrefab, isEcho: true);
        BuildBossPrefab("Boss_LumenDouble_EchoGreat", "GoldenKnight", profileEchoGreat, bodyOverrides["GoldenKnight"], slashOverrides["GoldenKnight"], playerFlashMat, whiteFlashMat, spellScreenMat, spellAdditiveMat, spellUnlitMat, vfxBundles["GoldenKnight"].deathHead, deathAssets.particlesPrefab, isEcho: true);
        BuildBossPrefab("Boss_LumenDouble_Finale", "WindElfWendy", profileFinale, bodyOverrides["WindElfWendy"], slashOverrides["WindElfWendy"], playerFlashMat, whiteFlashMat, spellScreenMat, spellAdditiveMat, spellUnlitMat, vfxBundles["WindElfWendy"].deathHead, deathAssets.particlesPrefab, isEcho: false);

        WirePlayerAndMarrowDuelistPrefabs(deathAssets);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[LumenDoubleAssetBuilder] BuildAll completed with 1:1 Player.prefab parity.");
    }

    private struct DeathAssetsBundle
    {
        public PhysicsMaterial2D geoSmallMat;
        public Material shadeMat;
        public GameObject chip1Prefab;
        public GameObject chip2Prefab;
        public GameObject particlesPrefab;
        public GameObject playerDeathHeadPrefab;
    }

    private struct SkinVfxBundle
    {
        public GameObject fireballProjectile;
        public GameObject fireballMuzzle;
        public GameObject dashEffect;
        public GameObject shadowDashEffect;
        public GameObject diveShockwave;
        public GameObject diveMegaWave;
        public GameObject wailBurst;
        public GameObject focusBurst;
        public GameObject superDashBurst;
        public GameObject superDashTrailEnd;
        public GameObject deathHead;
        public Sprite deathMaskSprite;
    }

    private static void EnsureDirectories()
    {
        foreach (string d in new[] { "Assets/Animations/AnimatorControllers", AnimRoot, VfxPrefabRoot, ProfileRoot, EnemyPrefabRoot })
        {
            Directory.CreateDirectory(d);
        }
    }

    private static void BuildPlayerGuidMap()
    {
        playerGuidToRelPath = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string metaFile in Directory.GetFiles(PlayerGraphicsRoot, "*.png.meta", SearchOption.AllDirectories))
        {
            string txt = File.ReadAllText(metaFile);
            Match m = Regex.Match(txt, @"^guid:\s*([0-9a-f]+)", RegexOptions.Multiline);
            if (!m.Success) continue;
            string pngPath = metaFile.Substring(0, metaFile.Length - 5).Replace('\\', '/');
            string rel = pngPath.Substring(PlayerGraphicsRoot.Length + 1);
            playerGuidToRelPath[m.Groups[1].Value] = rel;
        }
    }

    private static Dictionary<string, string> BuildSkinRelPathToGuidMap(string skin)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string skinDir = $"{GraphicsRoot}/{skin}";
        foreach (string metaFile in Directory.GetFiles(skinDir, "*.png.meta", SearchOption.AllDirectories))
        {
            string txt = File.ReadAllText(metaFile);
            Match m = Regex.Match(txt, @"^guid:\s*([0-9a-f]+)", RegexOptions.Multiline);
            if (!m.Success) continue;
            string pngPath = metaFile.Substring(0, metaFile.Length - 5).Replace('\\', '/');
            string rel = pngPath.Substring(skinDir.Length + 1);
            map[rel] = m.Groups[1].Value;
        }
        return map;
    }

    private static Material LoadMaterialOrFallback(string path, Material fallback = null)
    {
        Material mat = !string.IsNullOrEmpty(path) ? AssetDatabase.LoadAssetAtPath<Material>(path) : null;
        if (mat == null) mat = fallback != null ? fallback : AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        return mat;
    }

    private static GameObject BuildSharedLightStreamPrefab(Material additiveMat)
    {
        const string path = "Assets/Prefabs/VFX/BossReward_LightStream.prefab";
        GameObject go = new GameObject("BossReward_LightStream");

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = additiveMat;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 0;

        GameObject orbRef = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/SpellGetOrb_VFX.prefab");
        if (orbRef != null)
        {
            SpriteRenderer refSr = orbRef.GetComponentInChildren<SpriteRenderer>(true);
            if (refSr != null && refSr.sprite != null) sr.sprite = refSr.sprite;
        }
        if (sr.sprite == null)
        {
            sr.sprite = LoadFirstSprite($"{GraphicsRoot}/LittleRadiance/Light Effects/005-burst-effect.png");
        }

        TrailRenderer tr = go.AddComponent<TrailRenderer>();
        Material trailMat = LoadMaterialOrFallback("Assets/Materials/VFX/SpellGetOrb_Trail_Mat.mat", LoadMaterialOrFallback(SpellUnlitAlphaMatPath, additiveMat));
        tr.sharedMaterial = trailMat;
        tr.sortingLayerName = "Gameplay";
        tr.sortingOrder = 0;
        tr.time = 0.28f;
        tr.startWidth = 0.36f;
        tr.endWidth = 0.02f;
        tr.minVertexDistance = 0.08f;
        tr.emitting = false;

        go.AddComponent<PooledObject>();
        go.AddComponent<BossRewardLightStreamVFX>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return saved;
    }

    private static GameObject BuildDeathMaskDissolvePrefab(Material screenMat, Material additiveMat, Material unlitMat, GameObject lightStreamPrefab)
    {
        const string path = "Assets/Prefabs/VFX/DeathMaskDissolve_VFX.prefab";
        GameObject root = new GameObject("DeathMaskDissolve_VFX");
        root.AddComponent<PooledObject>();
        DeathMaskDissolveVFX vfx = root.AddComponent<DeathMaskDissolveVFX>();

        Sprite orbSprite = null;
        Sprite waveSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Graphics/VFX/ShinyItem/ShinyItem_WhiteWave.png");
        GameObject pedestalRef = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/AbilityPickup_Pedestal.prefab");
        if (pedestalRef != null)
        {
            Transform orbT = pedestalRef.transform.Find("ActiveOrbVisual");
            if (orbT != null) orbSprite = orbT.GetComponent<SpriteRenderer>()?.sprite;
            if (waveSprite == null)
            {
                Transform waveT = pedestalRef.transform.Find("White Wave");
                if (waveT != null) waveSprite = waveT.GetComponent<SpriteRenderer>()?.sprite;
            }
        }
        Sprite ringSprite = waveSprite != null ? waveSprite : orbSprite;

        SpriteRenderer CreateChildSr(string childName, Vector3 localPos, Material mat, Sprite sp)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(root.transform, false);
            child.transform.localPosition = localPos;
            SpriteRenderer sr = child.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = mat;
            sr.sortingLayerName = "Gameplay";
            sr.sortingOrder = 0;
            sr.sprite = sp;
            sr.enabled = false;
            return sr;
        }

        SpriteRenderer maskSr = CreateChildSr("MaskVisual", new Vector3(0f, 0f, -0.002f), unlitMat, null);
        SpriteRenderer innerAuraSr = CreateChildSr("InnerAuraRing", new Vector3(0f, 0f, 0.002f), additiveMat, ringSprite);
        SpriteRenderer outerAuraSr = CreateChildSr("OuterAuraRing", new Vector3(0f, 0f, 0.003f), additiveMat, ringSprite);
        SpriteRenderer glintSr = CreateChildSr("GlintStar", new Vector3(0f, 0f, -0.004f), additiveMat, orbSprite);
        SpriteRenderer innerWaveSr = CreateChildSr("InnerWaveRing", new Vector3(0f, 0f, -0.003f), additiveMat, ringSprite);
        SpriteRenderer outerWaveSr = CreateChildSr("OuterWaveRing", new Vector3(0f, 0f, -0.0025f), additiveMat, ringSprite);
        SpriteRenderer absorbRingSr = CreateChildSr("AbsorbRing", new Vector3(0f, 0f, -0.03f), additiveMat, ringSprite);

        Material shardMat = LoadMaterialOrFallback("Assets/Materials/VFX/ItemGetBurst_Particle_Mat.mat", additiveMat);
        ParticleSystem shardsPs = CreateParticleChild(root.transform, "ShatterShardsPS", new Vector3(0f, 0f, -0.005f), Quaternion.identity, Vector3.one, shardMat, ps =>
        {
            var main = ps.main;
            main.duration = 0.15f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.40f, 0.78f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 9.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.40f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = Color.white;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 26) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.22f;
            sh.arc = 360f;

            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0f;
            limit.dampen = 0.08f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
        });

        SerializedObject so = new SerializedObject(vfx);
        so.FindProperty("maskRenderer").objectReferenceValue = maskSr;
        so.FindProperty("innerAuraRingRenderer").objectReferenceValue = innerAuraSr;
        so.FindProperty("outerAuraRingRenderer").objectReferenceValue = outerAuraSr;
        so.FindProperty("glintRenderer").objectReferenceValue = glintSr;
        so.FindProperty("innerWaveRingRenderer").objectReferenceValue = innerWaveSr;
        so.FindProperty("outerWaveRingRenderer").objectReferenceValue = outerWaveSr;
        so.FindProperty("absorbRingRenderer").objectReferenceValue = absorbRingSr;
        so.FindProperty("shatterShardsPs").objectReferenceValue = shardsPs;
        so.FindProperty("lumenOrbPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/LumenOrb_VFX.prefab");
        so.FindProperty("lightStreamPrefab").objectReferenceValue = lightStreamPrefab;
        so.FindProperty("burstPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/ItemGetBurst_VFX.prefab");
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static GameObject BuildMaxMaskPickupPrefab(Material unlitMat, Material additiveMat)
    {
        const string srcPath = "Assets/Prefabs/World/Interactables/AbilityPickup_Pedestal.prefab";
        const string dstPath = "Assets/Prefabs/World/Interactables/MaxMaskPickup_DeathMask.prefab";
        GameObject pedRoot = PrefabUtility.LoadPrefabContents(srcPath);
        if (pedRoot != null)
        {
            AbilityPickup pedPickup = pedRoot.GetComponent<AbilityPickup>();
            if (pedPickup != null)
            {
                SerializedObject pso = new SerializedObject(pedPickup);
                PromptMarker pedPrompt = pso.FindProperty("promptMarker").objectReferenceValue as PromptMarker;
                if (pedPrompt != null)
                {
                    Vector3 plp = pedPrompt.transform.localPosition;
                    pedPrompt.transform.localPosition = new Vector3(plp.x, 3.55f, plp.z);
                    PrefabUtility.SaveAsPrefabAsset(pedRoot, srcPath);
                }
            }
            PrefabUtility.UnloadPrefabContents(pedRoot);
        }

        GameObject root = PrefabUtility.LoadPrefabContents(srcPath);
        if (root == null) throw new FileNotFoundException($"Missing {srcPath}");

        root.name = "MaxMaskPickup_DeathMask";
        root.transform.position = new Vector3(0f, 0f, 0.02f);

        AbilityPickup oldPickup = root.GetComponent<AbilityPickup>();
        PromptMarker prompt = null;
        GameObject activeOrb = null;
        WaveEffectControl wave = null;
        Collider2D col = root.GetComponent<Collider2D>();
        AudioSource audioSrc = root.GetComponent<AudioSource>();

        if (oldPickup != null)
        {
            SerializedObject oso = new SerializedObject(oldPickup);
            prompt = oso.FindProperty("promptMarker").objectReferenceValue as PromptMarker;
            activeOrb = oso.FindProperty("activeOrbVisual").objectReferenceValue as GameObject;
            wave = oso.FindProperty("whiteWaveEffect").objectReferenceValue as WaveEffectControl;
            UnityEngine.Object.DestroyImmediate(oldPickup, allowDestroyingAssets: false);
        }

        if (prompt != null)
        {
            Vector3 lp = prompt.transform.localPosition;
            prompt.transform.localPosition = new Vector3(lp.x, 3.55f, lp.z);
        }

        SpriteRenderer maskSr = null;
        SpriteRenderer auraRingSr = null;
        if (activeOrb != null)
        {
            if (activeOrb.TryGetComponent(out SpriteRenderer orbSr)) orbSr.enabled = false;
            if (activeOrb.TryGetComponent(out Animator orbAnim)) orbAnim.enabled = false;

            Transform existing = activeOrb.transform.Find("DeathMaskVisual");
            GameObject maskGo = existing != null ? existing.gameObject : new GameObject("DeathMaskVisual");
            maskGo.transform.SetParent(activeOrb.transform, false);
            maskGo.transform.localPosition = new Vector3(0f, 0f, -0.001f);
            maskGo.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
            maskSr = maskGo.GetComponent<SpriteRenderer>();
            if (maskSr == null) maskSr = maskGo.AddComponent<SpriteRenderer>();
            maskSr.sharedMaterial = unlitMat;
            maskSr.sortingLayerName = "Gameplay";
            maskSr.sortingOrder = 0;

            Transform existingRing = activeOrb.transform.Find("BossAuraRing");
            GameObject ringGo = existingRing != null ? existingRing.gameObject : new GameObject("BossAuraRing");
            ringGo.transform.SetParent(activeOrb.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0f, 0.002f);
            ringGo.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
            auraRingSr = ringGo.GetComponent<SpriteRenderer>();
            if (auraRingSr == null) auraRingSr = ringGo.AddComponent<SpriteRenderer>();
            auraRingSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Graphics/VFX/ShinyItem/ShinyItem_WhiteWave.png");
            auraRingSr.sharedMaterial = additiveMat;
            auraRingSr.sortingLayerName = "Gameplay";
            auraRingSr.sortingOrder = 0;
        }

        MaxMaskPickup maxPickup = root.AddComponent<MaxMaskPickup>();
        SerializedObject mso = new SerializedObject(maxPickup);
        mso.FindProperty("promptMarker").objectReferenceValue = prompt;
        mso.FindProperty("promptActionText").stringValue = "INSPECT";
        mso.FindProperty("activeOrbVisual").objectReferenceValue = activeOrb;
        mso.FindProperty("deathMaskRenderer").objectReferenceValue = maskSr;
        mso.FindProperty("auraRingRenderer").objectReferenceValue = auraRingSr;
        mso.FindProperty("whiteWaveEffect").objectReferenceValue = wave;
        mso.FindProperty("triggerCollider").objectReferenceValue = col;
        mso.FindProperty("ambientLoopSource").objectReferenceValue = audioSrc;
        mso.FindProperty("bobAmplitude").floatValue = 0.09f;
        mso.FindProperty("bobSpeed").floatValue = 2.2f;
        mso.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, dstPath);
        PrefabUtility.UnloadPrefabContents(root);
        return saved;
    }

    private static void WireArenaPresentationConfig(GameObject lightStreamPrefab, GameObject deathMaskDissolvePrefab, GameObject maxMaskPickupPrefab)
    {
        const string configPath = "Assets/Data/ArenaPresentationConfig.asset";
        ArenaPresentationConfig cfg = AssetDatabase.LoadAssetAtPath<ArenaPresentationConfig>(configPath);
        if (cfg == null)
        {
            throw new FileNotFoundException($"Missing ArenaPresentationConfig at {configPath}");
        }

        SerializedObject so = new SerializedObject(cfg);
        so.FindProperty("defaultRewardLightStreamPrefab").objectReferenceValue = lightStreamPrefab;
        so.FindProperty("defaultRewardConvergeBurstPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/ItemGetBurst_VFX.prefab");
        SetSoundCueProperty(so.FindProperty("defaultRewardConvergeCue"), "Assets/Audio/SFX/World/spell_pickup_final_boom.ogg", 0.9f, spatial3D: false);
        so.FindProperty("defaultRewardStreamCount").intValue = 10;
        so.FindProperty("defaultRewardStreamDuration").floatValue = 0.75f;
        so.FindProperty("defaultMaxMaskPickupPrefab").objectReferenceValue = maxMaskPickupPrefab;
        so.FindProperty("defaultDeathMaskDissolveVfxPrefab").objectReferenceValue = deathMaskDissolvePrefab;
        so.FindProperty("defaultSoulRewardOrbPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/LumenOrb_VFX.prefab");
        so.FindProperty("defaultSoulRewardOrbCount").intValue = 12;
        so.FindProperty("defaultSoulRewardLumenPerOrb").intValue = 5;
        so.FindProperty("defaultSoulRewardHealOneMask").boolValue = true;
        SetSoundCueProperty(so.FindProperty("defaultHeartPieceCollectCue"), "Assets/Audio/SFX/World/heartpiece_collect.ogg", 0.95f, spatial3D: false);
        SetSoundCueProperty(so.FindProperty("defaultFinalHeartPieceCue"), "Assets/Audio/SFX/World/final_heart_piece.ogg", 0.95f, spatial3D: false);
        SetSoundCueProperty(so.FindProperty("defaultHudMoverCue"), "Assets/Audio/SFX/Enemies/RingfallElder/dream_ghost_appear.ogg", 0.85f, spatial3D: false);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(cfg);
    }

    private static AnimatorController BuildBaseBodyController()
    {
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idleState = null;

        foreach (ClipMap spec in BodyClips)
        {
            ctrl.AddParameter(spec.stateName, AnimatorControllerParameterType.Bool);
            AnimationClip placeholder = new AnimationClip { name = spec.stateName };
            AssetDatabase.AddObjectToAsset(placeholder, ctrl);
            AnimatorState st = sm.AddState(spec.stateName);
            st.motion = placeholder;
            if (spec.stateName == "idle") idleState = st;

            AnimatorStateTransition t = sm.AddAnyStateTransition(st);
            t.hasExitTime = false;
            t.duration = 0f;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0f, spec.stateName);
        }

        if (idleState != null) sm.defaultState = idleState;
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static AnimatorController BuildSlashVfxController()
    {
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(SlashVfxControllerPath);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState first = null;
        foreach (ClipMap spec in SlashVfxClips)
        {
            AnimationClip placeholder = new AnimationClip { name = "vfx_" + spec.stateName };
            AssetDatabase.AddObjectToAsset(placeholder, ctrl);
            AnimatorState st = sm.AddState(spec.stateName);
            st.motion = placeholder;
            if (first == null) first = st;
        }
        if (first != null) sm.defaultState = first;
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static AnimationClip CloneClipForSkin(string sourceAnimPath, string destAnimPath, Dictionary<string, string> skinGuidMap)
    {
        if (!File.Exists(sourceAnimPath))
        {
            throw new FileNotFoundException($"Source animation clip not found: {sourceAnimPath}", sourceAnimPath);
        }
        string yaml = File.ReadAllText(sourceAnimPath);
        string newName = Path.GetFileNameWithoutExtension(destAnimPath);
        yaml = Regex.Replace(yaml, @"m_Name:\s*.*", $"m_Name: {newName}");

        // Strip AnimationEvents (m_Events: ...) cleanly so Player-specific event methods don't spam MissingReceiver on Boss
        yaml = Regex.Replace(yaml, @"m_Events:[\s\S]*\z", "m_Events: []\n");

        // Replace every Player texture GUID with matching skin texture GUID
        yaml = Regex.Replace(yaml, @"guid:\s*([0-9a-f]{32})", m =>
        {
            string g = m.Groups[1].Value;
            if (playerGuidToRelPath.TryGetValue(g, out string rel) && skinGuidMap.TryGetValue(rel, out string newGuid))
            {
                return $"guid: {newGuid}";
            }
            return m.Value;
        });

        string fullDest = Path.GetFullPath(destAnimPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullDest));
        File.WriteAllText(fullDest, yaml);
        AssetDatabase.ImportAsset(destAnimPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(destAnimPath);
    }

    private static AnimatorOverrideController BuildSkinBodyClipsAndOverride(string skin, AnimatorController baseCtrl, Dictionary<string, string> skinGuidMap)
    {
        string skinAnimDir = $"{AnimRoot}/{skin}";
        Directory.CreateDirectory(skinAnimDir);
        bool isFinale = skin == "WindElfWendy";

        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        AnimationClip[] baseClips = baseCtrl.animationClips;

        foreach (ClipMap spec in BodyClips)
        {
            string srcClip = isFinale ? spec.finaleAnimPath : spec.playerAnimPath;
            AnimationClip clip = CloneClipForSkin(srcClip, $"{skinAnimDir}/{skin}_{spec.stateName}.anim", skinGuidMap);
            AnimationClip baseClip = baseClips.FirstOrDefault(c => c.name == spec.stateName);
            if (baseClip != null && clip != null)
            {
                overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(baseClip, clip));
            }
        }

        string ovPath = $"Assets/Animations/AnimatorControllers/Boss_LumenDouble_{skin}.overrideController";
        var ov = new AnimatorOverrideController(baseCtrl);
        ov.ApplyOverrides(overrides);
        AssetDatabase.CreateAsset(ov, ovPath);
        return ov;
    }

    private static AnimatorOverrideController BuildSkinSlashVfxClipsAndOverride(string skin, AnimatorController slashCtrl, Dictionary<string, string> skinGuidMap)
    {
        string skinAnimDir = $"{AnimRoot}/{skin}";
        Directory.CreateDirectory(skinAnimDir);

        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        AnimationClip[] baseClips = slashCtrl.animationClips;

        foreach (ClipMap spec in SlashVfxClips)
        {
            AnimationClip clip = CloneClipForSkin(spec.playerAnimPath, $"{skinAnimDir}/{skin}_vfx_{spec.stateName}.anim", skinGuidMap);
            AnimationClip baseClip = baseClips.FirstOrDefault(c => c.name == "vfx_" + spec.stateName);
            if (baseClip != null && clip != null)
            {
                overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(baseClip, clip));
            }
        }

        string ovPath = $"Assets/Animations/AnimatorControllers/Boss_LumenDouble_SlashVFX_{skin}.overrideController";
        var ov = new AnimatorOverrideController(slashCtrl);
        ov.ApplyOverrides(overrides);
        AssetDatabase.CreateAsset(ov, ovPath);
        return ov;
    }

    private static SkinVfxBundle BuildSkinVfxPrefabs(string skin, Material screenMat, Material additiveMat, Material unlitMat, Material playerFlashMat, DeathAssetsBundle deathAssets, Dictionary<string, string> skinGuidMap)
    {
        string dir = $"{VfxPrefabRoot}/{skin}";
        Directory.CreateDirectory(dir);
        bool isVoid = skin == "WindElfWendy";

        return new SkinVfxBundle
        {
            fireballProjectile = CreateBoltPrefab($"{dir}/FireballBolt.prefab", skin,
                isVoid ? "Assets/Animations/Spells/eclipseLanceFlyLoop.anim" : "Assets/Animations/Spells/lumenBoltFly.anim",
                isVoid ? "Spells Anim/012-ball-lv2.png" : "Spells Anim/002-ball.png",
                isVoid ? unlitMat : screenMat, skinGuidMap),
            fireballMuzzle = CreateClonedVfxPrefab($"{dir}/FireballMuzzle.prefab", skin,
                isVoid ? "Assets/Animations/Spells/eclipseLanceMuzzle.anim" : "Assets/Animations/Spells/lumenBoltBlast.anim",
                isVoid ? "Spells Anim/013-blast-lv2.png" : "Spells Anim/001-blast.png", 0.25f,
                isVoid ? unlitMat : screenMat,
                isVoid ? new Vector3(1.5f, 1.5f, 1f) : Vector3.one,
                skinGuidMap),
            dashEffect = CreateClonedVfxPrefab($"{dir}/DashEffect.prefab", skin, "Assets/Animations/VFX/galeStepEffect.anim",
                "Knight/082-dash-effect.png", 0.25f, unlitMat, new Vector3(-1.6f, 1.6f, 1f), skinGuidMap),
            shadowDashEffect = CreateClonedVfxPrefab($"{dir}/ShadowDashEffect.prefab", skin, "Assets/Animations/VFX/umbralVeilBurst.anim",
                "Knight/122-shadow-dash-burst.png", 0.30f, unlitMat, new Vector3(1.92f, 1.92f, 1f), skinGuidMap),
            diveShockwave = CreateDiveShockwavePrefab($"{dir}/DiveShockwave.prefab", skin, isVoid, screenMat, unlitMat, skinGuidMap),
            diveMegaWave = CreateDiveMegaWavePrefab($"{dir}/DiveMegaWave.prefab", skin, unlitMat, skinGuidMap),
            wailBurst = CreateClonedVfxPrefab($"{dir}/WailBurst.prefab", skin,
                isVoid ? "Assets/Animations/Spells/voidTempestBurst.anim" : "Assets/Animations/Spells/astralWailBurst.anim",
                isVoid ? "Spells Anim/020-scream2.png" : "Spells Anim/018-scream1.png", 0.42f,
                isVoid ? unlitMat : additiveMat,
                isVoid ? new Vector3(2.48f, 2.34f, 1f) : new Vector3(1.86f, 2.29f, 1f),
                skinGuidMap),
            focusBurst = CreateClonedVfxPrefab($"{dir}/FocusBurst.prefab", skin, "Assets/Animations/VFX/lumenMendBurstEffect.anim",
                "Light Effects/005-burst-effect.png", 0.32f, screenMat, new Vector3(2.5f, 2.5f, 2.5f), skinGuidMap),
            superDashBurst = CreateClonedVfxPrefab($"{dir}/SuperDashBurst.prefab", skin, "Assets/Animations/VFX/astralSurgeBurst.anim",
                "Knight/090-sd-fx-burst.png", 0.32f, unlitMat, new Vector3(3f, 3f, 3f), skinGuidMap),
            superDashTrailEnd = CreateClonedVfxPrefab($"{dir}/SuperDashTrailEnd.prefab", skin, "Assets/Animations/VFX/astralSurgeTrailEnd.anim",
                "Knight/119-sd-trail.png", 0.30f, unlitMat, new Vector3(-1f, 1f, 1f), skinGuidMap),
            deathHead = CreateDeathHeadPrefab(
                $"{dir}/DeathHead.prefab",
                $"{GraphicsRoot}/{skin}/Knight/019-death-head-normal.png",
                $"{GraphicsRoot}/{skin}/Knight/020-death-head-cracked.png",
                playerFlashMat,
                deathAssets),
            deathMaskSprite = LoadFirstSprite($"{GraphicsRoot}/{skin}/Knight/019-death-head-normal.png"),
        };
    }

    private static void ConfigureHeroDeathTextureImporters()
    {
        foreach (string chipPath in new[] { "Assets/Graphics/VFX/HeroDeath/skull_chip1.png", "Assets/Graphics/VFX/HeroDeath/skull_chip2.png" })
        {
            if (AssetImporter.GetAtPath(chipPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 64f;
                ti.alphaIsTransparency = true;
                ti.filterMode = FilterMode.Point;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
        }

        foreach (string texPath in new[] { "Assets/Graphics/VFX/HeroDeath/Particles_ash.png", "Assets/Graphics/VFX/HeroDeath/particle_01.png" })
        {
            if (AssetImporter.GetAtPath(texPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
        }

        const string shockwavePath = "Assets/Graphics/VFX/HeroDeath/HeroDeath_ShockwaveRing.png";
        if (AssetImporter.GetAtPath(shockwavePath) is TextureImporter swTi)
        {
            swTi.textureType = TextureImporterType.Sprite;
            swTi.spriteImportMode = SpriteImportMode.Multiple;
            swTi.spritePixelsPerUnit = 46.022472f;
            swTi.alphaIsTransparency = true;
            swTi.filterMode = FilterMode.Bilinear;
            swTi.mipmapEnabled = false;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(swTi);
            dataProvider.InitSpriteEditorDataProvider();
            SpriteRect[] existing = dataProvider.GetSpriteRects();
            bool needsSlice = existing == null || existing.Length != 4;
            if (!needsSlice)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (existing[i].rect != new Rect(i * 256f, 0f, 256f, 256f))
                    {
                        needsSlice = true;
                        break;
                    }
                }
            }
            if (needsSlice)
            {
                SpriteRect[] rects = new SpriteRect[4];
                for (int i = 0; i < 4; i++)
                {
                    rects[i] = new SpriteRect
                    {
                        name = $"HeroDeath_ShockwaveRing_{i}",
                        rect = new Rect(i * 256f, 0f, 256f, 256f),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                        spriteID = (existing != null && i < existing.Length) ? existing[i].spriteID : GUID.Generate()
                    };
                }
                dataProvider.SetSpriteRects(rects);
                dataProvider.Apply();
            }
            swTi.SaveAndReimport();
        }

        ConfigureSingleHeroDeathSprite(
            "Assets/Graphics/VFX/HeroDeath/HeroDeath_PermaSpark.png",
            46.022472f,
            new Vector2(0.48378167f, 0.42109227f),
            SpriteAlignment.Custom);
        ConfigureSingleHeroDeathSprite(
            "Assets/Graphics/VFX/HeroDeath/HeroDeath_PermaRing.png",
            64f,
            new Vector2(0.5f, 0.5f),
            SpriteAlignment.Center);
    }

    private static void ConfigureSingleHeroDeathSprite(string path, float ppu, Vector2 pivot, SpriteAlignment alignment)
    {
        if (AssetImporter.GetAtPath(path) is not TextureImporter ti) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = ppu;
        ti.alphaIsTransparency = true;
        ti.filterMode = FilterMode.Bilinear;
        ti.mipmapEnabled = false;
        TextureImporterSettings tis = new TextureImporterSettings();
        ti.ReadTextureSettings(tis);
        tis.spriteAlignment = (int)alignment;
        tis.spritePivot = pivot;
        ti.SetTextureSettings(tis);
        ti.SaveAndReimport();
    }

    private static Material CreateOrUpdateParticleMaterial(string matPath, string texPath)
    {
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            Material template = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/VFX/ItemGetBurst_Particle_Mat.mat");
            mat = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        // Dark ash/shade textures MUST use Alpha Blend (SrcAlpha / OneMinusSrcAlpha); Additive turns black pixels invisible!
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject CreateDeathChipPrefab(string prefabPath, string spritePath, Material unlitMat, PhysicsMaterial2D geoSmallMat)
    {
        GameObject go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = unlitMat;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 0;
        sr.sprite = LoadFirstSprite(spritePath);

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 1.0f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.14f;
        col.isTrigger = false;
        col.sharedMaterial = geoSmallMat;

        go.AddComponent<PooledObject>();
        go.AddComponent<HeroDeathChipVFX>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return saved;
    }

    private static AnimatorController BuildHeroDeathShockwaveController()
    {
        const string clipPath = "Assets/Animations/VFX/HeroDeath_Shockwave.anim";
        const string ctrlPath = "Assets/Animations/AnimatorControllers/HeroDeath_Shockwave.controller";
        Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath("Assets/Graphics/VFX/HeroDeath/HeroDeath_ShockwaveRing.png")
            .OfType<Sprite>()
            .OrderBy(s => s.name)
            .ToArray();
        if (frames.Length < 4) throw new InvalidOperationException($"Expected 4 HeroDeath_ShockwaveRing sprites, found {frames.Length}");

        AnimationClip clip = new AnimationClip { frameRate = 12f };
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        var spriteBinding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, new[]
        {
            new ObjectReferenceKeyframe { time = 0f, value = frames[0] },
            new ObjectReferenceKeyframe { time = 1f / 12f, value = frames[1] },
            new ObjectReferenceKeyframe { time = 2f / 12f, value = frames[2] },
            new ObjectReferenceKeyframe { time = 3f / 12f, value = frames[3] },
        });

        AnimationCurve scaleCurve = new AnimationCurve(
            new Keyframe(0f, 2.618075f, 0f, 0f),
            new Keyframe(1f / 12f, 3.800457f, 12.15155f, 12.15155f),
            new Keyframe(2f / 12f, 4.643334f, 20.22905f, 20.22905f),
            new Keyframe(3f / 12f, 10.10971f, 0f, 0f));
        clip.SetCurve("", typeof(Transform), "m_LocalScale.x", scaleCurve);
        clip.SetCurve("", typeof(Transform), "m_LocalScale.y", scaleCurve);
        clip.SetCurve("", typeof(Transform), "m_LocalScale.z", scaleCurve);

        AnimationCurve alphaCurve = new AnimationCurve(
            new Keyframe(0f, 1f, 0f, 0f),
            new Keyframe(4f / 12f, 0f, 0f, 0f));
        clip.SetCurve("", typeof(SpriteRenderer), "m_Color.a", alphaCurve);

        SaveOrOverwriteClip(clip, clipPath);
        clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        return CreateSingleClipController(ctrlPath, "Shockwave", clip);
    }

    private static AnimatorController BuildHeroDeathHitCrackController()
    {
        const string clipPath = "Assets/Animations/VFX/HeroDeath_HitCrack.anim";
        const string ctrlPath = "Assets/Animations/AnimatorControllers/HeroDeath_HitCrack.controller";
        Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath("Assets/Graphics/VFX/022-hit-crack-simple.png")
            .OfType<Sprite>()
            .OrderBy(s => s.name)
            .ToArray();
        if (frames.Length < 3) throw new InvalidOperationException($"Expected 3 022-hit-crack-simple sprites, found {frames.Length}");

        AnimationClip clip = new AnimationClip { frameRate = 20f };
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        var spriteBinding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, new[]
        {
            new ObjectReferenceKeyframe { time = 0f, value = frames[0] },
            new ObjectReferenceKeyframe { time = 0.05f, value = frames[1] },
            new ObjectReferenceKeyframe { time = 0.10f, value = frames[2] },
        });

        AnimationCurve scaleCurve = new AnimationCurve(
            new Keyframe(0f, 2.107478f, 0f, 0f),
            new Keyframe(0.05f, 2.465749f, 6.295036f, 6.295035f),
            new Keyframe(0.10f, 2.736981f, 0f, 0f));
        clip.SetCurve("", typeof(Transform), "m_LocalScale.x", scaleCurve);
        clip.SetCurve("", typeof(Transform), "m_LocalScale.y", scaleCurve);
        clip.SetCurve("", typeof(Transform), "m_LocalScale.z", scaleCurve);

        AnimationCurve alphaCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.10f, 1f),
            new Keyframe(0.15f, 0f));
        clip.SetCurve("", typeof(SpriteRenderer), "m_Color.a", alphaCurve);

        SaveOrOverwriteClip(clip, clipPath);
        clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        return CreateSingleClipController(ctrlPath, "HitCrack", clip);
    }

    private static AnimatorController BuildHeroDeathPermaLoopController()
    {
        const string clipPath = "Assets/Animations/VFX/HeroDeath_PermaLoop.anim";
        const string ctrlPath = "Assets/Animations/AnimatorControllers/HeroDeath_PermaLoop.controller";
        const float stopTime = 0.21666667f;

        AnimationClip clip = new AnimationClip { frameRate = 60f };
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        settings.startTime = 0f;
        settings.stopTime = stopTime;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        // 1. double health hit (low_health_hit0003, black, inverted expanding scale 0..0.20s)
        AnimationCurve hitScale = new AnimationCurve(
            new Keyframe(0f, -0.086455986f, 0f, -22.781143f),
            new Keyframe(0.20f, -4.6426845f, -22.781143f, 0f));
        clip.SetCurve("double health hit", typeof(Transform), "m_LocalScale.x", hitScale);
        clip.SetCurve("double health hit", typeof(Transform), "m_LocalScale.y", hitScale);
        clip.SetCurve("double health hit", typeof(Transform), "m_LocalScale.z", hitScale);

        AnimationCurve hitAlpha = new AnimationCurve(
            new Keyframe(0f, 1f, 0f, 0f),
            new Keyframe(0.11666667f, 1f, -6f, -6f),
            new Keyframe(0.20f, 0f, -12f, 0f));
        clip.SetCurve("double health hit", typeof(SpriteRenderer), "m_Color.a", hitAlpha);

        // 2. double health hit spark (low_health_hit0001, black, fast spin + scale 0..0.0833s)
        AnimationCurve sparkZeroRot = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.083333336f, 0f));
        AnimationCurve sparkZRot = new AnimationCurve(
            new Keyframe(0f, -0.42249998f, 0f, -3265.5156f),
            new Keyframe(0.083333336f, -272.5488f, -3265.5142f, 0f));
        clip.SetCurve("double health hit spark", typeof(Transform), "localEulerAnglesRaw.x", sparkZeroRot);
        clip.SetCurve("double health hit spark", typeof(Transform), "localEulerAnglesRaw.y", sparkZeroRot);
        clip.SetCurve("double health hit spark", typeof(Transform), "localEulerAnglesRaw.z", sparkZRot);

        AnimationCurve sparkPosX = new AnimationCurve(
            new Keyframe(0f, -0.020000106f),
            new Keyframe(0.083333336f, -0.020000823f));
        AnimationCurve sparkPosY = new AnimationCurve(new Keyframe(0f, -0.19999999f), new Keyframe(0.083333336f, -0.19999999f));
        AnimationCurve sparkPosZ = new AnimationCurve(new Keyframe(0f, -0.0068f), new Keyframe(0.083333336f, -0.0068f));
        clip.SetCurve("double health hit spark", typeof(Transform), "m_LocalPosition.x", sparkPosX);
        clip.SetCurve("double health hit spark", typeof(Transform), "m_LocalPosition.y", sparkPosY);
        clip.SetCurve("double health hit spark", typeof(Transform), "m_LocalPosition.z", sparkPosZ);

        AnimationCurve sparkScale = new AnimationCurve(
            new Keyframe(0f, 0.78876895f, 0f, 64.9566f),
            new Keyframe(0.083333336f, 6.2018185f, 64.9566f, 0f));
        clip.SetCurve("double health hit spark", typeof(Transform), "m_LocalScale.x", sparkScale);
        clip.SetCurve("double health hit spark", typeof(Transform), "m_LocalScale.y", sparkScale);
        clip.SetCurve("double health hit spark", typeof(Transform), "m_LocalScale.z", sparkScale);

        AnimationCurve sparkAlpha = new AnimationCurve(
            new Keyframe(0f, 1f, 0f, -12f),
            new Keyframe(0.083333336f, 0f, -12f, 0f));
        clip.SetCurve("double health hit spark", typeof(SpriteRenderer), "m_Color.a", sparkAlpha);

        // 3. double health hit ring (low_health_hit0006, black, wide ring 0..0.2167s)
        AnimationCurve ringPosX = new AnimationCurve(new Keyframe(0f, 0.028f), new Keyframe(stopTime, 0.028f));
        AnimationCurve ringPosY = new AnimationCurve(new Keyframe(0f, -0.30f), new Keyframe(stopTime, -0.30f));
        AnimationCurve ringPosZ = new AnimationCurve(new Keyframe(0f, -0.0083f), new Keyframe(stopTime, -0.0083f));
        clip.SetCurve("double health hit ring", typeof(Transform), "m_LocalPosition.x", ringPosX);
        clip.SetCurve("double health hit ring", typeof(Transform), "m_LocalPosition.y", ringPosY);
        clip.SetCurve("double health hit ring", typeof(Transform), "m_LocalPosition.z", ringPosZ);

        AnimationCurve ringScale = new AnimationCurve(
            new Keyframe(0f, 0.39071506f, 0f, 34.903614f),
            new Keyframe(stopTime, 7.953165f, 34.903606f, 0f));
        clip.SetCurve("double health hit ring", typeof(Transform), "m_LocalScale.x", ringScale);
        clip.SetCurve("double health hit ring", typeof(Transform), "m_LocalScale.y", ringScale);
        clip.SetCurve("double health hit ring", typeof(Transform), "m_LocalScale.z", ringScale);

        AnimationCurve ringAlpha = new AnimationCurve(
            new Keyframe(0f, 1f, 0f, -4.6153846f),
            new Keyframe(stopTime, 0f, -4.6153846f, 0f));
        clip.SetCurve("double health hit ring", typeof(SpriteRenderer), "m_Color.a", ringAlpha);

        SaveOrOverwriteClip(clip, clipPath);
        clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        return CreateSingleClipController(ctrlPath, "PermaLoop", clip);
    }

    private static void SaveOrOverwriteClip(AnimationClip clip, string clipPath)
    {
        AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (existing != null)
        {
            EditorUtility.CopySerialized(clip, existing);
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(clip);
        }
        else
        {
            AssetDatabase.CreateAsset(clip, clipPath);
        }
    }

    private static AnimatorController CreateSingleClipController(string ctrlPath, string stateName, AnimationClip clip)
    {
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        AnimatorState st = ctrl.layers[0].stateMachine.AddState(stateName);
        st.motion = clip;
        ctrl.layers[0].stateMachine.defaultState = st;
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static GameObject CreateHeroDeathParticlesPrefab(Material shadeMat, Material spellUnlitMat)
    {
        const string prefabPath = "Assets/Prefabs/VFX/HeroDeathParticles_VFX.prefab";
        GameObject root = new GameObject("HeroDeathParticles_VFX");
        root.AddComponent<PooledObject>();
        HeroDeathParticlesVFX ctrl = root.AddComponent<HeroDeathParticlesVFX>();

        // 1. Particle Wave (Knight_0.prefab -> Hero Death: duration 0.13s, rate 3000, lifetime 0.7..1.25, speed 7..40, forceY 2..10 World, 2 late-shrinking size curves)
        ParticleSystem wavePs = CreateParticleChild(root.transform, "Particle Wave", new Vector3(0f, -0.43f, 0.01f), Quaternion.identity, new Vector3(1f, 1f, 1f), shadeMat, ps =>
        {
            var main = ps.main;
            main.duration = 0.13f;
            main.loop = false;
            main.playOnAwake = false;
            main.startDelay = 0.02f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.25f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(7f, 40f);
            main.startSize = 1.0f;
            main.startColor = Color.white;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.maxParticles = 9999;
            var em = ps.emission;
            em.rateOverTime = 3000f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 1.2f;
            sh.arc = 360f;
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.separateAxes = false;
            limit.limit = 0f;
            limit.dampen = 0.1f;
            limit.space = ParticleSystemSimulationSpace.Local;
            limit.drag = 0f;
            limit.multiplyDragByParticleSize = true;
            limit.multiplyDragByParticleVelocity = true;
            var fol = ps.forceOverLifetime;
            fol.enabled = true;
            fol.space = ParticleSystemSimulationSpace.World;
            fol.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            fol.y = new ParticleSystem.MinMaxCurve(2f, 10f);
            fol.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            AnimationCurve waveMinCurve = new AnimationCurve(
                new Keyframe(0f, 0.5675675f, 0f, 0f),
                new Keyframe(0.83148503f, 0.435755f, -0.7945299f, -0.7945299f),
                new Keyframe(1f, 0.06756492f, -1.6191037f, -1.6191037f));
            AnimationCurve waveMaxCurve = new AnimationCurve(
                new Keyframe(0f, 1f, 0f, 0f),
                new Keyframe(0.79142064f, 0.9081481f, -0.16047709f, -0.16047709f),
                new Keyframe(0.9970501f, 0.33783346f, -2.4897504f, -2.4897504f));
            sol.size = new ParticleSystem.MinMaxCurve(1f, waveMinCurve, waveMaxCurve);
        });

        // 2. Shade Particles (Knight_0.prefab -> Hero Death: duration 1.50s, rate 40, radius 0.46243668, forceY 0..0.5 World)
        ParticleSystem shadePs = CreateParticleChild(root.transform, "Shade Particles", new Vector3(-0.16f, -0.84f, 0.005f), Quaternion.identity, new Vector3(1f, 1f, 1f), shadeMat, ps =>
        {
            var main = ps.main;
            main.duration = 1.50f;
            main.loop = false;
            main.playOnAwake = false;
            main.startDelay = 0.50f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 2.0f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 1.0f);
            main.startColor = Color.white;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var em = ps.emission;
            em.rateOverTime = 40f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.46243668f;
            sh.arc = 360f;
            var fol = ps.forceOverLifetime;
            fol.enabled = true;
            fol.space = ParticleSystemSimulationSpace.World;
            fol.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            fol.y = new ParticleSystem.MinMaxCurve(0f, 0.5f);
            fol.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.35135144f),
                new Keyframe(0.7415425f, 0.6829743f),
                new Keyframe(1f, 0f)));
        });

        // 3. Death Crack (death_crack_new.anim) & Hit Crack (hit_crack_simple.anim) from Knight_0.prefab -> Hero Death
        AnimatorController shockwaveCtrl = BuildHeroDeathShockwaveController();
        AnimatorController hitCrackCtrl = BuildHeroDeathHitCrackController();
        Material spritesDefaultMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        Sprite shockwaveFrame0 = AssetDatabase.LoadAllAssetsAtPath("Assets/Graphics/VFX/HeroDeath/HeroDeath_ShockwaveRing.png")
            .OfType<Sprite>().OrderBy(s => s.name).FirstOrDefault();
        Sprite hitCrackFrame0 = AssetDatabase.LoadAllAssetsAtPath("Assets/Graphics/VFX/022-hit-crack-simple.png")
            .OfType<Sprite>().OrderBy(s => s.name).FirstOrDefault();

        GameObject deathCrackGo = new GameObject("Death Crack");
        deathCrackGo.transform.SetParent(root.transform, false);
        deathCrackGo.transform.localPosition = new Vector3(0f, -0.50f, -0.02f);
        SpriteRenderer deathCrackSr = deathCrackGo.AddComponent<SpriteRenderer>();
        deathCrackSr.sharedMaterial = spritesDefaultMat != null ? spritesDefaultMat : spellUnlitMat;
        deathCrackSr.sprite = shockwaveFrame0;
        deathCrackSr.sortingLayerName = "Gameplay";
        deathCrackSr.sortingOrder = 0;
        deathCrackSr.enabled = true;
        Animator deathCrackAnim = deathCrackGo.AddComponent<Animator>();
        deathCrackAnim.runtimeAnimatorController = shockwaveCtrl;
        deathCrackGo.SetActive(false);

        GameObject hitCrackGo = new GameObject("Hit Crack");
        hitCrackGo.transform.SetParent(root.transform, false);
        hitCrackGo.transform.localPosition = new Vector3(-0.21f, -0.50f, -0.025f);
        hitCrackGo.transform.localScale = new Vector3(2.10748f, 2.10748f, 2.10748f);
        SpriteRenderer hitCrackSr = hitCrackGo.AddComponent<SpriteRenderer>();
        hitCrackSr.sharedMaterial = spritesDefaultMat != null ? spritesDefaultMat : spellUnlitMat;
        hitCrackSr.sprite = hitCrackFrame0;
        hitCrackSr.sortingLayerName = "Gameplay";
        hitCrackSr.sortingOrder = 0;
        hitCrackSr.enabled = true;
        Animator hitCrackAnim = hitCrackGo.AddComponent<Animator>();
        hitCrackAnim.runtimeAnimatorController = hitCrackCtrl;
        hitCrackGo.SetActive(false);

        // 4. Steel Soul perma_death_looping_effects (Knight_0.prefab -> Hero Death -> perma_death_looping_effects)
        AnimatorController permaLoopCtrl = BuildHeroDeathPermaLoopController();
        Sprite permaSparkSprite = LoadFirstSprite("Assets/Graphics/VFX/HeroDeath/HeroDeath_PermaSpark.png");
        Sprite permaRingSprite = LoadFirstSprite("Assets/Graphics/VFX/HeroDeath/HeroDeath_PermaRing.png");
        Material defaultSpriteMat = spritesDefaultMat != null ? spritesDefaultMat : spellUnlitMat;

        const float permaScale = 2.6617863f;
        GameObject permaGo = new GameObject("perma_death_looping_effects");
        permaGo.transform.SetParent(root.transform, false);
        permaGo.transform.localPosition = Vector3.zero;
        permaGo.transform.localScale = new Vector3(permaScale, permaScale, permaScale);
        Animator permaAnim = permaGo.AddComponent<Animator>();
        permaAnim.runtimeAnimatorController = permaLoopCtrl;
        permaGo.SetActive(false);

        CreatePermaLoopSpriteChild(permaGo.transform, "double health hit", new Vector3(-0.02f, -0.20f, -0.0056f), Vector3.one, shockwaveFrame0, defaultSpriteMat);
        CreatePermaLoopSpriteChild(permaGo.transform, "double health hit spark", new Vector3(-0.020000106f, -0.19999999f, -0.0068f), Vector3.one, permaSparkSprite, defaultSpriteMat);
        CreatePermaLoopSpriteChild(permaGo.transform, "double health hit ring", new Vector3(0.028f, -0.30f, -0.0083f), new Vector3(0.39071506f, 0.39071506f, 0.39071506f), permaRingSprite, defaultSpriteMat);

        // Sibling black particle burst (rate 200, looping) so live emitted particles finish fading after permaGo deactivates at shatter.
        ParticleSystem permaBurstPs = CreateParticleChild(
            root.transform,
            "black particle burst",
            new Vector3(-0.03f * permaScale, -0.07f * permaScale, -0.028f),
            Quaternion.identity,
            new Vector3(0.66399723f * permaScale, 0.646226f * permaScale, 0.646226f * permaScale),
            shadeMat,
            ps =>
            {
                var main = ps.main;
                main.duration = 0.10f;
                main.loop = true;
                main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.9f, 60f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
                main.startColor = Color.white;
                main.gravityModifier = 0f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Shape;
                main.maxParticles = 213;

                var em = ps.emission;
                em.rateOverTime = 200f;

                var sh = ps.shape;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = 0.74f;
                sh.arc = 360f;

                var limit = ps.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.separateAxes = false;
                limit.limit = 1f;
                limit.dampen = 0.18f;
                limit.space = ParticleSystemSimulationSpace.Local;

                var fol = ps.forceOverLifetime;
                fol.enabled = true;
                fol.space = ParticleSystemSimulationSpace.World;
                fol.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                fol.y = new ParticleSystem.MinMaxCurve(-8f, -4f);
                fol.z = new ParticleSystem.MinMaxCurve(0f, 0f);

                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 1f, 0f, 0f),
                    new Keyframe(0.81313586f, 1f, -0.077016346f, -0.077016346f),
                    new Keyframe(1f, 0.6765969f, -1.5666713f, -1.5666713f)));

                var col = ps.colorOverLifetime;
                col.enabled = true;
                Gradient grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[]
                    {
                        new GradientAlphaKey(0f, 0f),
                        new GradientAlphaKey(1f, 5397f / 65535f),
                        new GradientAlphaKey(1f, 47609f / 65535f),
                        new GradientAlphaKey(0f, 1f),
                    });
                col.color = grad;
            });

        SerializedObject so = new SerializedObject(ctrl);
        so.FindProperty("particleWave").objectReferenceValue = wavePs;
        so.FindProperty("shadeParticles").objectReferenceValue = shadePs;
        so.FindProperty("deathShockwaveAnimator").objectReferenceValue = deathCrackAnim;
        so.FindProperty("deathShockwaveRenderer").objectReferenceValue = deathCrackSr;
        so.FindProperty("hitCrackAnimator").objectReferenceValue = hitCrackAnim;
        so.FindProperty("hitCrackRenderer").objectReferenceValue = hitCrackSr;
        so.FindProperty("permaDeathLoopingEffects").objectReferenceValue = permaGo;
        so.FindProperty("permaBlackBurst").objectReferenceValue = permaBurstPs;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    public static void RebuildHeroDeathParticlesOnly()
    {
        ConfigureHeroDeathTextureImporters();
        Material shadeMat = CreateOrUpdateParticleMaterial("Assets/Materials/VFX/HeroDeath_ShadeParticle_Mat.mat", "Assets/Graphics/VFX/HeroDeath/particle_01.png");
        Material spellUnlitMat = AssetDatabase.LoadAssetAtPath<Material>(SpellUnlitAlphaMatPath);
        CreateHeroDeathParticlesPrefab(shadeMat, spellUnlitMat);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[LumenDoubleAssetBuilder] RebuildHeroDeathParticlesOnly completed.");
    }

    private static void CreatePermaLoopSpriteChild(Transform parent, string name, Vector3 localPos, Vector3 localScale, Sprite sprite, Material mat)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = localPos;
        child.transform.localScale = localScale;
        SpriteRenderer sr = child.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = mat;
        sr.sprite = sprite;
        sr.color = Color.black;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 0;
    }

    private static ParticleSystem CreateParticleChild(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Material mat, Action<ParticleSystem> configure)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = pos;
        child.transform.localRotation = rot;
        child.transform.localScale = scale;

        ParticleSystem ps = child.AddComponent<ParticleSystem>();
        configure(ps);

        ParticleSystemRenderer psr = child.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = mat;
        psr.sortingLayerName = "Gameplay";
        psr.sortingOrder = 0;
        return ps;
    }

    private static DeathAssetsBundle BuildDeathHeadAssets(Material playerFlashMat, Material spellUnlitMat)
    {
        ConfigureHeroDeathTextureImporters();

        Directory.CreateDirectory("Assets/Materials/Physics");
        const string bounceMatPath = "Assets/Materials/Physics/HeroDeathHead_Bounce.physicsMaterial2D";
        PhysicsMaterial2D bounceMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(bounceMatPath);
        if (bounceMat == null)
        {
            bounceMat = new PhysicsMaterial2D("HeroDeathHead_Bounce");
            AssetDatabase.CreateAsset(bounceMat, bounceMatPath);
        }
        // export_alt Geo Small.physicsMaterial2D: bounciness = 0, friction = 0.2
        bounceMat.bounciness = 0f;
        bounceMat.friction = 0.2f;
        bounceMat.bounceCombine = PhysicsMaterialCombine2D.Average;
        EditorUtility.SetDirty(bounceMat);

        Material ashMat = CreateOrUpdateParticleMaterial("Assets/Materials/VFX/HeroDeath_AshParticle_Mat.mat", "Assets/Graphics/VFX/HeroDeath/Particles_ash.png");
        Material shadeMat = CreateOrUpdateParticleMaterial("Assets/Materials/VFX/HeroDeath_ShadeParticle_Mat.mat", "Assets/Graphics/VFX/HeroDeath/particle_01.png");

        GameObject chip1Prefab = CreateDeathChipPrefab("Assets/Prefabs/VFX/HeroDeathChip1_VFX.prefab", "Assets/Graphics/VFX/HeroDeath/skull_chip1.png", spellUnlitMat, bounceMat);
        GameObject chip2Prefab = CreateDeathChipPrefab("Assets/Prefabs/VFX/HeroDeathChip2_VFX.prefab", "Assets/Graphics/VFX/HeroDeath/skull_chip2.png", spellUnlitMat, bounceMat);
        GameObject particlesPrefab = CreateHeroDeathParticlesPrefab(shadeMat, spellUnlitMat);

        var bundle = new DeathAssetsBundle
        {
            geoSmallMat = bounceMat,
            shadeMat = shadeMat,
            chip1Prefab = chip1Prefab,
            chip2Prefab = chip2Prefab,
            particlesPrefab = particlesPrefab,
        };

        bundle.playerDeathHeadPrefab = CreateDeathHeadPrefab(
            "Assets/Prefabs/VFX/HeroDeathHead_Player.prefab",
            "Assets/Graphics/Player/Knight/019-death-head-normal.png",
            "Assets/Graphics/Player/Knight/020-death-head-cracked.png",
            playerFlashMat,
            bundle);

        const string deathCrackPath = "Assets/Prefabs/VFX/PlayerDeathCrack_VFX.prefab";
        GameObject crackRoot = PrefabUtility.LoadPrefabContents(deathCrackPath);
        if (crackRoot != null)
        {
            crackRoot.transform.localScale = new Vector3(2.5f, 2.5f, 1f);
            SpriteRenderer sr = crackRoot.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sharedMaterial = spellUnlitMat;
                sr.sortingLayerName = "Gameplay";
                sr.sortingOrder = 0;
                AnimationClip dcClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/VFX/deathCrack.anim");
                Sprite first = ExtractFirstSpriteFromClip(dcClip, null);
                if (first != null) sr.sprite = first;
            }
            AutoDestroyVFX adv = crackRoot.GetComponent<AutoDestroyVFX>();
            if (adv != null)
            {
                SerializedObject so = new SerializedObject(adv);
                so.FindProperty("autoDespawnAfterSeconds").floatValue = 0.45f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(crackRoot, deathCrackPath);
            PrefabUtility.UnloadPrefabContents(crackRoot);
        }

        const string ghostDarkPath = "Assets/Prefabs/VFX/HurtGhostDark_VFX.prefab";
        GameObject ghostRoot = PrefabUtility.LoadPrefabContents(ghostDarkPath);
        if (ghostRoot != null)
        {
            foreach (SpriteRenderer sr in ghostRoot.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sortingLayerName = "Gameplay";
                sr.sortingOrder = 0;
            }
            PrefabUtility.SaveAsPrefabAsset(ghostRoot, ghostDarkPath);
            PrefabUtility.UnloadPrefabContents(ghostRoot);
        }

        return bundle;
    }

    private static GameObject CreateDeathHeadPrefab(string prefabPath, string normalSpritePath, string crackedSpritePath, Material mat, DeathAssetsBundle deathAssets)
    {
        GameObject go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
        go.transform.localScale = new Vector3(1.25f, 1.25f, 1.25f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = mat;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 0;
        Sprite normalSp = LoadFirstSprite(normalSpritePath);
        Sprite crackedSp = LoadFirstSprite(crackedSpritePath);
        sr.sprite = normalSp;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 1.5f;
        rb.linearDamping = 0.12f;
        rb.angularDamping = 0.5f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        PolygonCollider2D col = go.AddComponent<PolygonCollider2D>();
        col.SetPath(0, new[]
        {
            new Vector2(-0.28f, -0.30f),
            new Vector2(0.28f, -0.30f),
            new Vector2(0.36f, 0.02f),
            new Vector2(0.24f, 0.34f),
            new Vector2(-0.24f, 0.34f),
            new Vector2(-0.36f, 0.02f),
        });
        col.isTrigger = false;
        col.sharedMaterial = deathAssets.geoSmallMat;

        go.AddComponent<PooledObject>();
        HeroDeathHeadVFX headVfx = go.AddComponent<HeroDeathHeadVFX>();
        SerializedObject so = new SerializedObject(headVfx);
        so.FindProperty("normalSprite").objectReferenceValue = normalSp;
        so.FindProperty("crackedSprite").objectReferenceValue = crackedSp;
        so.FindProperty("chip1Prefab").objectReferenceValue = deathAssets.chip1Prefab;
        so.FindProperty("chip2Prefab").objectReferenceValue = deathAssets.chip2Prefab;
        so.FindProperty("gravityScale").floatValue = 1.5f;
        so.FindProperty("launchSpeed").floatValue = 15f;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return saved;
    }

    private static void UpdatePlayerSpellPolygonHitboxes()
    {
        SetPrefabPolygonCollider("Assets/Prefabs/Starfall_Shockwave.prefab", DiveT1Points);
        SetPrefabPolygonCollider("Assets/Prefabs/Cataclysm_Shockwave.prefab", DiveT2Wave1Points);
        SetPrefabPolygonCollider("Assets/Prefabs/Cataclysm_MegaWave.prefab", DiveT2MegaPoints);
        SetPrefabPolygonCollider("Assets/Prefabs/AstralWail_Burst.prefab", ConvertWorldPointsToLocal(ScreamT1Points, 1.86f, 2.29f, 3.25f));
        SetPrefabPolygonCollider("Assets/Prefabs/VoidTempest_Burst.prefab", ConvertWorldPointsToLocal(ScreamT2Points, 2.48f, 2.34f, 4.74f));
    }

    private static Vector2[] ConvertWorldPointsToLocal(Vector2[] worldPoints, float scaleX, float scaleY, float offsetY)
    {
        Vector2[] local = new Vector2[worldPoints.Length];
        for (int i = 0; i < worldPoints.Length; i++)
        {
            local[i] = new Vector2(worldPoints[i].x / scaleX, (worldPoints[i].y - offsetY) / scaleY);
        }
        return local;
    }

    private static void SetPrefabPolygonCollider(string prefabPath, Vector2[] points)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root == null) return;
        try
        {
            PolygonCollider2D poly = root.GetComponent<PolygonCollider2D>();
            if (poly == null) poly = root.AddComponent<PolygonCollider2D>();
            poly.isTrigger = true;
            poly.offset = Vector2.zero;
            poly.pathCount = 1;
            poly.SetPath(0, points);

            foreach (BoxCollider2D oldBox in root.GetComponents<BoxCollider2D>())
            {
                UnityEngine.Object.DestroyImmediate(oldBox);
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Sprite ExtractFirstSpriteFromClip(AnimationClip clip, string fallbackSheetPath)
    {
        if (clip != null)
        {
            foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                if (binding.propertyName == "m_Sprite")
                {
                    ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                    if (keys != null && keys.Length > 0 && keys[0].value is Sprite s) return s;
                }
            }
        }
        return !string.IsNullOrEmpty(fallbackSheetPath) ? LoadFirstSprite(fallbackSheetPath) : null;
    }

    private static GameObject CreateDiveShockwavePrefab(string prefabPath, string skin, bool isVoid, Material screenMat, Material unlitMat, Dictionary<string, string> skinGuidMap)
    {
        GameObject root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
        root.AddComponent<PooledObject>();
        AutoDestroyVFX adv = root.AddComponent<AutoDestroyVFX>();
        SerializedObject so = new SerializedObject(adv);
        so.FindProperty("autoDespawnAfterSeconds").floatValue = 0.45f;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (isVoid)
        {
            CreateShockwaveChild(root.transform, "Blast_VFX", new Vector3(0.085f, -0.8f, -0.0014f), new Vector3(2.88f, 3.29f, 1f),
                screenMat, skin, "Assets/Animations/Spells/cataclysmBlast.anim", $"{AnimRoot}/{skin}/vfx_CataclysmBlast.anim",
                $"{GraphicsRoot}/{skin}/Spells Anim/008-quake-blast.png", skinGuidMap);
        }
        else
        {
            CreateShockwaveChild(root.transform, "Blast_VFX", new Vector3(0.03f, -0.58f, -0.0014f), new Vector3(2.07f, 2.05f, 1f),
                unlitMat, skin, "Assets/Animations/Spells/starfallBlast.anim", $"{AnimRoot}/{skin}/vfx_StarfallBlast.anim",
                $"{GraphicsRoot}/{skin}/Spells Anim/008-quake-blast.png", skinGuidMap);
            CreateShockwaveChild(root.transform, "Pillar_VFX", new Vector3(0f, -0.2f, -0.001f), new Vector3(2.6f, 2.6f, 1f),
                screenMat, skin, "Assets/Animations/Spells/starfallPillar.anim", $"{AnimRoot}/{skin}/vfx_StarfallPillar.anim",
                $"{GraphicsRoot}/{skin}/Spells Anim/008-quake-blast.png", skinGuidMap);
        }

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static GameObject CreateDiveMegaWavePrefab(string prefabPath, string skin, Material unlitMat, Dictionary<string, string> skinGuidMap)
    {
        GameObject root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
        root.AddComponent<PooledObject>();
        AutoDestroyVFX adv = root.AddComponent<AutoDestroyVFX>();
        SerializedObject so = new SerializedObject(adv);
        so.FindProperty("autoDespawnAfterSeconds").floatValue = 0.45f;
        so.ApplyModifiedPropertiesWithoutUndo();

        CreateShockwaveChild(root.transform, "Mega_VFX", new Vector3(0f, -0.55f, -0.0014f), new Vector3(1.6f, 2.02f, 1f),
            unlitMat, skin, "Assets/Animations/Spells/cataclysmMega.anim", $"{AnimRoot}/{skin}/vfx_CataclysmMega.anim",
            $"{GraphicsRoot}/{skin}/Spells Anim/015-quake-2-mega.png", skinGuidMap);
        CreateShockwaveChild(root.transform, "Pillar_VFX", new Vector3(-0.14f, -4.27f, -0.0005f), new Vector3(1.29f, 2.47f, 1f),
            unlitMat, skin, "Assets/Animations/Spells/cataclysmPillar.anim", $"{AnimRoot}/{skin}/vfx_CataclysmPillar.anim",
            $"{GraphicsRoot}/{skin}/Spells Anim/015-quake-2-mega.png", skinGuidMap);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static void CreateShockwaveChild(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, string skin, string sourceAnim, string destAnim, string fallbackSheet, Dictionary<string, string> skinGuidMap)
    {
        AnimationClip clip = CloneClipForSkin(sourceAnim, destAnim, skinGuidMap);
        AnimatorController ctrl = CreateSingleClipController(destAnim.Replace(".anim", ".controller"), clip);
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = localPos;
        child.transform.localScale = localScale;
        SpriteRenderer sr = child.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = mat;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 0;
        sr.sprite = ExtractFirstSpriteFromClip(clip, fallbackSheet);
        Animator anim = child.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
    }

    private static GameObject CreateBoltPrefab(string prefabPath, string skin, string sourceAnim, string fallbackSheet, Material mat, Dictionary<string, string> skinGuidMap)
    {
        string clipPath = $"{AnimRoot}/{skin}/bolt_{Path.GetFileNameWithoutExtension(fallbackSheet)}.anim";
        AnimationClip clip = File.Exists(sourceAnim)
            ? CloneClipForSkin(sourceAnim, clipPath, skinGuidMap)
            : null;
        AnimatorController ctrl = CreateSingleClipController(prefabPath.Replace(".prefab", ".controller"), clip);

        GameObject go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
        go.layer = 0;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = mat;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 0;
        sr.sprite = LoadFirstSprite($"{GraphicsRoot}/{skin}/{fallbackSheet}");

        Animator anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.offset = Vector2.zero;
        col.radius = 0.55f;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        go.AddComponent<PooledObject>();
        go.AddComponent<LumenDouble_BoltProjectile>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return saved;
    }

    private static GameObject CreateClonedVfxPrefab(string prefabPath, string skin, string sourceAnim, string fallbackSheet, float lifetime, Material mat, Vector3 localScale, Dictionary<string, string> skinGuidMap)
    {
        string clipPath = $"{AnimRoot}/{skin}/vfx_{Path.GetFileNameWithoutExtension(prefabPath)}.anim";
        AnimationClip clip = CloneClipForSkin(sourceAnim, clipPath, skinGuidMap);
        AnimatorController ctrl = CreateSingleClipController(prefabPath.Replace(".prefab", ".controller"), clip);

        GameObject go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
        go.transform.localScale = localScale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = mat;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 0;
        sr.sprite = ExtractFirstSpriteFromClip(clip, $"{GraphicsRoot}/{skin}/{fallbackSheet}");

        Animator anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;

        go.AddComponent<PooledObject>();
        AutoDestroyVFX adv = go.AddComponent<AutoDestroyVFX>();
        SerializedObject so = new SerializedObject(adv);
        so.FindProperty("autoDespawnAfterSeconds").floatValue = lifetime;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return saved;
    }

    private static AnimatorController CreateSingleClipController(string path, AnimationClip clip)
    {
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorState st = ctrl.layers[0].stateMachine.AddState("Play");
        st.motion = clip;
        ctrl.layers[0].stateMachine.defaultState = st;
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static Sprite LoadFirstSprite(string sheetPath)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
        return assets.OfType<Sprite>().FirstOrDefault();
    }

    private static LumenDoubleProfileSO BuildProfile(
        string assetName,
        string bossId,
        string displayName,
        float maxHp,
        bool isEchoChallenge,
        bool allowWallCling,
        bool allowShadowDash,
        bool allowSuperDash,
        bool allowDashSlash,
        bool allowCyclone,
        bool allowGreat,
        Player_Abilities.SpellTier fireballTier,
        bool allowDive,
        Player_Abilities.SpellTier diveTier,
        bool allowWail,
        Player_Abilities.SpellTier wailTier,
        int maxFocus,
        bool enablePhase2,
        SkinVfxBundle vfx,
        string skinName)
    {
        LumenDoubleProfileSO p = ScriptableObject.CreateInstance<LumenDoubleProfileSO>();
        p.bossId = bossId;
        p.displayName = displayName;
        p.maxHp = maxHp;
        p.isEchoChallenge = isEchoChallenge;
        p.contactDamage = 0f;
        p.allowWallCling = allowWallCling;
        p.allowShadowDash = allowShadowDash;
        p.allowSuperDash = allowSuperDash;
        p.allowDashSlash = allowDashSlash;
        p.allowCycloneSlash = allowCyclone;
        p.allowGreatSlash = allowGreat;
        p.allowFireball = true;
        p.fireballTier = fireballTier;
        p.allowDive = allowDive;
        p.diveTier = diveTier;
        p.diveDamage = diveTier == Player_Abilities.SpellTier.Upgraded ? 2f : 1f;
        p.allowWail = allowWail;
        p.wailTier = wailTier;
        p.wailDamage = wailTier == Player_Abilities.SpellTier.Upgraded ? 2f : 1f;
        p.maxFocusHeals = maxFocus;
        p.enablePhase2 = enablePhase2;
        p.phase2HpThresholdRatio = 0.5f;
        p.phase2DecisionSpeedMultiplier = 0.78f;
        p.phase2ComboChance = 0.55f;

        p.deathMaskSprite = vfx.deathMaskSprite;
        p.deathMaskVisualOffset = ComputeDeathMaskVisualOffset(skinName, 0.85f);
        AssignDeathMaskTheme(p, skinName);
        p.fireballProjectilePrefab = vfx.fireballProjectile;
        p.fireballMuzzlePrefab = vfx.fireballMuzzle;
        p.dashEffectPrefab = vfx.dashEffect;
        p.dashPuffPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/GaleStepPuff_VFX.prefab");
        p.shadowDashEffectPrefab = vfx.shadowDashEffect;
        p.diveShockwavePrefab = vfx.diveShockwave;
        p.diveMegaWavePrefab = vfx.diveMegaWave;
        p.wailBurstPrefab = vfx.wailBurst;
        p.focusBurstPrefab = vfx.focusBurst;
        p.superDashBurstPrefab = vfx.superDashBurst;
        p.superDashTrailEndPrefab = vfx.superDashTrailEnd;

        p.slashCue = LoadCue("Assets/Audio/SFX/Combat/Slash_Swing_01.ogg", 0.9f, true);
        p.dashCue = LoadCue("Assets/Audio/SFX/Player/Player_Dash.ogg", 0.9f, true);
        p.shadowDashCue = LoadCue("Assets/Audio/SFX/Player/hero_shade_dash_1.ogg", 0.95f, true);
        p.jumpCue = LoadCue("Assets/Audio/SFX/Player/Player_Jump.ogg", 0.85f, true);
        p.doubleJumpCue = LoadCue("Assets/Audio/SFX/Player/Player_DoubleJump.ogg", 0.85f, true);
        p.fireballCue = LoadCue("Assets/Audio/SFX/Spells/Spell_Fireball_Cast.ogg", 0.95f, true);
        p.diveAnticCue = LoadCue("Assets/Audio/SFX/Spells/Spell_Dive_Antic.ogg", 0.9f, true);
        p.diveImpactCue = LoadCue(diveTier == Player_Abilities.SpellTier.Upgraded ? "Assets/Audio/SFX/Spells/hero_void_quake_impact.ogg" : "Assets/Audio/SFX/Spells/Spell_Dive_Impact.ogg", 0.95f, true);
        p.wailCue = LoadCue(wailTier == Player_Abilities.SpellTier.Upgraded ? "Assets/Audio/SFX/Spells/hero_void_scream_spell.ogg" : "Assets/Audio/SFX/Spells/Spell_Scream_Cast.ogg", 0.95f, true);
        p.bladeArtChargeCue = LoadCue("Assets/Audio/SFX/Player/BladeArt_Charge_Initiate.ogg", 0.8f, true);
        p.bladeArtReleaseCue = LoadCue("Assets/Audio/SFX/Player/BladeArt_SunderSlash.ogg", 0.95f, true);
        p.focusCue = LoadCue("Assets/Audio/SFX/Spells/Focus_Heal.ogg", 0.9f, true);
        p.superDashChargeCue = LoadCue("Assets/Audio/SFX/Spells/SuperDash_Ready.ogg", 0.85f, true);
        p.superDashBurstCue = LoadCue("Assets/Audio/SFX/Spells/SuperDash_Burst.ogg", 0.95f, true);

        AssetDatabase.CreateAsset(p, $"{ProfileRoot}/{assetName}.asset");
        return p;
    }

    private static Vector2 ComputeDeathMaskVisualOffset(string skinName, float targetScale)
    {
        string assetPath = $"{GraphicsRoot}/{skinName}/Knight/019-death-head-normal.png";
        string fullPath = Path.GetFullPath(assetPath);
        if (!File.Exists(fullPath)) return Vector2.zero;

        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!tex.LoadImage(File.ReadAllBytes(fullPath)))
        {
            UnityEngine.Object.DestroyImmediate(tex);
            return Vector2.zero;
        }

        int w = tex.width;
        int h = tex.height;
        Color32[] pixels = tex.GetPixels32();
        UnityEngine.Object.DestroyImmediate(tex);

        int minX = w, maxX = -1, minY = h, maxY = -1;
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                if (pixels[row + x].a > 20)
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }
        if (maxX < minX || maxY < minY) return Vector2.zero;

        float bboxCenterX = (minX + maxX) * 0.5f;
        float bboxCenterY = (minY + maxY) * 0.5f;
        float rectCenterX = (w - 1) * 0.5f;
        float rectCenterY = (h - 1) * 0.5f;
        float ppu = 64f;
        if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti && ti.spritePixelsPerUnit > 0f)
        {
            ppu = ti.spritePixelsPerUnit;
        }

        return new Vector2(
            (rectCenterX - bboxCenterX) / ppu * targetScale,
            (rectCenterY - bboxCenterY) / ppu * targetScale);
    }

    private static void AssignDeathMaskTheme(LumenDoubleProfileSO p, string skinName)
    {
        switch (skinName)
        {
            case "LittleRadiance":
                p.deathMaskCoreColor = new Color(1.00f, 0.99f, 0.94f, 1f);
                p.deathMaskPrimaryColor = new Color(1.00f, 0.90f, 0.62f, 1f);
                p.deathMaskAccentColor = new Color(0.90f, 0.58f, 0.24f, 1f);
                break;
            case "PrayingRabbit":
                p.deathMaskCoreColor = new Color(0.96f, 1.00f, 1.00f, 1f);
                p.deathMaskPrimaryColor = new Color(0.58f, 0.95f, 1.00f, 1f);
                p.deathMaskAccentColor = new Color(0.26f, 0.58f, 0.92f, 1f);
                break;
            case "ZSmallBriquette":
                p.deathMaskCoreColor = new Color(0.95f, 0.97f, 1.00f, 1f);
                p.deathMaskPrimaryColor = new Color(0.68f, 0.76f, 0.94f, 1f);
                p.deathMaskAccentColor = new Color(0.38f, 0.34f, 0.62f, 1f);
                break;
            case "GoldenKnight":
                p.deathMaskCoreColor = new Color(1.00f, 0.98f, 0.88f, 1f);
                p.deathMaskPrimaryColor = new Color(0.96f, 0.78f, 0.30f, 1f);
                p.deathMaskAccentColor = new Color(0.74f, 0.42f, 0.16f, 1f);
                break;
            case "WindElfWendy":
                p.deathMaskCoreColor = new Color(0.96f, 1.00f, 0.97f, 1f);
                p.deathMaskPrimaryColor = new Color(0.48f, 0.92f, 0.76f, 1f);
                p.deathMaskAccentColor = new Color(0.88f, 0.82f, 0.44f, 1f);
                break;
        }
    }

    private static SoundCue LoadCue(string clipPath, float volume, bool spatial3D)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        return new SoundCue
        {
            clips = clip != null ? new[] { clip } : Array.Empty<AudioClip>(),
            volume = volume,
            pitchMin = 0.96f,
            pitchMax = 1.04f,
            spatial3D = spatial3D,
            cooldown = 0.03f
        };
    }

    private static GameObject CreateChildVfxObject(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, string sourceAnim, string skin, Dictionary<string, string> skinGuidMap, string fallbackSheet, Color? tint = null)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = mat;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 0;
        if (tint.HasValue) sr.color = tint.Value;

        if (!string.IsNullOrEmpty(sourceAnim) && File.Exists(sourceAnim))
        {
            string clipPath = $"{AnimRoot}/{skin}/child_{name}.anim";
            AnimationClip clip = CloneClipForSkin(sourceAnim, clipPath, skinGuidMap);
            sr.sprite = ExtractFirstSpriteFromClip(clip, !string.IsNullOrEmpty(fallbackSheet) ? $"{GraphicsRoot}/{skin}/{fallbackSheet}" : null);
            AnimatorController ctrl = CreateSingleClipController($"{AnimRoot}/{skin}/child_{name}.controller", clip);
            Animator anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
        }
        else if (!string.IsNullOrEmpty(fallbackSheet))
        {
            sr.sprite = LoadFirstSprite($"{GraphicsRoot}/{skin}/{fallbackSheet}");
        }

        go.SetActive(false);
        return go;
    }

    private static GameObject CreateTempestWhirlChild(Transform parent, string skin, Material unlitMat, Dictionary<string, string> skinGuidMap)
    {
        GameObject go = new GameObject("TempestWhirl_VFX");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(-0.258f, 0.028f, -0.0013f);
        go.transform.localScale = new Vector3(1.4403f, 1.9107f, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = unlitMat;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 0;

        AnimationClip loopClip = CloneClipForSkin("Assets/Animations/VFX/tempestWhirlVfx.anim", $"{AnimRoot}/{skin}/child_TempestWhirl_VFX.anim", skinGuidMap);
        AnimationClip endClip = CloneClipForSkin("Assets/Animations/VFX/tempestWhirlVfxEnd.anim", $"{AnimRoot}/{skin}/child_TempestWhirl_End_VFX.anim", skinGuidMap);
        sr.sprite = ExtractFirstSpriteFromClip(loopClip, $"{GraphicsRoot}/{skin}/Knight/127-cyclone-effect.png");

        string ctrlPath = $"{AnimRoot}/{skin}/child_TempestWhirl_VFX.controller";
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("ending", AnimatorControllerParameterType.Bool);
        AnimatorState playSt = ctrl.layers[0].stateMachine.AddState("Play");
        playSt.motion = loopClip;
        AnimatorState endSt = ctrl.layers[0].stateMachine.AddState("End");
        endSt.motion = endClip;
        ctrl.layers[0].stateMachine.defaultState = playSt;

        AnimatorStateTransition toEnd = playSt.AddTransition(endSt);
        toEnd.hasExitTime = false;
        toEnd.duration = 0f;
        toEnd.AddCondition(AnimatorConditionMode.If, 0f, "ending");

        AnimatorStateTransition toPlay = endSt.AddTransition(playSt);
        toPlay.hasExitTime = false;
        toPlay.duration = 0f;
        toPlay.AddCondition(AnimatorConditionMode.IfNot, 0f, "ending");
        EditorUtility.SetDirty(ctrl);

        Animator anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        go.SetActive(false);
        return go;
    }

    private static ParticleSystem CloneUmbralVeilParticlesFromPlayer(Transform parent)
    {
        GameObject playerRoot = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Player.prefab");
        if (playerRoot == null) return null;
        try
        {
            Transform src = playerRoot.transform.Find("VFX/UmbralVeil_Particles");
            if (src == null) return null;
            GameObject copy = UnityEngine.Object.Instantiate(src.gameObject, parent, false);
            copy.name = "UmbralVeil_Particles";
            copy.transform.localPosition = src.localPosition;
            copy.transform.localRotation = src.localRotation;
            copy.transform.localScale = src.localScale;
            ParticleSystemRenderer psr = copy.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.sortingLayerName = "Gameplay";
                psr.sortingOrder = 0;
            }
            copy.SetActive(false);
            return copy.GetComponent<ParticleSystem>();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }
    }

    private static void BuildBossPrefab(
        string prefabName,
        string skin,
        LumenDoubleProfileSO profile,
        AnimatorOverrideController bodyOverride,
        AnimatorOverrideController slashOverride,
        Material playerFlashMat,
        Material whiteFlashMat,
        Material screenMat,
        Material additiveMat,
        Material unlitMat,
        GameObject deathHeadPrefab,
        GameObject deathParticlesPrefab,
        bool isEcho)
    {
        Dictionary<string, string> skinGuidMap = BuildSkinRelPathToGuidMap(skin);
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        int interactiveLayer = LayerMask.NameToLayer("Interactive");
        int groundLayer = LayerMask.NameToLayer("Ground");
        int groundNoSlideLayer = LayerMask.NameToLayer("Ground_NoSlide");
        int playerLayer = LayerMask.NameToLayer("Player");

        GameObject root = new GameObject(prefabName);
        root.layer = enemyLayer >= 0 ? enemyLayer : 0;

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CapsuleCollider2D bodyCol = root.AddComponent<CapsuleCollider2D>();
        bodyCol.offset = new Vector2(0f, -0.2685f);
        bodyCol.size = new Vector2(0.8494f, 1.953f);

        // 1:1 Player.prefab child Animator at scale 1.25 with Player_SpriteLitFlash_Mat
        GameObject animGo = new GameObject("Animator");
        animGo.transform.SetParent(root.transform, false);
        animGo.transform.localPosition = Vector3.zero;
        animGo.transform.localScale = new Vector3(1.25f, 1.25f, 1.25f);
        SpriteRenderer sr = animGo.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = playerFlashMat;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 0;
        sr.sprite = LoadFirstSprite($"{GraphicsRoot}/{skin}/Knight/001-idle.png");
        Animator anim = animGo.AddComponent<Animator>();
        anim.runtimeAnimatorController = bodyOverride;

        root.AddComponent<Enemy_Health>();
        Enemy_ContactDamage contactDmg = root.AddComponent<Enemy_ContactDamage>();
        contactDmg.SetContactDamage(0f);
        contactDmg.enabled = false;

        Entity_VFX evfx = root.AddComponent<Entity_VFX>();
        SerializedObject evfxSo = new SerializedObject(evfx);
        evfxSo.FindProperty("onDamageMaterial").objectReferenceValue = whiteFlashMat;
        evfxSo.ApplyModifiedPropertiesWithoutUndo();

        Enemy_Audio eaudio = root.AddComponent<Enemy_Audio>();
        SerializedObject eaSo = new SerializedObject(eaudio);
        SetSoundCueProperty(eaSo.FindProperty("hitCue"), "Assets/Audio/SFX/Enemies/Enemy_Hit.ogg", 0.9f);
        SetSoundCueProperty(eaSo.FindProperty("deathCue"), "Assets/Audio/SFX/Enemies/Enemy_Death_Slash.ogg", 0.95f);
        eaSo.ApplyModifiedPropertiesWithoutUndo();

        Boss_LumenDouble boss = root.AddComponent<Boss_LumenDouble>();

        // Exact Player.prefab sensor transforms
        Transform groundCheck = new GameObject("GroundCheck").transform;
        groundCheck.SetParent(root.transform, false);
        groundCheck.localPosition = Vector3.zero;

        Transform primaryWallCheck = new GameObject("PrimaryWallCheck").transform;
        primaryWallCheck.SetParent(root.transform, false);
        primaryWallCheck.localPosition = new Vector3(0f, 0.5f, 0f);

        Transform secondaryWallCheck = new GameObject("SecondaryWallCheck").transform;
        secondaryWallCheck.SetParent(root.transform, false);
        secondaryWallCheck.localPosition = new Vector3(0f, -0.85f, 0f);

        // Hitboxes: defaultFacing = Left (-1), so FORWARD is NEGATIVE X!
        EnemyMeleeHitbox sideHb = CreateHitbox(root.transform, "SideSlashHitbox", new Vector2(-2.0f, -0.25f), new Vector2(3.0f, 2.0f), true);
        EnemyMeleeHitbox upHb = CreateHitbox(root.transform, "UpSlashHitbox", new Vector2(0f, 2.5f), new Vector2(3.0f, 3.5f), true);
        EnemyMeleeHitbox downHb = CreateHitbox(root.transform, "DownSlashHitbox", new Vector2(0f, -2.5f), new Vector2(3.0f, 3.0f), true);
        EnemyMeleeHitbox dashSlashHb = CreateHitbox(root.transform, "DashSlashHitbox", new Vector2(-2.6f, 0.25f), new Vector2(4.6f, 2.0f), true);
        EnemyMeleeHitbox greatSlashHb = CreateHitbox(root.transform, "GreatSlashHitbox", new Vector2(-2.2f, 0.45f), new Vector2(4.0f, 3.0f), true);
        bool isVoid = skin == "WindElfWendy";
        EnemyMeleeHitbox cycloneHb = CreateHitbox(root.transform, "CycloneSlashHitbox", new Vector2(0f, 0.03f), new Vector2(5.0f, 2.4f), true);
        EnemyMeleeHitbox diveHb = CreatePolygonHitbox(root.transform, "DiveShockwaveHitbox", new Vector2(0f, -1.245f), isVoid ? DiveT2Wave1Points : DiveT1Points, false);
        EnemyMeleeHitbox diveMegaHb = CreatePolygonHitbox(root.transform, "DiveMegaWaveHitbox", new Vector2(0f, -1.245f), DiveT2MegaPoints, false);
        EnemyMeleeHitbox wailHb = CreatePolygonHitbox(root.transform, "WailHitbox", Vector2.zero, isVoid ? ScreamT2Points : ScreamT1Points, false);
        EnemyMeleeHitbox superDashHb = CreateHitbox(root.transform, "SuperDashHitbox", new Vector2(-0.3f, 0f), new Vector2(1.6f, 1.8f), false);

        Transform fireballOrigin = new GameObject("FireballOrigin").transform;
        fireballOrigin.SetParent(root.transform, false);
        fireballOrigin.localPosition = new Vector3(-2.0f, -0.2f, 0f);

        // Exact Player.prefab child VFX transforms, materials, alphas & scales
        GameObject slashVfxGo = new GameObject("Slash_VFX");
        slashVfxGo.transform.SetParent(root.transform, false);
        slashVfxGo.transform.localPosition = new Vector3(0f, 0f, -0.001f);
        slashVfxGo.transform.localScale = new Vector3(1.25f, 1.25f, 1.25f);
        SpriteRenderer slashSr = slashVfxGo.AddComponent<SpriteRenderer>();
        slashSr.sharedMaterial = unlitMat;
        slashSr.sortingLayerName = "Gameplay";
        slashSr.sortingOrder = 0;
        Animator slashAnim = slashVfxGo.AddComponent<Animator>();
        slashAnim.runtimeAnimatorController = slashOverride;
        slashVfxGo.SetActive(false);

        GameObject galeRendVfx = CreateChildVfxObject(root.transform, "GaleRend_VFX", new Vector3(-0.724f, 0.246f, -0.001f), new Vector3(1.3162f, 1.3162f, 1f), unlitMat, "Assets/Animations/VFX/galeRendVfx.anim", skin, skinGuidMap, "Knight/151-na-dash-slash-effect.png");
        GameObject sunderSlashVfx = CreateChildVfxObject(root.transform, "SunderSlash_VFX", new Vector3(-0.426f, 0.668f, -0.001f), new Vector3(1.3162f, 1.3162f, 1f), unlitMat, "Assets/Animations/VFX/sunderSlashVfx.anim", skin, skinGuidMap, "Knight/104-na-big-slash-effect.png");
        GameObject tempestWhirlVfx = CreateTempestWhirlChild(root.transform, skin, unlitMat, skinGuidMap);
        GameObject bladeArtChargeVfx = CreateChildVfxObject(root.transform, "BladeArt_Charge_VFX", new Vector3(0.002f, 0.656f, -0.001f), new Vector3(1.5044f, 1.5044f, 1f), unlitMat, "Assets/Animations/VFX/bladeArtCharge.anim", skin, skinGuidMap, "Knight/106-na-charged-effect.png");
        GameObject bladeArtReadyVfx = CreateChildVfxObject(root.transform, "BladeArt_Ready_VFX", new Vector3(-0.031f, -0.241f, -0.001f), new Vector3(1.5044f, 1.5044f, 1f), unlitMat, "Assets/Animations/VFX/bladeArtReady.anim", skin, skinGuidMap, null, new Color(1f, 1f, 1f, 0.791f));
        GameObject bladeArtFlashVfx = CreateChildVfxObject(root.transform, "BladeArt_Flash_VFX", new Vector3(0.705f, -0.101f, -0.02f), new Vector3(8.8426f, 8.8425f, 1f), screenMat, "Assets/Animations/VFX/bladeArtSharpFlash.anim", skin, skinGuidMap, null);
        GameObject diveChargeVfx = CreateChildVfxObject(root.transform, "Dive_Charge_VFX", new Vector3(-0.36f, -0.21f, -0.0013f), new Vector3(3f, 3f, 1f), screenMat, "Assets/Animations/Spells/starfallCharge.anim", skin, skinGuidMap, "Spells Anim/010-quake-charge.png", new Color(1f, 1f, 1f, 0.728f));
        GameObject diveTrailVfx = CreateChildVfxObject(root.transform, "Dive_Trail_VFX",
            isVoid ? new Vector3(0.09f, 1.65f, -0.001f) : new Vector3(0.05f, 0.85f, -0.0013f),
            isVoid ? new Vector3(1.45f, 1.45f, 1f) : new Vector3(1.2f, 1.7f, 1f),
            isVoid ? unlitMat : screenMat,
            isVoid ? "Assets/Animations/Spells/cataclysmTrail.anim" : "Assets/Animations/Spells/starfallTrail.anim",
            skin, skinGuidMap, isVoid ? "Spells Anim/017-quake-2-trail.png" : "Spells Anim/011-quake-dash.png",
            isVoid ? Color.white : new Color(1f, 1f, 1f, 0.716f));
        GameObject focusChargeObj = CreateChildVfxObject(root.transform, "Focus_Charge", new Vector3(0f, 0.3f, -0.0001f), new Vector3(1.25f, 1.25f, 1.25f), screenMat, "Assets/Animations/VFX/lumenMendChargeEffect.anim", skin, skinGuidMap, "Light Effects/003-focus-effect.png");
        GameObject sdChargeObj = CreateChildVfxObject(root.transform, "SD_Charge", new Vector3(-0.25f, 0.85f, 0.0001f), new Vector3(2f, 2f, 2f), unlitMat, "Assets/Animations/VFX/astralSurgeFxCharge.anim", skin, skinGuidMap, "Knight/087-sd-fx-charge.png");
        GameObject sdTrailObj = CreateChildVfxObject(root.transform, "SD_Trail", new Vector3(0f, -0.25f, -0.0001f), new Vector3(-1f, 1f, 1f), unlitMat, "Assets/Animations/VFX/astralSurgeTrail.anim", skin, skinGuidMap, "Knight/119-sd-trail.png");
        GameObject wingsObj = CreateChildVfxObject(root.transform, "DoubleJump_Wings", new Vector3(0f, 0f, 0.0001f), Vector3.one, additiveMat, "Assets/Animations/VFX/seraphWings.anim", skin, skinGuidMap, "Knight/100-double-jump-wings-2.png");
        ParticleSystem umbralVeilPs = CloneUmbralVeilParticlesFromPlayer(root.transform);

        EchoChallengeInteractable echoInteractable = null;
        if (isEcho)
        {
            GameObject echoTriggerGo = new GameObject("EchoChallengeTrigger");
            echoTriggerGo.layer = interactiveLayer >= 0 ? interactiveLayer : 0;
            echoTriggerGo.transform.SetParent(root.transform, false);
            BoxCollider2D echoCol = echoTriggerGo.AddComponent<BoxCollider2D>();
            echoCol.isTrigger = true;
            echoCol.size = new Vector2(3.0f, 2.4f);

            echoInteractable = echoTriggerGo.AddComponent<EchoChallengeInteractable>();

            PromptMarker marker = null;
            GameObject markerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/WorldPromptMarker.prefab");
            if (markerPrefab != null)
            {
                GameObject markerGo = (GameObject)PrefabUtility.InstantiatePrefab(markerPrefab, echoTriggerGo.transform);
                markerGo.transform.localPosition = new Vector3(0f, 2.75f, -0.02f);
                marker = markerGo.GetComponent<PromptMarker>();
            }

            SerializedObject eso = new SerializedObject(echoInteractable);
            eso.FindProperty("boss").objectReferenceValue = boss;
            eso.FindProperty("promptMarker").objectReferenceValue = marker;
            eso.FindProperty("promptActionText").stringValue = "CHALLENGE";
            eso.ApplyModifiedPropertiesWithoutUndo();
        }

        SerializedObject bso = new SerializedObject(boss);
        bso.FindProperty("defaultFacing").enumValueIndex = 0; // FacingDirection.Left (-1)
        bso.FindProperty("groundCheck").objectReferenceValue = groundCheck;
        bso.FindProperty("ceilingCheck").objectReferenceValue = groundCheck;
        bso.FindProperty("primaryWallCheck").objectReferenceValue = primaryWallCheck;
        bso.FindProperty("secondaryWallCheck").objectReferenceValue = secondaryWallCheck;
        bso.FindProperty("keepCorpse").boolValue = false;

        bso.FindProperty("profile").objectReferenceValue = profile;
        bso.FindProperty("echoInteractable").objectReferenceValue = echoInteractable;
        bso.FindProperty("sideSlashHitbox").objectReferenceValue = sideHb;
        bso.FindProperty("upSlashHitbox").objectReferenceValue = upHb;
        bso.FindProperty("downSlashHitbox").objectReferenceValue = downHb;
        bso.FindProperty("dashSlashHitbox").objectReferenceValue = dashSlashHb;
        bso.FindProperty("greatSlashHitbox").objectReferenceValue = greatSlashHb;
        bso.FindProperty("cycloneSlashHitbox").objectReferenceValue = cycloneHb;
        bso.FindProperty("diveShockwaveHitbox").objectReferenceValue = diveHb;
        bso.FindProperty("diveMegaWaveHitbox").objectReferenceValue = diveMegaHb;
        bso.FindProperty("wailHitbox").objectReferenceValue = wailHb;
        bso.FindProperty("superDashHitbox").objectReferenceValue = superDashHb;
        bso.FindProperty("fireballOrigin").objectReferenceValue = fireballOrigin;
        bso.FindProperty("slashVfxAnim").objectReferenceValue = slashAnim;
        bso.FindProperty("wingsVfxAnim").objectReferenceValue = wingsObj.GetComponent<Animator>();
        bso.FindProperty("focusChargeObj").objectReferenceValue = focusChargeObj;
        bso.FindProperty("diveChargeObj").objectReferenceValue = diveChargeVfx;
        bso.FindProperty("diveTrailObj").objectReferenceValue = diveTrailVfx;
        bso.FindProperty("superDashChargeObj").objectReferenceValue = sdChargeObj;
        bso.FindProperty("superDashTrailObj").objectReferenceValue = sdTrailObj;
        bso.FindProperty("nailArtChargeObj").objectReferenceValue = bladeArtChargeVfx;
        bso.FindProperty("bladeArtReadyObj").objectReferenceValue = bladeArtReadyVfx;
        bso.FindProperty("bladeArtFlashObj").objectReferenceValue = bladeArtFlashVfx;
        bso.FindProperty("galeRendVfxObj").objectReferenceValue = galeRendVfx;
        bso.FindProperty("sunderSlashVfxObj").objectReferenceValue = sunderSlashVfx;
        bso.FindProperty("tempestWhirlVfxObj").objectReferenceValue = tempestWhirlVfx;
        bso.FindProperty("umbralVeilParticles").objectReferenceValue = umbralVeilPs;

        bso.FindProperty("hurtCrackVfxPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/HurtCrack_VFX.prefab");
        bso.FindProperty("hurtGhostDarkVfxPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/HurtGhostDark_VFX.prefab");
        bso.FindProperty("deathCrackVfxPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/PlayerDeathCrack_VFX.prefab");
        bso.FindProperty("deathHeadPrefab").objectReferenceValue = deathHeadPrefab;
        bso.FindProperty("deathParticlesPrefab").objectReferenceValue = deathParticlesPrefab;
        SetSoundCueProperty(bso.FindProperty("deathTailCue"), "Assets/Audio/SFX/Player/Player_Death_Tail.ogg", 0.9f, spatial3D: true);
        bso.FindProperty("deathAnimDuration").floatValue = 1.80f;

        int terrainMask = 0;
        if (groundLayer >= 0) terrainMask |= 1 << groundLayer;
        if (groundNoSlideLayer >= 0) terrainMask |= 1 << groundNoSlideLayer;
        bso.FindProperty("whatIsGround").intValue = terrainMask;
        bso.FindProperty("whatIsWall").intValue = terrainMask;
        if (playerLayer >= 0) bso.FindProperty("whatIsPlayer").intValue = 1 << playerLayer;
        bso.FindProperty("knockbackMultiplier").floatValue = 0.25f;
        bso.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, $"{EnemyPrefabRoot}/{prefabName}.prefab");
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static void SetSoundCueProperty(SerializedProperty cueProp, string clipPath, float volume, bool spatial3D = true)
    {
        if (cueProp == null) return;
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        SerializedProperty clipsProp = cueProp.FindPropertyRelative("clips");
        if (clipsProp != null)
        {
            clipsProp.arraySize = clip != null ? 1 : 0;
            if (clip != null) clipsProp.GetArrayElementAtIndex(0).objectReferenceValue = clip;
        }
        cueProp.FindPropertyRelative("volume").floatValue = volume;
        cueProp.FindPropertyRelative("pitchMin").floatValue = 0.95f;
        cueProp.FindPropertyRelative("pitchMax").floatValue = 1.05f;
        cueProp.FindPropertyRelative("spatial3D").boolValue = spatial3D;
        cueProp.FindPropertyRelative("cooldown").floatValue = 0.03f;
    }

    private static EnemyMeleeHitbox CreateHitbox(Transform parent, string name, Vector2 offset, Vector2 size, bool canBeParried)
    {
        GameObject go = new GameObject(name);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(offset.x, offset.y, 0f);

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = size;
        col.enabled = false;

        EnemyMeleeHitbox hb = go.AddComponent<EnemyMeleeHitbox>();
        SerializedObject so = new SerializedObject(hb);
        so.FindProperty("canBeParried").boolValue = canBeParried;
        so.ApplyModifiedPropertiesWithoutUndo();
        return hb;
    }

    private static EnemyMeleeHitbox CreatePolygonHitbox(Transform parent, string name, Vector2 offset, Vector2[] points, bool canBeParried)
    {
        GameObject go = new GameObject(name);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(offset.x, offset.y, 0f);

        PolygonCollider2D col = go.AddComponent<PolygonCollider2D>();
        col.isTrigger = true;
        col.offset = Vector2.zero;
        col.pathCount = 1;
        col.SetPath(0, points);
        col.enabled = false;

        EnemyMeleeHitbox hb = go.AddComponent<EnemyMeleeHitbox>();
        SerializedObject so = new SerializedObject(hb);
        so.FindProperty("canBeParried").boolValue = canBeParried;
        so.ApplyModifiedPropertiesWithoutUndo();
        return hb;
    }

    private static void WirePlayerAndMarrowDuelistPrefabs(DeathAssetsBundle deathAssets)
    {
        string playerPath = "Assets/Prefabs/Player.prefab";
        GameObject playerRoot = PrefabUtility.LoadPrefabContents(playerPath);
        if (playerRoot != null)
        {
            Player_VFX pvfx = playerRoot.GetComponent<Player_VFX>();
            GameObject clashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/NailClash_VFX.prefab");
            if (pvfx != null)
            {
                SerializedObject so = new SerializedObject(pvfx);
                if (clashPrefab != null) so.FindProperty("nailClashVfxPrefab").objectReferenceValue = clashPrefab;
                if (deathAssets.playerDeathHeadPrefab != null) so.FindProperty("heroDeathHeadPrefab").objectReferenceValue = deathAssets.playerDeathHeadPrefab;
                if (deathAssets.particlesPrefab != null) so.FindProperty("heroDeathParticlesPrefab").objectReferenceValue = deathAssets.particlesPrefab;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Player_Audio paudio = playerRoot.GetComponent<Player_Audio>();
            AudioClip parryClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Combat/Hero_Parry.ogg");
            if (paudio != null && parryClip != null)
            {
                SerializedObject so = new SerializedObject(paudio);
                SerializedProperty cueProp = so.FindProperty("parryCue");
                if (cueProp != null)
                {
                    SerializedProperty clipsProp = cueProp.FindPropertyRelative("clips");
                    clipsProp.arraySize = 1;
                    clipsProp.GetArrayElementAtIndex(0).objectReferenceValue = parryClip;
                    cueProp.FindPropertyRelative("volume").floatValue = 1.0f;
                    cueProp.FindPropertyRelative("pitchMin").floatValue = 0.95f;
                    cueProp.FindPropertyRelative("pitchMax").floatValue = 1.05f;
                    cueProp.FindPropertyRelative("spatial3D").boolValue = false;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            Transform leakT = playerRoot.transform.Find("Knight Damage Leak");
            if (leakT != null)
            {
                leakT.localPosition = new Vector3(0f, -0.68f, 0.001f);
                leakT.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                leakT.localScale = new Vector3(1f, 0.01f, 1f);

                ParticleSystem leakPs = leakT.GetComponent<ParticleSystem>();
                if (leakPs != null)
                {
                    var main = leakPs.main;
                    main.duration = 1.2f;
                    main.loop = true;
                    main.playOnAwake = false;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 2.0f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.0f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.8f);
                    main.startRotation = 0f;
                    main.startColor = Color.white;
                    main.gravityModifier = 0f;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    main.scalingMode = ParticleSystemScalingMode.Shape;
                    main.maxParticles = 9999;

                    var em = leakPs.emission;
                    em.enabled = false;
                    em.rateOverTime = 0f;

                    var sh = leakPs.shape;
                    sh.enabled = true;
                    sh.shapeType = ParticleSystemShapeType.Box;
                    sh.position = Vector3.zero;
                    sh.rotation = Vector3.zero;
                    sh.scale = new Vector3(0.75349355f, 1f, 1.3612746f);

                    var fol = leakPs.forceOverLifetime;
                    fol.enabled = true;
                    fol.space = ParticleSystemSimulationSpace.World;
                    fol.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                    fol.y = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
                    fol.z = new ParticleSystem.MinMaxCurve(0f, 0f);

                    var col = leakPs.colorOverLifetime;
                    col.enabled = true;
                    Gradient grad = new Gradient();
                    grad.SetKeys(
                        new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                        new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 23901f / 65535f), new GradientAlphaKey(1f, 1f) }
                    );
                    col.color = new ParticleSystem.MinMaxGradient(grad);

                    var sol = leakPs.sizeOverLifetime;
                    sol.enabled = true;
                    sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                        new Keyframe(0f, 0.18918926f),
                        new Keyframe(0.24069329f, 0.9420667f),
                        new Keyframe(0.77033716f, 0.675465f),
                        new Keyframe(1f, 0f)));
                }

                ParticleSystemRenderer leakPsr = leakT.GetComponent<ParticleSystemRenderer>();
                if (leakPsr != null)
                {
                    if (deathAssets.shadeMat != null) leakPsr.sharedMaterial = deathAssets.shadeMat;
                    leakPsr.sortingLayerName = "Gameplay";
                    leakPsr.sortingOrder = 0;
                    leakPsr.renderMode = ParticleSystemRenderMode.Billboard;
                }

                Lumenfall.UI.HUD.LowHealthLeakController leakCtrl = leakT.GetComponent<Lumenfall.UI.HUD.LowHealthLeakController>();
                if (leakCtrl != null)
                {
                    SerializedObject leakSo = new SerializedObject(leakCtrl);
                    leakSo.FindProperty("leakEmissionRate").floatValue = 18f;
                    leakSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            PrefabUtility.SaveAsPrefabAsset(playerRoot, playerPath);
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }

        string duelistPath = "Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab";
        GameObject duelistRoot = PrefabUtility.LoadPrefabContents(duelistPath);
        if (duelistRoot != null)
        {
            foreach (EnemyMeleeHitbox hb in duelistRoot.GetComponentsInChildren<EnemyMeleeHitbox>(true))
            {
                SerializedObject so = new SerializedObject(hb);
                so.FindProperty("canBeParried").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(duelistRoot, duelistPath);
            PrefabUtility.UnloadPrefabContents(duelistRoot);
        }
    }
}
