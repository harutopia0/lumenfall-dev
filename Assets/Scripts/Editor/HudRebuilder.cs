#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Lumenfall.UI.HUD;

public static class HudRebuilder
{
    private const int UiLayer = 5;
    private const string HudGraphicsDir = "Assets/Graphics/HUD";
    private const string HudAnimDir = "Assets/Graphics/Player/HUD Anim";
    private const string ExtrasDir = "Assets/Graphics/Player/0.Atlases/Extras";
    private const string MaterialsDir = "Assets/Materials/HUD";
    private const string PrefabsDir = "Assets/Prefabs/HUD";
    private const string CoreScenePath = "Assets/Scenes/Core_Persistent.unity";
    private const string MainCamPrefabPath = "Assets/Prefabs/Main Camera.prefab";
    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";

    [MenuItem("Lumenfall/HUD/Rebuild HUD")]
    public static void BuildAll()
    {
        EnsureFolder(MaterialsDir);
        EnsureFolder(PrefabsDir);

        ConfigureTextures();
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

        // Create materials (strict separation of SpriteRenderers vs MeshRenderers vs Particles for URP 2D SRP Batcher safety)
        Material matSprite = CreateOrUpdateMat(MaterialsDir + "/HudSpriteDefault.mat", "Lumenfall/HUD/SpriteUnlit", null);
        Material matAdditive = CreateOrUpdateMat(MaterialsDir + "/HudOrbGlowAdditive.mat", "Lumenfall/HUD/SpriteAdditive", null);
        Material matScreen = CreateOrUpdateMat(MaterialsDir + "/HudSpriteScreen.mat", "Lumenfall/HUD/SpriteScreen", null);

        Texture2D hudClnTex = AssetDatabase.LoadAssetAtPath<Texture2D>(HudAnimDir + "/0.Atlases/HUD Cln.png");
        Texture2D liquidTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ExtrasDir + "/Liquid.png");
        Texture2D soulParticleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(HudGraphicsDir + "/HUD_soul_orb_particle.png");
        Texture2D shadeParticleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(HudGraphicsDir + "/HUD_particle_01.png");
        Texture2D leakTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ExtrasDir + "/Leak.png");

        Material matEyesAtlas = CreateOrUpdateMat(MaterialsDir + "/HudEyesAtlas.mat", "Lumenfall/HUD/MeshUnlit", hudClnTex);

        Material matLiquid = CreateOrUpdateMat(MaterialsDir + "/HudLiquid.mat", "Lumenfall/HUD/AlphaMaskWorld", liquidTex);
        if (hudClnTex != null)
        {
            matLiquid.SetTexture("_AlphaTex", hudClnTex);
            matLiquid.SetFloat("_UseAlphaChannel", 1f);
            matLiquid.SetFloat("_OuterFeather", 0.115f);
            EditorUtility.SetDirty(matLiquid);
        }

        Material matWhiteOrbParticle = CreateOrUpdateMat(MaterialsDir + "/HudParticleWhiteOrb.mat", "Lumenfall/HUD/ParticleAdditive", soulParticleTex);
        Material matShadeParticle = CreateOrUpdateMat(MaterialsDir + "/HudParticleShade.mat", "Lumenfall/HUD/MeshUnlit", shadeParticleTex);
        Material matLeakParticle = CreateOrUpdateMat(MaterialsDir + "/HudParticleLeak.mat", "Lumenfall/HUD/MeshUnlit", leakTex);

        AssetDatabase.SaveAssets();

        // Build HudMask.prefab
        GameObject maskPrefab = BuildMaskPrefab(matSprite, matWhiteOrbParticle);

        // Update Main Camera prefab (exclude UI layer)
        UpdateMainCameraPrefab();

        // Update Player prefab (attach Knight Damage Leak)
        UpdatePlayerPrefab(matLeakParticle);

        // Build Core_Persistent HUD System
        BuildCoreSceneHud(maskPrefab, matSprite, matAdditive, matScreen, matEyesAtlas, matLiquid, matWhiteOrbParticle, matShadeParticle, hudClnTex, liquidTex);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[HudRebuilder] Successfully rebuilt HUD in Core_Persistent.unity.");
    }

    private static void ConfigureTextures()
    {
        SetSpriteImport(HudGraphicsDir + "/HUD_vignette_low_health.png", 64f, new Vector2(0.5f, 0.5f));
        SetSpriteImport(HudGraphicsDir + "/HUD_white_light.png", 40.899406f, new Vector2(0.5f, 0.5f));
        SetTextureImport(HudGraphicsDir + "/HUD_soul_orb_particle.png");
        SetTextureImport(HudGraphicsDir + "/HUD_particle_01.png");

        SetTextureFilterBilinear(ExtrasDir + "/Liquid.png", TextureWrapMode.Clamp);
        SetTextureFilterBilinear(HudAnimDir + "/0.Atlases/HUD Cln.png", null);

        string[] hudAnimSheets =
        {
            "/001-health-empty.png",
            "/002-health-idle.png",
            "/003-health-break.png",
            "/004-health-refill.png",
            "/005-health-appear.png",
            "/006-health-max-up.png",
            "/017-soul-burst.png",
            "/018-hud-frame.png",
            "/019-soul-orb-glow.png",
            "/050-hud-frame-idle.png"
        };
        foreach (string rel in hudAnimSheets)
        {
            SetTextureFilterBilinear(HudAnimDir + rel, null);
        }
    }

    private static void SetTextureFilterBilinear(string path, TextureWrapMode? wrapMode)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            ti = AssetImporter.GetAtPath(path) as TextureImporter;
        }
        if (ti == null) return;

        TextureImporterSettings settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);

        bool dirty = ti.filterMode != FilterMode.Bilinear || settings.filterMode != FilterMode.Bilinear;
        ti.filterMode = FilterMode.Bilinear;
        settings.filterMode = FilterMode.Bilinear;

        if (wrapMode.HasValue && (ti.wrapMode != wrapMode.Value || settings.wrapMode != wrapMode.Value))
        {
            ti.wrapMode = wrapMode.Value;
            settings.wrapMode = wrapMode.Value;
            dirty = true;
        }

        if (dirty)
        {
            ti.SetTextureSettings(settings);
            EditorUtility.SetDirty(ti);
            AssetDatabase.WriteImportSettingsIfDirty(path);
            ti.SaveAndReimport();
        }
    }

    private static void SetSpriteImport(string path, float ppu, Vector2 pivot)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) throw new Exception("Missing TextureImporter at " + path);

        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.wrapMode = TextureWrapMode.Clamp;

        TextureImporterSettings settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spritePixelsPerUnit = ppu;
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        ti.SetTextureSettings(settings);
        ti.SaveAndReimport();
    }

    private static void SetTextureImport(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) throw new Exception("Missing TextureImporter at " + path);

        ti.textureType = TextureImporterType.Default;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.SaveAndReimport();
    }

    private static Material CreateOrUpdateMat(string path, string shaderName, Texture mainTex)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null) throw new Exception("Shader not found: " + shaderName);

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        if (mainTex != null)
        {
            mat.SetTexture("_MainTex", mainTex);
        }
        mat.SetColor("_Color", Color.white);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject BuildMaskPrefab(Material matSprite, Material matWhiteOrb)
    {
        string path = PrefabsDir + "/HudMask.prefab";
        GameObject root = new GameObject("Health 1");
        root.layer = UiLayer;
        root.transform.localScale = new Vector3(0.71349716f, 0.71349716f, 0.71349716f);

        // Child: Backboard (keeps Empty/Appear/Break/Refill/MaxUp clip offsets isolated from LowHealth root shake and Idle)
        GameObject backboardGo = new GameObject("Backboard");
        backboardGo.layer = UiLayer;
        backboardGo.transform.SetParent(root.transform, false);
        backboardGo.transform.localPosition = Vector3.zero;
        SpriteRenderer parentSr = backboardGo.AddComponent<SpriteRenderer>();
        parentSr.sharedMaterial = matSprite;
        parentSr.sortingLayerName = "UI";
        parentSr.sortingOrder = 0;

        HudSpriteFrameAnimator parentAnim = backboardGo.AddComponent<HudSpriteFrameAnimator>();
        Sprite[] emptySprites = LoadSlicedSprites(HudAnimDir + "/001-health-empty.png");
        Sprite[] idleSprites = LoadSlicedSprites(HudAnimDir + "/002-health-idle.png");
        Sprite[] breakSprites = LoadSlicedSprites(HudAnimDir + "/003-health-break.png");
        Sprite[] refillSprites = LoadSlicedSprites(HudAnimDir + "/004-health-refill.png");
        Sprite[] appearSprites = LoadSlicedSprites(HudAnimDir + "/005-health-appear.png");
        Sprite[] maxUpSprites = LoadSlicedSprites(HudAnimDir + "/006-health-max-up.png");

        parentAnim.SetClips(new[]
        {
            new HudSpriteClip { name = "Health Break", frames = breakSprites, fps = 20f, loop = false, localOffset = new Vector2(0.0078125f, 0.03125f) },
            new HudSpriteClip { name = "Health Refill", frames = refillSprites, fps = 20f, loop = false, localOffset = new Vector2(-0.0234375f, 0.171875f) },
            new HudSpriteClip { name = "Health Appear", frames = appearSprites, fps = 20f, loop = false, localOffset = new Vector2(-0.0078125f, 0.1953125f) },
            new HudSpriteClip { name = "Health Max Up", frames = maxUpSprites, fps = 20f, loop = false, triggerFrame = 11, localOffset = new Vector2(0.0078125f, 0.0625f) }
        });

        // Child: Idle
        GameObject idleGo = new GameObject("Idle");
        idleGo.layer = UiLayer;
        idleGo.transform.SetParent(root.transform, false);
        idleGo.transform.localPosition = new Vector3(-0.0390625f, 0.171875f, -0.1f);
        SpriteRenderer idleSr = idleGo.AddComponent<SpriteRenderer>();
        idleSr.sharedMaterial = matSprite;
        idleSr.sortingLayerName = "UI";
        idleSr.sortingOrder = 2;
        HudSpriteFrameAnimator idleAnim = idleGo.AddComponent<HudSpriteFrameAnimator>();
        idleAnim.SetClips(new[]
        {
            new HudSpriteClip { name = "Health Idle", frames = idleSprites, fps = 20f, loop = true, loopStart = 0 }
        });

        // Child: Max Up particle container (wz = -9.135, above Pulse/Burst (-5.0), below Can Heal (-10.0))
        GameObject maxUpGo = new GameObject("Max Up");
        maxUpGo.layer = UiLayer;
        maxUpGo.transform.SetParent(root.transform, false);
        maxUpGo.transform.localPosition = new Vector3(0f, 0f, -10f);
        maxUpGo.SetActive(false);

        CreateMaskParticleEmitter("Max Up 1", maxUpGo.transform, matWhiteOrb, sortingOrder: 8, rotateOpposite: false);
        CreateMaskParticleEmitter("Max Up 2", maxUpGo.transform, matWhiteOrb, sortingOrder: 8, rotateOpposite: true);

        // Child: Heal Particles container (matches HP Up Particles.prefab spawned at Self wz = -2.0 on Health Refill: above Backboard (0), below Idle (-2.071))
        GameObject healGo = new GameObject("Heal Particles");
        healGo.layer = UiLayer;
        healGo.transform.SetParent(root.transform, false);
        healGo.transform.localPosition = new Vector3(0f, 0f, -0.05f);
        healGo.SetActive(false);

        CreateMaskParticleEmitter("Max Up 1", healGo.transform, matWhiteOrb, sortingOrder: 1, rotateOpposite: false);
        CreateMaskParticleEmitter("Max Up 2", healGo.transform, matWhiteOrb, sortingOrder: 1, rotateOpposite: true);

        HealthMaskController ctrl = root.AddComponent<HealthMaskController>();
        SetSerializedField(ctrl, "frameAnimator", parentAnim);
        SetSerializedField(ctrl, "idleAnimator", idleAnim);
        SetSerializedField(ctrl, "emptySprite", emptySprites.Length > 0 ? emptySprites[0] : null);
        SetSerializedField(ctrl, "emptyLocalOffset", new Vector2(-0.046875f, -0.046875f));
        SetSerializedField(ctrl, "maxUpBurstContainer", maxUpGo);
        SetSerializedField(ctrl, "healBurstContainer", healGo);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static void CreateMaskParticleEmitter(string name, Transform parent, Material mat, int sortingOrder, bool rotateOpposite)
    {
        GameObject go = new GameObject(name);
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(-0.01999984f, 0.25999996f, 0f);
        go.transform.localRotation = rotateOpposite ? new Quaternion(0f, 0f, -1f, 0f) : Quaternion.identity;
        go.transform.localScale = new Vector3(1.4015473f, 1.4015474f, 1.4015474f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = mat;
        psr.sortingLayerName = "UI";
        psr.sortingOrder = sortingOrder;
        psr.enableGPUInstancing = false;

        var main = ps.main;
        main.duration = 0.1f;
        main.loop = false;
        main.playOnAwake = true;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = 999999;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 10f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
        main.startColor = Color.white;

        var em = ps.emission;
        em.enabled = true;
        em.rateOverTime = 300f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.SingleSidedEdge;
        shape.radius = 0.31072712f;
        shape.radiusThickness = 1f;
        shape.arc = 360f;

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve maxCurve = new AnimationCurve(
            new Keyframe(0f, 0.29729736f),
            new Keyframe(0.13223906f, 1f),
            new Keyframe(0.73631614f, 1f),
            new Keyframe(1f, 0.040540636f));
        AnimationCurve minCurve = new AnimationCurve(
            new Keyframe(0f, 0.05405405f),
            new Keyframe(0.13225363f, 0.4976265f),
            new Keyframe(0.7526813f, 0.47818628f),
            new Keyframe(1f, 0f));
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, minCurve, maxCurve);

        var limitVel = ps.limitVelocityOverLifetime;
        limitVel.enabled = true;
        limitVel.limit = new ParticleSystem.MinMaxCurve(0f, 1f);
        limitVel.dampen = 0.1f;
        limitVel.space = ParticleSystemSimulationSpace.Local;
        limitVel.multiplyDragByParticleSize = true;
        limitVel.multiplyDragByParticleVelocity = true;
    }

    private static void UpdateMainCameraPrefab()
    {
        GameObject contents = PrefabUtility.LoadPrefabContents(MainCamPrefabPath);
        Camera cam = contents.GetComponent<Camera>();
        if (cam != null)
        {
            cam.cullingMask &= ~(1 << UiLayer);
        }
        PrefabUtility.SaveAsPrefabAsset(contents, MainCamPrefabPath);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    private static void UpdatePlayerPrefab(Material matLeak)
    {
        GameObject contents = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        Transform existing = contents.transform.Find("Knight Damage Leak");
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }

        GameObject leakGo = new GameObject("Knight Damage Leak");
        leakGo.layer = contents.layer;
        leakGo.transform.SetParent(contents.transform, false);
        // Same sorting layer/order as Player, slightly behind sprite (+Z) so dark smoke emerges behind silhouette
        leakGo.transform.localPosition = new Vector3(0f, -0.2f, 0.0001f);
        leakGo.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);
        leakGo.transform.localScale = new Vector3(1f, 0.3f, 1f);

        ParticleSystem ps = leakGo.AddComponent<ParticleSystem>();
        ParticleSystemRenderer psr = leakGo.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = matLeak;
        psr.sortingLayerName = "Gameplay";
        psr.sortingOrder = 0;
        psr.enableGPUInstancing = false;

        var main = ps.main;
        main.duration = 1.2f;
        main.loop = true;
        main.playOnAwake = false;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startDelay = 0.3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.8f);
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        var em = ps.emission;
        em.enabled = false;
        em.rateOverTime = 0f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(0.75349355f, 1f, 1.3612746f);

        var force = ps.forceOverLifetime;
        force.enabled = true;
        force.space = ParticleSystemSimulationSpace.World;
        force.y = new ParticleSystem.MinMaxCurve(-1.0f, -0.5f);

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0.189f),
            new Keyframe(0.241f, 0.942f),
            new Keyframe(0.770f, 0.675f),
            new Keyframe(1f, 0f));
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.365f), new GradientAlphaKey(0f, 1f) });
        colorOverLife.color = grad;

        leakGo.AddComponent<LowHealthLeakController>();

        PrefabUtility.SaveAsPrefabAsset(contents, PlayerPrefabPath);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    private static void BuildCoreSceneHud(
        GameObject maskPrefab,
        Material matSprite,
        Material matAdditive,
        Material matScreen,
        Material matEyesAtlas,
        Material matLiquid,
        Material matWhiteOrbParticle,
        Material matShadeParticle,
        Texture2D hudClnTex,
        Texture2D liquidTex)
    {
        Scene scene = EditorSceneManager.OpenScene(CoreScenePath, OpenSceneMode.Single);

        // Clean any prior HUD System
        foreach (GameObject rootObj in scene.GetRootGameObjects())
        {
            if (rootObj.name == "HUD System" || rootObj.name == "HudCamera")
            {
                UnityEngine.Object.DestroyImmediate(rootObj);
            }
        }

        // Load sprite assets
        Sprite[] hudFrameSprites = LoadSlicedSprites(HudAnimDir + "/018-hud-frame.png");
        Sprite[] hudFrameIdleSprites = LoadSlicedSprites(HudAnimDir + "/050-hud-frame-idle.png");
        Sprite[] soulBurstSprites = LoadSlicedSprites(HudAnimDir + "/017-soul-burst.png");
        Sprite[] orbFullSprites = LoadSlicedSprites(HudAnimDir + "/019-soul-orb-glow.png");
        Dictionary<string, Sprite> hudClnSprites = LoadSlicedSprites(HudAnimDir + "/0.Atlases/HUD Cln.png")
            .ToDictionary(s => s.name, s => s);

        Sprite whiteLightSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HudGraphicsDir + "/HUD_white_light.png");
        Sprite vignetteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HudGraphicsDir + "/HUD_vignette_low_health.png");

        // Root HUD System + UIManager
        GameObject hudSystem = new GameObject("HUD System");
        hudSystem.layer = UiLayer;
        UIManager uiManager = hudSystem.AddComponent<UIManager>();

        // 1. HudCamera
        GameObject hudCamGo = new GameObject("HudCamera");
        hudCamGo.layer = UiLayer;
        hudCamGo.tag = "Hud Camera";
        hudCamGo.transform.SetParent(hudSystem.transform, false);
        hudCamGo.transform.localPosition = new Vector3(0f, 0f, -38.1f);

        Camera hudCam = hudCamGo.AddComponent<Camera>();
        hudCam.orthographic = true;
        hudCam.orthographicSize = 8.710664f;
        hudCam.nearClipPlane = 0.3f;
        hudCam.farClipPlane = 1000f;
        hudCam.depth = 100f;
        hudCam.cullingMask = 1 << UiLayer;
        hudCam.clearFlags = CameraClearFlags.Nothing;
        hudCam.allowHDR = true;
        hudCam.allowMSAA = false;

        UniversalAdditionalCameraData hudCamData = hudCamGo.AddComponent<UniversalAdditionalCameraData>();
        hudCamData.renderType = CameraRenderType.Overlay;
        hudCamData.renderPostProcessing = false;
        hudCamData.requiresDepthOption = CameraOverrideOption.Off;
        hudCamData.requiresColorOption = CameraOverrideOption.Off;
        hudCamData.antialiasing = AntialiasingMode.None;

        HudAspectAnchor aspectAnchor = hudCamGo.AddComponent<HudAspectAnchor>();

        // 2. Anchor TL -> Hud Canvas Offset -> Hud Canvas
        GameObject anchorTl = new GameObject("Anchor TL");
        anchorTl.layer = UiLayer;
        anchorTl.transform.SetParent(hudCamGo.transform, false);
        SetSerializedField(aspectAnchor, "anchorTopLeft", anchorTl.transform);

        GameObject hudOffset = new GameObject("Hud Canvas Offset");
        hudOffset.layer = UiLayer;
        hudOffset.transform.SetParent(anchorTl.transform, false);
        HudCanvasController canvasCtrl = hudOffset.AddComponent<HudCanvasController>();

        GameObject hudCanvas = new GameObject("Hud Canvas");
        hudCanvas.layer = UiLayer;
        hudCanvas.transform.SetParent(hudOffset.transform, false);
        hudCanvas.transform.localPosition = new Vector3(-8.71f, 6.6f, 38.1f);

        SetSerializedField(canvasCtrl, "canvasOffsetTransform", hudOffset.transform);
        SetSerializedField(canvasCtrl, "hudCanvasTransform", hudCanvas.transform);

        // 3. Soul Orb
        GameObject soulOrbGo = new GameObject("Soul Orb");
        soulOrbGo.layer = UiLayer;
        soulOrbGo.transform.SetParent(hudCanvas.transform, false);
        soulOrbGo.transform.localPosition = new Vector3(-2.99f, -0.9f, 0f);
        LumenOrbController soulCtrl = soulOrbGo.AddComponent<LumenOrbController>();

        // 3a. Can Heal Particles
        GameObject canHealGo = new GameObject("Can Heal Particles");
        canHealGo.layer = UiLayer;
        canHealGo.transform.SetParent(soulOrbGo.transform, false);
        canHealGo.transform.localPosition = new Vector3(-0.734f, 0.632f, -10f);
        ParticleSystem canHealPs = ConfigureCanHealParticles(canHealGo, matWhiteOrbParticle);

        // 3b. White Flash
        GameObject whiteFlashGo = new GameObject("White Flash");
        whiteFlashGo.layer = UiLayer;
        whiteFlashGo.transform.SetParent(soulOrbGo.transform, false);
        whiteFlashGo.transform.localPosition = new Vector3(-0.7f, 0.79f, -15f);
        whiteFlashGo.transform.localScale = new Vector3(0.83f, 0.83f, 10f);
        SpriteRenderer whiteFlashSr = whiteFlashGo.AddComponent<SpriteRenderer>();
        whiteFlashSr.sprite = whiteLightSprite;
        whiteFlashSr.sharedMaterial = matScreen;
        whiteFlashSr.sortingLayerName = "UI";
        whiteFlashSr.sortingOrder = 12;
        whiteFlashSr.enabled = false;

        // 3c. Orb Full + Pulse Sprite (soul_orb_glow0000: 130x125@100PPU * 1.5824263 => world 2.05715 x 1.97803)
        GameObject orbFullGo = new GameObject("Orb Full");
        orbFullGo.layer = UiLayer;
        orbFullGo.transform.SetParent(soulOrbGo.transform, false);
        orbFullGo.transform.localPosition = new Vector3(-0.72182f, 0.65085f, -5f);
        orbFullGo.transform.localScale = new Vector3(1.02060f, 1.00472f, 1f);
        SpriteRenderer orbFullSr = orbFullGo.AddComponent<SpriteRenderer>();
        orbFullSr.sprite = orbFullSprites.Length > 0 ? orbFullSprites[0] : null;
        orbFullSr.sharedMaterial = matScreen;
        orbFullSr.sortingLayerName = "UI";
        orbFullSr.sortingOrder = 5;

        GameObject pulseGo = new GameObject("Pulse Sprite");
        pulseGo.layer = UiLayer;
        pulseGo.transform.SetParent(orbFullGo.transform, false);
        pulseGo.transform.localPosition = new Vector3(0f, 0f, -0.001f);
        SpriteRenderer pulseSr = pulseGo.AddComponent<SpriteRenderer>();
        bool hasMultipleGlowFrames = orbFullSprites.Length > 1;
        pulseSr.sprite = hasMultipleGlowFrames
            ? orbFullSprites[Mathf.Min(15, orbFullSprites.Length - 1)]
            : (orbFullSprites.Length > 0 ? orbFullSprites[0] : null);
        pulseSr.sharedMaterial = hasMultipleGlowFrames ? matSprite : matAdditive;
        pulseSr.sortingLayerName = "UI";
        pulseSr.sortingOrder = 7;
        pulseSr.color = new Color(1f, 1f, 1f, 0f);
        float pulseHighAlpha = hasMultipleGlowFrames ? 1f : 0.28f;
        orbFullGo.SetActive(false);

        // 3d. Eyes (flipped=1 sprite from HUD Cln.png: [152] soul_orb_eyes)
        GameObject eyesGo = new GameObject("Eyes");
        eyesGo.layer = UiLayer;
        eyesGo.transform.SetParent(soulOrbGo.transform, false);
        eyesGo.transform.localPosition = new Vector3(-0.7255545f, 0.2941093f, -3f);
        eyesGo.AddComponent<MeshFilter>();
        MeshRenderer eyesMr = eyesGo.AddComponent<MeshRenderer>();
        eyesMr.sharedMaterial = matEyesAtlas;
        eyesMr.sortingLayerName = "UI";
        eyesMr.sortingOrder = 4;
        HudAtlasQuadAnimator eyesQuad = eyesGo.AddComponent<HudAtlasQuadAnimator>();
        eyesQuad.Configure(
            hudClnTex,
            new[]
            {
                new HudAtlasFrameSpec
                {
                    name = "soul_orb_eyes",
                    pixelRect = new Rect(2010f, 655f, 33f, 87f),
                    meshMin = new Vector2(-0.671875f, -0.265625f),
                    meshMax = new Vector2(0.6875f, 0.25f),
                    flipped = true
                }
            },
            Array.Empty<HudAtlasClipSpec>(),
            cloneMaterialForMask: false);

        // 3e. HUD_frame (pos=(0.12, 0.92, -1.853); 018-hud-frame offset (0, -0.046875), 050-hud-frame-idle offset (0, -0.0390625))
        GameObject frameGo = new GameObject("HUD_frame");
        frameGo.layer = UiLayer;
        frameGo.transform.SetParent(soulOrbGo.transform, false);
        frameGo.transform.localPosition = new Vector3(0.12f, 0.92f, -1.853f);
        SpriteRenderer frameSr = frameGo.AddComponent<SpriteRenderer>();
        frameSr.sprite = hudFrameIdleSprites.Length > 0 ? hudFrameIdleSprites[0] : null;
        frameSr.sharedMaterial = matSprite;
        frameSr.sortingLayerName = "UI";
        frameSr.sortingOrder = -4;
        HudSpriteFrameAnimator frameAnim = frameGo.AddComponent<HudSpriteFrameAnimator>();
        frameAnim.SetClips(new[]
        {
            new HudSpriteClip { name = "HUD Frame", frames = hudFrameSprites, fps = 15f, loop = false, localOffset = new Vector2(0f, -0.046875f) },
            new HudSpriteClip { name = "HUD Frame Idle", frames = hudFrameIdleSprites, fps = 30f, loop = true, localOffset = new Vector2(0f, -0.0390625f) }
        });

        // 3f. Burst Anim ((-0.71500754, 0.4318241, -5) + scale 2 * 017-soul-burst cell reqOff (0, +0.1875) => y=0.8068241)
        GameObject burstGo = new GameObject("Burst Anim");
        burstGo.layer = UiLayer;
        burstGo.transform.SetParent(soulOrbGo.transform, false);
        burstGo.transform.localPosition = new Vector3(-0.71500754f, 0.8068241f, -5f);
        burstGo.transform.localScale = new Vector3(2f, 2f, 2f);
        SpriteRenderer burstSr = burstGo.AddComponent<SpriteRenderer>();
        burstSr.sharedMaterial = matScreen;
        burstSr.sortingLayerName = "UI";
        burstSr.sortingOrder = 6;
        HudSpriteFrameAnimator burstAnim = burstGo.AddComponent<HudSpriteFrameAnimator>();
        burstAnim.SetClips(new[]
        {
            new HudSpriteClip { name = "Soul Burst", frames = soulBurstSprites, fps = 20f, loop = false }
        });
        burstGo.SetActive(false);

        // 3g. SoulOrb_fill -> Liquid + mask
        GameObject fillParent = new GameObject("SoulOrb_fill");
        fillParent.layer = UiLayer;
        fillParent.transform.SetParent(soulOrbGo.transform, false);
        fillParent.transform.localPosition = new Vector3(1.56f, -0.68f, -0.53f);

        GameObject liquidGo = new GameObject("Liquid");
        liquidGo.layer = UiLayer;
        liquidGo.transform.SetParent(fillParent.transform, false);
        liquidGo.transform.localPosition = new Vector3(-2.2288795f, -10f, -1.5699985f);
        liquidGo.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
        liquidGo.AddComponent<MeshFilter>();
        MeshRenderer liquidMr = liquidGo.AddComponent<MeshRenderer>();
        liquidMr.sharedMaterial = matLiquid;
        liquidMr.sortingLayerName = "UI";
        liquidMr.sortingOrder = 3;
        HudAtlasQuadAnimator liquidQuad = liquidGo.AddComponent<HudAtlasQuadAnimator>();
        ConfigureLiquidQuad(liquidQuad, liquidTex);

        GameObject maskGo = new GameObject("mask");
        maskGo.layer = UiLayer;
        maskGo.transform.SetParent(fillParent.transform, false);
        maskGo.transform.localPosition = new Vector3(-2.2916f, 1.3290f, -1.57f);
        maskGo.transform.localScale = new Vector3(1.662f, 1.686f, 1f);
        MeshFilter maskMf = maskGo.AddComponent<MeshFilter>();
        maskMf.sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        MeshRenderer maskMr = maskGo.AddComponent<MeshRenderer>();
        maskMr.enabled = false;
        HudWorldMask worldMask = maskGo.AddComponent<HudWorldMask>();
        hudClnSprites.TryGetValue("soul_orb_shape", out Sprite shapeSprite);
        worldMask.Configure(liquidQuad, shapeSprite, hudClnTex, new Rect(1448f, 1527f, 110f, 110f));

        SetSerializedField(soulCtrl, "hudFrameAnimator", frameAnim);
        SetSerializedField(soulCtrl, "burstAnimator", burstAnim);
        SetSerializedField(soulCtrl, "idleFrameSprite", hudFrameIdleSprites.Length > 0 ? hudFrameIdleSprites[0] : null);
        SetSerializedField(soulCtrl, "idleFrameOffset", new Vector2(0f, -0.0390625f));
        SetSerializedField(soulCtrl, "liquidAnimator", liquidQuad);
        SetSerializedField(soulCtrl, "liquidWorldMask", worldMask);
        SetSerializedField(soulCtrl, "eyesAnimator", eyesQuad);
        SetSerializedField(soulCtrl, "whiteFlashRenderer", whiteFlashSr);
        SetSerializedField(soulCtrl, "orbFullObject", orbFullGo);
        SetSerializedField(soulCtrl, "pulseSpriteRenderer", pulseSr);
        SetSerializedField(soulCtrl, "pulseHighAlpha", pulseHighAlpha);
        SetSerializedField(soulCtrl, "canHealParticles", canHealPs);

        // 4. Health
        GameObject healthGo = new GameObject("Health");
        healthGo.layer = UiLayer;
        healthGo.transform.SetParent(hudCanvas.transform, false);
        healthGo.transform.localPosition = new Vector3(8.19f, -7.51f, 0f);
        HealthHudController healthCtrl = healthGo.AddComponent<HealthHudController>();

        // 4a. Low Health Vignette
        GameObject vigGo = new GameObject("Low Health Vignette");
        vigGo.layer = UiLayer;
        vigGo.transform.SetParent(healthGo.transform, false);
        vigGo.transform.localPosition = new Vector3(0f, 0f, 0.5f);
        vigGo.transform.localScale = new Vector3(5.8584113f, 5.858411f, 3.4742868f);
        SpriteRenderer vigSr = vigGo.AddComponent<SpriteRenderer>();
        vigSr.sprite = vignetteSprite;
        vigSr.sharedMaterial = matSprite;
        vigSr.sortingLayerName = "UI";
        vigSr.sortingOrder = -10;
        vigSr.color = new Color(1f, 1f, 1f, 0f);
        vigSr.enabled = false;

        // 4b. Low Health Particles
        GameObject lowHpPsGo = new GameObject("Low Health Particles");
        lowHpPsGo.layer = UiLayer;
        lowHpPsGo.transform.SetParent(healthGo.transform, false);
        lowHpPsGo.transform.localPosition = new Vector3(-10.32f, 7.8f, -2f);
        ParticleSystem lowHpPs = ConfigureLowHealthParticles(lowHpPsGo, matShadeParticle);

        // 4c. Health 1..5
        List<HealthMaskController> maskList = new List<HealthMaskController>();
        for (int i = 0; i < 5; i++)
        {
            GameObject maskInst = PrefabUtility.InstantiatePrefab(maskPrefab, healthGo.transform) as GameObject;
            maskInst.name = "Health " + (i + 1);
            maskInst.transform.localPosition = new Vector3(-10.32f + i * 0.94f, 7.7f, -2f);
            maskInst.transform.localScale = new Vector3(0.71349716f, 0.71349716f, 0.71349716f);
            maskList.Add(maskInst.GetComponent<HealthMaskController>());
        }

        SetSerializedField(healthCtrl, "maskPrefab", maskPrefab.GetComponent<HealthMaskController>());
        SetSerializedField(healthCtrl, "masks", maskList);
        SetSerializedField(healthCtrl, "lowHealthVignetteRenderer", vigSr);
        SetSerializedField(healthCtrl, "lowHealthParticles", lowHpPs);

        // 5. Wire UIManager
        SetSerializedField(uiManager, "hudCamera", hudCam);
        SetSerializedField(uiManager, "hudCanvasController", canvasCtrl);
        SetSerializedField(uiManager, "lumenOrbController", soulCtrl);
        SetSerializedField(uiManager, "healthHudController", healthCtrl);

        // 6. Wire Main Camera URP Stack in Core_Persistent
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            mainCam = UnityEngine.Object.FindAnyObjectByType<Camera>(FindObjectsInactive.Include);
        }
        if (mainCam != null && mainCam != hudCam)
        {
            mainCam.cullingMask &= ~(1 << UiLayer);
            UniversalAdditionalCameraData mainData = mainCam.GetUniversalAdditionalCameraData();
            if (mainData != null)
            {
                mainData.renderType = CameraRenderType.Base;
                mainData.cameraStack.Clear();
                mainData.cameraStack.Add(hudCam);
                EditorUtility.SetDirty(mainData);
            }
            EditorUtility.SetDirty(mainCam);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static ParticleSystem ConfigureCanHealParticles(GameObject go, Material mat)
    {
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = mat;
        psr.sortingLayerName = "UI";
        psr.sortingOrder = 9;
        psr.enableGPUInstancing = false;

        var main = ps.main;
        main.duration = 0.2f;
        main.loop = false;
        main.playOnAwake = false;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.startDelay = 0.11f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
        main.startColor = Color.white;

        var em = ps.emission;
        em.enabled = true;
        em.rateOverTime = 250f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.88243294f;
        shape.radiusThickness = 0f;

        var force = ps.forceOverLifetime;
        force.enabled = true;
        force.space = ParticleSystemSimulationSpace.World;
        force.y = new ParticleSystem.MinMaxCurve(0f, 0.75f);

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve maxCurve = new AnimationCurve(
            new Keyframe(0f, 0.29729736f),
            new Keyframe(0.13223906f, 1f),
            new Keyframe(0.73631614f, 1f),
            new Keyframe(1f, 0.040540636f));
        AnimationCurve minCurve = new AnimationCurve(
            new Keyframe(0f, 0.05405405f),
            new Keyframe(0.13225363f, 0.4976265f),
            new Keyframe(0.7526813f, 0.47818628f),
            new Keyframe(1f, 0f));
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, minCurve, maxCurve);

        return ps;
    }

    private static ParticleSystem ConfigureLowHealthParticles(GameObject go, Material mat)
    {
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = mat;
        psr.sortingLayerName = "UI";
        psr.sortingOrder = -2;
        psr.enableGPUInstancing = false;

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = true;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = 9999;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2f);
        main.startSpeed = 0f;
        main.startSize = 1f;
        main.startColor = Color.white;

        var em = ps.emission;
        em.enabled = false;
        em.rateOverTime = 0f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.5488186f;
        shape.radiusThickness = 1f;

        var force = ps.forceOverLifetime;
        force.enabled = true;
        force.space = ParticleSystemSimulationSpace.World;
        force.y = new ParticleSystem.MinMaxCurve(0.8000001f, 1.5f);

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve maxCurve = new AnimationCurve(
            new Keyframe(0f, 0.10810822f),
            new Keyframe(0.14015567f, 0.9803564f),
            new Keyframe(1f, 0f));
        AnimationCurve minCurve = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.1489674f, 0.56079996f),
            new Keyframe(0.9712988f, 0f),
            new Keyframe(1f, 0f));
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, minCurve, maxCurve);

        return ps;
    }

    private static void ConfigureLiquidQuad(HudAtlasQuadAnimator liquidQuad, Texture2D liquidTex)
    {
        // Exact coordinates & flipped flags matching HUD_Soulorb_fills.prefab (512x1024)
        HudAtlasFrameSpec[] frames =
        {
            Spec("soul_grow0000", 2, 462, 114, 110, -0.875f, -0.90625f, 0.84374994f, 0.87500006f, true),
            Spec("soul_grow0001", 356, 348, 114, 110, -0.875f, -0.90625f, 0.84374994f, 0.87500006f, true),
            Spec("soul_grow0002", 2, 233, 114, 111, -0.875f, -0.90625f, 0.859375f, 0.87500006f, true),
            Spec("soul_grow0003", 364, 2, 115, 112, -0.890625f, -0.90625f, 0.859375f, 0.89062494f, true),
            Spec("soul_grow0004", 246, 2, 114, 113, -0.90625f, -0.90625f, 0.859375f, 0.87500006f, true),
            Spec("soul_grow0005", 238, 233, 113, 111, -0.90625f, -0.90625f, 0.859375f, 0.82812494f, false),
            Spec("soul_grow0006", 120, 117, 114, 112, -0.890625f, -0.90625f, 0.859375f, 0.87500006f, true),
            Spec("soul_grow0007", 2, 117, 114, 112, -0.890625f, -0.90625f, 0.859375f, 0.87500006f, true),
            Spec("soul_idle0000", 238, 348, 114, 110, -0.890625f, -0.90625f, 0.890625f, 0.81250006f, false),
            Spec("soul_idle0001", 2, 348, 114, 110, -0.890625f, -0.90625f, 0.890625f, 0.81250006f, false),
            Spec("soul_idle0002", 364, 118, 114, 112, -0.890625f, -0.90625f, 0.890625f, 0.84375f, false),
            Spec("soul_idle0003", 355, 234, 114, 110, -0.890625f, -0.90625f, 0.890625f, 0.81250006f, false),
            Spec("soul_idle0004", 120, 348, 114, 110, -0.921875f, -0.90625f, 0.859375f, 0.81250006f, false),
            Spec("soul_idle0005", 238, 119, 116, 110, -0.921875f, -0.90625f, 0.890625f, 0.81250006f, false),
            Spec("soul_shrink0000", 356, 462, 111, 110, -0.875f, -0.90625f, 0.859375f, 0.81250006f, false),
            Spec("soul_shrink0001", 120, 233, 114, 111, -0.875f, -0.90625f, 0.859375f, 0.87500006f, true),
            Spec("soul_shrink0002", 125, 2, 117, 111, -0.875f, -0.90625f, 0.859375f, 0.921875f, true),
            Spec("soul_shrink0003", 2, 2, 119, 111, -0.875f, -0.90625f, 0.859375f, 0.95312494f, true),
            Spec("soul_shrink0004", 238, 462, 114, 110, -0.875f, -0.90625f, 0.84374994f, 0.87500006f, true),
            Spec("soul_shrink0005", 120, 462, 114, 110, -0.875f, -0.90625f, 0.84374994f, 0.87500006f, true)
        };

        HudAtlasClipSpec[] clips =
        {
            new HudAtlasClipSpec { name = "Fill", fps = 15f, loop = false, loopStart = 0, frameIndices = new[] { 0, 1, 2, 3, 4, 5, 6, 7 } },
            new HudAtlasClipSpec { name = "Idle", fps = 10f, loop = true, loopStart = 0, frameIndices = new[] { 8, 9, 10, 11, 12, 13 } },
            new HudAtlasClipSpec { name = "Shrink", fps = 15f, loop = true, loopStart = 7, frameIndices = new[] { 14, 15, 16, 17, 18, 3, 4, 8, 9, 10, 11, 12, 13 } },
            new HudAtlasClipSpec { name = "Drain", fps = 30f, loop = true, loopStart = 0, frameIndices = new[] { 8, 9, 10, 11, 12, 13 } }
        };

        liquidQuad.Configure(liquidTex, frames, clips, cloneMaterialForMask: true);
    }

    private static HudAtlasFrameSpec Spec(string name, float x, float y, float w, float h, float minX, float minY, float maxX, float maxY, bool flipped)
    {
        return new HudAtlasFrameSpec
        {
            name = name,
            pixelRect = new Rect(x, y, w, h),
            meshMin = new Vector2(minX, minY),
            meshMax = new Vector2(maxX, maxY),
            flipped = flipped
        };
    }

    private static Sprite[] LoadSlicedSprites(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Sprite>()
            .OrderBy(s => ExtractTrailingNumber(s.name))
            .ThenBy(s => s.name, StringComparer.Ordinal)
            .ToArray();
    }

    private static int ExtractTrailingNumber(string name)
    {
        int us = name.LastIndexOf('_');
        if (us >= 0 && int.TryParse(name.Substring(us + 1), out int val)) return val;
        return 0;
    }

    private static void SetSerializedField(UnityEngine.Object target, string fieldName, object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty sp = so.FindProperty(fieldName);
        if (sp == null) throw new Exception("Property not found: " + fieldName + " on " + target.GetType().Name);

        if (sp.isArray && value is List<HealthMaskController> list)
        {
            sp.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++)
            {
                sp.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }
        }
        else if (value is Vector2 vec2)
        {
            sp.vector2Value = vec2;
        }
        else if (value is float floatVal)
        {
            sp.floatValue = floatVal;
        }
        else if (value is UnityEngine.Object obj)
        {
            sp.objectReferenceValue = obj;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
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
}
#endif
