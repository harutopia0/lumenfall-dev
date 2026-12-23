using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Lumenfall.Core;

namespace Lumenfall.Tests.EditMode
{
    public class AbilityAndWorldWave2EditModeTests
    {
        [Test]
        public void AbilityCatalog_HasAll14EntriesWithCustomFantasyIcons()
        {
            AbilityCatalogSO catalog = AssetDatabase.LoadAssetAtPath<AbilityCatalogSO>("Assets/Data/AbilityCatalog.asset");
            Assert.IsNotNull(catalog, "Missing Assets/Data/AbilityCatalog.asset");

            AbilityId[] expectedIds = Enum.GetValues(typeof(AbilityId))
                .Cast<AbilityId>()
                .Where(id => id != AbilityId.None)
                .ToArray();

            Assert.AreEqual(14, expectedIds.Length);
            foreach (AbilityId id in expectedIds)
            {
                Assert.IsTrue(catalog.TryGetEntry(id, out AbilityDisplayData data), $"Catalog missing {id}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(data.displayName), $"Empty displayName for {id}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(data.description), $"Empty description for {id}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(data.actionLine), $"Empty actionLine for {id}");
                Assert.IsTrue(string.IsNullOrEmpty(data.keycapLabel), $"Keycap button must be removed for {id}");
                Assert.IsNotNull(data.icon, $"Missing custom icon for {id}");

                string iconPath = AssetDatabase.GetAssetPath(data.icon);
                Assert.IsTrue(iconPath.StartsWith("Assets/Graphics/UI/AbilityIcons/"), $"Icon for {id} must be custom icon, got {iconPath}");
            }
        }

        [Test]
        public void CollectAnimations_ExistWithValidModdedFramesAndControllerStates()
        {
            var expected = new (string clipName, string stateName)[]
            {
                ("playerCollectNormal1", "CollectNormal1"),
                ("playerCollectNormal2", "CollectNormal2"),
                ("playerCollectNormal3", "CollectNormal3"),
                ("playerCollectStandToIdle", "CollectStandToIdle"),
                ("playerCollectMagical1", "CollectMagical1"),
                ("playerCollectMagical2Intro", "CollectMagical2Intro"),
                ("playerCollectMagical2", "CollectMagical2"),
                ("playerCollectMagical3", "CollectMagical3"),
                ("playerCollectMagical3b", "CollectMagical3b"),
                ("playerCollectMagicalFallIntro", "CollectMagicalFallIntro"),
                ("playerCollectMagicalFall", "CollectMagicalFall"),
                ("playerCollectMagicalLand", "CollectMagicalLand"),
                ("playerCollectProstrate", "CollectProstrate"),
                ("playerCollectSeraphLand", "CollectSeraphLand"),
                ("playerCollectSurge1", "CollectSurge1"),
                ("playerCollectSurge2", "CollectSurge2"),
                ("playerCollectSurge3", "CollectSurge3"),
                ("playerCollectSurge4", "CollectSurge4"),
                ("playerCollectVoidTempest", "CollectVoidTempest"),
            };

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/AnimatorControllers/Player.controller");
            Assert.IsNotNull(controller);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            foreach (var (clipName, stateName) in expected)
            {
                string clipPath = $"Assets/Animations/Player/{clipName}.anim";
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                Assert.IsNotNull(clip, $"Missing clip {clipPath}");
                Assert.AreEqual(12f, clip.frameRate, 0.01f, $"Clip {clipName} must run at 12 FPS matching export_alt");

                EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                Assert.IsTrue(bindings.Length > 0, $"Clip {clipName} has no sprite bindings");
                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
                Assert.IsTrue(keys.Length > 0, $"Clip {clipName} has 0 keyframes");

                int prevIdx = -1;
                foreach (ObjectReferenceKeyframe k in keys)
                {
                    Assert.IsNotNull(k.value, $"Null sprite keyframe in {clipName}");
                    string spriteAssetPath = AssetDatabase.GetAssetPath(k.value);
                    Assert.IsFalse(spriteAssetPath.Contains("149-collect-shadow"), $"Unmodded 149-collect-shadow referenced in {clipName}");
                    int sep = k.value.name.LastIndexOf('_');
                    if (sep >= 0 && int.TryParse(k.value.name.Substring(sep + 1), out int frameIdx))
                    {
                        Assert.Greater(frameIdx, prevIdx, $"Clip {clipName} frame {k.value.name} is out of numeric order");
                        prevIdx = frameIdx;
                    }
                }

                AnimatorState state = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == stateName);
                Assert.IsNotNull(state, $"Missing AnimatorState {stateName} in Player.controller");
                Assert.AreEqual(clip, state.motion, $"State {stateName} motion mismatch");
            }
        }

        [Test]
        public void All14NewPrefabs_ExistWithExpectedComponentsAndExplicitPooledObject()
        {
            GameObject spellOrb = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/SpellGetOrb_VFX.prefab");
            Assert.IsNotNull(spellOrb);
            Assert.IsNotNull(spellOrb.GetComponent<PooledObject>());
            Assert.IsNotNull(spellOrb.GetComponent<SpellGetOrbVFX>());

            GameObject turretProj = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/PracticeTurret_Projectile.prefab");
            Assert.IsNotNull(turretProj);
            Assert.IsNotNull(turretProj.GetComponent<PooledObject>());
            Assert.IsNotNull(turretProj.GetComponent<PracticeTurretProjectile>());

            AssertWorldPrefab<AbilityPickup>("AbilityPickup_Pedestal.prefab");
            AssertWorldPrefab<AbilityGate>("AbilityGate.prefab");
            AssertWorldPrefab<FountainLockSwitch>("FountainLockSwitch.prefab");
            AssertWorldPrefab<FountainGate>("FountainGate.prefab");
            AssertWorldPrefab<PrismBeamEmitter>("PrismBeam_Puzzle.prefab");
            AssertWorldPrefab<PrismBeamEmitter>("PrismBeam_TimedHazard.prefab");
            AssertWorldPrefab<PrismMirror>("PrismMirror.prefab");
            AssertWorldPrefab<PrismMirrorBell>("PrismMirror_Bell.prefab");
            AssertWorldPrefab<PrismCrystalReceiver>("PrismCrystalReceiver.prefab");
            AssertWorldPrefab<PracticeTurret>("PracticeTurret.prefab");
            GameObject hedge = AssertWorldPrefab<VeilHedge>("VeilHedge.prefab");
            Assert.AreEqual(LayerMask.NameToLayer("Enemy"), hedge.layer);
            Assert.IsNull(hedge.GetComponent<Enemy_Health>());

            AssertWorldPrefab<WorldChest>("WorldChest.prefab");

            string[] all14Prefabs =
            {
                "Assets/Prefabs/VFX/SpellGetOrb_VFX.prefab",
                "Assets/Prefabs/VFX/PracticeTurret_Projectile.prefab",
                "Assets/Prefabs/World/Interactables/AbilityPickup_Pedestal.prefab",
                "Assets/Prefabs/World/Interactables/AbilityGate.prefab",
                "Assets/Prefabs/World/Interactables/FountainLockSwitch.prefab",
                "Assets/Prefabs/World/Interactables/FountainGate.prefab",
                "Assets/Prefabs/World/Interactables/PrismBeam_Puzzle.prefab",
                "Assets/Prefabs/World/Interactables/PrismBeam_TimedHazard.prefab",
                "Assets/Prefabs/World/Interactables/PrismMirror.prefab",
                "Assets/Prefabs/World/Interactables/PrismMirror_Bell.prefab",
                "Assets/Prefabs/World/Interactables/PrismCrystalReceiver.prefab",
                "Assets/Prefabs/World/Interactables/PracticeTurret.prefab",
                "Assets/Prefabs/World/Interactables/VeilHedge.prefab",
                "Assets/Prefabs/World/Interactables/WorldChest.prefab",
            };

            foreach (string prefabPath in all14Prefabs)
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Assert.IsNotNull(go, $"Missing prefab {prefabPath}");
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.GetType().Name.Contains("TextMeshPro")) continue;
                    Assert.IsNotNull(r.sharedMaterial, $"Null material on {prefabPath} -> {r.gameObject.name} ({r.GetType().Name})");
                    Assert.AreNotEqual("Hidden/InternalErrorShader", r.sharedMaterial.shader.name, $"Error shader on {prefabPath} -> {r.gameObject.name}");
                    if (r is TrailRenderer || r is ParticleSystemRenderer || r is LineRenderer)
                    {
                        Assert.AreNotEqual("Lumenfall/Sprite-Unlit-LinearDodge", r.sharedMaterial.shader.name,
                            $"{r.GetType().Name} on {prefabPath} must not use Sprite-only LinearDodge shader");
                    }
                }
            }
        }

        [Test]
        public void CollectSpriteSheets_HaveConstantPerSheetPivots()
        {
            string[] sheetPaths =
            {
                "Assets/Graphics/Player/Knight/028-collect-magical-1.png",
                "Assets/Graphics/Player/Knight/029-collect-magical-2.png",
                "Assets/Graphics/Player/Knight/030-collect-magical-3.png",
                "Assets/Graphics/Player/Knight/139-collect-magical-3b.png",
                "Assets/Graphics/Player/Knight/063-collect-magical-fall.png",
                "Assets/Graphics/Player/Knight/064-collect-magical-land.png",
                "Assets/Graphics/Player/Knight/031-collect-normal-1.png",
                "Assets/Graphics/Player/Knight/032-collect-normal-2.png",
                "Assets/Graphics/Player/Knight/033-collect-normal-3.png",
                "Assets/Graphics/Player/Knight/045-prostrate.png",
                "Assets/Graphics/Player/Knight/074-scream-2-get.png",
                "Assets/Graphics/Player/Knight/141-collect-sd-1.png",
                "Assets/Graphics/Player/Knight/142-collect-sd-2.png",
                "Assets/Graphics/Player/Knight/143-collect-sd-3.png",
                "Assets/Graphics/Player/Knight/144-collect-sd-4.png",
                "Assets/Graphics/Player/Knight/169-dj-get-land.png",
                "Assets/Graphics/Player/Knight/199-collect-stand-to-idle.png",
            };

            foreach (string sheetPath in sheetPaths)
            {
                Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>().ToArray();
                Assert.IsTrue(sprites.Length > 0, $"No sprites in {sheetPath}");
                Vector2 firstNorm = new Vector2(sprites[0].pivot.x / sprites[0].rect.width, sprites[0].pivot.y / sprites[0].rect.height);
                foreach (Sprite s in sprites)
                {
                    Vector2 norm = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
                    Assert.Less(Mathf.Abs(norm.x - firstNorm.x), 0.002f, $"Pivot X jitter on {s.name}");
                    Assert.Less(Mathf.Abs(norm.y - firstNorm.y), 0.002f, $"Pivot Y jitter on {s.name}");
                }
            }
        }

        [Test]
        public void PlayerPrefabAndCorePersistent_HaveAcquireAndDialogueWiring()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(playerPrefab);
            Player p = playerPrefab.GetComponent<Player>();
            Assert.IsNotNull(p);
            Assert.IsNotNull(p.AbilityCatalog, "Player.prefab must reference AbilityCatalog");
            Assert.IsNotNull(p.SpellGetOrbVfxPrefab, "Player.prefab must reference SpellGetOrb_VFX");

            // Preserve playtest defaults on Player.prefab
            Player_Abilities ab = playerPrefab.GetComponent<Player_Abilities>();
            Assert.IsTrue(ab.HasGaleStep);
            Assert.IsTrue(ab.HasBriarGrip);
            Assert.IsTrue(ab.HasSeraphWings);
            Assert.IsTrue(ab.HasAstralSurge);

            Scene coreScene = EditorSceneManager.OpenScene("Assets/Scenes/Core_Persistent.unity", OpenSceneMode.Additive);
            try
            {
                AbilityAcquirePopupController popup = coreScene.GetRootGameObjects()
                    .Select(g => g.GetComponentInChildren<AbilityAcquirePopupController>(true))
                    .FirstOrDefault(c => c != null);
                Assert.IsNotNull(popup, "Core_Persistent missing AbilityAcquirePopupController");

                UnityEngine.Object trajanSdf = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Fonts/AbilityPopup/TrajanPro-Bold SDF.asset");
                UnityEngine.Object perpetuaSdf = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Fonts/AbilityPopup/Perpetua SDF.asset");
                UnityEngine.Object liberationSdf = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                Assert.IsNotNull(trajanSdf, "Missing TrajanPro-Bold SDF.asset");
                Assert.IsNotNull(perpetuaSdf, "Missing Perpetua SDF.asset");
                Assert.GreaterOrEqual(new SerializedObject(trajanSdf).FindProperty("m_FontWeightTable").arraySize, 10);
                Assert.GreaterOrEqual(new SerializedObject(perpetuaSdf).FindProperty("m_FontWeightTable").arraySize, 10);
                Assert.GreaterOrEqual(new SerializedObject(trajanSdf).FindProperty("m_CharacterTable").arraySize, 90, "TrajanPro-Bold SDF must have baked ASCII characters");
                Assert.GreaterOrEqual(new SerializedObject(perpetuaSdf).FindProperty("m_CharacterTable").arraySize, 90, "Perpetua SDF must have baked ASCII characters");
                Assert.GreaterOrEqual(new SerializedObject(trajanSdf).FindProperty("m_GlyphTable").arraySize, 90);
                Assert.GreaterOrEqual(new SerializedObject(perpetuaSdf).FindProperty("m_GlyphTable").arraySize, 90);

                AbilityDisplayData surgeData = p.AbilityCatalog.GetEntryOrDefault(AbilityId.AstralSurge);
                Assert.AreEqual(Color.white, surgeData.flashColor, "AstralSurge flashColor must be pure white (no purple flash)");

                Transform itemNameTr = popup.transform.Find("ContentRoot/RibbonBand/TextGroup/ItemName");
                Transform catLabelTr = popup.transform.Find("ContentRoot/RibbonBand/TextGroup/CategoryRow/CategoryLabel");
                Transform promptRowTr = popup.transform.Find("ContentRoot/RibbonBand/TextGroup/PromptRow");
                Transform pressTr = popup.transform.Find("ContentRoot/RibbonBand/TextGroup/PromptRow/Press");
                Transform keycapLabelTr = popup.transform.Find("ContentRoot/RibbonBand/TextGroup/PromptRow/Button/Label");
                Transform msg1Tr = popup.transform.Find("ContentRoot/RibbonBand/TextGroup/PromptRow/Msg1");
                Transform msg2Tr = popup.transform.Find("ContentRoot/RibbonBand/Msg2Group/Msg2");
                Transform stopTr = popup.transform.Find("ContentRoot/RibbonBand/StopGroup/Stop");
                Transform iconTr = popup.transform.Find("ContentRoot/RibbonBand/EmblemGroup/Icon");
                Transform frameTr = popup.transform.Find("ContentRoot/RibbonBand/EmblemGroup/EmblemFrame");

                Assert.IsNotNull(itemNameTr);
                Assert.IsNotNull(catLabelTr);
                Assert.IsNotNull(promptRowTr);
                Assert.IsNotNull(pressTr);
                Assert.IsNotNull(keycapLabelTr);
                Assert.IsNotNull(msg1Tr);
                Assert.IsNotNull(msg2Tr);
                Assert.IsNotNull(stopTr);
                Assert.IsNotNull(iconTr);
                Assert.IsNotNull(frameTr);

                Assert.IsTrue(promptRowTr.GetComponent<HorizontalLayoutGroup>().childControlWidth, "PromptRow must control child width");
                Assert.IsNull(pressTr.GetComponent<ContentSizeFitter>(), "Press must not use ContentSizeFitter under childControlWidth=true");

                SerializedObject itemNameSo = new SerializedObject(itemNameTr.GetComponent("TextMeshProUGUI"));
                Assert.AreEqual(trajanSdf, itemNameSo.FindProperty("m_fontAsset").objectReferenceValue);
                Assert.AreEqual(0, itemNameSo.FindProperty("m_fontStyle").intValue, "ItemName must use Normal (0) uniform uppercase");

                Assert.AreEqual(perpetuaSdf, new SerializedObject(pressTr.GetComponent("TextMeshProUGUI")).FindProperty("m_fontAsset").objectReferenceValue);
                Assert.AreEqual(perpetuaSdf, new SerializedObject(msg1Tr.GetComponent("TextMeshProUGUI")).FindProperty("m_fontAsset").objectReferenceValue);
                Assert.AreEqual(perpetuaSdf, new SerializedObject(msg2Tr.GetComponent("TextMeshProUGUI")).FindProperty("m_fontAsset").objectReferenceValue);

                SerializedObject labelSo = new SerializedObject(keycapLabelTr.GetComponent("TextMeshProUGUI"));
                Assert.AreEqual(liberationSdf, labelSo.FindProperty("m_fontAsset").objectReferenceValue);
                Assert.AreEqual(0, labelSo.FindProperty("m_fontStyle").intValue, "Keycap Label must use Normal (0), not Bold");

                Sprite ribbonKeycap = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Graphics/UI/AbilityPopup/UI_Ribbon_Keycap.png");
                Assert.IsNotNull(ribbonKeycap);
                Assert.Greater(ribbonKeycap.border.x, 0f);
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Graphics/UI/AbilityPopup/UI_Ribbon_EmblemFrame.png"));

                GameObject itemBurst = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/ItemGetBurst_VFX.prefab");
                Assert.IsNotNull(itemBurst, "Missing ItemGetBurst_VFX.prefab");
                Assert.IsNotNull(itemBurst.GetComponent<PooledObject>());
                Assert.IsNotNull(p.ItemGetBurstVfxPrefab, "Player.prefab must wire ItemGetBurst_VFX");
                Assert.IsFalse(System.IO.File.Exists("Assets/Scripts/Editor/OneShotRibbonPopupRebuild.cs"), "OneShotRibbonPopupRebuild.cs must be removed");
                Assert.IsFalse(System.IO.File.Exists("Assets/Scripts/Editor/OneShotPopupAndInteractablesBuilder.cs"), "OneShotPopupAndInteractablesBuilder.cs must be removed");
                Assert.IsFalse(System.IO.File.Exists("Assets/Scripts/Editor/OneShotWidescreenPopupFixer.cs"), "OneShotWidescreenPopupFixer.cs must be removed");
                Assert.IsFalse(System.IO.File.Exists("Assets/Scripts/Editor/OneShotOrnateRibbonBuilder.cs"), "OneShotOrnateRibbonBuilder.cs must be removed");
                Assert.IsFalse(System.IO.File.Exists("Assets/Scripts/Editor/OneShotPrecisionPopupBuilder.cs"), "OneShotPrecisionPopupBuilder.cs must be removed");
                Assert.IsFalse(System.IO.File.Exists("Assets/Scripts/Editor/OneShotSymmetricalPopupBuilder.cs"), "OneShotSymmetricalPopupBuilder.cs must be removed");
                Assert.IsFalse(System.IO.File.Exists("Assets/Scripts/Editor/OneShotTallPopupAndTestSceneBuilder.cs"), "OneShotTallPopupAndTestSceneBuilder.cs must be removed");
                Assert.IsFalse(System.IO.File.Exists("Assets/Scripts/Editor/OneShotPopupSymmetryFixer.cs"), "OneShotPopupSymmetryFixer.cs must be removed");

                RectTransform bandRt = popup.transform.Find("ContentRoot/RibbonBand").GetComponent<RectTransform>();
                RectTransform frameRt = frameTr.GetComponent<RectTransform>();
                RectTransform iconRt = iconTr.GetComponent<RectTransform>();
                RectTransform promptRt = promptRowTr.GetComponent<RectTransform>();
                Assert.AreEqual(0f, promptRt.sizeDelta.x, 0.001f, "PromptRow.sizeDelta.x must be 0 so Msg1 centers cleanly");
                Assert.GreaterOrEqual(bandRt.sizeDelta.y, 540f, "RibbonBand must have generous height");
                Assert.GreaterOrEqual(iconRt.sizeDelta.x, 136f, "Skill icon must be large and clearly readable");

                Transform catDotLeft = popup.transform.Find("ContentRoot/RibbonBand/TextGroup/CategoryRow/CategoryDot");
                Transform catDotRight = popup.transform.Find("ContentRoot/RibbonBand/TextGroup/CategoryRow/CategoryDotRight");
                Transform stopLeft = popup.transform.Find("ContentRoot/RibbonBand/StopGroup/Stop");
                Transform stopRight = popup.transform.Find("ContentRoot/RibbonBand/StopGroup/StopRight");
                Transform continueLbl = popup.transform.Find("ContentRoot/RibbonBand/StopGroup/ContinueLabel");
                Assert.IsNotNull(catDotRight, "CategoryRow missing symmetrical CategoryDotRight");
                Assert.IsNotNull(stopRight, "StopGroup missing symmetrical StopRight");
                Assert.AreEqual(0, catDotLeft.GetSiblingIndex(), "CategoryDot must be left of CategoryLabel");
                Assert.AreEqual(1, catLabelTr.GetSiblingIndex(), "CategoryLabel must sit between CategoryDot and CategoryDotRight");
                Assert.AreEqual(2, catDotRight.GetSiblingIndex(), "CategoryDotRight must be right of CategoryLabel");
                Assert.AreEqual(0, stopLeft.GetSiblingIndex(), "Stop must be left of ContinueLabel");
                Assert.AreEqual(1, continueLbl.GetSiblingIndex(), "ContinueLabel must sit between Stop and StopRight");
                Assert.AreEqual(2, stopRight.GetSiblingIndex(), "StopRight must be right of ContinueLabel");

                RectTransform stopGrpRt = popup.transform.Find("ContentRoot/RibbonBand/StopGroup").GetComponent<RectTransform>();
                Assert.Greater(stopGrpRt.anchoredPosition.y, -bandRt.sizeDelta.y * 0.5f + 20f, "Continue prompt must sit strictly inside dark band");

                RectTransform botBorderRt = popup.transform.Find("ContentRoot/RibbonBand/BottomBorder").GetComponent<RectTransform>();
                Assert.AreEqual(0.5f, botBorderRt.pivot.y, 0.001f, "BottomBorder pivot.y must be 0.5 so flipped scale stays inside RibbonBand");
                Assert.Greater(botBorderRt.anchoredPosition.y, 0f, "BottomBorder must sit inside RibbonBand");

                Transform topCrest = popup.transform.Find("ContentRoot/RibbonBand/TopCrest");
                Transform botCrest = popup.transform.Find("ContentRoot/RibbonBand/BottomCrest");
                Assert.IsNotNull(topCrest, "RibbonBand missing TopCrest");
                Assert.IsNotNull(botCrest, "RibbonBand missing BottomCrest");
                Assert.IsNotNull(topCrest.GetComponent<Image>().sprite, "TopCrest missing sprite");
                Assert.IsNotNull(botCrest.GetComponent<Image>().sprite, "BottomCrest missing sprite");

                Assert.IsNull(popup.transform.Find("ContentRoot/RibbonBand/LeftBracket"), "LeftBracket must be removed");
                Assert.IsNull(popup.transform.Find("ContentRoot/RibbonBand/RightBracket"), "RightBracket must be removed");

                Transform wingsTr = popup.transform.Find("ContentRoot/RibbonBand/EmblemGroup/EmblemWings");
                Assert.IsNotNull(wingsTr, "EmblemGroup missing EmblemWings");
                Assert.IsNotNull(wingsTr.GetComponent<Image>().sprite, "EmblemWings missing sprite");

                Assert.AreEqual(0f, popup.transform.Find("ContentRoot/RibbonBand/EmblemGroup").GetComponent<RectTransform>().anchoredPosition.x, 0.001f);
                Assert.AreEqual(0f, popup.transform.Find("ContentRoot/RibbonBand/TextGroup").GetComponent<RectTransform>().anchoredPosition.x, 0.001f);
                Assert.AreEqual(0f, popup.transform.Find("ContentRoot/RibbonBand/Msg2Group").GetComponent<RectTransform>().anchoredPosition.x, 0.001f);
                Assert.AreEqual(0f, popup.transform.Find("ContentRoot/RibbonBand/StopGroup").GetComponent<RectTransform>().anchoredPosition.x, 0.001f);

                SerializedObject popupSo = new SerializedObject(popup);
                Assert.LessOrEqual(popupSo.FindProperty("minDisplayDuration").floatValue, 0.6f, "Popup minDisplayDuration must be snappy");
                Assert.LessOrEqual(popupSo.FindProperty("stopStageDelay").floatValue, 0.6f, "Popup stopStageDelay must be snappy");
                Assert.LessOrEqual(popupSo.FindProperty("fadeOutDuration").floatValue, 0.35f, "Popup fadeOutDuration must be snappy");

                Assert.AreEqual(0f, bandRt.anchorMin.x, 0.001f, "RibbonBand must span full screen width");
                Assert.AreEqual(1f, bandRt.anchorMax.x, 0.001f, "RibbonBand must span full screen width");
                Assert.AreEqual(0f, bandRt.sizeDelta.x, 0.001f, "RibbonBand must span full screen width");
                Assert.LessOrEqual(iconRt.sizeDelta.x, frameRt.sizeDelta.x * 0.75f, "Popup Icon must fit strictly inside EmblemFrame");
                Assert.LessOrEqual(iconRt.sizeDelta.y, frameRt.sizeDelta.y * 0.75f, "Popup Icon must fit strictly inside EmblemFrame");

                string[] upgradedPrefabs =
                {
                    "Assets/Prefabs/VFX/PracticeTurret_Projectile.prefab",
                    "Assets/Prefabs/World/Interactables/WorldChest.prefab",
                    "Assets/Prefabs/World/Interactables/PracticeTurret.prefab",
                    "Assets/Prefabs/World/Interactables/PrismBeam_Puzzle.prefab",
                    "Assets/Prefabs/World/Interactables/PrismBeam_TimedHazard.prefab",
                    "Assets/Prefabs/World/Interactables/PrismMirror.prefab",
                    "Assets/Prefabs/World/Interactables/PrismMirror_Bell.prefab",
                    "Assets/Prefabs/World/Interactables/PrismCrystalReceiver.prefab",
                    "Assets/Prefabs/World/Interactables/FountainLockSwitch.prefab",
                    "Assets/Prefabs/World/Interactables/FountainGate.prefab",
                    "Assets/Prefabs/World/Interactables/AbilityGate.prefab",
                    "Assets/Prefabs/World/Interactables/VeilHedge.prefab",
                    "Assets/Prefabs/World/Interactables/VeilGate.prefab",
                    "Assets/Prefabs/World/Interactables/ShortcutGate_Vertical.prefab",
                    "Assets/Prefabs/World/Interactables/ShortcutLever.prefab",
                    "Assets/Prefabs/World/Interactables/OneWayHatch_Horizontal.prefab",
                };
                foreach (string pfPath in upgradedPrefabs)
                {
                    GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(pfPath);
                    Assert.IsNotNull(pf, $"Missing upgraded prefab {pfPath}");
                    foreach (SpriteRenderer sr in pf.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        if (sr.sprite != null)
                        {
                            string spPath = AssetDatabase.GetAssetPath(sr.sprite);
                            Assert.IsFalse(spPath.Contains("VFX_SolidSquare") || spPath.Contains("TestWhiteSquare"),
                                $"Placeholder square sprite {spPath} still on {pfPath} -> {sr.gameObject.name}");
                        }

                        if (sr.drawMode == SpriteDrawMode.Tiled || sr.drawMode == SpriteDrawMode.Sliced)
                        {
                            Assert.AreEqual(Vector3.one, sr.transform.localScale,
                                $"Tiled/Sliced SpriteRenderer on {pfPath} -> {sr.gameObject.name} must have localScale == (1,1,1) to avoid double-scaling");
                        }
                    }
                }

                GameObject oldDialogue = coreScene.GetRootGameObjects()
                    .FirstOrDefault(g => g.name == "Canvas_Dialogue");
                Assert.IsNull(oldDialogue, "Core_Persistent should not contain Canvas_Dialogue");
            }
            finally
            {
                EditorSceneManager.CloseScene(coreScene, true);
            }
        }

        [Test]
        public void TestScenesFolder_ContainsWaveABAndEnemyRosterWithoutDuplicatePlayerOrCamera()
        {
            Assert.IsTrue(System.IO.File.Exists("Assets/Scenes/Tests/Test_EnemyRoster.unity"));
            Assert.IsTrue(System.IO.File.Exists("Assets/Scenes/Tests/Test_WaveAB_Mechanics.unity"));

            Scene testSc = EditorSceneManager.OpenScene("Assets/Scenes/Tests/Test_WaveAB_Mechanics.unity", OpenSceneMode.Single);
            Assert.IsNotNull(GameObject.Find("Spawn_Default"), "Test_WaveAB_Mechanics must have Spawn_Default");
            Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<RoomSceneSettings>(), "Missing RoomSceneSettings");
            Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<CameraLockArea>(), "Missing CameraLockArea");
            Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<Camera>(), "Test scene must not duplicate Main Camera");
            Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<Player>(), "Test scene must not duplicate Player");
            Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<TestSceneAbilityResetter>(), "Test_WaveAB_Mechanics must have TestSceneAbilityResetter so player starts with 0 abilities");
            AbilityPickup[] testPickups = UnityEngine.Object.FindObjectsByType<AbilityPickup>(FindObjectsInactive.Include);
            Assert.AreEqual(14, testPickups.Length, "Test_WaveAB_Mechanics must have all 14 AbilityPickup pedestals");
            Assert.AreEqual(14, testPickups.Select(p => p.AbilityId).Distinct().Count(), "All 14 pedestals must be distinct AbilityIds");
            Assert.GreaterOrEqual(UnityEngine.Object.FindObjectsByType<FountainGate>(FindObjectsInactive.Include).Length, 2);
            Assert.GreaterOrEqual(UnityEngine.Object.FindObjectsByType<WorldChest>(FindObjectsInactive.Include).Length, 2);
            Assert.GreaterOrEqual(UnityEngine.Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsInactive.Include).Length, 1, "Test_WaveAB_Mechanics must use real biome Tilemap");
            Assert.IsNotNull(GameObject.Find("Global Light 2D"), "Test_WaveAB_Mechanics must have Global Light 2D");

            GameObject platform = GameObject.Find("Platform");
            GameObject ground = GameObject.Find("Ground");
            GameObject spawnDefault = GameObject.Find("Spawn_Default");
            Assert.IsNotNull(platform, "Test_WaveAB_Mechanics must have Platform");
            Assert.IsNotNull(ground, "Test_WaveAB_Mechanics must have Ground");
            Assert.IsNotNull(platform.GetComponent<HideTilemap>(), "Platform must have HideTilemap");
            Assert.IsNotNull(ground.GetComponent<HideTilemap>(), "Ground must have HideTilemap");

            UnityEngine.Tilemaps.TilemapRenderer tmr = ground.GetComponent<UnityEngine.Tilemaps.TilemapRenderer>();
            Assert.IsNotNull(tmr);
            Assert.IsFalse(tmr.enabled, "Ground TilemapRenderer must be hidden");

            CompositeCollider2D comp = ground.GetComponent<CompositeCollider2D>();
            Assert.IsNotNull(comp);
            Assert.Greater(comp.pathCount, 0, "Ground CompositeCollider2D must have baked geometry paths");

            Assert.IsNotNull(spawnDefault.GetComponent<SpawnPoint>(), "Spawn_Default must have SpawnPoint");
            Assert.IsNotNull(spawnDefault.GetComponent<RespawnMarker>(), "Spawn_Default must have RespawnMarker");

            Assert.IsFalse(System.IO.File.Exists("Assets/Scripts/Editor/WaveABAssetBuilder.cs"), "WaveABAssetBuilder.cs must be removed");
            Assert.IsFalse(System.IO.File.Exists("Assets/Scripts/Editor/TestSceneBiomeFixer.cs"), "TestSceneBiomeFixer.cs must be removed");
            Assert.IsFalse(System.IO.File.Exists("Assets/Scripts/Editor/WaveABPolishFixer.cs"), "WaveABPolishFixer.cs must be removed");
            Assert.IsFalse(System.IO.File.Exists("Assets/Scripts/Editor/ExportAltVfxParityFixer.cs"), "ExportAltVfxParityFixer.cs must be removed");

            GameObject spellOrb = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/SpellGetOrb_VFX.prefab");
            Transform orbTrail = spellOrb.transform.Find("Trail");
            Assert.IsNotNull(orbTrail);
            Assert.AreEqual(0.1f, orbTrail.GetComponent<TrailRenderer>().time, 0.001f);
            Assert.IsFalse(spellOrb.transform.Find("Pt Idle").gameObject.activeSelf, "Pt Idle must be inactive matching Ruins1_24");
            Assert.IsFalse(spellOrb.transform.Find("Pt Zoom").gameObject.activeSelf, "Pt Zoom must be inactive matching Ruins1_24");

            Material trailMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/VFX/SpellGetOrb_Trail_Mat.mat");
            Material voidTrailMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/VFX/SpellGetOrb_VoidTrail_Mat.mat");
            Assert.IsNotNull(trailMat);
            Assert.IsNotNull(voidTrailMat);
            Assert.IsNotNull(trailMat.GetTexture("_BaseMap"));
            Assert.IsNotNull(voidTrailMat.GetTexture("_BaseMap"));
            Assert.AreEqual("trail_white", trailMat.GetTexture("_BaseMap").name);
            Assert.AreEqual("trail_black", voidTrailMat.GetTexture("_BaseMap").name);

            GameObject pedestal = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/AbilityPickup_Pedestal.prefab");
            Transform activeOrb = pedestal.transform.Find("ActiveOrbVisual");
            Assert.IsNotNull(activeOrb);
            Assert.IsNotNull(activeOrb.GetComponent<Animator>(), "Pedestal ActiveOrbVisual must play ShinyItem_Plink animation");
            Assert.AreEqual("Spell_UnlitAlpha_Mat", activeOrb.GetComponent<SpriteRenderer>().sharedMaterial.name);
            Transform whiteWave = activeOrb.Find("White Wave");
            Assert.IsNotNull(whiteWave, "Pedestal must have White Wave child");
            Assert.IsNotNull(whiteWave.GetComponent<WaveEffectControl>(), "White Wave must use WaveEffectControl");
            Assert.IsFalse(whiteWave.gameObject.activeSelf, "White Wave must start inactive and pulse every 2.2s");
            Transform appearTrail = activeOrb.Find("Appear Trail");
            Assert.IsNotNull(appearTrail, "Pedestal must have Appear Trail particle child");
            Assert.IsFalse(appearTrail.gameObject.activeSelf, "Appear Trail must be inactive at rest matching Shiny Item");

            AnimationClip surge2 = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Player/playerCollectSurge2.anim");
            Assert.IsNotNull(surge2);
            Assert.IsFalse(surge2.isLooping, "playerCollectSurge2 must be Once (non-looping) matching export_alt");

            AnimationClip magical1 = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Player/playerCollectMagical1.anim");
            Assert.IsNotNull(magical1);
            Assert.IsTrue(magical1.isLooping, "playerCollectMagical1 must loop smoothly during levitation matching export_alt");

            SerializedObject orbSo = new SerializedObject(spellOrb.GetComponent<SpellGetOrbVFX>());
            Assert.IsNotNull(spellOrb.GetComponent<SpriteRenderer>().sprite, "SpellGetOrb_VFX SpriteRenderer.sprite must not be null");
            Assert.IsNotNull(orbSo.FindProperty("lightOrbSprite").objectReferenceValue, "SpellGetOrb_VFX lightOrbSprite must be assigned");
            Assert.IsNotNull(orbSo.FindProperty("voidOrbSprite").objectReferenceValue, "SpellGetOrb_VFX voidOrbSprite must be assigned");

            PromptMarker pedMarker = pedestal.GetComponentInChildren<PromptMarker>(true);
            Assert.IsNotNull(pedMarker, "Pedestal missing PromptMarker");
            Assert.GreaterOrEqual(pedMarker.transform.localPosition.y, 3.2f, "Pedestal PromptMarker must sit cleanly above light mote");

            AbilityCatalogSO catalog = AssetDatabase.LoadAssetAtPath<AbilityCatalogSO>("Assets/Data/AbilityCatalog.asset");
            Assert.IsTrue(catalog.TryGetEntry(AbilityId.UmbralVeil, out AbilityDisplayData veilData));
            Assert.AreEqual(AbilityAcquireStyle.ShadowCloak, veilData.acquireStyle, "UmbralVeil must use ShadowCloak void acquire style");
        }

        private static GameObject AssertWorldPrefab<T>(string fileName) where T : Component
        {
            string path = $"Assets/Prefabs/World/Interactables/{fileName}";
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(go, $"Missing prefab {path}");
            Assert.IsNotNull(go.GetComponent<T>(), $"Prefab {fileName} missing {typeof(T).Name}");
            return go;
        }
    }
}
