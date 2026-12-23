using System.Collections.Generic;
using System.IO;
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
    public class EnemyRosterEditModeTests
    {
        private static readonly (string prefabName, float expectedHp, float expectedDamage)[] ExpectedSingleEnemies =
        {
            ("Enemy_Turfback", 8f, 1f),
            ("Enemy_Cinderback", 8f, 1f),
            ("Enemy_Leafback", 8f, 1f),
            ("Enemy_Clingmite", 8f, 1f),
            ("Enemy_Ashmite", 8f, 1f),
            ("Enemy_VaultBeetle", 8f, 1f),
            ("Enemy_Sporeflit", 15f, 1f),
            ("Enemy_PetalMoth", 15f, 1f),
            ("Enemy_Ashwraith", 13f, 1f),
            ("Enemy_PrismWisp", 13f, 1f),
            ("Enemy_MarrowDuelist", 180f, 1f),
            ("Enemy_BloomflameSprout", 50f, 1f),
            ("Enemy_BloomflameWarden", 80f, 1f),
            ("Enemy_BloomflameDread", 100f, 2f),
            ("Boss_RingfallElder", 200f, 1f),
        };

        private static readonly string[] ExpectedVfxPrefabs =
        {
            "Assets/Prefabs/VFX/Enemies/SoulOrb_Projectile.prefab",
            "Assets/Prefabs/VFX/Enemies/SoulOrb_ImpactVfx.prefab",
            "Assets/Prefabs/VFX/Enemies/Bloomflame_Fireball.prefab",
            "Assets/Prefabs/VFX/Enemies/Bloomflame_BallExplodeVfx.prefab",
            "Assets/Prefabs/VFX/Enemies/Bloomflame_TeleVfx.prefab",
            "Assets/Prefabs/VFX/Enemies/Bloomflame_Pillar.prefab",
            "Assets/Prefabs/VFX/Enemies/BriarBeast_SpitGlob.prefab",
            "Assets/Prefabs/VFX/Enemies/Ringfall_Ring.prefab",
            "Assets/Prefabs/VFX/Enemies/Bloomflame_DeathExplodeVfx.prefab",
            "Assets/Prefabs/VFX/Enemies/Ringfall_DeathVfx.prefab",
            "Assets/Prefabs/VFX/Enemies/Ringfall_WarpVfx.prefab",
            "Assets/Prefabs/VFX/Enemies/MarrowDuelist_TeleVfx.prefab",
            "Assets/Prefabs/VFX/Enemies/BriarBeast_CorpseChunk.prefab",
        };

        [Test]
        public void All16EnemyAndBossPrefabs_Exist_WithValidComponentsAndExportAltStats()
        {
            foreach (var (name, expectedHp, expectedDmg) in ExpectedSingleEnemies)
            {
                string path = $"Assets/Prefabs/Enemies/{name}.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing prefab: {path}");
                Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(prefab), $"Missing script on {name}");

                Enemy_Health health = prefab.GetComponent<Enemy_Health>();
                Assert.IsNotNull(health, $"Missing Enemy_Health on {name}");
                Assert.AreEqual(expectedHp, health.MaxHp, 0.01f, $"HP mismatch on {name}");

                Enemy_ContactDamage cd = prefab.GetComponent<Enemy_ContactDamage>();
                Assert.IsNotNull(cd, $"Missing Enemy_ContactDamage on {name}");
                Assert.AreEqual(expectedDmg, cd.ContactDamage, 0.01f, $"ContactDamage mismatch on {name}");

                Animator anim = prefab.GetComponentInChildren<Animator>(true);
                Assert.IsNotNull(anim, $"Missing Animator on {name}");
                Assert.IsNotNull(anim.runtimeAnimatorController, $"Missing AnimatorController on {name}");

                Collider2D bodyCol = prefab.GetComponent<Collider2D>();
                Assert.IsNotNull(bodyCol, $"Missing BodyCollider on {name}");
                Assert.IsFalse(bodyCol.isTrigger, $"BodyCollider on {name} must be solid (isTrigger == false)");

                SpriteRenderer sr = prefab.GetComponentInChildren<SpriteRenderer>(true);
                Assert.IsNotNull(sr, $"Missing SpriteRenderer on {name}");
                Assert.IsNotNull(sr.sprite, $"Missing default sprite on {name}");
                Assert.AreEqual(64f, sr.sprite.pixelsPerUnit, 0.01f, $"Sprite PPU must be 64 on {name}");
            }

            // Solo Boss_BriarBeast (unified single Enemy + IArenaBossEncounter component on root GameObject)
            GameObject briar = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_BriarBeast.prefab");
            Assert.IsNotNull(briar, "Missing Boss_BriarBeast.prefab");
            Boss_BriarBeast coord = briar.GetComponent<Boss_BriarBeast>();
            Assert.IsNotNull(coord);
            Assert.IsTrue(coord is IArenaBossEncounter, "Boss_BriarBeast must implement IArenaBossEncounter");
            Assert.AreEqual(1, briar.GetComponents<Enemy>().Length, "Boss_BriarBeast must have exactly 1 Enemy component");
            Assert.AreEqual(LayerMask.NameToLayer("Enemy"), briar.layer, "Boss_BriarBeast root layer must be Enemy");
            Assert.AreEqual(300f, briar.GetComponent<Enemy_Health>().MaxHp, 0.01f);

            // Verify BUG-02..05 wiring fixes
            GameObject spore = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Sporeflit.prefab");
            GameObject petal = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_PetalMoth.prefab");
            Assert.IsTrue(((SoundCue)GetField(spore.GetComponent<Enemy_Sporeflit>(), "emergeCue")).IsValid, "Sporeflit emergeCue missing");
            Assert.IsTrue(((SoundCue)GetField(petal.GetComponent<Enemy_PetalMoth>(), "emergeCue")).IsValid, "PetalMoth emergeCue missing");
            Assert.IsNotNull(GetField(coord, "rollEffectVisual"), "BriarBeast rollEffectVisual missing");

            GameObject spit = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Enemies/BriarBeast_SpitGlob.prefab");
            EnemySpitGlob spitComp = spit.GetComponent<EnemySpitGlob>();
            Assert.IsNotNull(spitComp, "BriarBeast_SpitGlob must use EnemySpitGlob");
            Assert.AreEqual(6208, ((LayerMask)GetField(spitComp, "whatIsGround")).value, "SpitGlob whatIsGround must be Ground|Ground_NoSlide|Breakable (6208)");
            Assert.AreEqual(128, ((LayerMask)GetField(spitComp, "whatIsPlayer")).value, "SpitGlob whatIsPlayer must be Player (128)");
            Assert.AreEqual(0.9f * Enemy.ExportAltGravityScale, spit.GetComponent<Rigidbody2D>().gravityScale, 0.05f, "SpitGlob gravityScale");
            Assert.IsFalse(coord.GetComponent<Collider2D>().isTrigger, "BriarBeast BodyCollider must be solid");
            Assert.AreEqual(2.0f * Enemy.ExportAltGravityScale, coord.GetComponent<Rigidbody2D>().gravityScale, 0.05f, "Beast gravityScale");
            EnemyMeleeHitbox hitBall = (EnemyMeleeHitbox)GetField(coord, "hitBallHitbox");
            Assert.IsNotNull(hitBall, "Beast missing hitBallHitbox");
            Assert.AreEqual(LayerMask.NameToLayer("Enemy"), hitBall.gameObject.layer, "HitBall layer must be Enemy");
            Assert.AreEqual(128, ((LayerMask)GetField(hitBall, "whatIsPlayer")).value, "HitBall whatIsPlayer must be Player (128)");

            GameObject duelist = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab");
            Assert.Greater(duelist.GetComponentInChildren<EnemyMeleeHitbox>(true).transform.localPosition.x, 0f, "MarrowDuelist MeleeHitbox should face +X (Right-normalized)");
        }

        private static object GetField(object obj, string name)
        {
            var t = obj.GetType();
            while (t != null)
            {
                var f = t.GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(obj);
                t = t.BaseType;
            }
            return null;
        }

        [Test]
        public void AllPooledProjectileAndHazardPrefabs_HaveExplicitPooledObjectAndIPoolable()
        {
            foreach (string path in ExpectedVfxPrefabs)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing pooled prefab: {path}");
                Assert.IsNotNull(prefab.GetComponent<PooledObject>(), $"Missing explicit PooledObject on {path}");
                Assert.IsNotNull(prefab.GetComponent<IPoolable>(), $"Missing IPoolable implementation on {path}");
            }
        }

        [Test]
        public void UnusedV1EnemyPrefabsAndScripts_AreRemoved()
        {
            string[] removedPaths =
            {
                "Assets/Prefabs/Enemies/Enemy_LichenBrawler.prefab",
                "Assets/Prefabs/Enemies/Enemy_SporeGnat.prefab",
                "Assets/Prefabs/Enemies/Enemy_Puffcap.prefab",
                "Assets/Scripts/Enemy/Enemies/Enemy_LichenBrawler.cs",
                "Assets/Scripts/Enemy/Enemies/Enemy_SporeGnat.cs",
                "Assets/Scripts/Enemy/Enemies/Enemy_Puffcap.cs",
            };

            foreach (string p in removedPaths)
            {
                Assert.IsFalse(File.Exists(p), $"Old v1 asset still exists: {p}");
            }
        }

        [Test]
        public void Glowcap02_HasNoMissingPrefabs_And_TestEnemyRosterSceneExists()
        {
            Assert.IsTrue(File.Exists("Assets/Scenes/Tests/Test_EnemyRoster.unity"), "Test_EnemyRoster.unity missing");
            Assert.IsFalse(File.Exists("Assets/Scripts/Editor/EnemyRosterBuilder.cs"), "EnemyRosterBuilder.cs must be deleted (no MenuItem/runtime builder)");

            AnimatorController ringCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/AnimatorControllers/Enemies/Ringfall_Ring.controller");
            Assert.IsNotNull(ringCtrl, "Ringfall_Ring.controller missing");
            var anyConds = ringCtrl.layers[0].stateMachine.anyStateTransitions.SelectMany(t => t.conditions).Select(c => c.parameter).ToList();
            Assert.Contains("antic1", anyConds, "Ringfall_Ring.controller missing AnyState -> antic1");
            Assert.Contains("antic2", anyConds, "Ringfall_Ring.controller missing AnyState -> antic2");
            Assert.Contains("down", anyConds, "Ringfall_Ring.controller missing AnyState -> down");
            Assert.Contains("impact1", anyConds, "Ringfall_Ring.controller missing AnyState -> impact1");
            Assert.Contains("impact2", anyConds, "Ringfall_Ring.controller missing AnyState -> impact2");

            Scene testSc = EditorSceneManager.OpenScene("Assets/Scenes/Tests/Test_EnemyRoster.unity", OpenSceneMode.Single);
            var renderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            Assert.Greater(renderers.Length, 10, "Test_EnemyRoster should have visible floor/wall/gate SpriteRenderers");
            Assert.IsNotNull(GameObject.Find("Spawn_Default"), "Test_EnemyRoster must have Spawn_Default");
            Assert.IsNotNull(Object.FindAnyObjectByType<RoomSceneSettings>(), "Test_EnemyRoster must have RoomSceneSettings");
            Assert.IsNull(Object.FindAnyObjectByType<Camera>(), "Test_EnemyRoster must not duplicate Core_Persistent Main Camera");
            Assert.IsNull(Object.FindAnyObjectByType<Player>(), "Test_EnemyRoster must not duplicate Core_Persistent Player");

            Scene gc02 = EditorSceneManager.OpenScene("Assets/Scenes/Glowcap_Caverns_02.unity", OpenSceneMode.Single);
            var missing = new List<string>();
            foreach (GameObject root in gc02.GetRootGameObjects())
            {
                CollectMissing(root.transform, missing);
            }
            Assert.AreEqual(0, missing.Count, $"Glowcap_Caverns_02 has missing prefabs/scripts: {string.Join(", ", missing)}");
            Assert.IsNull(GameObject.Find("Enemy_VaultBeetle"), "Glowcap_Caverns_02 must not contain test Enemy_VaultBeetle");
        }

        [Test]
        public void AllEnemyAndVfxAnimators_HaveValidSpriteBindingPaths_NoDummyDefaultState_AndCompleteStates()
        {
            var animatorsToVerify = new List<(string label, Animator anim)>();
            foreach (var (name, _, _) in ExpectedSingleEnemies)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Enemies/{name}.prefab");
                animatorsToVerify.Add((name, prefab.GetComponentInChildren<Animator>(true)));
            }

            GameObject briar = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_BriarBeast.prefab");
            Boss_BriarBeast coord = briar.GetComponent<Boss_BriarBeast>();
            animatorsToVerify.Add(("BriarBeast", coord.GetComponentInChildren<Animator>(true)));
            Transform rollFx = coord.transform.Find("RollEffect");
            Assert.IsNotNull(rollFx, "BriarBeast missing RollEffect child");
            animatorsToVerify.Add(("BriarBeast_RollEffect", rollFx.GetComponent<Animator>()));

            foreach (string vfxPath in ExpectedVfxPrefabs)
            {
                GameObject vfx = AssetDatabase.LoadAssetAtPath<GameObject>(vfxPath);
                Animator vfxAnim = vfx.GetComponentInChildren<Animator>(true);
                if (vfxAnim != null)
                {
                    animatorsToVerify.Add((Path.GetFileNameWithoutExtension(vfxPath), vfxAnim));
                }
            }

            foreach (var (label, anim) in animatorsToVerify)
            {
                Assert.IsNotNull(anim, $"Missing Animator on {label}");
                AnimatorController ctrl = anim.runtimeAnimatorController as AnimatorController;
                Assert.IsNotNull(ctrl, $"RuntimeAnimatorController is not an AnimatorController on {label}");

                AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
                Assert.IsNotNull(sm.defaultState, $"{label}: defaultState is null");
                Assert.IsNotNull(sm.defaultState.motion, $"{label}: defaultState '{sm.defaultState.name}' has null motion");
                Assert.IsFalse(sm.states.Any(s => s.state.name == "Default"), $"{label}: dummy 'Default' state must not exist");

                foreach (ChildAnimatorState child in sm.states)
                {
                    Assert.AreEqual(0, child.state.transitions.Length, $"{label}: state '{child.state.name}' should not have transition back to dummy Default");
                }

                // Every Bool parameter must have a state with non-null motion and an AnyState transition
                foreach (AnimatorControllerParameter param in ctrl.parameters)
                {
                    if (param.type != AnimatorControllerParameterType.Bool) continue;
                    ChildAnimatorState matchingState = sm.states.FirstOrDefault(s => s.state.name == param.name);
                    Assert.IsNotNull(matchingState.state, $"{label}: Bool parameter '{param.name}' has no matching AnimatorState");
                    Assert.IsNotNull(matchingState.state.motion, $"{label}: AnimatorState '{param.name}' has null motion");

                    bool hasAny = sm.anyStateTransitions.Any(t =>
                        t.destinationState == matchingState.state &&
                        !t.hasExitTime &&
                        Mathf.Approximately(t.duration, 0f) &&
                        !t.canTransitionToSelf &&
                        t.conditions.Any(c => c.parameter == param.name && c.mode == AnimatorConditionMode.If));
                    Assert.IsTrue(hasAny, $"{label}: Missing clean AnyState -> '{param.name}' transition");
                }

                // Every AnimationClip must bind m_Sprite cleanly to a Transform holding SpriteRenderer (path == "")
                foreach (AnimationClip clip in ctrl.animationClips.Distinct())
                {
                    Assert.IsNotNull(clip, $"{label}: null AnimationClip in controller");
                    EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                    Assert.AreEqual(1, bindings.Length, $"{label}/{clip.name}: expected 1 sprite binding, found {bindings.Length}");
                    Assert.AreEqual(string.Empty, bindings[0].path, $"{label}/{clip.name}: binding.path must be empty (not 'Animator')");

                    Transform targetTr = string.IsNullOrEmpty(bindings[0].path) ? anim.transform : anim.transform.Find(bindings[0].path);
                    Assert.IsNotNull(targetTr, $"{label}/{clip.name}: binding path '{bindings[0].path}' cannot be resolved from Animator");
                    Assert.IsNotNull(targetTr.GetComponent<SpriteRenderer>(), $"{label}/{clip.name}: resolved transform lacks SpriteRenderer");
                }
            }
        }

        [Test]
        public void ExportAltFpsAndPrefabSensors_MatchSpecifications()
        {
            // Spot-check exact export_alt sample rates
            AssertClipRate("Assets/Animations/Enemies/VaultBeetle/Walk.anim", 10f, true);
            AssertClipRate("Assets/Animations/Enemies/BriarBeast/Lobster_Roll.anim", 30f, true);
            AssertClipRate("Assets/Animations/VFX/Enemies/RingfallRing/Ring_Down.anim", 18f, true);
            AssertClipRate("Assets/Animations/VFX/Enemies/Flameball/Pillar.anim", 18f, false);
            AssertClipRate("Assets/Animations/Enemies/MarrowDuelist/Tele_Out.anim", 24f, false);

            // Ground Crawlers (Right-facing normalized)
            foreach (string name in new[] { "Enemy_Turfback", "Enemy_Cinderback", "Enemy_Leafback" })
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Enemies/{name}.prefab");
                Enemy e = go.GetComponent<Enemy>();
                Assert.AreEqual(FacingDirection.Right, (FacingDirection)GetField(e, "defaultFacing"), $"{name} defaultFacing");
                Assert.LessOrEqual((float)GetField(e, "groundCheckDistance"), 0.25f, $"{name} groundCheckDistance");
            }

            // Surface Crawlers
            foreach (string name in new[] { "Enemy_Clingmite", "Enemy_Ashmite", "Enemy_VaultBeetle" })
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Enemies/{name}.prefab");
                Enemy e = go.GetComponent<Enemy>();
                Assert.AreEqual(FacingDirection.Right, (FacingDirection)GetField(e, "defaultFacing"), $"{name} defaultFacing");
                Transform wallCheck = go.transform.Find("PrimaryWallCheck");
                Assert.IsNotNull(wallCheck);
                Assert.Greater(wallCheck.localPosition.x, 0f, $"{name} PrimaryWallCheck should face +X");
            }

            // Bloomflame & RingfallElder must have isTrigger == false (solid terrain collision + 1.0u clearance)
            foreach (string name in new[] { "Enemy_BloomflameSprout", "Enemy_BloomflameWarden", "Enemy_BloomflameDread", "Boss_RingfallElder" })
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Enemies/{name}.prefab");
                Collider2D col = go.GetComponent<Collider2D>();
                Assert.IsNotNull(col, $"{name} missing Collider2D");
                Assert.IsFalse(col.isTrigger, $"{name} body collider must be solid (isTrigger=false)");
            }

            // Dedicated Boss Hitboxes
            GameObject duelist = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab");
            EnemyMeleeHitbox duelistSlash = (EnemyMeleeHitbox)GetField(duelist.GetComponent<Enemy_MarrowDuelist>(), "meleeHitbox");
            EnemyMeleeHitbox duelistStomp = (EnemyMeleeHitbox)GetField(duelist.GetComponent<Enemy_MarrowDuelist>(), "stompHitbox");
            Assert.IsNotNull(duelistSlash);
            Assert.IsNotNull(duelistStomp, "MarrowDuelist missing stompHitbox");
            Assert.GreaterOrEqual(duelistSlash.GetComponent<BoxCollider2D>().size.x, 7f, "MarrowDuelist SlashHitbox size");
            Assert.GreaterOrEqual(duelistStomp.GetComponent<BoxCollider2D>().size.x, 5f, "MarrowDuelist SlashStompHitbox size");

            GameObject briar = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_BriarBeast.prefab");
            Boss_BriarBeast coord = briar.GetComponent<Boss_BriarBeast>();
            Assert.IsNotNull(GetField(coord, "spitAnticHitbox"), "Beast missing spitAnticHitbox");
            Assert.IsNotNull(GetField(coord, "spitHitbox"), "Beast missing spitHitbox");

            // Bloomflame_Pillar 1.49 x 11.84 + Visual child
            GameObject pillar = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Enemies/Bloomflame_Pillar.prefab");
            Assert.GreaterOrEqual(pillar.GetComponent<BoxCollider2D>().size.y, 11f, "Bloomflame_Pillar height");
            Transform pillarVis = pillar.transform.Find("Visual");
            Assert.IsNotNull(pillarVis, "Bloomflame_Pillar missing Visual child");
            Assert.IsNotNull(pillarVis.GetComponent<Animator>());
            Assert.IsNotNull(pillarVis.GetComponent<SpriteRenderer>());
        }

        [Test]
        public void All16Enemies_HaveExportAlt3DAudio_SpecializedVfx_AndAggroParity()
        {
            Scene core = EditorSceneManager.OpenScene("Assets/Scenes/Core_Persistent.unity", OpenSceneMode.Single);
            AudioManager audioMgr = Object.FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
            Assert.IsNotNull(audioMgr, "Core_Persistent missing AudioManager");
            Assert.AreEqual(1f, (float)GetField(audioMgr, "spatialBlend3D"), 0.01f, "AudioManager spatialBlend3D must be 1.0");
            Assert.AreEqual(39f, (float)GetField(audioMgr, "minDistance3D"), 0.01f, "AudioManager minDistance3D must be 39");
            Assert.AreEqual(50f, (float)GetField(audioMgr, "maxDistance3D"), 0.01f, "AudioManager maxDistance3D must be 50");

            foreach (var (name, _, _) in ExpectedSingleEnemies)
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Enemies/{name}.prefab");
                AssertAudioSourceParity(name, go);
            }

            GameObject briar = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_BriarBeast.prefab");
            Boss_BriarBeast coord = briar.GetComponent<Boss_BriarBeast>();
            AssertAudioSourceParity("Boss_BriarBeast", coord.gameObject);

            // Specialized pooled Death / Combat VFX
            GameObject bloomDeath = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Enemies/Bloomflame_DeathExplodeVfx.prefab");
            GameObject ringDeath = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Enemies/Ringfall_DeathVfx.prefab");
            GameObject ringWarp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Enemies/Ringfall_WarpVfx.prefab");
            GameObject duelTele = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Enemies/MarrowDuelist_TeleVfx.prefab");
            GameObject briarDeath = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Enemies/BriarBeast_DeathVfx.prefab");
            Assert.IsNotNull(briarDeath.GetComponent<PooledObject>());
            Assert.IsNotNull(briarDeath.GetComponent<EnemyDeathVFX>());
            Assert.IsNotNull(briarDeath.GetComponent<AutoDestroyVFX>());

            foreach (GameObject vfxGo in new[] { bloomDeath, ringDeath, ringWarp, duelTele, briarDeath })
            {
                ParticleSystem ps = vfxGo.GetComponentInChildren<ParticleSystem>(true);
                Assert.IsNotNull(ps, $"{vfxGo.name} missing ParticleSystem");
                Assert.IsTrue(ps.emission.enabled, $"{vfxGo.name} ParticleSystem EmissionModule must be enabled");
                Assert.GreaterOrEqual(ps.emission.burstCount, 1, $"{vfxGo.name} ParticleSystem must have at least 1 burst");
                ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
                Assert.IsNotNull(psr.sharedMaterial, $"{vfxGo.name} ParticleSystemRenderer missing material");
                Assert.AreNotEqual("Sprites-Default", psr.sharedMaterial.name, $"{vfxGo.name} must not use untextured Sprites-Default");
            }

            // Verify BriarBeast Corpse Lobster death assets & controller
            AnimatorController briarCtrl = briar.GetComponentInChildren<Animator>(true).runtimeAnimatorController as AnimatorController;
            var deadStateMotion = briarCtrl.layers[0].stateMachine.states.First(s => s.state.name == "dead").state.motion;
            Assert.IsNotNull(deadStateMotion);
            Assert.AreEqual("Lobster_Death", deadStateMotion.name, "BriarBeast dead state must use Lobster_Death clip");
            ParticleSystem briarSteam = (ParticleSystem)GetField(coord, "corpseSteamParticles");
            Assert.IsNotNull(briarSteam, "BriarBeast missing corpseSteamParticles");
            Assert.IsFalse(briarSteam.main.loop, "BriarBeast corpseSteamParticles must not loop forever");
            Assert.IsNotNull(GetField(coord, "corpseChunkPrefab"), "BriarBeast missing corpseChunkPrefab");
            ParticleSystem briarBlood = (ParticleSystem)GetField(coord, "steamBloodParticles");
            Assert.IsNotNull(briarBlood, "BriarBeast missing steamBloodParticles");
            Assert.IsTrue(briarBlood.GetComponent<ParticleSystemRenderer>().sharedMaterial.name.Contains("OrangeBlood"), "BriarBeast steamBloodParticles must use Particle_OrangeBlood_Mat");
            Sprite[] chunkSprites = (Sprite[])GetField(coord, "corpseChunkSprites");
            Assert.IsNotNull(chunkSprites);
            Assert.AreEqual(4, chunkSprites.Length, "BriarBeast must have 4 corpseChunkSprites");

            // Verify EnemyDeath_VFX & BriarBeast_DeathVfx use OrangePuff + OrangeBlood (NO InfectionGhost / SlashGhost)
            GameObject regularDeath = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/EnemyDeath_VFX.prefab");
            foreach (GameObject dVfx in new[] { regularDeath, briarDeath })
            {
                Assert.IsNull(GetField(dVfx.GetComponent<EnemyDeathVFX>(), "infectionGhostPrefab"), $"{dVfx.name} must not fling SlashGhost/InfectionGhost");
                var rs = dVfx.GetComponentsInChildren<ParticleSystemRenderer>(true);
                Assert.IsTrue(rs.Any(r => r.sharedMaterial != null && r.sharedMaterial.name.Contains("OrangePuff")), $"{dVfx.name} missing Particle_OrangePuff_Mat");
                Assert.IsTrue(rs.Any(r => r.sharedMaterial != null && r.sharedMaterial.name.Contains("OrangeBlood")), $"{dVfx.name} missing Particle_OrangeBlood_Mat");
            }

            // Verify Ringfall_DeathVfx & Ringfall_WarpVfx use Particle_DreamEssence_Mat (NO Animator, NO WhiteWave/DreamFlash, NO InfectionGhost)
            Assert.AreEqual(0, ringDeath.GetComponentsInChildren<Animator>(true).Length, "Ringfall_DeathVfx must not have Animator");
            Assert.IsNull(GetField(ringDeath.GetComponent<EnemyDeathVFX>(), "infectionGhostPrefab"), "Ringfall_DeathVfx must not fling InfectionGhost");
            Assert.IsTrue(ringDeath.GetComponentsInChildren<ParticleSystemRenderer>(true).Any(r => r.sharedMaterial != null && r.sharedMaterial.name.Contains("DreamEssence")));
            Assert.AreEqual(0, ringWarp.GetComponentsInChildren<Animator>(true).Length, "Ringfall_WarpVfx must not have DreamFlash Animator");

            // Verify Bloomflame_DeathExplodeVfx & Bloomflame_TeleVfx
            Assert.IsNull(GetField(bloomDeath.GetComponent<EnemyDeathVFX>(), "infectionGhostPrefab"), "Bloomflame_DeathExplodeVfx must not fling InfectionGhost");
            var bloomRenderers = bloomDeath.GetComponentsInChildren<ParticleSystemRenderer>(true);
            Assert.IsTrue(bloomRenderers.Any(r => r.sharedMaterial != null && r.sharedMaterial.name.Contains("GrimmDream")), "Bloomflame_DeathExplodeVfx missing Particle_GrimmDream_Mat");
            Assert.IsTrue(bloomRenderers.Any(r => r.sharedMaterial != null && r.sharedMaterial.name.Contains("WispyFlame")), "Bloomflame_DeathExplodeVfx missing Particle_WispyFlame_Mat");
            Assert.IsTrue(bloomRenderers.Any(r => r.sharedMaterial != null && r.sharedMaterial.name.Contains("GrimmSmoke")), "Bloomflame_DeathExplodeVfx missing Particle_GrimmSmoke_Mat");
            GameObject bloomTele = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Enemies/Bloomflame_TeleVfx.prefab");
            Assert.AreEqual(0, bloomTele.GetComponentsInChildren<Animator>(true).Length, "Bloomflame_TeleVfx must not use Pillar Animator");
            Assert.IsTrue(bloomTele.GetComponentsInChildren<ParticleSystemRenderer>(true).Any(r => r.sharedMaterial != null && r.sharedMaterial.name.Contains("GrimmDream")));

            // Verify MarrowDuelist_TeleVfx uses Particle_SoulOrb_Mat (NO DreamFlash Animator, NO EnemySpore)
            Assert.AreEqual(0, duelTele.GetComponentsInChildren<Animator>(true).Length, "MarrowDuelist_TeleVfx must not use DreamFlash Animator");
            Assert.IsTrue(duelTele.GetComponentsInChildren<ParticleSystemRenderer>(true).Any(r => r.sharedMaterial != null && r.sharedMaterial.name.Contains("SoulOrb")), "MarrowDuelist_TeleVfx must use Particle_SoulOrb_Mat");

            foreach (string name in new[] { "Enemy_BloomflameSprout", "Enemy_BloomflameWarden", "Enemy_BloomflameDread" })
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Enemies/{name}.prefab");
                Enemy_BloomflameBase b = go.GetComponent<Enemy_BloomflameBase>();
                Assert.AreSame(bloomDeath, b.DeathVfxPrefab, $"{name} deathVfxPrefab");
                Assert.AreEqual(0.45f, b.TeleportInDuration, 0.01f, $"{name} teleportInDuration must match Tele_In 0.45s");
                ParticleSystem embers = (ParticleSystem)GetField(b, "deathEmberParticles");
                Assert.IsNotNull(embers, $"{name} missing deathEmberParticles");
                Assert.IsTrue(embers.emission.enabled, $"{name} deathEmberParticles EmissionModule must be enabled");
                Assert.AreEqual(8f, b.DetectionRadius, 0.01f, $"{name} detectionRadius");
                Assert.IsFalse((bool)GetField(b, "requireLineOfSight"), $"{name} requireLineOfSight");
                Assert.AreEqual(9f, b.HoverOffsetX, 0.01f, $"{name} hoverOffsetX");
            }

            Boss_RingfallElder elder = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_RingfallElder.prefab").GetComponent<Boss_RingfallElder>();
            Assert.AreSame(ringDeath, elder.DeathVfxPrefab, "RingfallElder deathVfxPrefab");
            Assert.AreSame(ringWarp, GetField(elder, "warpVfxPrefab"), "RingfallElder warpVfxPrefab");
            ParticleSystem blowPs = (ParticleSystem)GetField(elder, "deathBlowParticles");
            Assert.IsNotNull(blowPs, "RingfallElder missing deathBlowParticles");
            Assert.IsTrue(blowPs.emission.enabled, "RingfallElder deathBlowParticles EmissionModule must be enabled");
            Assert.AreEqual(24f, elder.DetectionRadius, 0.01f);
            Assert.IsFalse((bool)GetField(elder, "requireLineOfSight"));

            GameObject pillarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Enemies/Bloomflame_Pillar.prefab");
            EnemyFlamePillar pillarComp = pillarPrefab.GetComponent<EnemyFlamePillar>();
            Assert.AreEqual(1.64f, (float)GetField(pillarComp, "afterBurnRadius"), 0.01f, "Bloomflame_Pillar afterBurnRadius");
            ParticleSystem flameBlastPs = (ParticleSystem)GetField(pillarComp, "flameBlastParticles");
            Assert.IsNotNull(flameBlastPs, "Bloomflame_Pillar missing flameBlastParticles");
            Assert.IsNotNull(GetField(pillarComp, "flameBlastParticlesSecondary"), "Bloomflame_Pillar missing flameBlastParticlesSecondary");
            Assert.AreEqual(8.7085f, pillarPrefab.transform.Find("Visual").localPosition.y, 0.02f, "Bloomflame_Pillar Visual localPosition.y must match export_alt 6.15 * 1.416");
            Assert.IsTrue(flameBlastPs.GetComponent<ParticleSystemRenderer>().sharedMaterial.name.Contains("WispyFlame"), "Bloomflame_Pillar flameBlastParticles must use Particle_WispyFlame_Mat");
            ParticleSystem afterBurnPs = (ParticleSystem)GetField(pillarComp, "afterBurnParticles");
            Assert.IsNotNull(afterBurnPs, "Bloomflame_Pillar missing afterBurnParticles");
            Assert.IsTrue(afterBurnPs.emission.enabled, "Bloomflame_Pillar afterBurnParticles EmissionModule must be enabled");

            // Verify all 7 URP enemy particle materials are Two-Sided (_Cull == 0) so flipped Scale.x=-1 never culls particles
            foreach (string matGuid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials/VFX/Enemies" }))
            {
                string matPath = AssetDatabase.GUIDToAssetPath(matGuid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat != null && mat.HasProperty("_Cull"))
                {
                    Assert.AreEqual(0f, mat.GetFloat("_Cull"), 0.01f, $"{matPath} must have _Cull=0 (Two-Sided)");
                }
            }

            // Verify corpse collider overrides and MarrowDuelist grounded collider + settle delay
            foreach (string name in new[] { "Enemy_Sporeflit", "Enemy_PetalMoth", "Enemy_Turfback", "Enemy_Cinderback", "Enemy_Leafback", "Enemy_Clingmite", "Enemy_Ashmite", "Enemy_VaultBeetle", "Enemy_MarrowDuelist" })
            {
                Enemy e = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Enemies/{name}.prefab").GetComponent<Enemy>();
                Assert.IsTrue((bool)GetField(e, "overrideCorpseCollider"), $"{name} must have overrideCorpseCollider enabled");
            }

            Enemy_MarrowDuelist duelist = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab").GetComponent<Enemy_MarrowDuelist>();
            Assert.GreaterOrEqual(duelist.CorpseSettleDelay, 4.0f, "MarrowDuelist corpseSettleDelay must allow falling from UpTeleStomp");
            BoxCollider2D duelistBody = duelist.GetComponent<BoxCollider2D>();
            Assert.AreEqual(-3.40f, duelistBody.offset.y - duelistBody.size.y * 0.5f, 0.02f, "MarrowDuelist body collider bottom must align with feet");
            Assert.AreSame(duelTele, GetField(duelist, "teleVfxPrefab"), "MarrowDuelist teleVfxPrefab");
            ParticleSystem duelSteam = (ParticleSystem)GetField(duelist, "corpseSteamParticles");
            Assert.IsNotNull(duelSteam, "MarrowDuelist missing corpseSteamParticles");
            Assert.IsFalse(duelSteam.main.loop, "MarrowDuelist corpseSteamParticles must not loop forever");
            Assert.LessOrEqual(duelSteam.emission.rateOverTime.constant, 30f, "MarrowDuelist corpseSteamParticles rate");
            Assert.IsTrue(duelSteam.emission.enabled, "MarrowDuelist corpseSteamParticles EmissionModule must be enabled");
            Assert.AreEqual(11f, duelist.DetectionRadius, 0.01f);
            Assert.AreEqual(3.0f, duelist.EvadeTriggerDistance, 0.01f);
            Assert.IsFalse((bool)GetField(duelist, "requireLineOfSight"));

            Assert.AreSame(briarDeath, coord.DeathVfxPrefab, "BriarBeast deathVfxPrefab");
            Assert.AreEqual(24f, coord.DetectionRadius, 0.01f);
            Assert.IsFalse((bool)GetField(coord, "requireLineOfSight"));

            foreach (string name in new[] { "Enemy_Sporeflit", "Enemy_PetalMoth" })
            {
                Enemy_AmbushFlyer f = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Enemies/{name}.prefab").GetComponent<Enemy_AmbushFlyer>();
                Assert.AreEqual(6.12f, f.AlertRadius, 0.01f, $"{name} alertRadius");
                Assert.AreEqual(8.5f, f.LoseAggroRadius, 0.01f, $"{name} loseAggroRadius");
                Assert.IsFalse((bool)GetField(f, "requireLineOfSight"), $"{name} requireLineOfSight");
            }

            foreach (string name in new[] { "Enemy_Ashwraith", "Enemy_PrismWisp" })
            {
                Enemy_HomingFlyer f = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Enemies/{name}.prefab").GetComponent<Enemy_HomingFlyer>();
                Assert.AreEqual(7.8f, f.DetectionRadius, 0.01f, $"{name} detectionRadius");
                Assert.AreEqual(6f, f.AttentionSpan, 0.01f, $"{name} attentionSpan");
                Assert.IsTrue((bool)GetField(f, "requireLineOfSight"), $"{name} requireLineOfSight");
            }
        }

        [Test]
        public void GroundAndCorpseColliders_MatchExportAltFeetAndSolidCorpseBounds()
        {
            GameObject briar = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_BriarBeast.prefab");
            BoxCollider2D briarCol = briar.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(briarCol);
            Assert.AreEqual(-3.4638f, briarCol.offset.y - briarCol.size.y * 0.5f, 0.01f, "BriarBeast solid BoxCollider2D bottom must match export_alt (-3.4638)");
            Transform briarWallCheck = briar.transform.Find("PrimaryWallCheck");
            Assert.IsNotNull(briarWallCheck);
            Assert.IsFalse(float.IsNaN(briarWallCheck.localPosition.y), "BriarBeast PrimaryWallCheck.y must be finite");

            foreach (string name in new[] { "Enemy_Turfback", "Enemy_Cinderback", "Enemy_Leafback" })
            {
                GameObject crawlid = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Enemies/{name}.prefab");
                BoxCollider2D col = crawlid.GetComponent<BoxCollider2D>();
                Assert.AreEqual(-1.0625f, col.offset.y - col.size.y * 0.5f, 0.01f, $"{name} solid BoxCollider2D bottom must match export_alt (-1.0625)");
            }

            GameObject duelist = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab");
            Enemy_MarrowDuelist duelistComp = duelist.GetComponent<Enemy_MarrowDuelist>();
            Vector2 cOff = (Vector2)GetField(duelistComp, "corpseColliderOffset");
            Vector2 cSz = (Vector2)GetField(duelistComp, "corpseColliderSize");
            Assert.AreEqual(-3.37f, cOff.y - cSz.y * 0.5f, 0.02f, "MarrowDuelist corpse collider bottom must sit flush on Death_Land solid pixels (-3.37)");

            GameObject ringfall = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_RingfallElder.prefab");
            Assert.AreEqual(6.3f, (float)GetField(ringfall.GetComponent<Boss_RingfallElder>(), "hoverHeightOffset"), 0.05f, "RingfallElder hoverHeightOffset must match GG_Ghost_Hu (+6.3u)");
        }

        [Test]
        public void ArenaPresentation_CorePersistentAndPooledVfx_AreProperlyWired()
        {
            ArenaPresentationConfig cfg = AssetDatabase.LoadAssetAtPath<ArenaPresentationConfig>("Assets/Data/ArenaPresentationConfig.asset");
            Assert.IsNotNull(cfg, "Missing Assets/Data/ArenaPresentationConfig.asset");
            Assert.IsTrue(cfg.defaultGateSlamCue.IsValid, "ArenaPresentationConfig missing defaultGateSlamCue");
            Assert.IsTrue(cfg.defaultGateOpenCue.IsValid, "ArenaPresentationConfig missing defaultGateOpenCue");
            Assert.IsNotNull(cfg.defaultGateDustVfxPrefab, "ArenaPresentationConfig missing defaultGateDustVfxPrefab");
            Assert.IsNotNull(cfg.defaultRoarWaveVfxPrefab, "ArenaPresentationConfig missing defaultRoarWaveVfxPrefab");

            foreach (GameObject vfxGo in new[] { cfg.defaultGateDustVfxPrefab, cfg.defaultRoarWaveVfxPrefab })
            {
                Assert.IsNotNull(vfxGo.GetComponent<PooledObject>(), $"{vfxGo.name} must have PooledObject directly attached");
                ParticleSystemRenderer psr = vfxGo.GetComponentInChildren<ParticleSystemRenderer>(true);
                Assert.IsNotNull(psr, $"{vfxGo.name} missing ParticleSystemRenderer");
                Assert.IsNotNull(psr.sharedMaterial, $"{vfxGo.name} ParticleSystemRenderer missing material");
                Assert.AreNotEqual("Sprites-Default", psr.sharedMaterial.name, $"{vfxGo.name} must not use Sprites-Default");
            }

            Assert.IsNotNull(cfg.defaultRoarWaveVfxPrefab.GetComponent<RoarWaveEmitterVFX>(), "RoarWaveEmitter_VFX missing RoarWaveEmitterVFX");

            EditorSceneManager.OpenScene("Assets/Scenes/Core_Persistent.unity", OpenSceneMode.Single);
            AudioManager audioMgr = Object.FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
            Assert.IsNotNull(audioMgr, "Core_Persistent missing AudioManager");
            Assert.IsNotNull(GetField(audioMgr, "musicMixerGroup"), "AudioManager missing musicMixerGroup");

            ArenaPresentationService svc = Object.FindAnyObjectByType<ArenaPresentationService>(FindObjectsInactive.Include);
            Assert.IsNotNull(svc, "Core_Persistent missing ArenaPresentationService");
            Assert.AreSame(cfg, svc.Config, "ArenaPresentationService must reference ArenaPresentationConfig.asset");
        }

        private static void AssertAudioSourceParity(string label, GameObject go)
        {
            AudioSource src = go.GetComponentInChildren<AudioSource>(true);
            Assert.IsNotNull(src, $"{label} missing AudioSource");
            Assert.AreEqual(39f, src.minDistance, 0.01f, $"{label} minDistance");
            Assert.AreEqual(50f, src.maxDistance, 0.01f, $"{label} maxDistance");
            Assert.AreEqual(AudioRolloffMode.Linear, src.rolloffMode, $"{label} rolloffMode");
            Assert.AreEqual(1f, src.spatialBlend, 0.01f, $"{label} spatialBlend");
            Assert.IsNotNull(src.clip, $"{label} AudioSource clip is null");
            Assert.IsNotNull(src.outputAudioMixerGroup, $"{label} AudioSource outputAudioMixerGroup is null");
        }

        private static void AssertClipRate(string clipPath, float expectedFps, bool expectedLoop)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            Assert.IsNotNull(clip, $"Missing clip {clipPath}");
            Assert.AreEqual(expectedFps, clip.frameRate, 0.01f, $"FrameRate mismatch on {clipPath}");
            Assert.AreEqual(expectedLoop, clip.isLooping, $"Loop mismatch on {clipPath}");
        }

        private static void CollectMissing(Transform tr, List<string> missing)
        {
            if (PrefabUtility.IsPrefabAssetMissing(tr.gameObject) ||
                GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject) > 0)
            {
                missing.Add(tr.name);
            }
            for (int i = 0; i < tr.childCount; i++)
            {
                CollectMissing(tr.GetChild(i), missing);
            }
        }
    }
}
