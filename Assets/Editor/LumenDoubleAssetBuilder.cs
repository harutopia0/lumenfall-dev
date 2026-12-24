using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Lumenfall.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class LumenDoubleAssetBuilder
{
    private const string GraphicsRoot = "Assets/Graphics/Bosses/LumenDouble";
    private const string AnimRoot = "Assets/Animations/Bosses/LumenDouble";
    private const string ControllerPath = "Assets/Animations/AnimatorControllers/Boss_LumenDouble.controller";
    private const string SlashVfxControllerPath = "Assets/Animations/AnimatorControllers/Boss_LumenDouble_SlashVFX.controller";
    private const string VfxPrefabRoot = "Assets/Prefabs/VFX/LumenDouble";
    private const string ProfileRoot = "Assets/Data/Bosses/LumenDouble";
    private const string EnemyPrefabRoot = "Assets/Prefabs/Enemies";
    private const string SpriteLitMatGuid = "a97c105638bdf8b4a8650670310a4cd3";

    private struct ClipSpec
    {
        public string stateName;
        public string relSheetPath;
        public float fps;
        public bool loop;

        public ClipSpec(string stateName, string relSheetPath, float fps, bool loop)
        {
            this.stateName = stateName;
            this.relSheetPath = relSheetPath;
            this.fps = fps;
            this.loop = loop;
        }
    }

    private static readonly ClipSpec[] BodyClips =
    {
        new ClipSpec("idle", "Knight/001-idle.png", 12f, true),
        new ClipSpec("run", "Knight/005-run.png", 16f, true),
        new ClipSpec("jump", "Knight/003-airborne.png", 12f, false),
        new ClipSpec("fall", "Knight/061-fall.png", 12f, true),
        new ClipSpec("land", "Knight/011-land.png", 18f, false),
        new ClipSpec("dash", "Knight/002-dash.png", 24f, false),
        new ClipSpec("shadowDash", "Knight/121-shadow-dash.png", 24f, false),
        new ClipSpec("wallSlide", "Knight/084-wall-slide.png", 12f, true),
        new ClipSpec("wallJump", "Knight/133-walljump.png", 18f, false),
        new ClipSpec("doubleJump", "Knight/098-double-jump.png", 18f, false),
        new ClipSpec("slashSide", "Knight/006-slash.png", 24f, false),
        new ClipSpec("slashAlt", "Knight/004-slash-alt.png", 24f, false),
        new ClipSpec("slashUp", "Knight/009-up-slash.png", 24f, false),
        new ClipSpec("slashDown", "Knight/010-down-slash.png", 24f, false),
        new ClipSpec("wallSlash", "Knight/125-wall-slash.png", 24f, false),
        new ClipSpec("nailArtCharge", "Knight/034-na-charge.png", 12f, true),
        new ClipSpec("greatSlash", "Knight/103-na-big-slash.png", 24f, false),
        new ClipSpec("dashSlash", "Knight/150-na-dash-slash.png", 24f, false),
        new ClipSpec("cycloneSlash", "Knight/108-na-cyclone.png", 24f, true),
        new ClipSpec("fireballAntic", "Knight/071-fireball-antic.png", 18f, false),
        new ClipSpec("fireballCast", "Knight/070-fireball1-cast.png", 24f, false),
        new ClipSpec("diveAntic", "Knight/092-quake-antic.png", 18f, false),
        new ClipSpec("diveFall", "Knight/093-quake-fall.png", 18f, true),
        new ClipSpec("diveLand", "Knight/094-quake-land.png", 20f, false),
        new ClipSpec("wailAntic", "Knight/116-scream-start.png", 18f, false),
        new ClipSpec("wail", "Knight/113-scream.png", 20f, true),
        new ClipSpec("wailEnd", "Knight/115-scream-end.png", 18f, false),
        new ClipSpec("superDashCharge", "Knight/085-sd-charge-ground.png", 16f, true),
        new ClipSpec("superDash", "Knight/086-sd-dash.png", 24f, true),
        new ClipSpec("superDashEnd", "Knight/096-sd-air-brake.png", 18f, false),
        new ClipSpec("focus", "Knight/050-focus.png", 12f, true),
        new ClipSpec("focusGet", "Knight/051-focus-get.png", 18f, false),
        new ClipSpec("focusEnd", "Knight/052-focus-end.png", 18f, false),
        new ClipSpec("death", "Knight/017-death.png", 14f, false),
    };

    private static readonly ClipSpec[] SlashVfxClips =
    {
        new ClipSpec("slashSide", "Knight/007-slash-effect.png", 24f, false),
        new ClipSpec("slashAlt", "Knight/008-slash-effect-alt.png", 24f, false),
        new ClipSpec("slashUp", "Knight/015-up-slash-effect.png", 24f, false),
        new ClipSpec("slashDown", "Knight/016-down-slash-effect.png", 24f, false),
        new ClipSpec("wallSlash", "Knight/007-slash-effect.png", 24f, false),
    };

    [MenuItem("Lumenfall/Bosses/Build All Lumen Double Assets")]
    public static void BuildAll()
    {
        EnsureDirectories();
        Material spriteLitMat = LoadSpriteLitMaterial();

        AnimatorController baseCtrl = BuildBaseBodyController();
        AnimatorController slashVfxCtrl = BuildSlashVfxController();

        string[] skins = { "LittleRadiance", "PrayingRabbit", "TheNovelist", "ZSmallBriquette", "WindElfWendy" };
        var bodyOverrides = new Dictionary<string, AnimatorOverrideController>();
        var slashOverrides = new Dictionary<string, AnimatorOverrideController>();
        var vfxBundles = new Dictionary<string, SkinVfxBundle>();

        foreach (string skin in skins)
        {
            bodyOverrides[skin] = BuildSkinBodyClipsAndOverride(skin, baseCtrl);
            slashOverrides[skin] = BuildSkinSlashVfxClipsAndOverride(skin, slashVfxCtrl);
            vfxBundles[skin] = BuildSkinVfxPrefabs(skin, spriteLitMat);
        }

        var profileEchoDash = BuildProfile("Profile_EchoDash", "echo_dash", "Echo of Swift Step", 150f, true, false, false, false,
            allowDashSlash: true, allowCyclone: false, allowGreat: false,
            fireballTier: Player_Abilities.SpellTier.Base, allowDive: false, diveTier: Player_Abilities.SpellTier.Base,
            allowWail: false, wailTier: Player_Abilities.SpellTier.Base, maxFocus: 1, vfxBundles["LittleRadiance"]);

        var profileGuardian = BuildProfile("Profile_Guardian", "lumen_double_guardian", "Lumen Double", 380f, false, false, false, false,
            allowDashSlash: true, allowCyclone: false, allowGreat: false,
            fireballTier: Player_Abilities.SpellTier.Base, allowDive: false, diveTier: Player_Abilities.SpellTier.Base,
            allowWail: false, wailTier: Player_Abilities.SpellTier.Base, maxFocus: 2, vfxBundles["PrayingRabbit"]);

        var profileEchoCyclone = BuildProfile("Profile_EchoCyclone", "echo_cyclone", "Echo of Tempest", 220f, true, false, false, false,
            allowDashSlash: false, allowCyclone: true, allowGreat: false,
            fireballTier: Player_Abilities.SpellTier.Base, allowDive: true, diveTier: Player_Abilities.SpellTier.Base,
            allowWail: true, wailTier: Player_Abilities.SpellTier.Base, maxFocus: 1, vfxBundles["ZSmallBriquette"]);

        var profileEchoGreat = BuildProfile("Profile_EchoGreat", "echo_great", "Echo of Sunder", 300f, true, true, false, false,
            allowDashSlash: false, allowCyclone: false, allowGreat: true,
            fireballTier: Player_Abilities.SpellTier.Base, allowDive: true, diveTier: Player_Abilities.SpellTier.Base,
            allowWail: true, wailTier: Player_Abilities.SpellTier.Base, maxFocus: 1, vfxBundles["TheNovelist"]);

        var profileFinale = BuildProfile("Profile_Finale", "lumen_double_finale", "Lumen Double (Awakened)", 700f, false, true, true, true,
            allowDashSlash: true, allowCyclone: true, allowGreat: true,
            fireballTier: Player_Abilities.SpellTier.Upgraded, allowDive: true, diveTier: Player_Abilities.SpellTier.Upgraded,
            allowWail: true, wailTier: Player_Abilities.SpellTier.Upgraded, maxFocus: 2, vfxBundles["WindElfWendy"]);

        BuildBossPrefab("Boss_LumenDouble_EchoDash", "LittleRadiance", profileEchoDash, bodyOverrides["LittleRadiance"], slashOverrides["LittleRadiance"], spriteLitMat, isEcho: true);
        BuildBossPrefab("Boss_LumenDouble_Guardian", "PrayingRabbit", profileGuardian, bodyOverrides["PrayingRabbit"], slashOverrides["PrayingRabbit"], spriteLitMat, isEcho: false);
        BuildBossPrefab("Boss_LumenDouble_EchoCyclone", "ZSmallBriquette", profileEchoCyclone, bodyOverrides["ZSmallBriquette"], slashOverrides["ZSmallBriquette"], spriteLitMat, isEcho: true);
        BuildBossPrefab("Boss_LumenDouble_EchoGreat", "TheNovelist", profileEchoGreat, bodyOverrides["TheNovelist"], slashOverrides["TheNovelist"], spriteLitMat, isEcho: true);
        BuildBossPrefab("Boss_LumenDouble_Finale", "WindElfWendy", profileFinale, bodyOverrides["WindElfWendy"], slashOverrides["WindElfWendy"], spriteLitMat, isEcho: false);

        WirePlayerAndMarrowDuelistPrefabs();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[LumenDoubleAssetBuilder] BuildAll completed successfully.");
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
    }

    private static void EnsureDirectories()
    {
        string[] dirs =
        {
            "Assets/Animations/AnimatorControllers",
            AnimRoot,
            VfxPrefabRoot,
            ProfileRoot,
            EnemyPrefabRoot
        };
        foreach (string d in dirs)
        {
            Directory.CreateDirectory(d);
        }
    }

    private static Material LoadSpriteLitMaterial()
    {
        string path = AssetDatabase.GUIDToAssetPath(SpriteLitMatGuid);
        Material mat = !string.IsNullOrEmpty(path) ? AssetDatabase.LoadAssetAtPath<Material>(path) : null;
        if (mat == null)
        {
            mat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        }
        return mat;
    }

    private static AnimatorController BuildBaseBodyController()
    {
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idleState = null;

        foreach (ClipSpec spec in BodyClips)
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
        foreach (ClipSpec spec in SlashVfxClips)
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

    private static AnimatorOverrideController BuildSkinBodyClipsAndOverride(string skin, AnimatorController baseCtrl)
    {
        string skinAnimDir = $"{AnimRoot}/{skin}";
        Directory.CreateDirectory(skinAnimDir);

        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        AnimationClip[] baseClips = baseCtrl.animationClips;

        foreach (ClipSpec spec in BodyClips)
        {
            string sheetPath = $"{GraphicsRoot}/{skin}/{spec.relSheetPath}";
            AnimationClip clip = CreateSpriteClip($"{skinAnimDir}/{skin}_{spec.stateName}.anim", sheetPath, spec.fps, spec.loop);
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

    private static AnimatorOverrideController BuildSkinSlashVfxClipsAndOverride(string skin, AnimatorController slashCtrl)
    {
        string skinAnimDir = $"{AnimRoot}/{skin}";
        Directory.CreateDirectory(skinAnimDir);

        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        AnimationClip[] baseClips = slashCtrl.animationClips;

        foreach (ClipSpec spec in SlashVfxClips)
        {
            string sheetPath = $"{GraphicsRoot}/{skin}/{spec.relSheetPath}";
            AnimationClip clip = CreateSpriteClip($"{skinAnimDir}/{skin}_vfx_{spec.stateName}.anim", sheetPath, spec.fps, spec.loop);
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

    private static SkinVfxBundle BuildSkinVfxPrefabs(string skin, Material spriteLitMat)
    {
        string dir = $"{VfxPrefabRoot}/{skin}";
        Directory.CreateDirectory(dir);
        bool isVoid = skin == "WindElfWendy";

        return new SkinVfxBundle
        {
            fireballProjectile = CreateBoltPrefab($"{dir}/FireballBolt.prefab", skin, isVoid ? "Spells Anim/012-ball-lv2.png" : "Spells Anim/002-ball.png", spriteLitMat),
            fireballMuzzle = CreatePooledVfxPrefab($"{dir}/FireballMuzzle.prefab", skin, isVoid ? "Spells Anim/013-blast-lv2.png" : "Spells Anim/001-blast.png", 24f, 0.25f, spriteLitMat),
            dashEffect = CreatePooledVfxPrefab($"{dir}/DashEffect.prefab", skin, "Knight/082-dash-effect.png", 24f, 0.25f, spriteLitMat),
            shadowDashEffect = CreatePooledVfxPrefab($"{dir}/ShadowDashEffect.prefab", skin, "Knight/122-shadow-dash-burst.png", 24f, 0.30f, spriteLitMat),
            diveShockwave = CreatePooledVfxPrefab($"{dir}/DiveShockwave.prefab", skin, isVoid ? "Spells Anim/014-quake-2-blast.png" : "Spells Anim/008-quake-blast.png", 22f, 0.35f, spriteLitMat),
            diveMegaWave = CreatePooledVfxPrefab($"{dir}/DiveMegaWave.prefab", skin, "Spells Anim/015-quake-2-mega.png", 22f, 0.40f, spriteLitMat),
            wailBurst = CreatePooledVfxPrefab($"{dir}/WailBurst.prefab", skin, isVoid ? "Spells Anim/020-scream2.png" : "Spells Anim/018-scream1.png", 22f, 0.42f, spriteLitMat),
            focusBurst = CreatePooledVfxPrefab($"{dir}/FocusBurst.prefab", skin, "Light Effects/005-burst-effect.png", 22f, 0.32f, spriteLitMat),
            superDashBurst = CreatePooledVfxPrefab($"{dir}/SuperDashBurst.prefab", skin, "Knight/090-sd-fx-burst.png", 24f, 0.32f, spriteLitMat),
        };
    }

    private static GameObject CreateBoltPrefab(string prefabPath, string skin, string relSheet, Material mat)
    {
        string clipPath = $"{AnimRoot}/{skin}/bolt_{Path.GetFileNameWithoutExtension(relSheet)}.anim";
        AnimationClip clip = CreateSpriteClip(clipPath, $"{GraphicsRoot}/{skin}/{relSheet}", 20f, true);
        AnimatorController ctrl = CreateSingleClipController(prefabPath.Replace(".prefab", ".controller"), clip);

        GameObject go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
        go.layer = LayerMask.NameToLayer("Enemy");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = mat;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 0;
        sr.sprite = LoadFirstSprite($"{GraphicsRoot}/{skin}/{relSheet}");

        Animator anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.55f;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        go.AddComponent<PooledObject>();
        go.AddComponent<LumenDouble_BoltProjectile>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return saved;
    }

    private static GameObject CreatePooledVfxPrefab(string prefabPath, string skin, string relSheet, float fps, float lifetime, Material mat)
    {
        string clipPath = $"{AnimRoot}/{skin}/vfx_{Path.GetFileNameWithoutExtension(relSheet)}.anim";
        AnimationClip clip = CreateSpriteClip(clipPath, $"{GraphicsRoot}/{skin}/{relSheet}", fps, false);
        AnimatorController ctrl = CreateSingleClipController(prefabPath.Replace(".prefab", ".controller"), clip);

        GameObject go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = mat;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 0;
        sr.sprite = LoadFirstSprite($"{GraphicsRoot}/{skin}/{relSheet}");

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

    private static AnimationClip CreateSpriteClip(string clipPath, string sheetPath, float fps, bool loop)
    {
        Sprite[] sprites = LoadSortedSprites(sheetPath);
        AnimationClip clip = new AnimationClip
        {
            name = Path.GetFileNameWithoutExtension(clipPath),
            frameRate = fps
        };

        if (sprites.Length > 0)
        {
            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };
            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe
                {
                    time = i / fps,
                    value = sprites[i]
                };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        }

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, clipPath);
        return clip;
    }

    private static Sprite[] LoadSortedSprites(string sheetPath)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
        return assets
            .OfType<Sprite>()
            .OrderBy(s => ExtractTrailingNumber(s.name))
            .ToArray();
    }

    private static Sprite LoadFirstSprite(string sheetPath)
    {
        Sprite[] all = LoadSortedSprites(sheetPath);
        return all.Length > 0 ? all[0] : null;
    }

    private static int ExtractTrailingNumber(string name)
    {
        int idx = name.LastIndexOf('_');
        if (idx >= 0 && int.TryParse(name.Substring(idx + 1), out int n))
        {
            return n;
        }
        return 0;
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
        SkinVfxBundle vfx)
    {
        LumenDoubleProfileSO p = ScriptableObject.CreateInstance<LumenDoubleProfileSO>();
        p.bossId = bossId;
        p.displayName = displayName;
        p.maxHp = maxHp;
        p.isEchoChallenge = isEchoChallenge;
        p.contactDamage = 1f;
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

        p.fireballProjectilePrefab = vfx.fireballProjectile;
        p.fireballMuzzlePrefab = vfx.fireballMuzzle;
        p.dashEffectPrefab = vfx.dashEffect;
        p.shadowDashEffectPrefab = vfx.shadowDashEffect;
        p.diveShockwavePrefab = vfx.diveShockwave;
        p.diveMegaWavePrefab = vfx.diveMegaWave;
        p.wailBurstPrefab = vfx.wailBurst;
        p.focusBurstPrefab = vfx.focusBurst;
        p.superDashBurstPrefab = vfx.superDashBurst;

        p.slashCue = LoadCue("Assets/Audio/SFX/Combat/Slash_Swing_01.ogg", 0.9f);
        p.dashCue = LoadCue("Assets/Audio/SFX/Player/Player_Dash.ogg", 0.9f);
        p.shadowDashCue = LoadCue("Assets/Audio/SFX/Player/hero_shade_dash_1.ogg", 0.95f);
        p.jumpCue = LoadCue("Assets/Audio/SFX/Player/Player_Jump.ogg", 0.85f);
        p.doubleJumpCue = LoadCue("Assets/Audio/SFX/Player/Player_DoubleJump.ogg", 0.85f);
        p.fireballCue = LoadCue("Assets/Audio/SFX/Spells/Spell_Fireball_Cast.ogg", 0.95f);
        p.diveAnticCue = LoadCue("Assets/Audio/SFX/Spells/Spell_Dive_Antic.ogg", 0.9f);
        p.diveImpactCue = LoadCue(diveTier == Player_Abilities.SpellTier.Upgraded ? "Assets/Audio/SFX/Spells/hero_void_quake_impact.ogg" : "Assets/Audio/SFX/Spells/Spell_Dive_Impact.ogg", 0.95f);
        p.wailCue = LoadCue(wailTier == Player_Abilities.SpellTier.Upgraded ? "Assets/Audio/SFX/Spells/hero_void_scream_spell.ogg" : "Assets/Audio/SFX/Spells/Spell_Scream_Cast.ogg", 0.95f);
        p.bladeArtChargeCue = LoadCue("Assets/Audio/SFX/Player/BladeArt_Charge_Initiate.ogg", 0.8f);
        p.bladeArtReleaseCue = LoadCue("Assets/Audio/SFX/Player/BladeArt_SunderSlash.ogg", 0.95f);
        p.focusCue = LoadCue("Assets/Audio/SFX/Spells/Focus_Heal.ogg", 0.9f);
        p.superDashChargeCue = LoadCue("Assets/Audio/SFX/Spells/SuperDash_Ready.ogg", 0.85f);
        p.superDashBurstCue = LoadCue("Assets/Audio/SFX/Spells/SuperDash_Burst.ogg", 0.95f);

        AssetDatabase.CreateAsset(p, $"{ProfileRoot}/{assetName}.asset");
        return p;
    }

    private static SoundCue LoadCue(string clipPath, float volume)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        return new SoundCue
        {
            clips = clip != null ? new[] { clip } : Array.Empty<AudioClip>(),
            volume = volume,
            pitchMin = 0.96f,
            pitchMax = 1.04f,
            spatial3D = true,
            cooldown = 0.03f
        };
    }

    private static void BuildBossPrefab(
        string prefabName,
        string skin,
        LumenDoubleProfileSO profile,
        AnimatorOverrideController bodyOverride,
        AnimatorOverrideController slashOverride,
        Material spriteLitMat,
        bool isEcho)
    {
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        int interactiveLayer = LayerMask.NameToLayer("Interactive");
        int groundLayer = LayerMask.NameToLayer("Ground");
        int groundNoSlideLayer = LayerMask.NameToLayer("Ground_NoSlide");
        int playerLayer = LayerMask.NameToLayer("Player");

        GameObject root = new GameObject(prefabName);
        root.layer = enemyLayer >= 0 ? enemyLayer : 0;

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        CapsuleCollider2D bodyCol = root.AddComponent<CapsuleCollider2D>();
        bodyCol.offset = new Vector2(0f, -0.2685f);
        bodyCol.size = new Vector2(0.8494f, 1.953f);

        SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = spriteLitMat;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 0;
        sr.sprite = LoadFirstSprite($"{GraphicsRoot}/{skin}/Knight/001-idle.png");

        Animator anim = root.AddComponent<Animator>();
        anim.runtimeAnimatorController = bodyOverride;

        root.AddComponent<Enemy_Health>();
        root.AddComponent<Enemy_ContactDamage>();
        root.AddComponent<Entity_VFX>();
        root.AddComponent<Enemy_Audio>();
        Boss_LumenDouble boss = root.AddComponent<Boss_LumenDouble>();

        // Hitboxes (Z = 0, Layer = Enemy)
        EnemyMeleeHitbox sideHb = CreateHitbox(root.transform, "SideSlashHitbox", new Vector2(1.6f, 0f), new Vector2(2.6f, 1.8f), true);
        EnemyMeleeHitbox upHb = CreateHitbox(root.transform, "UpSlashHitbox", new Vector2(0f, 1.7f), new Vector2(2.2f, 2.2f), true);
        EnemyMeleeHitbox downHb = CreateHitbox(root.transform, "DownSlashHitbox", new Vector2(0f, -1.5f), new Vector2(2.2f, 2.0f), true);
        EnemyMeleeHitbox dashSlashHb = CreateHitbox(root.transform, "DashSlashHitbox", new Vector2(2.4f, 0f), new Vector2(4.2f, 1.8f), true);
        EnemyMeleeHitbox greatSlashHb = CreateHitbox(root.transform, "GreatSlashHitbox", new Vector2(2.1f, 0f), new Vector2(3.8f, 2.8f), true);
        EnemyMeleeHitbox cycloneHb = CreateHitbox(root.transform, "CycloneSlashHitbox", new Vector2(0f, 0f), new Vector2(4.6f, 2.2f), true);
        EnemyMeleeHitbox diveHb = CreateHitbox(root.transform, "DiveShockwaveHitbox", new Vector2(0f, -0.4f), new Vector2(4.4f, 2.2f), false);
        EnemyMeleeHitbox wailHb = CreateHitbox(root.transform, "WailHitbox", new Vector2(0f, 1.5f), new Vector2(4.8f, 4.4f), false);
        EnemyMeleeHitbox superDashHb = CreateHitbox(root.transform, "SuperDashHitbox", new Vector2(0.4f, 0f), new Vector2(1.6f, 1.8f), false);

        Transform fireballOrigin = new GameObject("FireballOrigin").transform;
        fireballOrigin.SetParent(root.transform, false);
        fireballOrigin.localPosition = new Vector3(1.1f, 0f, -0.02f);

        GameObject slashVfxGo = new GameObject("SlashVFX");
        slashVfxGo.transform.SetParent(root.transform, false);
        slashVfxGo.transform.localPosition = new Vector3(1.4f, 0f, -0.01f);
        SpriteRenderer slashSr = slashVfxGo.AddComponent<SpriteRenderer>();
        slashSr.sharedMaterial = spriteLitMat;
        slashSr.sortingLayerName = "Gameplay";
        slashSr.sortingOrder = 0;
        Animator slashAnim = slashVfxGo.AddComponent<Animator>();
        slashAnim.runtimeAnimatorController = slashOverride;
        slashVfxGo.SetActive(false);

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
                markerGo.transform.localPosition = new Vector3(0f, 1.85f, -0.02f);
                marker = markerGo.GetComponent<PromptMarker>();
            }

            SerializedObject eso = new SerializedObject(echoInteractable);
            eso.FindProperty("boss").objectReferenceValue = boss;
            eso.FindProperty("promptMarker").objectReferenceValue = marker;
            eso.FindProperty("promptActionText").stringValue = "CHALLENGE";
            eso.ApplyModifiedPropertiesWithoutUndo();
        }

        // Wire Entity & Boss_LumenDouble SerializedProperties
        SerializedObject bso = new SerializedObject(boss);
        bso.FindProperty("profile").objectReferenceValue = profile;
        bso.FindProperty("echoInteractable").objectReferenceValue = echoInteractable;
        bso.FindProperty("sideSlashHitbox").objectReferenceValue = sideHb;
        bso.FindProperty("upSlashHitbox").objectReferenceValue = upHb;
        bso.FindProperty("downSlashHitbox").objectReferenceValue = downHb;
        bso.FindProperty("dashSlashHitbox").objectReferenceValue = dashSlashHb;
        bso.FindProperty("greatSlashHitbox").objectReferenceValue = greatSlashHb;
        bso.FindProperty("cycloneSlashHitbox").objectReferenceValue = cycloneHb;
        bso.FindProperty("diveShockwaveHitbox").objectReferenceValue = diveHb;
        bso.FindProperty("wailHitbox").objectReferenceValue = wailHb;
        bso.FindProperty("superDashHitbox").objectReferenceValue = superDashHb;
        bso.FindProperty("fireballOrigin").objectReferenceValue = fireballOrigin;
        bso.FindProperty("slashVfxAnim").objectReferenceValue = slashAnim;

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

    private static void WirePlayerAndMarrowDuelistPrefabs()
    {
        // 1. Wire Player.prefab: nailClashVfxPrefab & parryCue
        string playerPath = "Assets/Prefabs/Player.prefab";
        GameObject playerRoot = PrefabUtility.LoadPrefabContents(playerPath);
        if (playerRoot != null)
        {
            Player_VFX pvfx = playerRoot.GetComponent<Player_VFX>();
            GameObject clashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/NailClash_VFX.prefab");
            if (pvfx != null && clashPrefab != null)
            {
                SerializedObject so = new SerializedObject(pvfx);
                so.FindProperty("nailClashVfxPrefab").objectReferenceValue = clashPrefab;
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

            PrefabUtility.SaveAsPrefabAsset(playerRoot, playerPath);
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }

        // 2. Wire Enemy_MarrowDuelist.prefab: canBeParried = true on meleeHitbox and stompHitbox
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
