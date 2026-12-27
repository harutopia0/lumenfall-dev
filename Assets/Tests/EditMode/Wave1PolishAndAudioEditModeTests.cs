using System.Linq;
using System.Text.RegularExpressions;
using Lumenfall.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lumenfall.Tests.EditMode
{
    public class Wave1PolishAndAudioEditModeTests
    {
        private static readonly (string clipPath, float fps, bool loop, int count, int startIdx)[] ChargeAndFocusClips =
        {
            ("Assets/Animations/Player/playerAstralSurgeChargeGround.anim", 20f, false, 4, 0),
            ("Assets/Animations/Player/playerAstralSurgeChargeGroundLoop.anim", 20f, true, 4, 4),
            ("Assets/Animations/Player/playerAstralSurgeChargeWall.anim", 20f, false, 6, 0),
            ("Assets/Animations/Player/playerAstralSurgeChargeWallLoop.anim", 20f, true, 3, 6),
            ("Assets/Animations/Player/playerLumenMend.anim", 12f, false, 2, 0),
            ("Assets/Animations/Player/playerLumenMendLoop.anim", 12f, true, 5, 2),
            ("Assets/Animations/Player/playerLumenMendGet.anim", 12f, false, 6, 0),
            ("Assets/Animations/Player/playerLumenMendGetLoop.anim", 12f, true, 5, 6),
        };

        [Test]
        public void ChargeAndFocusClips_MatchExportAltLoopStartSlicesAndNumericOrder()
        {
            foreach (var (clipPath, fps, loop, count, startIdx) in ChargeAndFocusClips)
            {
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                Assert.IsNotNull(clip, $"Missing clip '{clipPath}'.");
                Assert.AreEqual(fps, clip.frameRate, 0.01f, $"Unexpected fps on '{clipPath}'.");
                Assert.AreEqual(loop, clip.isLooping, $"Unexpected isLooping on '{clipPath}'.");

                var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                Assert.IsNotEmpty(bindings, $"Missing sprite binding on '{clipPath}'.");
                var keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
                Assert.AreEqual(count, keys.Length, $"Unexpected frame count on '{clipPath}'.");

                for (int i = 0; i < keys.Length; i++)
                {
                    Sprite sp = keys[i].value as Sprite;
                    Assert.IsNotNull(sp);
                    Match m = Regex.Match(sp.name, @"_(\d+)$");
                    Assert.IsTrue(m.Success);
                    Assert.AreEqual(startIdx + i, int.Parse(m.Groups[1].Value),
                        $"Unexpected sprite index at frame {i} of '{clipPath}' ('{sp.name}').");
                }
            }
        }

        [Test]
        public void PlayerController_WiresIntroToLoopTransitionsForChargeAndFocus()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/AnimatorControllers/Player.controller");
            Assert.IsNotNull(ctrl);

            AnimatorStateMachine rootSm = ctrl.layers[0].stateMachine;
            foreach (var (introName, loopName) in new[]
            {
                ("playerAstralSurgeChargeGround", "playerAstralSurgeChargeGroundLoop"),
                ("playerAstralSurgeChargeWall", "playerAstralSurgeChargeWallLoop"),
                ("playerLumenMend", "playerLumenMendLoop"),
                ("playerLumenMendGet", "playerLumenMendGetLoop"),
            })
            {
                AnimatorState intro = FindStateRecursive(rootSm, introName);
                AnimatorState loop = FindStateRecursive(rootSm, loopName);
                Assert.IsNotNull(intro, $"Missing state '{introName}'.");
                Assert.IsNotNull(loop, $"Missing state '{loopName}'.");
                Assert.IsTrue(intro.transitions.Any(t => t.destinationState == loop && t.hasExitTime),
                    $"Missing hasExitTime transition {introName} -> {loopName}.");
            }
        }

        [Test]
        public void BiomeAudioCatalogAndCorePersistent_AreWired()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeAudioCatalogSO>("Assets/Data/Audio/BiomeAudioCatalog.asset");
            Assert.IsNotNull(catalog, "Missing Assets/Data/Audio/BiomeAudioCatalog.asset");
            Assert.IsNotNull(catalog.mainMenuBgm);
            Assert.IsNotNull(catalog.bossStandardBgm);
            Assert.IsNotNull(catalog.bossEchoBgm);
            Assert.IsNotNull(catalog.bossFinaleBgm);

            foreach (MapZone zone in new[] { MapZone.GlowcapCaverns, MapZone.Ribhaven, MapZone.TrefoilSanctum })
            {
                Assert.IsTrue(catalog.TryGetBiome(zone, out var entry), $"Missing BiomeAudioEntry for {zone}");
                Assert.IsNotNull(entry.explorationBgm, $"Missing explorationBgm for {zone}");
                Assert.IsNotNull(entry.ambientLoop, $"Missing ambientLoop for {zone}");
            }

            Scene core = EditorSceneManager.OpenScene("Assets/Scenes/Core_Persistent.unity", OpenSceneMode.Additive);
            try
            {
                var ctrl = core.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<BiomeAudioController>(true))
                    .FirstOrDefault();
                Assert.IsNotNull(ctrl, "Core_Persistent missing BiomeAudioController.");
                Assert.AreSame(catalog, ctrl.Catalog);
            }
            finally
            {
                EditorSceneManager.CloseScene(core, true);
            }
        }

        [Test]
        public void PlayerPrefab_HasLowHealthHeartbeatCueWired()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(prefab);
            Player_Audio pa = prefab.GetComponent<Player_Audio>();
            Assert.IsNotNull(pa);
            var so = new SerializedObject(pa);
            var clips = so.FindProperty("lowHealthHeartbeatCue").FindPropertyRelative("clips");
            Assert.AreEqual(3, clips.arraySize);
            for (int i = 0; i < 3; i++)
            {
                Assert.IsNotNull(clips.GetArrayElementAtIndex(i).objectReferenceValue);
            }
        }

        [Test]
        public void BreakablePropsAndDebrisVfx_AreProperlyConfigured()
        {
            GameObject debris = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/BreakablePropDebris_VFX.prefab");
            Assert.IsNotNull(debris);
            Assert.IsNotNull(debris.GetComponent<PooledObject>());
            Assert.IsNotNull(debris.GetComponent<BreakablePropDebrisVFX>());
            var debrisSr = debris.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(debrisSr);
            Assert.AreEqual("Gameplay", debrisSr.sortingLayerName);
            Assert.AreEqual(0, debrisSr.sortingOrder);

            int breakableLayer = LayerMask.NameToLayer("Breakable");
            foreach (string path in new[]
            {
                "Assets/Prefabs/Map/Glowcap Caverns/Props/GC_Prop_BreakBonePillar_01.prefab",
                "Assets/Prefabs/Map/Ribhaven/Props/RH_Break_Mound_01.prefab",
                "Assets/Prefabs/Map/Trefoil Sanctum/Props/TS_Break_Sprouts_01.prefab",
            })
            {
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(pf, $"Missing '{path}'.");
                Assert.AreEqual(breakableLayer, pf.layer, $"'{path}' must be on Breakable layer.");
                var col = pf.GetComponent<BoxCollider2D>();
                Assert.IsNotNull(col);
                Assert.IsTrue(col.isTrigger);
                Assert.IsNotNull(pf.GetComponent<BreakableProp>());
                Transform rem = pf.transform.Find("Remnant");
                Assert.IsNotNull(rem, $"'{path}' expected Remnant child.");
                Assert.IsFalse(rem.gameObject.activeSelf, $"'{path}' Remnant must start inactive.");
            }

            foreach (string structuralPath in new[]
            {
                "Assets/Prefabs/Map/Glowcap Caverns/Props/GC_Prop_BreakWall_01.prefab",
                "Assets/Prefabs/Map/Glowcap Caverns/Props/GC_Prop_BreakWall_02.prefab",
                "Assets/Prefabs/Map/Glowcap Caverns/Props/GC_Prop_BreakWall_Cracked_01.prefab",
                "Assets/Prefabs/Map/Ribhaven/Props/RH_Break_Wall_01.prefab",
                "Assets/Prefabs/Map/Ribhaven/Props/RH_Break_WallHouse_01.prefab",
                "Assets/Prefabs/Map/Ribhaven/Props/RH_Break_RubbleWall_01.prefab",
                "Assets/Prefabs/Map/Ribhaven/Props/RH_Break_Platform_01.prefab",
                "Assets/Prefabs/Map/Ribhaven/Props/RH_Break_Platform_02.prefab",
            })
            {
                GameObject spf = AssetDatabase.LoadAssetAtPath<GameObject>(structuralPath);
                Assert.IsNotNull(spf, $"Missing '{structuralPath}'.");
                Assert.IsNull(spf.GetComponent<BreakableProp>(), $"Structural prefab '{structuralPath}' must NOT have BreakableProp.");
            }
        }

        [Test]
        public void BoneLiftPrefab_UsesExportAltHeroPlatformStickAndNoInterpolation()
        {
            GameObject liftPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/BoneLift.prefab");
            Assert.IsNotNull(liftPf);
            Assert.IsNotNull(liftPf.GetComponent<HeroPlatformStick>(), "BoneLift.prefab must have HeroPlatformStick.");
            Rigidbody2D rb = liftPf.GetComponent<Rigidbody2D>();
            Assert.IsNotNull(rb);
            Assert.AreEqual(RigidbodyInterpolation2D.None, rb.interpolation, "BoneLift Rigidbody2D must use Interpolation=None matching export_alt RuinsLift.");
        }

        private static AnimatorState FindStateRecursive(AnimatorStateMachine sm, string name)
        {
            foreach (var child in sm.states)
            {
                if (child.state.name == name) return child.state;
            }
            foreach (var sub in sm.stateMachines)
            {
                var found = FindStateRecursive(sub.stateMachine, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
