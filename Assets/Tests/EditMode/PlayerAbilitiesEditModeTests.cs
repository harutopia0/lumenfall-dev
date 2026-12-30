using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Lumenfall.Core;

namespace Lumenfall.Tests.EditMode
{
    public class PlayerAbilitiesEditModeTests
    {
        private static readonly string[] PooledSpellAndVfxPrefabs =
        {
            "Assets/Prefabs/LumenBolt_Projectile.prefab",
            "Assets/Prefabs/EclipseLance_Projectile.prefab",
            "Assets/Prefabs/Starfall_Shockwave.prefab",
            "Assets/Prefabs/Cataclysm_Shockwave.prefab",
            "Assets/Prefabs/Cataclysm_MegaWave.prefab",
            "Assets/Prefabs/AstralWail_Burst.prefab",
            "Assets/Prefabs/VoidTempest_Burst.prefab",
            "Assets/Prefabs/VFX/LumenBolt_Muzzle_VFX.prefab",
            "Assets/Prefabs/VFX/EclipseLance_Muzzle_VFX.prefab",
            "Assets/Prefabs/VFX/UmbralVeil_Burst_VFX.prefab"
        };

        [Test]
        public void PlayerPrefab_HasNoMissingScripts_AndDefaultsToBaseTier()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(playerPrefab, "Missing Assets/Prefabs/Player.prefab");

            foreach (Transform t in playerPrefab.GetComponentsInChildren<Transform>(true))
            {
                Component[] comps = t.GetComponents<Component>();
                for (int i = 0; i < comps.Length; i++)
                {
                    Assert.IsNotNull(comps[i], $"Missing script component on Player.prefab child '{t.name}'.");
                }
            }

            Player_Abilities abilities = playerPrefab.GetComponent<Player_Abilities>();
            Assert.IsNotNull(abilities, "Player.prefab must have Player_Abilities component.");
            Assert.IsTrue(abilities.HasGaleStep);
            Assert.IsFalse(abilities.HasUmbralVeil, "Umbral Veil must default to false on Player.prefab.");
            Assert.AreEqual(Player_Abilities.SpellTier.Base, abilities.LumenBoltTier);
            Assert.AreEqual(Player_Abilities.SpellTier.Base, abilities.StarfallSlamTier);
            Assert.AreEqual(Player_Abilities.SpellTier.Base, abilities.AstralWailTier);

            Player_Lumen lumen = playerPrefab.GetComponent<Player_Lumen>();
            Assert.IsNotNull(lumen, "Player.prefab must have Player_Lumen.");
            Assert.AreEqual(99, lumen.MaxLumen);
            Assert.AreEqual(11, lumen.LumenPerHit);
            Assert.AreEqual(33, lumen.MendLumenCost);

            Player_BladeSlashController bladeSlash = playerPrefab.GetComponent<Player_BladeSlashController>();
            Assert.IsNotNull(bladeSlash, "Player.prefab must have Player_BladeSlashController.");
            Assert.IsNotNull(bladeSlash.Config, "Player_BladeSlashController.Config must be assigned.");
        }

        [Test]
        public void PlayerPrefab_SerializedSpellVfxAndAudioFields_AreNonNull()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(playerPrefab);

            Player_Spells spells = playerPrefab.GetComponent<Player_Spells>();
            Assert.IsNotNull(spells);
            SerializedObject soSpells = new SerializedObject(spells);
            Assert.IsNotNull(soSpells.FindProperty("lumenBoltPrefab").objectReferenceValue, "lumenBoltPrefab");
            Assert.IsNotNull(soSpells.FindProperty("eclipseLancePrefab").objectReferenceValue, "eclipseLancePrefab");
            Assert.AreEqual(0f, spells.StarfallAirLiftForce, 0.001f);
            Assert.AreEqual(0.4f, spells.StarfallPostLandInvulnDuration, 0.001f);
            Assert.AreEqual(20f, playerPrefab.GetComponent<Player>().galeStepSpeed, 0.001f);

            Player_VFX vfx = playerPrefab.GetComponent<Player_VFX>();
            Assert.IsNotNull(vfx);
            SerializedObject soVfx = new SerializedObject(vfx);
            string[] vfxProps =
            {
                "galeStepVfxPrefab", "galeStepPuffVfxPrefab", "umbralVeilBurstVfxPrefab",
                "umbralVeilParticles", "umbralVeilRechargeVfx", "lumenBoltMuzzlePrefab", "eclipseLanceMuzzlePrefab",
                "astralWailPrefab", "voidTempestPrefab", "starfallTrailObj", "cataclysmTrailObj",
                "starfallShockwavePrefab", "cataclysmShockwavePrefab", "cataclysmMegaWavePrefab"
            };
            foreach (string prop in vfxProps)
            {
                Assert.IsNotNull(soVfx.FindProperty(prop).objectReferenceValue, $"Player_VFX.{prop} must be assigned.");
            }
        }

        [Test]
        public void PooledSpellAndVfxPrefabs_HaveExplicitPooledObject_AndValidClips()
        {
            foreach (string path in PooledSpellAndVfxPrefabs)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing prefab: {path}");
                Assert.IsNotNull(prefab.GetComponent<PooledObject>(), $"Explicit PooledObject missing on {path}");

                foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
                {
                    Component[] comps = t.GetComponents<Component>();
                    for (int i = 0; i < comps.Length; i++)
                    {
                        Assert.IsNotNull(comps[i], $"Missing script on {path} child '{t.name}'.");
                    }
                }
            }

            LumenBolt_Projectile lv1Bolt = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LumenBolt_Projectile.prefab").GetComponent<LumenBolt_Projectile>();
            Assert.AreEqual(15f, lv1Bolt.Damage, 0.001f);
            Assert.AreEqual(40f, lv1Bolt.Speed, 0.001f);
            Assert.AreEqual(0.45f, lv1Bolt.Lifetime, 0.001f);
            Assert.IsFalse(lv1Bolt.PierceWalls);

            LumenBolt_Projectile lv2Lance = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EclipseLance_Projectile.prefab").GetComponent<LumenBolt_Projectile>();
            Assert.AreEqual(30f, lv2Lance.Damage, 0.001f);
            Assert.AreEqual(45f, lv2Lance.Speed, 0.001f);
            Assert.AreEqual(0.475f, lv2Lance.Lifetime, 0.001f);
            Assert.IsTrue(lv2Lance.PierceWalls);

            Starfall_Shockwave lv1Wave = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Starfall_Shockwave.prefab").GetComponent<Starfall_Shockwave>();
            Assert.AreEqual(20f, lv1Wave.Damage, 0.001f);

            Starfall_Shockwave lv2Wave1 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cataclysm_Shockwave.prefab").GetComponent<Starfall_Shockwave>();
            Assert.AreEqual(35f, lv2Wave1.Damage, 0.001f);

            Starfall_Shockwave lv2Wave2 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cataclysm_MegaWave.prefab").GetComponent<Starfall_Shockwave>();
            Assert.AreEqual(15f, lv2Wave2.Damage, 0.001f);

            AstralWail_Burst lv1Wail = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AstralWail_Burst.prefab").GetComponent<AstralWail_Burst>();
            Assert.AreEqual(13f, lv1Wail.DamagePerHit, 0.001f);
            Assert.AreEqual(3, lv1Wail.MaxHitsPerTarget);

            AstralWail_Burst lv2Void = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VoidTempest_Burst.prefab").GetComponent<AstralWail_Burst>();
            Assert.AreEqual(20f, lv2Void.DamagePerHit, 0.001f);
            Assert.AreEqual(4, lv2Void.MaxHitsPerTarget);
        }

        [Test]
        public void PlayerController_HasAllFantasyParametersAndUpgradedStates()
        {
            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/AnimatorControllers/Player.controller");
            Assert.IsNotNull(ctrl);

            HashSet<string> paramNames = new HashSet<string>(ctrl.parameters.Select(p => p.name));
            string[] expectedParams =
            {
                "galeStep", "umbralVeil", "galeStepToIdle", "briarCling", "briarLeap",
                "bladeSlash", "bladeSlashAlt", "bladeSlashDirY", "briarWallSlash",
                "seraphJump", "astralSurgeCharge", "astralSurge", "astralSurgeChargeCancel",
                "astralSurgeBrake", "astralSurgeImpact", "lumenMend", "lumenMendGet",
                "lumenMendGetOnce", "lumenMendEnd", "lumenBolt", "astralWail",
                "starfallAntic", "starfallPlunge", "starfallLand", "spellTier", "astralWailPhase"
            };
            foreach (string p in expectedParams)
            {
                Assert.IsTrue(paramNames.Contains(p), $"Player.controller missing parameter '{p}'.");
            }
            Assert.IsFalse(paramNames.Contains("starfallToIdle"), "Legacy starfallToIdle parameter must be removed.");

            Dictionary<string, AnimatorState> allStates = new Dictionary<string, AnimatorState>();
            CollectStates(ctrl.layers[0].stateMachine, allStates);

            string[] expectedStates =
            {
                "playerGaleStep", "playerUmbralVeil", "playerGaleStepToIdle",
                "playerBriarCling", "playerBriarLeap", "playerBladeSlash", "playerBladeSlashAlt",
                "playerBladeUpSlash", "playerBladeDownSlash", "playerBriarWallSlash",
                "playerSeraphJump", "playerAstralSurge", "playerLumenMend",
                "playerLumenBoltAntic", "playerLumenBoltCast", "playerEclipseLanceCast",
                "playerStarfallAntic", "playerStarfallPlunge", "playerCataclysmPlunge",
                "playerStarfallLand", "playerCataclysmLand",
                "playerAstralWailAntic", "playerAstralWailCast", "playerAstralWailEnd",
                "playerVoidTempestCast", "playerVoidTempestEnd"
            };
            foreach (string st in expectedStates)
            {
                Assert.IsTrue(allStates.ContainsKey(st), $"Player.controller missing state '{st}'.");
                Assert.IsNotNull(allStates[st].motion, $"Player.controller state '{st}' has null motion clip.");
                Assert.Greater(allStates[st].motion.averageDuration, 0f, $"Clip for '{st}' must have duration > 0.");
            }
        }

        [Test]
        public void AllPlayerAndSpellVfxRenderers_UseGameplaySortingLayer_AndZeroSortingOrder()
        {
            List<string> paths = new List<string>(PooledSpellAndVfxPrefabs)
            {
                "Assets/Prefabs/Player.prefab",
                "Assets/Prefabs/VFX/HardLand_VFX.prefab",
                "Assets/Prefabs/VFX/HardLandRock_VFX.prefab",
                "Assets/Prefabs/VFX/SlashHit_VFX.prefab"
            };

            foreach (string path in paths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing prefab: {path}");
                foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    Assert.AreEqual("Gameplay", r.sortingLayerName, $"{path}/{r.name} must use Gameplay sorting layer.");
                    Assert.AreEqual(0, r.sortingOrder, $"{path}/{r.name} must use sortingOrder = 0 for Z-depth sorting.");
                }
            }

            // Verify export_alt shockwave polygon hitbox widths
            PolygonCollider2D lv1WaveCol = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Starfall_Shockwave.prefab").GetComponent<PolygonCollider2D>();
            Assert.IsNotNull(lv1WaveCol);
            Vector2[] lv1Pts = lv1WaveCol.GetPath(0);
            Assert.AreEqual(16.02f, lv1Pts.Max(p => p.x) - lv1Pts.Min(p => p.x), 0.05f);
            PolygonCollider2D lv2WaveCol = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cataclysm_Shockwave.prefab").GetComponent<PolygonCollider2D>();
            Assert.IsNotNull(lv2WaveCol);
            Vector2[] lv2Pts = lv2WaveCol.GetPath(0);
            Assert.AreEqual(20.24f, lv2Pts.Max(p => p.x) - lv2Pts.Min(p => p.x), 0.05f);

            // Verify export_alt blend mode shaders on Spell VFX
            Assert.AreEqual("Lumenfall/Sprite-Unlit-Screen", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Starfall_Shockwave.prefab").transform.Find("Blast_VFX").GetComponent<SpriteRenderer>().sharedMaterial.shader.name);
            Assert.AreEqual("Lumenfall/Sprite-Unlit-Screen", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cataclysm_Shockwave.prefab").transform.Find("Blast_VFX").GetComponent<SpriteRenderer>().sharedMaterial.shader.name);
            Assert.AreEqual("Lumenfall/Sprite-Unlit-LinearDodge", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AstralWail_Burst.prefab").GetComponent<SpriteRenderer>().sharedMaterial.shader.name);
            Assert.AreEqual("Lumenfall/Sprite-Unlit-Alpha", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VoidTempest_Burst.prefab").GetComponent<SpriteRenderer>().sharedMaterial.shader.name);
        }

        [Test]
        public void QuakeAndScreamClips_EndWithNullSpriteKeyframe_AndLifetimesCoverClips()
        {
            string[] clipPaths =
            {
                "Assets/Animations/Spells/cataclysmBlast.anim",
                "Assets/Animations/Spells/cataclysmPillar.anim",
                "Assets/Animations/Spells/cataclysmMega.anim",
                "Assets/Animations/Spells/astralWailBurst.anim",
                "Assets/Animations/Spells/voidTempestBurst.anim"
            };

            foreach (string path in clipPaths)
            {
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                Assert.IsNotNull(clip, $"Missing clip: {path}");

                EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                EditorCurveBinding spriteBinding = bindings.FirstOrDefault(b => b.type == typeof(SpriteRenderer) && b.propertyName == "m_Sprite");
                Assert.AreEqual("m_Sprite", spriteBinding.propertyName, $"Missing m_Sprite binding on {path}");

                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, spriteBinding);
                Assert.IsNotNull(keys);
                Assert.Greater(keys.Length, 1, $"Expected multiple sprite keys on {path}");
                Assert.IsNull(keys[keys.Length - 1].value, $"{path} must end with a null sprite keyframe so it hides immediately.");
            }

            AnimationClip catBlast = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Spells/cataclysmBlast.anim");
            Assert.IsTrue(catBlast.events.Any(e => e.functionName == "OnShockwaveHitboxEnd"), "cataclysmBlast must retain OnShockwaveHitboxEnd.");

            AnimationClip catMega = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Spells/cataclysmMega.anim");
            Assert.IsTrue(catMega.events.Any(e => e.functionName == "OnShockwaveHitboxStart"), "cataclysmMega must retain OnShockwaveHitboxStart.");
            Assert.IsTrue(catMega.events.Any(e => e.functionName == "OnShockwaveHitboxEnd"), "cataclysmMega must retain OnShockwaveHitboxEnd.");

            AnimationClip astralBurst = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Spells/astralWailBurst.anim");
            AnimationEvent astralDestroy = astralBurst.events.FirstOrDefault(e => e.functionName == "DestroySelf");
            Assert.GreaterOrEqual(astralDestroy.time, 0.64f, "astralWailBurst DestroySelf must occur at >= 0.64s.");

            AnimationClip voidBurst = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Spells/voidTempestBurst.anim");
            AnimationEvent voidDestroy = voidBurst.events.FirstOrDefault(e => e.functionName == "DestroySelf");
            Assert.GreaterOrEqual(voidDestroy.time, 0.666f, "voidTempestBurst DestroySelf must occur at >= 0.666s so voidTempestBase finishes.");

            GameObject megaWave = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cataclysm_MegaWave.prefab");
            SerializedObject soAuto = new SerializedObject(megaWave.GetComponent<AutoDestroyVFX>());
            Assert.GreaterOrEqual(soAuto.FindProperty("autoDespawnAfterSeconds").floatValue, 0.50f, "Cataclysm_MegaWave autoDespawnAfterSeconds must cover cataclysmMega.anim.");
        }

        [Test]
        public void RemainingPlayerVfx_UseExportAltShaders_AndGameplaySorting()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(playerPrefab);

            SerializedObject soVfx = new SerializedObject(playerPrefab.GetComponent<Player_VFX>());

            AssertChildShader(soVfx, "lumenMendChargeObj", "Lumenfall/Sprite-Unlit-Screen");
            AssertChildShader(soVfx, "seraphWingsAnim", "Lumenfall/Sprite-Unlit-LinearDodge");
            AssertChildShader(soVfx, "slashVfxAnim", "Lumenfall/Sprite-Unlit-Alpha");
            AssertChildShader(soVfx, "astralSurgeChargeObj", "Lumenfall/Sprite-Unlit-Alpha");
            AssertChildShader(soVfx, "astralSurgeTrailObj", "Lumenfall/Sprite-Unlit-Alpha");

            AssertPrefabShaderAndSorting(soVfx, "lumenMendBurstPrefab", "Lumenfall/Sprite-Unlit-Screen");
            AssertPrefabShaderAndSorting(soVfx, "galeStepVfxPrefab", "Lumenfall/Sprite-Unlit-Alpha");
            AssertPrefabShaderAndSorting(soVfx, "astralSurgeBurstPrefab", "Lumenfall/Sprite-Unlit-Alpha");
            AssertPrefabShaderAndSorting(soVfx, "astralSurgeTrailEndPrefab", "Lumenfall/Sprite-Unlit-Alpha");
            AssertPrefabShaderAndSorting(soVfx, "astralSurgeBreakPrefab", "Lumenfall/Sprite-Unlit-Alpha");
            AssertPrefabShaderAndSorting(soVfx, "astralSurgeWallHitVfxPrefab", "Lumenfall/Sprite-Unlit-Alpha");
        }

        private static void AssertChildShader(SerializedObject soVfx, string propName, string expectedShader)
        {
            UnityEngine.Object obj = soVfx.FindProperty(propName).objectReferenceValue;
            Assert.IsNotNull(obj, $"Player_VFX.{propName} must be assigned.");
            GameObject go = obj as GameObject ?? (obj as Component)?.gameObject;
            Assert.IsNotNull(go, $"Player_VFX.{propName} could not resolve to GameObject.");

            SpriteRenderer[] renderers = go.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.Greater(renderers.Length, 0, $"No SpriteRenderer under {go.name}");
            foreach (SpriteRenderer sr in renderers)
            {
                Assert.AreEqual(expectedShader, sr.sharedMaterial.shader.name, $"{go.name}/{sr.name} shader mismatch.");
                Assert.AreEqual("Gameplay", sr.sortingLayerName, $"{go.name}/{sr.name} must use Gameplay sorting layer.");
                Assert.AreEqual(0, sr.sortingOrder, $"{go.name}/{sr.name} must use sortingOrder = 0.");
            }
        }

        private static void AssertPrefabShaderAndSorting(SerializedObject soVfx, string propName, string expectedShader)
        {
            GameObject prefab = soVfx.FindProperty(propName).objectReferenceValue as GameObject;
            Assert.IsNotNull(prefab, $"Player_VFX.{propName} must be assigned.");

            SpriteRenderer[] srs = prefab.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.Greater(srs.Length, 0, $"No SpriteRenderer in {prefab.name}");
            foreach (SpriteRenderer sr in srs)
            {
                Assert.AreEqual(expectedShader, sr.sharedMaterial.shader.name, $"{prefab.name}/{sr.name} shader mismatch.");
            }

            foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                Assert.AreEqual("Gameplay", r.sortingLayerName, $"{prefab.name}/{r.name} must use Gameplay sorting layer.");
                Assert.AreEqual(0, r.sortingOrder, $"{prefab.name}/{r.name} must use sortingOrder = 0.");
            }
        }

        [Test]
        public void PlayerController_StarfallTransitions_AreTierGatedForLv1AndLv2()
        {
            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/AnimatorControllers/Player.controller");
            Dictionary<string, AnimatorState> allStates = new Dictionary<string, AnimatorState>();
            CollectStates(ctrl.layers[0].stateMachine, allStates);

            AnimatorState antic = allStates["playerStarfallAntic"];
            AnimatorState plungeLv1 = allStates["playerStarfallPlunge"];
            AnimatorState plungeLv2 = allStates["playerCataclysmPlunge"];
            AnimatorState landLv2 = allStates["playerCataclysmLand"];

            AnimatorStateTransition toLv1 = antic.transitions.FirstOrDefault(t => t.destinationState == plungeLv1);
            AnimatorStateTransition toLv2 = antic.transitions.FirstOrDefault(t => t.destinationState == plungeLv2);
            Assert.IsNotNull(toLv1);
            Assert.IsNotNull(toLv2);
            Assert.IsTrue(toLv1.conditions.Any(c => c.parameter == "spellTier" && c.mode == AnimatorConditionMode.Less && c.threshold == 2f), "Lv1 plunge must require spellTier < 2.");
            Assert.IsTrue(toLv2.conditions.Any(c => c.parameter == "spellTier" && c.mode == AnimatorConditionMode.Equals && c.threshold == 2f), "Lv2 plunge must require spellTier == 2.");
            Assert.IsTrue(plungeLv2.transitions.Any(t => t.destinationState == landLv2), "Lv2 plunge must transition to playerCataclysmLand.");
        }

        [Test]
        public void SkillParityFix2_LumenBoltVfx_And_CoreHudSoulOrb_UseExpectedShaders()
        {
            string[] boltVfxPaths =
            {
                "Assets/Prefabs/VFX/LumenBolt_Impact_VFX.prefab",
                "Assets/Prefabs/VFX/LumenBolt_Expire_VFX.prefab",
                "Assets/Prefabs/VFX/LumenBolt_WallImpact_VFX.prefab"
            };
            foreach (string path in boltVfxPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing prefab: {path}");
                foreach (SpriteRenderer sr in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    Assert.AreEqual("Lumenfall/Sprite-Unlit-Screen", sr.sharedMaterial.shader.name, $"{path}/{sr.name} must use Screen shader.");
                    Assert.AreEqual("Gameplay", sr.sortingLayerName);
                    Assert.AreEqual(0, sr.sortingOrder);
                }
            }

            Scene coreScene = EditorSceneManager.OpenScene("Assets/Scenes/Core_Persistent.unity", OpenSceneMode.Additive);
            try
            {
                GameObject hudSystem = coreScene.GetRootGameObjects().FirstOrDefault(go => go.name == "HUD System");
                Assert.IsNotNull(hudSystem, "Missing HUD System in Core_Persistent.unity");

                SpriteRenderer whiteFlashSr = hudSystem.GetComponentsInChildren<SpriteRenderer>(true)
                    .FirstOrDefault(sr => sr.gameObject.name == "White Flash");
                SpriteRenderer burstAnimSr = hudSystem.GetComponentsInChildren<SpriteRenderer>(true)
                    .FirstOrDefault(sr => sr.gameObject.name == "Burst Anim");
                SpriteRenderer orbFullSr = hudSystem.GetComponentsInChildren<SpriteRenderer>(true)
                    .FirstOrDefault(sr => sr.gameObject.name == "Orb Full");

                Assert.IsNotNull(whiteFlashSr, "Missing White Flash SpriteRenderer");
                Assert.IsNotNull(burstAnimSr, "Missing Burst Anim SpriteRenderer");
                Assert.IsNotNull(orbFullSr, "Missing Orb Full SpriteRenderer");
                Assert.AreEqual("Lumenfall/HUD/SpriteScreen", whiteFlashSr.sharedMaterial.shader.name);
                Assert.AreEqual("Lumenfall/HUD/SpriteScreen", burstAnimSr.sharedMaterial.shader.name);
                Assert.AreEqual("Lumenfall/HUD/SpriteScreen", orbFullSr.sharedMaterial.shader.name);

                Assert.IsNotNull(hudSystem.GetComponentInChildren<Lumenfall.UI.HUD.LumenOrbController>(true), "HUD System missing LumenOrbController");
                Assert.IsNull(hudSystem.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Eyes"), "Soul Orb HUD must not contain Eyes object");
            }
            finally
            {
                if (coreScene.IsValid())
                {
                    EditorSceneManager.CloseScene(coreScene, true);
                }
            }
        }

        [Test]
        public void SkillParityFix2_EclipseLanceMuzzle_UmbralVeilVfx_And_QuakeLandClips_MatchExportAlt()
        {
            // 1. Eclipse Lance muzzle: 6 non-null frames + trailing null at 0.25s + DestroySelf at 0.25s
            AnimationClip muzzleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Spells/eclipseLanceMuzzle.anim");
            EditorCurveBinding muzzleBinding = AnimationUtility.GetObjectReferenceCurveBindings(muzzleClip)
                .First(b => b.type == typeof(SpriteRenderer) && b.propertyName == "m_Sprite");
            ObjectReferenceKeyframe[] muzzleKeys = AnimationUtility.GetObjectReferenceCurve(muzzleClip, muzzleBinding);
            Assert.AreEqual(7, muzzleKeys.Length);
            for (int i = 0; i < 6; i++)
            {
                Assert.IsNotNull(muzzleKeys[i].value, $"eclipseLanceMuzzle frame {i} must be non-null.");
            }
            Assert.IsNull(muzzleKeys[6].value, "eclipseLanceMuzzle must end with null keyframe.");
            Assert.AreEqual(0.25f, muzzleKeys[6].time, 0.001f);
            Assert.AreEqual(0.25f, muzzleClip.events.First(e => e.functionName == "DestroySelf").time, 0.001f);

            // 2. Umbral Veil Burst (Shadow Ring removed)
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/UmbralVeil_Ring_VFX.prefab"), "UmbralVeil_Ring_VFX.prefab must be deleted.");
            GameObject burstPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/UmbralVeil_Burst_VFX.prefab");
            Assert.AreEqual(1.92f, burstPrefab.transform.localScale.x, 0.01f);
            AnimationClip burstClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/VFX/umbralVeilBurst.anim");
            EditorCurveBinding burstBinding = AnimationUtility.GetObjectReferenceCurveBindings(burstClip)
                .First(b => b.type == typeof(SpriteRenderer) && b.propertyName == "m_Sprite");
            ObjectReferenceKeyframe[] burstKeys = AnimationUtility.GetObjectReferenceCurve(burstClip, burstBinding);
            Assert.IsNull(burstKeys[burstKeys.Length - 1].value);

            // 3. Quake Land Lv1 (9 frames, 0.75s) and Lv2 (14 frames, 0.70s)
            AnimationClip lv1Land = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Player/playerStarfallLand.anim");
            EditorCurveBinding lv1Binding = AnimationUtility.GetObjectReferenceCurveBindings(lv1Land)
                .First(b => b.type == typeof(SpriteRenderer) && b.propertyName == "m_Sprite");
            Assert.AreEqual(9, AnimationUtility.GetObjectReferenceCurve(lv1Land, lv1Binding).Length);
            Assert.AreEqual(0.75f, lv1Land.events.First(e => e.functionName == "CurrentStateTrigger").time, 0.001f);

            AnimationClip lv2Land = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Player/playerCataclysmLand.anim");
            EditorCurveBinding lv2Binding = AnimationUtility.GetObjectReferenceCurveBindings(lv2Land)
                .First(b => b.type == typeof(SpriteRenderer) && b.propertyName == "m_Sprite");
            Assert.AreEqual(14, AnimationUtility.GetObjectReferenceCurve(lv2Land, lv2Binding).Length);
            Assert.AreEqual(0.35f, lv2Land.events.First(e => e.functionName == "CustomAnimationTrigger").time, 0.001f);
            Assert.AreEqual(0.70f, lv2Land.events.First(e => e.functionName == "CurrentStateTrigger").time, 0.001f);
        }

        [Test]
        public void ParityFix3_HowlingNoBase_UmbralVeilWorldParticles_And_BilinearTextures()
        {
            GameObject astralPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AstralWail_Burst.prefab");
            GameObject voidPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VoidTempest_Burst.prefab");
            Assert.IsNull(astralPrefab.transform.Find("Base_VFX"), "AstralWail_Burst must not have Base_VFX.");
            Assert.IsNull(voidPrefab.transform.Find("Base_VFX"), "VoidTempest_Burst must not have Base_VFX.");

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            SerializedObject soVfx = new SerializedObject(playerPrefab.GetComponent<Player_VFX>());
            Assert.AreEqual(new Vector3(-1.10f, -0.58f, 0.00101f), soVfx.FindProperty("umbralVeilBurstOffset").vector3Value);

            Assert.AreEqual(-0.58f, AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Starfall_Shockwave.prefab").transform.Find("Blast_VFX").localPosition.y, 0.001f);
            Assert.AreEqual(-0.80f, AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cataclysm_Shockwave.prefab").transform.Find("Blast_VFX").localPosition.y, 0.001f);
            Assert.AreEqual(-4.27f, AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cataclysm_MegaWave.prefab").transform.Find("Pillar_VFX").localPosition.y, 0.001f);

            ParticleSystem umbralPs = soVfx.FindProperty("umbralVeilParticles").objectReferenceValue as ParticleSystem;
            Assert.IsNotNull(umbralPs, "Player_VFX.umbralVeilParticles must be assigned.");
            Assert.AreEqual(ParticleSystemSimulationSpace.World, umbralPs.main.simulationSpace);
            Assert.GreaterOrEqual(umbralPs.emission.rateOverTime.constant, 250f);

            string[] bilinearPaths =
            {
                "Assets/Graphics/Player/Light Effects/003-focus-effect.png",
                "Assets/Graphics/Player/Light Effects/005-burst-effect.png"
            };
            foreach (string texPath in bilinearPaths)
            {
                TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                Assert.IsNotNull(ti, $"Missing TextureImporter at {texPath}");
                Assert.AreEqual(FilterMode.Bilinear, ti.filterMode, $"{texPath} must use Bilinear filtering.");
            }
        }

        [Test]
        public void ParityFix4_FullExportAltOffsetScaleHitboxAndTimingParity()
        {
            // 1. Cataclysm_MegaWave Pillar_VFX matches exact export_alt offset (-0.14, -4.27, -0.0005)
            GameObject megaWave = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cataclysm_MegaWave.prefab");
            Assert.AreEqual(new Vector3(-0.14f, -4.27f, -0.0005f), megaWave.transform.Find("Pillar_VFX").localPosition);

            // 2. Cataclysm_Shockwave: no Shade_VFX, Blast_VFX scale (2.88, 3.29), 008-quake-blast clip, delayed hitbox
            GameObject catWave = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cataclysm_Shockwave.prefab");
            Assert.IsNull(catWave.transform.Find("Shade_VFX"), "Cataclysm_Shockwave must not have extra Shade_VFX.");
            Transform catBlastTr = catWave.transform.Find("Blast_VFX");
            Assert.AreEqual(new Vector3(0.085f, -0.80f, -0.0014f), catBlastTr.localPosition);
            Assert.AreEqual(new Vector3(2.88f, 3.29f, 1f), catBlastTr.localScale);
            Assert.IsFalse(new SerializedObject(catWave.GetComponent<Starfall_Shockwave>()).FindProperty("activateHitboxOnSpawn").boolValue);

            // 3. Starfall_Shockwave: Blast_VFX scale (2.07, 2.05), delayed hitbox
            GameObject starWave = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Starfall_Shockwave.prefab");
            Transform starBlastTr = starWave.transform.Find("Blast_VFX");
            Assert.AreEqual(new Vector3(0.03f, -0.58f, -0.0014f), starBlastTr.localPosition);
            Assert.AreEqual(new Vector3(2.07f, 2.05f, 1f), starBlastTr.localScale);
            Assert.IsFalse(new SerializedObject(starWave.GetComponent<Starfall_Shockwave>()).FindProperty("activateHitboxOnSpawn").boolValue);

            // 4. Both starfallBlast and cataclysmBlast fire OnShockwaveHitboxStart@0.10s and OnShockwaveHitboxEnd@0.20s
            foreach (string clipPath in new[] { "Assets/Animations/Spells/starfallBlast.anim", "Assets/Animations/Spells/cataclysmBlast.anim" })
            {
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                Assert.AreEqual(0.10f, clip.events.First(e => e.functionName == "OnShockwaveHitboxStart").time, 0.001f, clipPath);
                Assert.AreEqual(0.20f, clip.events.First(e => e.functionName == "OnShockwaveHitboxEnd").time, 0.001f, clipPath);
            }

            // 5. Player.prefab Dive_Charge_VFX and Player_VFX offsets
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            SerializedObject soVfx = new SerializedObject(playerPrefab.GetComponent<Player_VFX>());
            GameObject diveChargeObj = soVfx.FindProperty("starfallChargeObj").objectReferenceValue as GameObject;
            Assert.IsNotNull(diveChargeObj);
            Transform diveCharge = diveChargeObj.transform;
            Assert.AreEqual(new Vector3(-0.36f, -0.21f, -0.0013f), diveCharge.localPosition);
            Assert.AreEqual(new Vector3(3f, 3f, 1f), diveCharge.localScale);

            Assert.AreEqual(new Vector3(-4.11f, -0.55f, -0.0001f), soVfx.FindProperty("galeStepVfxOffset").vector3Value);
            Assert.AreEqual(new Vector3(1.13f, 0f, -0.001f), soVfx.FindProperty("lumenBoltMuzzleOffset").vector3Value);
            Assert.AreEqual(new Vector3(1.31f, -0.03f, -0.001f), soVfx.FindProperty("eclipseLanceMuzzleOffset").vector3Value);
            Assert.AreEqual(4.74f, soVfx.FindProperty("voidTempestOffset").vector3Value.y, 0.001f);

            // 6. Projectiles and standalone VFX scales
            GameObject bolt = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LumenBolt_Projectile.prefab");
            Assert.AreEqual(Vector3.one, bolt.transform.localScale);
            BoxCollider2D boltBox = bolt.GetComponent<BoxCollider2D>();
            Assert.AreEqual(Vector2.zero, boltBox.offset);
            Assert.AreEqual(new Vector2(4f, 1.75f), boltBox.size);

            GameObject lance = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EclipseLance_Projectile.prefab");
            Assert.AreEqual(Vector3.one, lance.transform.localScale);
            BoxCollider2D lanceBox = lance.GetComponent<BoxCollider2D>();
            Assert.AreEqual(new Vector2(4.5f, 2f), lanceBox.size);

            Assert.AreEqual(Vector3.one, AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/LumenBolt_Muzzle_VFX.prefab").transform.localScale);
            Assert.AreEqual(new Vector3(1.5f, 1.5f, 1f), AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/EclipseLance_Muzzle_VFX.prefab").transform.localScale);
            Assert.AreEqual(Vector3.one, AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/LumenBolt_WallImpact_VFX.prefab").transform.localScale);
            Assert.AreEqual(new Vector3(-1.6f, 1.6f, 1f), AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/GaleStep_Effect_VFX.prefab").transform.localScale);

            // 7. lumenBoltIntro @ 20fps and umbralVeilRecharge OnUmbralVeilRechargeFinished @ 1.05s
            AnimationClip introClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Spells/lumenBoltIntro.anim");
            Assert.AreEqual(20f, introClip.frameRate, 0.001f);

            AnimationClip rechargeClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/VFX/umbralVeilRecharge.anim");
            Assert.AreEqual(1.05f, rechargeClip.events.First(e => e.functionName == "OnUmbralVeilRechargeFinished").time, 0.001f);
        }

        [Test]
        public void ParityFix5_DashPivots_UmbralVeilParticles_And_DeadAssetsRemoved()
        {
            // 1. UmbralVeil_Particles matches export_alt Shadow Dash Blobs (Shape scaling, Circle shape, ForceModule enabled)
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            SerializedObject soVfx = new SerializedObject(playerPrefab.GetComponent<Player_VFX>());
            ParticleSystem umbralPs = soVfx.FindProperty("umbralVeilParticles").objectReferenceValue as ParticleSystem;
            Assert.IsNotNull(umbralPs);
            Assert.AreEqual(ParticleSystemScalingMode.Shape, umbralPs.main.scalingMode);
            Assert.AreEqual(ParticleSystemShapeType.Circle, umbralPs.shape.shapeType);
            Assert.IsTrue(umbralPs.forceOverLifetime.enabled);

            // 2. 121-shadow-dash and 002-dash sprite pivots aligned with export_alt
            Sprite[] shadowDashSprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Graphics/Player/Knight/121-shadow-dash.png").OfType<Sprite>().ToArray();
            Assert.AreEqual(11, shadowDashSprites.Length);
            foreach (Sprite s in shadowDashSprites)
            {
                Vector2 normPivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
                Assert.AreEqual(0.445f, normPivot.x, 0.005f, $"{s.name} pivot.x");
                Assert.AreEqual(0.483f, normPivot.y, 0.005f, $"{s.name} pivot.y");
            }

            Sprite[] dashSprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Graphics/Player/Knight/002-dash.png").OfType<Sprite>().ToArray();
            Assert.AreEqual(12, dashSprites.Length);
            foreach (Sprite s in dashSprites)
            {
                Vector2 normPivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
                Assert.AreEqual(0.25f, normPivot.x, 0.005f, $"{s.name} pivot.x");
                Assert.AreEqual(0.57f, normPivot.y, 0.005f, $"{s.name} pivot.y");
            }

            // 3. Dead unused Spell Base / ShadeBurst anims and controllers removed
            string[] removedPaths =
            {
                "Assets/Animations/Spells/astralWailBase.anim",
                "Assets/Animations/Spells/AstralWail_Base.controller",
                "Assets/Animations/Spells/voidTempestBase.anim",
                "Assets/Animations/Spells/VoidTempest_Base.controller",
                "Assets/Animations/Spells/cataclysmShadeBurst.anim",
                "Assets/Animations/Spells/Cataclysm_ShadeBurst.controller"
            };
            foreach (string path in removedPaths)
            {
                Assert.IsNull(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path), $"Dead asset must be deleted: {path}");
            }
        }

        private static void CollectStates(AnimatorStateMachine sm, Dictionary<string, AnimatorState> dict)
        {
            foreach (ChildAnimatorState cs in sm.states)
            {
                dict[cs.state.name] = cs.state;
            }
            foreach (ChildAnimatorStateMachine child in sm.stateMachines)
            {
                CollectStates(child.stateMachine, dict);
            }
        }
    }
}
