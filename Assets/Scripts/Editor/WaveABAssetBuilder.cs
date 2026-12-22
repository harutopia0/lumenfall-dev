using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Lumenfall.Core;

/// <summary>
/// Batchmode-capable Editor builder that generates and wires all Wave A &amp; Wave B assets:
/// 14 fantasy icons, <see cref="AbilityCatalogSO"/>, 16 modded Player collect clips,
/// <c>Player.controller</c> states, <c>Player.prefab</c> refs, <c>Core_Persistent.unity</c> UI canvases,
/// starter dialogue assets, and all 15 new VFX/World Prefabs.
/// </summary>
public static class WaveABAssetBuilder
{
    private const string IconsDir = "Assets/Graphics/UI/AbilityIcons";
    private const string CatalogPath = "Assets/Data/AbilityCatalog.asset";
    private const string DialoguesDir = "Assets/Data/Dialogues";
    private const string PlayerAnimDir = "Assets/Animations/Player";
    private const string PlayerControllerPath = "Assets/Animations/AnimatorControllers/Player.controller";
    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private const string CorePersistentPath = "Assets/Scenes/Core_Persistent.unity";
    private const string VfxPrefabsDir = "Assets/Prefabs/VFX";
    private const string WorldPrefabsDir = "Assets/Prefabs/World/Interactables";

    private const string BoldFontPath = "Assets/Fonts/MiSans/MiSansLatin-Bold SDF.asset";
    private const string SemiboldFontPath = "Assets/Fonts/MiSans/MiSansLatin-Semibold SDF.asset";
    private const string AdditiveMatPath = "Assets/Materials/Spell_Additive_Mat.mat";
    private const string PromptMarkerPrefabPath = "Assets/Prefabs/UI/WorldPromptMarker.prefab";
    private const string LumenOrbPrefabPath = "Assets/Prefabs/VFX/LumenOrb_VFX.prefab";

    [MenuItem("Lumenfall/Build Wave A & B Assets")]
    public static void BuildAllFromMenu()
    {
        BuildAllInternal();
        Debug.Log("[WaveABAssetBuilder] Completed Wave A & B asset build.");
    }

    public static void BuildAllFromBatchmode()
    {
        try
        {
            BuildAllInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[WaveABAssetBuilder] Batchmode build succeeded.");
        }
        catch (Exception ex)
        {
            Debug.LogError("[WaveABAssetBuilder] Batchmode build failed: " + ex);
            EditorApplication.Exit(1);
        }
    }

    private static void BuildAllInternal()
    {
        EnsureFolder("Assets/Data");
        EnsureFolder(DialoguesDir);
        EnsureFolder(PlayerAnimDir);
        EnsureFolder(VfxPrefabsDir);
        EnsureFolder(WorldPrefabsDir);

        ConfigureCustomIcons();
        AbilityCatalogSO catalog = BuildAbilityCatalog();
        BuildStarterDialogues();

        BuildCollectAnimationsAndController();

        GameObject spellOrbPrefab = BuildSpellGetOrbPrefab();
        GameObject turretProjPrefab = BuildTurretProjectilePrefab();

        WirePlayerPrefab(catalog, spellOrbPrefab);
        WireCorePersistentCanvases();

        BuildWorldInteractablePrefabs(catalog, turretProjPrefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void EnsureFolder(string assetFolder)
    {
        string[] parts = assetFolder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }

    private static void ConfigureCustomIcons()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { IconsDir });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }
            if (changed)
            {
                importer.SaveAndReimport();
            }
        }
    }

    private static Sprite LoadIcon(AbilityId id)
    {
        string path = $"{IconsDir}/Icon_{id}.png";
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static AbilityCatalogSO BuildAbilityCatalog()
    {
        AbilityCatalogSO catalog = AssetDatabase.LoadAssetAtPath<AbilityCatalogSO>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<AbilityCatalogSO>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        Color windCyan = new Color(0.38f, 0.90f, 1.00f, 1f);
        Color voidCrimson = new Color(0.88f, 0.25f, 0.45f, 1f);
        Color briarGreen = new Color(0.35f, 0.90f, 0.56f, 1f);
        Color seraphWhite = new Color(0.75f, 0.97f, 1.00f, 1f);
        Color crystalPink = new Color(0.92f, 0.45f, 1.00f, 1f);
        Color lumenWhite = new Color(0.92f, 0.96f, 1.00f, 1f);
        Color bladeGold = new Color(1.00f, 0.82f, 0.38f, 1f);

        AbilityDisplayData[] entries = new[]
        {
            MakeEntry(AbilityId.GaleStep, "Gale Step", "MOVEMENT ABILITY",
                "Channel a burst of condensed wind to dash swiftly across gaps and evade incoming strikes.",
                "Press DASH to surge forward", AbilityAcquireStyle.NormalItem, windCyan, windCyan, AbilityId.None),

            MakeEntry(AbilityId.UmbralVeil, "Umbral Veil", "MOVEMENT UPGRADE",
                "Cloak your dash in abyssal shadow, passing harmlessly through enemies, projectiles, and shadow barriers.",
                "DASH while Veil is charged to phase through hazards", AbilityAcquireStyle.NormalItem, voidCrimson, voidCrimson, AbilityId.GaleStep),

            MakeEntry(AbilityId.BriarGrip, "Briar Grip", "MOVEMENT ABILITY",
                "Cling to vertical stone and bone surfaces, then kick off to scale towering shafts.",
                "Slide against a wall and press JUMP to leap", AbilityAcquireStyle.NormalItem, briarGreen, briarGreen, AbilityId.None),

            MakeEntry(AbilityId.SeraphWings, "Seraph Wings", "MOVEMENT ABILITY",
                "Unfurl ethereal wings mid-air to perform a second upward leap above perilous chasms.",
                "Press JUMP again while airborne", AbilityAcquireStyle.SeraphWings, seraphWhite, seraphWhite, AbilityId.None),

            MakeEntry(AbilityId.AstralSurge, "Astral Surge", "MOVEMENT ABILITY",
                "Focus crystalline energy to rocket horizontally across vast caverns until impact or manual brake.",
                "Hold SUPER DASH on ground or wall, then release", AbilityAcquireStyle.CrystalSurge, crystalPink, crystalPink, AbilityId.None),

            MakeEntry(AbilityId.LumenBolt, "Lumen Bolt", "ARCANE SPELL",
                "Project a concentrated sphere of pure Lumen forward, piercing foes from afar.",
                "Press CAST to fire (costs 33 Lumen)", AbilityAcquireStyle.MagicalSpell, lumenWhite, lumenWhite, AbilityId.None),

            MakeEntry(AbilityId.EclipseLance, "Eclipse Lance", "SPELL UPGRADE",
                "Condense shadow into a ferocious void lance that tears through multiple foes with heightened force.",
                "Press CAST to unleash Eclipse Lance", AbilityAcquireStyle.MagicalSpell, voidCrimson, voidCrimson, AbilityId.LumenBolt),

            MakeEntry(AbilityId.StarfallSlam, "Starfall Slam", "ARCANE SPELL",
                "Plunge downward with crushing force, shattering fragile floors and erupting on impact.",
                "Hold DOWN + press CAST", AbilityAcquireStyle.MagicalSpell, lumenWhite, lumenWhite, AbilityId.None),

            MakeEntry(AbilityId.AbyssalCataclysm, "Abyssal Cataclysm", "SPELL UPGRADE",
                "Descend in an abyssal vortex that unleashes twin void shockwaves upon striking the earth.",
                "Hold DOWN + press CAST", AbilityAcquireStyle.MagicalSpell, voidCrimson, voidCrimson, AbilityId.StarfallSlam),

            MakeEntry(AbilityId.AstralWail, "Astral Wail", "ARCANE SPELL",
                "Release a resonant upward cry of Lumen that blasts airborne enemies and cracked ceilings above.",
                "Hold UP + press CAST", AbilityAcquireStyle.MagicalSpell, lumenWhite, lumenWhite, AbilityId.None),

            MakeEntry(AbilityId.VoidTempest, "Void Tempest", "SPELL UPGRADE",
                "Summon a howling abyssal maelstrom overhead, striking relentlessly with darkened fury.",
                "Hold UP + press CAST", AbilityAcquireStyle.VoidScream, voidCrimson, voidCrimson, AbilityId.AstralWail),

            MakeEntry(AbilityId.SunderSlash, "Sunder Slash", "BLADE ART",
                "Focus your blade's edge into a single devastating arc that cleaves through armored foes.",
                "Hold ATTACK until charged, then release", AbilityAcquireStyle.NormalItem, bladeGold, bladeGold, AbilityId.None),

            MakeEntry(AbilityId.GaleRend, "Gale Rend", "BLADE ART",
                "Unleash a lunging crescent strike at the end of a dash, extending your reach across the arena.",
                "Hold ATTACK until charged, DASH, then release", AbilityAcquireStyle.NormalItem, bladeGold, bladeGold, AbilityId.None),

            MakeEntry(AbilityId.TempestWhirl, "Tempest Whirl", "BLADE ART",
                "Spin in a relentless whirlwind of steel; tap Attack repeatedly to extend the tempest.",
                "Hold UP/DOWN + release charged ATTACK; tap ATTACK to extend", AbilityAcquireStyle.NormalItem, bladeGold, bladeGold, AbilityId.None),
        };

        catalog.SetEntries(entries);
        EditorUtility.SetDirty(catalog);
        return catalog;
    }

    private static AbilityDisplayData MakeEntry(
        AbilityId id,
        string name,
        string category,
        string desc,
        string hint,
        AbilityAcquireStyle style,
        Color orbTint,
        Color flashTint,
        AbilityId prereq)
    {
        return new AbilityDisplayData
        {
            id = id,
            displayName = name,
            categoryLabel = category,
            description = desc,
            controlHint = hint,
            icon = LoadIcon(id),
            acquireStyle = style,
            orbTintColor = orbTint,
            flashColor = flashTint,
            prerequisiteAbility = prereq
        };
    }

    private static void BuildStarterDialogues()
    {
        CreateOrUpdateDialogue(
            $"{DialoguesDir}/Dialogue_RibhavenElder.asset",
            "Elder of Ribhaven",
            new[]
            {
                "Mind the great bone lift beside me, traveler. Its chains still answer a sharp strike of your blade.",
                "Below these ribs lie echoes of those who guarded the sanctum long before the stillness fell."
            });

        CreateOrUpdateDialogue(
            $"{DialoguesDir}/Dialogue_RibhavenCantor.asset",
            "Cantor of the Nave",
            new[]
            {
                "Your footsteps carry the faint hum of Lumen... yet your voice has not learned to rise.",
                "Take this resonance. Let your cry shatter the brittle vaults above when you strike skyward."
            });
    }

    private static void CreateOrUpdateDialogue(string path, string speaker, string[] pages)
    {
        DialogueSequenceAsset asset = AssetDatabase.LoadAssetAtPath<DialogueSequenceAsset>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<DialogueSequenceAsset>();
            AssetDatabase.CreateAsset(asset, path);
        }
        asset.Configure(speaker, pages);
        EditorUtility.SetDirty(asset);
    }

    private static void BuildCollectAnimationsAndController()
    {
        var specs = new (string clipName, string stateName, string sheetPath, float fps, bool loop)[]
        {
            ("playerCollectNormal1", "CollectNormal1", "Assets/Graphics/Player/Knight/031-collect-normal-1.png", 12f, false),
            ("playerCollectNormal2", "CollectNormal2", "Assets/Graphics/Player/Knight/032-collect-normal-2.png", 12f, true),
            ("playerCollectNormal3", "CollectNormal3", "Assets/Graphics/Player/Knight/033-collect-normal-3.png", 12f, false),
            ("playerCollectStandToIdle", "CollectStandToIdle", "Assets/Graphics/Player/Knight/199-collect-stand-to-idle.png", 15f, false),
            ("playerCollectMagical1", "CollectMagical1", "Assets/Graphics/Player/Knight/028-collect-magical-1.png", 12f, false),
            ("playerCollectMagical2", "CollectMagical2", "Assets/Graphics/Player/Knight/029-collect-magical-2.png", 12f, true),
            ("playerCollectMagical3", "CollectMagical3", "Assets/Graphics/Player/Knight/030-collect-magical-3.png", 12f, false),
            ("playerCollectMagical3b", "CollectMagical3b", "Assets/Graphics/Player/Knight/139-collect-magical-3b.png", 12f, false),
            ("playerCollectMagicalFall", "CollectMagicalFall", "Assets/Graphics/Player/Knight/063-collect-magical-fall.png", 12f, true),
            ("playerCollectMagicalLand", "CollectMagicalLand", "Assets/Graphics/Player/Knight/064-collect-magical-land.png", 10f, false),
            ("playerCollectSeraphLand", "CollectSeraphLand", "Assets/Graphics/Player/Knight/169-dj-get-land.png", 12f, false),
            ("playerCollectSurge1", "CollectSurge1", "Assets/Graphics/Player/Knight/141-collect-sd-1.png", 12f, false),
            ("playerCollectSurge2", "CollectSurge2", "Assets/Graphics/Player/Knight/142-collect-sd-2.png", 12f, false),
            ("playerCollectSurge3", "CollectSurge3", "Assets/Graphics/Player/Knight/143-collect-sd-3.png", 12f, true),
            ("playerCollectSurge4", "CollectSurge4", "Assets/Graphics/Player/Knight/144-collect-sd-4.png", 15f, false),
            ("playerCollectVoidTempest", "CollectVoidTempest", "Assets/Graphics/Player/Knight/074-scream-2-get.png", 12f, false),
        };

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
        if (controller == null)
        {
            throw new InvalidOperationException("Missing Player.controller at " + PlayerControllerPath);
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idleState = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Idle" || s.name == "playerIdle");

        foreach (var spec in specs)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(spec.sheetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal)
                .ToArray();

            if (sprites.Length == 0)
            {
                throw new InvalidOperationException("No sliced sprites found in " + spec.sheetPath);
            }

            string clipPath = $"{PlayerAnimDir}/{spec.clipName}.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            clip.frameRate = spec.fps;
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = spec.loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = string.Empty,
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i / spec.fps,
                    value = sprites[i]
                };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            EditorUtility.SetDirty(clip);

            AnimatorState state = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == spec.stateName);
            if (state == null)
            {
                state = sm.AddState(spec.stateName);
            }
            state.motion = clip;

            if (idleState != null && !state.transitions.Any(t => t.destinationState == idleState))
            {
                AnimatorStateTransition toIdle = state.AddTransition(idleState);
                toIdle.hasExitTime = false;
                toIdle.duration = 0f;
                toIdle.AddCondition(AnimatorConditionMode.If, 0f, "idle");
            }
        }

        EditorUtility.SetDirty(controller);
    }

    private static GameObject BuildSpellGetOrbPrefab()
    {
        string path = $"{VfxPrefabsDir}/SpellGetOrb_VFX.prefab";
        GameObject root = new GameObject("SpellGetOrb_VFX");

        SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = GetBuiltinKnobSprite();
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 15;
        Material addMat = AssetDatabase.LoadAssetAtPath<Material>(AdditiveMatPath);
        if (addMat != null) sr.sharedMaterial = addMat;

        TrailRenderer trail = root.AddComponent<TrailRenderer>();
        trail.time = 0.22f;
        trail.startWidth = 0.28f;
        trail.endWidth = 0.01f;
        trail.emitting = false;
        trail.sortingLayerName = "Gameplay";
        trail.sortingOrder = 14;
        if (addMat != null) trail.sharedMaterial = addMat;

        root.AddComponent<PooledObject>();
        root.AddComponent<SpellGetOrbVFX>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static GameObject BuildTurretProjectilePrefab()
    {
        string path = $"{VfxPrefabsDir}/PracticeTurret_Projectile.prefab";
        GameObject root = new GameObject("PracticeTurret_Projectile");
        root.layer = LayerMask.NameToLayer("Enemy");

        SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = GetBuiltinKnobSprite();
        sr.color = new Color(1f, 0.42f, 0.35f, 0.95f);
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 12;
        Material addMat = AssetDatabase.LoadAssetAtPath<Material>(AdditiveMatPath);
        if (addMat != null) sr.sharedMaterial = addMat;

        CircleCollider2D col = root.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.32f;

        root.AddComponent<PooledObject>();
        root.AddComponent<PracticeTurretProjectile>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static void WirePlayerPrefab(AbilityCatalogSO catalog, GameObject spellOrbPrefab)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            SerializedObject so = new SerializedObject(root.GetComponent<Player>());
            so.FindProperty("abilityCatalog").objectReferenceValue = catalog;
            so.FindProperty("spellGetOrbVfxPrefab").objectReferenceValue = spellOrbPrefab;
            AssignSoundCue(so.FindProperty("acquireNormalStartCue"), "Assets/Audio/SFX/World/shiny_item_pickup.ogg", 0.9f, 1f, false);
            AssignSoundCue(so.FindProperty("acquireSpellStartCue"), "Assets/Audio/SFX/World/spell_pickup_pickup.ogg", 0.95f, 1f, false);
            AssignSoundCue(so.FindProperty("acquireShadowStartCue"), "Assets/Audio/SFX/World/dark_spell_absorb.ogg", 0.95f, 1f, false);
            AssignSoundCue(so.FindProperty("acquireOrbPickupCue"), "Assets/Audio/SFX/World/dream_orb_pickup.ogg", 0.45f, 1f, true);
            AssignSoundCue(so.FindProperty("acquireFinalBoomCue"), "Assets/Audio/SFX/World/spell_pickup_final_boom.ogg", 0.95f, 1f, false);
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireCorePersistentCanvases()
    {
        Scene scene = EditorSceneManager.OpenScene(CorePersistentPath, OpenSceneMode.Single);
        TMP_FontAsset boldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BoldFontPath);
        TMP_FontAsset semiboldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SemiboldFontPath);

        BuildOrReplaceAbilityAcquireCanvas(scene, boldFont, semiboldFont);
        BuildOrReplaceDialogueCanvas(scene, boldFont, semiboldFont);

        EditorSceneManager.SaveScene(scene);
    }

    private static void BuildOrReplaceAbilityAcquireCanvas(Scene scene, TMP_FontAsset boldFont, TMP_FontAsset semiboldFont)
    {
        GameObject existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Canvas_AbilityAcquire");
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

        GameObject canvasGo = new GameObject("Canvas_AbilityAcquire");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 95;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasGo.AddComponent<GraphicRaycaster>();

        CanvasGroup cg = canvasGo.AddComponent<CanvasGroup>();
        AbilityAcquirePopupController ctrl = canvasGo.AddComponent<AbilityAcquirePopupController>();

        GameObject content = CreatePanel("ContentRoot", canvasGo.transform, new Color(0.03f, 0.04f, 0.07f, 0.84f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        GameObject card = CreatePanel("Card", content.transform, new Color(0.07f, 0.09f, 0.14f, 0.94f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460f, -310f), new Vector2(460f, 310f));

        GameObject glowGo = CreatePanel("IconGlow", card.transform, new Color(1f, 1f, 1f, 0.35f),
            new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), new Vector2(-120f, -120f), new Vector2(120f, 120f));
        Image glowImg = glowGo.GetComponent<Image>();
        glowImg.sprite = GetBuiltinKnobSprite();

        GameObject iconGo = CreatePanel("Icon", card.transform, Color.white,
            new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), new Vector2(-95f, -95f), new Vector2(95f, 95f));
        Image iconImg = iconGo.GetComponent<Image>();

        TMP_Text catText = CreateTmp("CategoryText", card.transform, semiboldFont, 22f, new Color(0.75f, 0.86f, 1f, 0.9f),
            new Vector2(0.1f, 0.48f), new Vector2(0.9f, 0.55f), TextAlignmentOptions.Center);
        TMP_Text titleText = CreateTmp("TitleText", card.transform, boldFont, 48f, Color.white,
            new Vector2(0.08f, 0.37f), new Vector2(0.92f, 0.48f), TextAlignmentOptions.Center);
        TMP_Text descText = CreateTmp("DescriptionText", card.transform, semiboldFont, 25f, new Color(0.88f, 0.91f, 0.96f, 0.95f),
            new Vector2(0.1f, 0.21f), new Vector2(0.9f, 0.36f), TextAlignmentOptions.Center);
        TMP_Text hintText = CreateTmp("ControlHintText", card.transform, boldFont, 23f, new Color(1f, 0.88f, 0.55f, 1f),
            new Vector2(0.1f, 0.12f), new Vector2(0.9f, 0.20f), TextAlignmentOptions.Center);
        TMP_Text continueText = CreateTmp("ContinuePromptText", card.transform, semiboldFont, 20f, new Color(0.85f, 0.92f, 1f, 0.85f),
            new Vector2(0.1f, 0.03f), new Vector2(0.9f, 0.10f), TextAlignmentOptions.Center);

        ctrl.ConfigureReferences(cg, content, iconImg, glowImg, catText, titleText, descText, hintText, continueText);

        SoundCue openCue = MakeSoundCue("Assets/Audio/SFX/UI/spell_information_screen.ogg", 0.9f, 1f, false);
        SoundCue confirmCue = MakeSoundCue("Assets/Audio/SFX/UI/ui_button_confirm.ogg", 0.85f, 1f, false);
        ctrl.ConfigureAudio(openCue, confirmCue);
    }

    private static void BuildOrReplaceDialogueCanvas(Scene scene, TMP_FontAsset boldFont, TMP_FontAsset semiboldFont)
    {
        GameObject existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Canvas_Dialogue");
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

        GameObject canvasGo = new GameObject("Canvas_Dialogue");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasGo.AddComponent<GraphicRaycaster>();

        CanvasGroup cg = canvasGo.AddComponent<CanvasGroup>();
        DialogueBoxController ctrl = canvasGo.AddComponent<DialogueBoxController>();

        GameObject boxRoot = CreatePanel("DialogueBox", canvasGo.transform, new Color(0.05f, 0.07f, 0.11f, 0.92f),
            new Vector2(0.16f, 0.06f), new Vector2(0.84f, 0.30f), Vector2.zero, Vector2.zero);

        TMP_Text speakerText = CreateTmp("SpeakerName", boxRoot.transform, boldFont, 30f, new Color(1f, 0.88f, 0.56f, 1f),
            new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.92f), TextAlignmentOptions.Left);
        TMP_Text bodyText = CreateTmp("BodyText", boxRoot.transform, semiboldFont, 27f, Color.white,
            new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.70f), TextAlignmentOptions.TopLeft);
        TMP_Text hintText = CreateTmp("ContinueHint", boxRoot.transform, semiboldFont, 19f, new Color(0.78f, 0.88f, 1f, 0.85f),
            new Vector2(0.55f, 0.04f), new Vector2(0.96f, 0.18f), TextAlignmentOptions.Right);
        hintText.text = "PRESS ATTACK / ENTER TO CONTINUE";

        ctrl.ConfigureReferences(cg, boxRoot, speakerText, bodyText, hintText);
        ctrl.ConfigureAudio(MakeSoundCue("Assets/Audio/SFX/UI/ui_button_confirm.ogg", 0.75f, 1f, false));
    }

    private static void BuildWorldInteractablePrefabs(AbilityCatalogSO catalog, GameObject turretProjPrefab)
    {
        TMP_FontAsset boldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BoldFontPath);
        GameObject promptPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PromptMarkerPrefabPath);
        GameObject lumenOrbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LumenOrbPrefabPath);
        Material addMat = AssetDatabase.LoadAssetAtPath<Material>(AdditiveMatPath);

        BuildAbilityPickupPrefab(catalog, promptPrefab, boldFont, addMat);
        BuildAbilityGatePrefab();
        BuildFountainLockSwitchPrefab();
        BuildFountainGatePrefab();
        BuildPrismBeamPrefabs(addMat);
        BuildPrismMirrorPrefab();
        BuildPrismMirrorBellPrefab();
        BuildPrismCrystalReceiverPrefab();
        BuildPracticeTurretPrefab(turretProjPrefab);
        BuildVeilHedgePrefab();
        BuildWorldChestPrefab(lumenOrbPrefab);
        BuildNpcInteractablePrefab(catalog, promptPrefab);
    }

    private static void BuildAbilityPickupPrefab(AbilityCatalogSO catalog, GameObject promptPrefab, TMP_FontAsset boldFont, Material addMat)
    {
        GameObject root = new GameObject("AbilityPickup_Pedestal");
        root.layer = LayerMask.NameToLayer("Interactive");
        BoxCollider2D trig = root.AddComponent<BoxCollider2D>();
        trig.isTrigger = true;
        trig.size = new Vector2(2.2f, 2.4f);

        root.AddComponent<PersistentBoolItem>();

        GameObject orbVis = new GameObject("ActiveOrbVisual");
        orbVis.transform.SetParent(root.transform, false);
        orbVis.transform.localPosition = new Vector3(0f, 0.85f, 0f);
        SpriteRenderer orbSr = orbVis.AddComponent<SpriteRenderer>();
        orbSr.sprite = GetBuiltinKnobSprite();
        orbSr.sortingLayerName = "Gameplay";
        orbSr.sortingOrder = 10;
        if (addMat != null) orbSr.sharedMaterial = addMat;

        GameObject warnIconGo = new GameObject("MissingPrereqIcon");
        warnIconGo.transform.SetParent(root.transform, false);
        warnIconGo.transform.localPosition = new Vector3(0f, 2.0f, 0f);
        warnIconGo.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
        SpriteRenderer warnSr = warnIconGo.AddComponent<SpriteRenderer>();
        warnSr.sortingLayerName = "Gameplay";
        warnSr.sortingOrder = 20;
        warnIconGo.SetActive(false);

        GameObject warnLabelGo = new GameObject("MissingPrereqLabel");
        warnLabelGo.transform.SetParent(root.transform, false);
        warnLabelGo.transform.localPosition = new Vector3(0f, 2.65f, 0f);
        TextMeshPro warnTmp = warnLabelGo.AddComponent<TextMeshPro>();
        warnTmp.font = boldFont;
        warnTmp.fontSize = 3.2f;
        warnTmp.alignment = TextAlignmentOptions.Center;
        warnTmp.color = new Color(1f, 0.72f, 0.55f, 1f);
        warnLabelGo.SetActive(false);

        PromptMarker marker = null;
        if (promptPrefab != null)
        {
            GameObject pmGo = (GameObject)PrefabUtility.InstantiatePrefab(promptPrefab, root.transform);
            pmGo.transform.localPosition = new Vector3(0f, 1.9f, 0f);
            marker = pmGo.GetComponent<PromptMarker>();
        }

        AbilityPickup pickup = root.AddComponent<AbilityPickup>();
        SerializedObject so = new SerializedObject(pickup);
        so.FindProperty("catalog").objectReferenceValue = catalog;
        so.FindProperty("promptMarker").objectReferenceValue = marker;
        so.FindProperty("activeOrbVisual").objectReferenceValue = orbVis;
        so.FindProperty("iconPreviewRenderer").objectReferenceValue = orbSr;
        so.FindProperty("missingPrereqIconRenderer").objectReferenceValue = warnSr;
        so.FindProperty("missingPrereqLabel").objectReferenceValue = warnTmp;
        so.FindProperty("triggerCollider").objectReferenceValue = trig;
        AssignSoundCue(so.FindProperty("rejectCue"), "Assets/Audio/SFX/UI/ui_option_click.ogg", 0.85f, 1f, false);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root, $"{WorldPrefabsDir}/AbilityPickup_Pedestal.prefab");
    }

    private static void BuildAbilityGatePrefab()
    {
        GameObject root = new GameObject("AbilityGate");
        root.layer = LayerMask.NameToLayer("Ground");
        BoxCollider2D col = root.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.4f, 5f);

        GameObject visual = CreateSpriteVisual("GateVisual", root.transform, new Vector2(1.4f, 5f), new Color(0.28f, 0.34f, 0.42f, 1f));
        root.AddComponent<PersistentBoolItem>();

        AbilityGate gate = root.AddComponent<AbilityGate>();
        SerializedObject so = new SerializedObject(gate);
        so.FindProperty("gateVisualRoot").objectReferenceValue = visual.transform;
        AssignSoundCue(so.FindProperty("openSoundCue"), "Assets/Audio/SFX/World/ShortcutGate_Open.ogg", 0.9f, 1f, true);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root, $"{WorldPrefabsDir}/AbilityGate.prefab");
    }

    private static void BuildFountainLockSwitchPrefab()
    {
        GameObject root = new GameObject("FountainLockSwitch");
        root.layer = LayerMask.NameToLayer("Interactive");
        BoxCollider2D col = root.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2f, 3f);

        GameObject visA = CreateSpriteVisual("StateAVisual", root.transform, new Vector2(1.5f, 2.5f), new Color(0.25f, 0.85f, 0.72f, 1f));
        GameObject visB = CreateSpriteVisual("StateBVisual", root.transform, new Vector2(1.5f, 2.5f), new Color(1f, 0.82f, 0.30f, 1f));
        visB.SetActive(false);

        FountainLockSwitch sw = root.AddComponent<FountainLockSwitch>();
        SerializedObject so = new SerializedObject(sw);
        so.FindProperty("stateAVisual").objectReferenceValue = visA;
        so.FindProperty("stateBVisual").objectReferenceValue = visB;
        AssignSoundCue(so.FindProperty("toggleSoundCue"), "Assets/Audio/SFX/World/water_splash.ogg", 0.9f, 1f, true);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root, $"{WorldPrefabsDir}/FountainLockSwitch.prefab");
    }

    private static void BuildFountainGatePrefab()
    {
        GameObject root = new GameObject("FountainGate");
        root.layer = LayerMask.NameToLayer("Ground");
        BoxCollider2D col = root.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.4f, 5f);

        GameObject visual = CreateSpriteVisual("GateVisual", root.transform, new Vector2(1.4f, 5f), new Color(0.22f, 0.56f, 0.62f, 1f));

        FountainGate gate = root.AddComponent<FountainGate>();
        SerializedObject so = new SerializedObject(gate);
        so.FindProperty("gateVisualRoot").objectReferenceValue = visual.transform;
        AssignSoundCue(so.FindProperty("moveCue"), "Assets/Audio/SFX/World/ShortcutGate_Open.ogg", 0.85f, 1f, true);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root, $"{WorldPrefabsDir}/FountainGate.prefab");
    }

    private static void BuildPrismBeamPrefabs(Material addMat)
    {
        CreatePrismBeamPrefab($"{WorldPrefabsDir}/PrismBeam_Puzzle.prefab", "PrismBeam_Puzzle", PrismBeamEmitter.PrismBeamMode.ContinuousPuzzle, addMat);
        CreatePrismBeamPrefab($"{WorldPrefabsDir}/PrismBeam_TimedHazard.prefab", "PrismBeam_TimedHazard", PrismBeamEmitter.PrismBeamMode.TimedHazard, addMat);
    }

    private static void CreatePrismBeamPrefab(string path, string goName, PrismBeamEmitter.PrismBeamMode mode, Material addMat)
    {
        GameObject root = new GameObject(goName);
        LineRenderer lr = root.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.sortingLayerName = "Gameplay";
        lr.sortingOrder = 14;
        if (addMat != null) lr.sharedMaterial = addMat;

        PrismBeamEmitter emitter = root.AddComponent<PrismBeamEmitter>();
        SerializedObject so = new SerializedObject(emitter);
        so.FindProperty("mode").enumValueIndex = (int)mode;
        so.FindProperty("lineRenderer").objectReferenceValue = lr;
        AssignSoundCue(so.FindProperty("fireCue"), "Assets/Audio/SFX/World/crystal_flyer_shoot.ogg", 0.75f, 1f, true);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root, path);
    }

    private static void BuildPrismMirrorPrefab()
    {
        GameObject root = new GameObject("PrismMirror");
        root.layer = LayerMask.NameToLayer("Interactive");
        BoxCollider2D col = root.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.4f, 1.4f);

        root.AddComponent<PersistentBoolItem>();
        GameObject visual = CreateSpriteVisual("MirrorVisual", root.transform, new Vector2(1.2f, 0.35f), new Color(0.8f, 0.95f, 1f, 1f));

        PrismMirror mirror = root.AddComponent<PrismMirror>();
        SerializedObject so = new SerializedObject(mirror);
        so.FindProperty("mirrorVisual").objectReferenceValue = visual.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root, $"{WorldPrefabsDir}/PrismMirror.prefab");
    }

    private static void BuildPrismMirrorBellPrefab()
    {
        GameObject root = new GameObject("PrismMirror_Bell");
        root.layer = LayerMask.NameToLayer("Interactive");
        BoxCollider2D col = root.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.4f, 1.6f);

        GameObject visual = CreateSpriteVisual("BellVisual", root.transform, new Vector2(0.9f, 1.2f), new Color(0.95f, 0.85f, 0.45f, 1f));

        PrismMirrorBell bell = root.AddComponent<PrismMirrorBell>();
        SerializedObject so = new SerializedObject(bell);
        so.FindProperty("bellVisual").objectReferenceValue = visual.transform;
        AssignSoundCue(so.FindProperty("bellHitCue"), "Assets/Audio/SFX/World/bell_hit.ogg", 0.9f, 1f, true);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root, $"{WorldPrefabsDir}/PrismMirror_Bell.prefab");
    }

    private static void BuildPrismCrystalReceiverPrefab()
    {
        GameObject root = new GameObject("PrismCrystalReceiver");
        root.layer = LayerMask.NameToLayer("Interactive");
        BoxCollider2D col = root.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.6f, 1.6f);

        root.AddComponent<PersistentBoolItem>();
        GameObject visual = CreateSpriteVisual("CrystalVisual", root.transform, new Vector2(1.1f, 1.4f), new Color(0.55f, 0.85f, 1f, 0.9f));

        PrismCrystalReceiver receiver = root.AddComponent<PrismCrystalReceiver>();
        SerializedObject so = new SerializedObject(receiver);
        so.FindProperty("crystalRenderer").objectReferenceValue = visual.GetComponent<SpriteRenderer>();
        AssignSoundCue(so.FindProperty("solvedCue"), "Assets/Audio/SFX/World/crystal_break_1.ogg", 0.95f, 1f, true);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root, $"{WorldPrefabsDir}/PrismCrystalReceiver.prefab");
    }

    private static void BuildPracticeTurretPrefab(GameObject turretProjPrefab)
    {
        GameObject root = new GameObject("PracticeTurret");
        CreateSpriteVisual("TurretVisual", root.transform, new Vector2(1.1f, 1.1f), new Color(0.45f, 0.25f, 0.35f, 1f));

        PracticeTurret turret = root.AddComponent<PracticeTurret>();
        SerializedObject so = new SerializedObject(turret);
        so.FindProperty("projectilePrefab").objectReferenceValue = turretProjPrefab;
        AssignSoundCue(so.FindProperty("shootCue"), "Assets/Audio/SFX/World/crystal_flyer_shoot.ogg", 0.65f, 1f, true);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root, $"{WorldPrefabsDir}/PracticeTurret.prefab");
    }

    private static void BuildVeilHedgePrefab()
    {
        GameObject root = new GameObject("VeilHedge");
        root.layer = LayerMask.NameToLayer("Enemy");

        BoxCollider2D solidCol = root.AddComponent<BoxCollider2D>();
        solidCol.isTrigger = false;
        solidCol.size = new Vector2(1.6f, 5f);

        BoxCollider2D passTrig = root.AddComponent<BoxCollider2D>();
        passTrig.isTrigger = true;
        passTrig.size = new Vector2(2.2f, 5f);

        CreateSpriteVisual("HedgeVisual", root.transform, new Vector2(1.6f, 5f), new Color(0.10f, 0.08f, 0.14f, 0.95f));

        VeilHedge hedge = root.AddComponent<VeilHedge>();
        SerializedObject so = new SerializedObject(hedge);
        so.FindProperty("blockingCollider").objectReferenceValue = solidCol;
        so.FindProperty("passDetectorTrigger").objectReferenceValue = passTrig;
        AssignSoundCue(so.FindProperty("passThroughCue"), "Assets/Audio/SFX/World/VeilGate_PassThrough.ogg", 0.9f, 1f, true);
        AssignSoundCue(so.FindProperty("repelCue"), "Assets/Audio/SFX/World/VeilGate_Repel.ogg", 0.9f, 1f, true);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root, $"{WorldPrefabsDir}/VeilHedge.prefab");
    }

    private static void BuildWorldChestPrefab(GameObject lumenOrbPrefab)
    {
        GameObject root = new GameObject("WorldChest");
        root.layer = LayerMask.NameToLayer("Interactive");
        BoxCollider2D col = root.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.8f, 1.4f);

        root.AddComponent<PersistentBoolItem>();

        GameObject closedVis = CreateSpriteVisual("ClosedVisual", root.transform, new Vector2(1.6f, 1.1f), new Color(0.55f, 0.42f, 0.25f, 1f));
        GameObject openedVis = CreateSpriteVisual("OpenedVisual", root.transform, new Vector2(1.6f, 1.3f), new Color(0.75f, 0.60f, 0.35f, 1f));
        openedVis.SetActive(false);

        WorldChest chest = root.AddComponent<WorldChest>();
        SerializedObject so = new SerializedObject(chest);
        so.FindProperty("closedVisual").objectReferenceValue = closedVis;
        so.FindProperty("openedVisual").objectReferenceValue = openedVis;
        so.FindProperty("chestCollider").objectReferenceValue = col;
        so.FindProperty("lumenOrbPrefab").objectReferenceValue = lumenOrbPrefab;
        AssignSoundCue(so.FindProperty("openSoundCue"), "Assets/Audio/SFX/World/chest_open.ogg", 0.95f, 1f, true);
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root, $"{WorldPrefabsDir}/WorldChest.prefab");
    }

    private static void BuildNpcInteractablePrefab(AbilityCatalogSO catalog, GameObject promptPrefab)
    {
        GameObject root = new GameObject("NpcInteractable");
        root.layer = LayerMask.NameToLayer("Interactive");
        BoxCollider2D col = root.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2.6f, 2.6f);

        root.AddComponent<PersistentBoolItem>();
        GameObject visual = CreateSpriteVisual("NpcVisual", root.transform, new Vector2(1.1f, 1.8f), new Color(0.75f, 0.80f, 0.88f, 1f));

        PromptMarker marker = null;
        if (promptPrefab != null)
        {
            GameObject pmGo = (GameObject)PrefabUtility.InstantiatePrefab(promptPrefab, root.transform);
            pmGo.transform.localPosition = new Vector3(0f, 2.1f, 0f);
            marker = pmGo.GetComponent<PromptMarker>();
        }

        NpcInteractable npc = root.AddComponent<NpcInteractable>();
        SerializedObject so = new SerializedObject(npc);
        so.FindProperty("abilityCatalog").objectReferenceValue = catalog;
        so.FindProperty("promptMarker").objectReferenceValue = marker;
        so.FindProperty("visualToFlip").objectReferenceValue = visual.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root, $"{WorldPrefabsDir}/NpcInteractable.prefab");
    }

    private static GameObject CreateSpriteVisual(string name, Transform parent, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetBuiltinSquareSprite();
        sr.color = color;
        sr.sortingLayerName = "Gameplay";
        sr.sortingOrder = 5;
        return go;
    }

    private static void SavePrefab(GameObject root, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static GameObject CreatePanel(
        string name,
        Transform parent,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        Image img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    private static TMP_Text CreateTmp(
        string name,
        Transform parent,
        TMP_FontAsset font,
        float fontSize,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax,
        TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static void AssignSoundCue(SerializedProperty prop, string clipPath, float vol, float pitch, bool spatial)
    {
        if (prop == null) return;
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        SerializedProperty clipsProp = prop.FindPropertyRelative("clips");
        clipsProp.arraySize = clip != null ? 1 : 0;
        if (clip != null)
        {
            clipsProp.GetArrayElementAtIndex(0).objectReferenceValue = clip;
        }
        prop.FindPropertyRelative("volume").floatValue = vol;
        prop.FindPropertyRelative("pitchMin").floatValue = pitch;
        prop.FindPropertyRelative("pitchMax").floatValue = pitch;
        prop.FindPropertyRelative("spatial3D").boolValue = spatial;
    }

    private static SoundCue MakeSoundCue(string clipPath, float vol, float pitch, bool spatial)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        return new SoundCue
        {
            clips = clip != null ? new[] { clip } : Array.Empty<AudioClip>(),
            volume = vol,
            pitchMin = pitch,
            pitchMax = pitch,
            spatial3D = spatial
        };
    }

    private static Sprite cachedKnob;
    private static Sprite GetBuiltinKnobSprite()
    {
        if (cachedKnob != null) return cachedKnob;
        string dir = "Assets/Graphics/VFX/Primitives";
        EnsureFolder(dir);
        string assetPath = $"{dir}/VFX_GlowOrb.png";
        if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), assetPath)))
        {
            Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 31.5f;
                    float dy = (y - 31.5f) / 31.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            tex.Apply();
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), assetPath), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        }

        ConfigureSingleSprite(assetPath, 64f);
        cachedKnob = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        return cachedKnob;
    }

    private static Sprite cachedSquare;
    private static Sprite GetBuiltinSquareSprite()
    {
        if (cachedSquare != null) return cachedSquare;
        string dir = "Assets/Graphics/VFX/Primitives";
        EnsureFolder(dir);
        string assetPath = $"{dir}/VFX_SolidSquare.png";
        if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), assetPath)))
        {
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            Color[] cols = Enumerable.Repeat(Color.white, 256).ToArray();
            tex.SetPixels(cols);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), assetPath), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        }

        ConfigureSingleSprite(assetPath, 16f);
        cachedSquare = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        return cachedSquare;
    }

    private static void ConfigureSingleSprite(string assetPath, float ppu)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return;
        bool changed = false;
        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
        if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
        if (!Mathf.Approximately(imp.spritePixelsPerUnit, ppu)) { imp.spritePixelsPerUnit = ppu; changed = true; }
        if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
        if (changed) imp.SaveAndReimport();
    }
}
