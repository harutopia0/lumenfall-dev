using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Lumenfall.Tests.EditMode
{
    public class GameplayParityEditModeTests
    {
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        private const string DebugToolsPath = "Assets/Scripts/Player/Player_DebugTools.cs";
        private readonly List<GameObject> spawnedObjects = new List<GameObject>();
        private GameplaySceneScanCache sceneScanCache;

        private sealed class GameplaySceneScanCache
        {
            public int gameplaySceneCount;
            public int glowcapSceneCount;
            public int checkedSpikeRooms;
            public int spikesLayer;
            public readonly List<string> glowcapSpikeTriggerViolations = new List<string>();
            public readonly List<string> spikeLayerViolations = new List<string>();
            public readonly List<string> glowcapTransitionViolations = new List<string>();
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            sceneScanCache = null;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = spawnedObjects.Count - 1; i >= 0; i--)
            {
                if (spawnedObjects[i] != null)
                {
                    Object.DestroyImmediate(spawnedObjects[i]);
                }
            }
            spawnedObjects.Clear();
        }

        [Test]
        public void DebugTools_DoesNotUseDeprecatedDevelopmentBuildDirective()
        {
            Assert.IsTrue(File.Exists(DebugToolsPath), $"Missing {DebugToolsPath}");
            string source = File.ReadAllText(DebugToolsPath);
            Assert.IsFalse(source.Contains("DEVELOPMENT_BUILD"), "Player_DebugTools.cs must not contain deprecated DEVELOPMENT_BUILD directive (UAC0009).");
        }

        [Test]
        public void PlayerPrefab_UsesSpriteLitFlashMaterialAtZeroFlash()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.IsNotNull(prefab, $"Could not load {PlayerPrefabPath}");

            Animator anim = prefab.GetComponentInChildren<Animator>(true);
            Assert.IsNotNull(anim, "Player.prefab is missing child Animator");

            SpriteRenderer sr = anim.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(sr, "Player Animator is missing SpriteRenderer");
            Assert.IsNotNull(sr.sharedMaterial, "Player SpriteRenderer has null material");
            Assert.AreEqual("Custom/SpriteLitFlash", sr.sharedMaterial.shader.name);
            Assert.AreEqual(0f, sr.sharedMaterial.GetFloat("_FlashAmount"), 0.001f);
        }

        [Test]
        public void SpikeHazard_ResolveRespawnPosition_FollowsCheckpointPriority()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.IsNotNull(playerPrefab);

            GameObject playerGo = Object.Instantiate(playerPrefab);
            spawnedObjects.Add(playerGo);
            Player player = playerGo.GetComponent<Player>();
            Assert.IsNotNull(player);

            Vector3 fallback = new Vector3(50f, 0f, 0f);

            GameObject farCloserMarkerGo = new GameObject("CloserMarker");
            farCloserMarkerGo.transform.position = new Vector3(48f, 0f, 0f);
            spawnedObjects.Add(farCloserMarkerGo);
            HazardRespawnMarker closerMarker = farCloserMarkerGo.AddComponent<HazardRespawnMarker>();

            GameObject triggerMarkerGo = new GameObject("TriggerCheckpointMarker");
            triggerMarkerGo.transform.position = new Vector3(10f, 2f, 0f);
            spawnedObjects.Add(triggerMarkerGo);
            HazardRespawnMarker triggerMarker = triggerMarkerGo.AddComponent<HazardRespawnMarker>();

            GameObject overrideMarkerGo = new GameObject("OverrideMarker");
            overrideMarkerGo.transform.position = new Vector3(-25f, 5f, 0f);
            spawnedObjects.Add(overrideMarkerGo);
            HazardRespawnMarker overrideMarker = overrideMarkerGo.AddComponent<HazardRespawnMarker>();

            GameObject spikeGo = new GameObject("TestSpikeHazard");
            spawnedObjects.Add(spikeGo);
            spikeGo.AddComponent<BoxCollider2D>();
            SpikeHazard spike = spikeGo.AddComponent<SpikeHazard>();

            // Without a recorded checkpoint, falls back to nearest HazardRespawnMarker.
            Assert.AreEqual(closerMarker.RespawnPosition, spike.ResolveRespawnPosition(player, fallback));

            // After walking through a HazardRespawnTrigger / setting checkpoint, prioritizes LastHazardRespawnPosition even if closer marker exists.
            player.SetHazardRespawn(triggerMarker.RespawnPosition);
            Assert.AreEqual(triggerMarker.RespawnPosition, spike.ResolveRespawnPosition(player, fallback));

            // Explicit per-hazard override takes highest priority.
            SerializedObject so = new SerializedObject(spike);
            so.FindProperty("overrideRespawnPoint").objectReferenceValue = overrideMarker;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual(overrideMarker.RespawnPosition, spike.ResolveRespawnPosition(player, fallback));
        }

        private GameplaySceneScanCache EnsureGameplayScenesScanned()
        {
            if (sceneScanCache != null)
            {
                return sceneScanCache;
            }

            string previousScenePath = SceneManager.GetActiveScene().path;
            int spikesLayer = LayerMask.NameToLayer("Spikes");

            string[] allSceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
            var gameplayScenePaths = new List<string>();
            foreach (string guid in allSceneGuids)
            {
                string scenePath = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileNameWithoutExtension(scenePath);
                if (fileName.StartsWith("Glowcap_Caverns_") ||
                    fileName.StartsWith("Ribhaven_") ||
                    fileName.StartsWith("Trefoil_Sanctum_"))
                {
                    gameplayScenePaths.Add(scenePath);
                }
            }
            gameplayScenePaths.Sort();

            var cache = new GameplaySceneScanCache
            {
                gameplaySceneCount = gameplayScenePaths.Count,
                spikesLayer = spikesLayer,
            };

            var gateLinks = new Dictionary<(string scene, string gate), (string targetScene, string entryPoint)>();
            string[] forbiddenDoorNames = { "Left_Door", "Right_Door", "Top_Door", "Bottom_Door" };

            try
            {
                foreach (string scenePath in gameplayScenePaths)
                {
                    Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    string sceneName = scene.name;
                    bool isGlowcap = sceneName.StartsWith("Glowcap_Caverns_");
                    if (isGlowcap)
                    {
                        cache.glowcapSceneCount++;
                    }

                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                        {
                            GameObject go = t.gameObject;

                            if (isGlowcap)
                            {
                                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) != 0)
                                {
                                    cache.glowcapSpikeTriggerViolations.Add($"Missing script found on {t.name} in {scenePath}");
                                    cache.glowcapTransitionViolations.Add($"Missing script on {t.name} in {sceneName}");
                                }

                                foreach (string forbidden in forbiddenDoorNames)
                                {
                                    if (t.name == forbidden)
                                    {
                                        cache.glowcapTransitionViolations.Add($"Legacy spawn door '{forbidden}' must be removed in {sceneName}.");
                                    }
                                }
                                if (!sceneName.EndsWith("_Boss") && t.name == "_Auto_Doors")
                                {
                                    cache.glowcapTransitionViolations.Add($"Empty container '_Auto_Doors' must be removed in {sceneName}.");
                                }
                                if (t.name.StartsWith("HazardRespawn_"))
                                {
                                    cache.glowcapTransitionViolations.Add($"Legacy flat marker '{t.name}' must be migrated under its gate in {sceneName}.");
                                }
                            }

                            Tilemap tilemap = go.GetComponent<Tilemap>();
                            bool isSpikeCandidate = go.layer == spikesLayer || (go.name == "Spike" && tilemap != null);
                            if (!isSpikeCandidate) continue;

                            int tileCount = tilemap != null ? CountTilesOnTilemap(tilemap) : 0;

                            if (go.layer != spikesLayer)
                            {
                                cache.spikeLayerViolations.Add($"{scene.name}/{go.name}: expected layer {spikesLayer} (Spikes), got {go.layer} (tiles={tileCount})");
                            }

                            if (go.GetComponent<SpikeHazard>() == null)
                            {
                                cache.spikeLayerViolations.Add($"{scene.name}/{go.name}: missing SpikeHazard component (tiles={tileCount})");
                            }

                            CompositeCollider2D composite = go.GetComponent<CompositeCollider2D>();
                            if (composite != null)
                            {
                                if (!composite.isTrigger)
                                {
                                    cache.spikeLayerViolations.Add($"{scene.name}/{go.name}: CompositeCollider2D.isTrigger must be true (tiles={tileCount})");
                                }
                            }
                            else
                            {
                                Collider2D[] cols = go.GetComponents<Collider2D>();
                                bool hasTrigger = false;
                                foreach (Collider2D col in cols)
                                {
                                    if (col.isTrigger)
                                    {
                                        hasTrigger = true;
                                        break;
                                    }
                                }
                                if (!hasTrigger)
                                {
                                    cache.spikeLayerViolations.Add($"{scene.name}/{go.name}: missing trigger Collider2D (tiles={tileCount})");
                                }
                            }
                        }
                    }

                    if (!isGlowcap) continue;

                    SpikeHazard[] spikes = Object.FindObjectsByType<SpikeHazard>(FindObjectsInactive.Include);
                    int paintedTiles = CountPaintedSpikeTiles(spikes);
                    if (paintedTiles > 0)
                    {
                        cache.checkedSpikeRooms++;
                        HazardRespawnTrigger[] triggers = Object.FindObjectsByType<HazardRespawnTrigger>(FindObjectsInactive.Include);
                        if (triggers.Length < 2)
                        {
                            cache.glowcapSpikeTriggerViolations.Add($"{scenePath} has {paintedTiles} painted spike tiles but fewer than 2 HazardRespawnTriggers.");
                        }
                        foreach (HazardRespawnTrigger trigger in triggers)
                        {
                            if (trigger.RespawnMarker == null)
                            {
                                cache.glowcapSpikeTriggerViolations.Add($"HazardRespawnTrigger {trigger.name} in {scenePath} has null RespawnMarker.");
                                continue;
                            }
                            if (!trigger.name.StartsWith("Hazard Respawn Trigger"))
                            {
                                cache.glowcapSpikeTriggerViolations.Add($"HazardRespawnTrigger '{trigger.name}' in {scenePath} must follow 'Hazard Respawn Trigger' naming.");
                            }
                            if (trigger.RespawnMarker.transform.parent != trigger.transform)
                            {
                                cache.glowcapSpikeTriggerViolations.Add($"HazardRespawnMarker under '{trigger.name}' in {scenePath} must be a direct child.");
                            }
                            if (trigger.RespawnMarker.name != "Hazard Respawn Marker")
                            {
                                cache.glowcapSpikeTriggerViolations.Add($"HazardRespawnMarker under '{trigger.name}' in {scenePath} must be named 'Hazard Respawn Marker'.");
                            }
                        }
                    }

                    RoomSceneSettings settings = Object.FindAnyObjectByType<RoomSceneSettings>(FindObjectsInactive.Include);
                    if (settings == null)
                    {
                        cache.glowcapTransitionViolations.Add($"{sceneName} is missing RoomSceneSettings.");
                    }
                    else if (settings.mapZone != MapZone.GlowcapCaverns)
                    {
                        cache.glowcapTransitionViolations.Add($"{sceneName} should use MapZone.GlowcapCaverns.");
                    }

                    TransitionPoint[] gates = Object.FindObjectsByType<TransitionPoint>(FindObjectsInactive.Include);
                    if (gates.Length < 1)
                    {
                        cache.glowcapTransitionViolations.Add($"{sceneName} has no TransitionPoints.");
                    }

                    foreach (TransitionPoint tp in gates)
                    {
                        if (tp.GetGatePosition() == GatePosition.Unknown)
                        {
                            cache.glowcapTransitionViolations.Add($"TransitionPoint '{tp.name}' in {sceneName} has Unknown GatePosition.");
                        }
                        if (string.IsNullOrEmpty(tp.targetScene))
                        {
                            cache.glowcapTransitionViolations.Add($"TransitionPoint '{tp.name}' in {sceneName} has empty targetScene.");
                        }
                        if (string.IsNullOrEmpty(tp.entryPoint))
                        {
                            cache.glowcapTransitionViolations.Add($"TransitionPoint '{tp.name}' in {sceneName} has empty entryPoint.");
                        }
                        if (tp.respawnMarker == null)
                        {
                            cache.glowcapTransitionViolations.Add($"TransitionPoint '{tp.name}' in {sceneName} is missing respawnMarker.");
                        }
                        else
                        {
                            if (tp.respawnMarker.parent != tp.transform)
                            {
                                cache.glowcapTransitionViolations.Add($"TransitionPoint '{tp.name}' respawnMarker in {sceneName} must be a direct child.");
                            }
                            if (tp.respawnMarker.name != "Hazard Respawn Marker")
                            {
                                cache.glowcapTransitionViolations.Add($"TransitionPoint '{tp.name}' respawnMarker in {sceneName} must be named 'Hazard Respawn Marker'.");
                            }
                            if (tp.respawnMarker.GetComponent<HazardRespawnMarker>() == null)
                            {
                                cache.glowcapTransitionViolations.Add($"TransitionPoint '{tp.name}' respawnMarker in {sceneName} must have HazardRespawnMarker.");
                            }
                        }

                        gateLinks[(sceneName, tp.name)] = (tp.targetScene, tp.entryPoint);

                        if ((sceneName == "Glowcap_Caverns_04" || sceneName == "Glowcap_Caverns_07" || sceneName == "Glowcap_Caverns_08")
                            && tp.name == "bot1")
                        {
                            if (!tp.alwaysEnterRight)
                            {
                                cache.glowcapTransitionViolations.Add($"{sceneName}/bot1 must have alwaysEnterRight = true.");
                            }
                            if (tp.entryOffset.y <= 0f)
                            {
                                cache.glowcapTransitionViolations.Add($"{sceneName}/bot1 must have positive entryOffset.y to clear high pit rim under export_alt launch.");
                            }
                        }
                    }

                    if (sceneName == "Glowcap_Caverns_01")
                    {
                        Transform spawnDefault = null;
                        foreach (GameObject root in scene.GetRootGameObjects())
                        {
                            Transform candidate = root.transform.Find("Spawn_Default");
                            if (candidate != null) { spawnDefault = candidate; break; }
                        }
                        if (spawnDefault != null && spawnDefault.TryGetComponent<RespawnMarker>(out var defaultMarker))
                        {
                            if (defaultMarker.respawnFacingRight)
                            {
                                cache.glowcapTransitionViolations.Add("Glowcap_Caverns_01 Spawn_Default must face Left (defaultFacing) on first entry.");
                            }
                        }
                    }

                    if (sceneName == "Glowcap_Caverns_03" || sceneName == "Glowcap_Caverns_11")
                    {
                        RestBench bench = Object.FindAnyObjectByType<RestBench>(FindObjectsInactive.Include);
                        if (bench == null)
                        {
                            cache.glowcapTransitionViolations.Add($"{sceneName} must have a wired RestBench.");
                        }
                        else
                        {
                            if (bench.GetComponent<RespawnMarker>() == null)
                            {
                                cache.glowcapTransitionViolations.Add($"{sceneName} RestBench must have a RespawnMarker.");
                            }
                            if (bench.PromptMarker == null)
                            {
                                cache.glowcapTransitionViolations.Add($"{sceneName} RestBench must have a wired PromptMarker.");
                            }
                            if (bench.SitOffset.y < 0.7f)
                            {
                                cache.glowcapTransitionViolations.Add($"{sceneName} RestBench sitOffset.y must align with seat top.");
                            }
                            SpriteRenderer benchSr = bench.GetComponent<SpriteRenderer>();
                            if (benchSr == null)
                            {
                                cache.glowcapTransitionViolations.Add($"{sceneName} RestBench must have SpriteRenderer.");
                            }
                            else if (benchSr.sortingOrder != 0)
                            {
                                cache.glowcapTransitionViolations.Add($"{sceneName} RestBench must keep sortingOrder == 0 (project sorts by Z axis).");
                            }
                            if (bench.transform.position.z <= 0f)
                            {
                                cache.glowcapTransitionViolations.Add($"{sceneName} RestBench must have z > 0 to render behind Player (z = 0) under CustomAxis Z sorting.");
                            }
                        }
                    }
                }

                foreach (var kvp in gateLinks)
                {
                    var key = kvp.Key;
                    var dest = kvp.Value;
                    if (!dest.targetScene.StartsWith("Glowcap_Caverns_")) continue;
                    if (!gateLinks.ContainsKey((dest.targetScene, dest.entryPoint)))
                    {
                        cache.glowcapTransitionViolations.Add($"Gate {key.scene}/{key.gate} targets missing {dest.targetScene}/{dest.entryPoint}.");
                    }
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
                {
                    EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
                }
                else
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
            }

            sceneScanCache = cache;
            return cache;
        }

        [Test]
        public void ScenesWithPaintedSpikes_HaveWiredHazardRespawnTriggersAndZeroMissingScripts()
        {
            GameplaySceneScanCache cache = EnsureGameplayScenesScanned();
            Assert.Greater(cache.glowcapSceneCount, 0, "No Glowcap_Caverns scenes found.");
            Assert.IsEmpty(cache.glowcapSpikeTriggerViolations, string.Join("\n", cache.glowcapSpikeTriggerViolations));
            Assert.GreaterOrEqual(cache.checkedSpikeRooms, 1, "Expected at least one Glowcap_Caverns room with painted spikes.");
        }

        private static int CountPaintedSpikeTiles(SpikeHazard[] spikes)
        {
            int count = 0;
            foreach (SpikeHazard spike in spikes)
            {
                Tilemap tm = spike.GetComponent<Tilemap>();
                if (tm == null) continue;
                foreach (Vector3Int pos in tm.cellBounds.allPositionsWithin)
                {
                    if (tm.HasTile(pos)) count++;
                }
            }
            return count;
        }

        [Test]
        public void AllGameplayScenes_SpikeLayerObjects_HaveSpikeHazardAndTriggerColliders()
        {
            GameplaySceneScanCache cache = EnsureGameplayScenesScanned();
            Assert.GreaterOrEqual(cache.spikesLayer, 0, "Layer 'Spikes' must exist in TagManager.");
            Assert.Greater(cache.gameplaySceneCount, 0, "No gameplay scenes found in Assets/Scenes.");
            Assert.IsEmpty(cache.spikeLayerViolations,
                $"Found {cache.spikeLayerViolations.Count} Spike/Layer-9 hazard wiring violation(s):\n" + string.Join("\n", cache.spikeLayerViolations));
        }

        private static int CountTilesOnTilemap(Tilemap tm)
        {
            int count = 0;
            foreach (Vector3Int pos in tm.cellBounds.allPositionsWithin)
            {
                if (tm.HasTile(pos)) count++;
            }
            return count;
        }

        [Test]
        public void Scenes_TransitionPoints_HaveValidDirectionsBidirectionalTargetsAndRespawnMarkers()
        {
            GameplaySceneScanCache cache = EnsureGameplayScenesScanned();
            Assert.AreEqual(14, cache.glowcapSceneCount, "Expected 14 Glowcap_Caverns scenes (01-13 + 05_Boss).");
            Assert.IsEmpty(cache.glowcapTransitionViolations, string.Join("\n", cache.glowcapTransitionViolations));
        }

        [Test]
        public void SceneData_SaveFindAndResetSemiPersistent_WorksCorrectly()
        {
            SceneData data = SceneData.Instance;
            data.Reset();

            try
            {
                data.SaveMyState(new PersistentBoolData { id = "floor_1", sceneName = "Glowcap_Caverns_02", activated = true, semiPersistent = false });
                data.SaveMyState(new PersistentBoolData { id = "enemy_1", sceneName = "Glowcap_Caverns_02", activated = true, semiPersistent = true });
                data.SaveMyState(new PersistentIntData { id = "switch_perm", sceneName = "Glowcap_Caverns_02", value = 42, semiPersistent = false });
                data.SaveMyState(new PersistentIntData { id = "counter_semi", sceneName = "Glowcap_Caverns_02", value = 7, semiPersistent = true });

                data.MarkSceneVisited("Glowcap_Caverns_02");
                Assert.IsTrue(data.HasVisitedScene("Glowcap_Caverns_02"));

                data.SetBenchRespawn("GC_Bench_StoneMossy_01", "Glowcap_Caverns_03", true, MapZone.GlowcapCaverns);
                Assert.AreEqual(1, data.RespawnType);
                Assert.AreEqual("Glowcap_Caverns_03", data.RespawnScene);
                Assert.AreEqual("GC_Bench_StoneMossy_01", data.RespawnMarkerName);

                Assert.IsTrue(data.FindMyState(new PersistentBoolData { id = "floor_1", sceneName = "Glowcap_Caverns_02" }).activated);
                Assert.IsTrue(data.FindMyState(new PersistentBoolData { id = "enemy_1", sceneName = "Glowcap_Caverns_02" }).activated);

                data.ResetSemiPersistentItems();

                Assert.IsTrue(data.FindMyState(new PersistentBoolData { id = "floor_1", sceneName = "Glowcap_Caverns_02" }).activated,
                    "Permanent bool item must survive ResetSemiPersistentItems.");
                Assert.IsFalse(data.FindMyState(new PersistentBoolData { id = "enemy_1", sceneName = "Glowcap_Caverns_02" }).activated,
                    "Semi-persistent bool item must reset.");
                Assert.AreEqual(42, data.FindMyState(new PersistentIntData { id = "switch_perm", sceneName = "Glowcap_Caverns_02" }).value,
                    "Permanent int item must survive ResetSemiPersistentItems.");
                Assert.AreEqual(-1, data.FindMyState(new PersistentIntData { id = "counter_semi", sceneName = "Glowcap_Caverns_02" }).value,
                    "Semi-persistent int item must reset to -1.");
            }
            finally
            {
                data.Reset();
            }
        }

        [Test]
        public void PlayerController_HasRootEntryTransitionsForSuperDashAndDiveFall()
        {
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(
                "Assets/Animations/AnimatorControllers/Player.controller");
            Assert.IsNotNull(controller, "Could not load Player.controller");

            var rootSm = controller.layers[0].stateMachine;
            bool hasSuperDashEntry = false;
            bool hasDiveFallEntry = false;

            foreach (var entry in rootSm.entryTransitions)
            {
                if (entry == null || entry.destinationState == null) continue;
                foreach (var cond in entry.conditions)
                {
                    if (cond.mode != UnityEditor.Animations.AnimatorConditionMode.If) continue;
                    if (cond.parameter == "astralSurge" && entry.destinationState.name == "playerAstralSurge")
                    {
                        hasSuperDashEntry = true;
                    }
                    if (cond.parameter == "starfallPlunge" && entry.destinationState.name == "playerStarfallPlunge")
                    {
                        hasDiveFallEntry = true;
                    }
                }
            }

            Assert.IsTrue(hasSuperDashEntry, "Player.controller root must have Entry -> playerSuperDash on superDash == true.");
            Assert.IsTrue(hasDiveFallEntry, "Player.controller root must have Entry -> playerDiveFall on diveFall == true.");
        }

        [Test]
        public void PromptMarker_AndBenchPrefabs_AreConfiguredCorrectly()
        {
            string[] benchPrefabPaths =
            {
                "Assets/Prefabs/Map/Glowcap Caverns/Benches/GC_Bench_StoneMossy_01.prefab",
                "Assets/Prefabs/Map/Glowcap Caverns/Benches/GC_Bench_Ornate_01.prefab",
                "Assets/Prefabs/Map/Glowcap Caverns/Benches/GC_Bench_MossTrim_01.prefab"
            };

            foreach (string path in benchPrefabPaths)
            {
                GameObject benchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(benchPrefab, $"Missing bench prefab: {path}");
                SpriteRenderer sr = benchPrefab.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(sr, $"Missing SpriteRenderer on {path}");
                Assert.AreEqual(0, sr.sortingOrder, $"{path} must keep sortingOrder == 0 (project sorts by Z axis).");
            }

            UnityEngine.Object[] atlasAssets = AssetDatabase.LoadAllAssetsAtPath("Assets/Graphics/Player/HUD Anim/0.Atlases/Prompts Cln.png");
            var spriteNames = new HashSet<string>();
            foreach (UnityEngine.Object obj in atlasAssets)
            {
                if (obj is Sprite s) spriteNames.Add(s.name);
            }
            Assert.IsTrue(spriteNames.Contains("prompt_arrow_up"), "Missing prompt_arrow_up slice.");
            Assert.IsTrue(spriteNames.Contains("prompt_fleur_top"), "Missing prompt_fleur_top slice.");
            Assert.IsTrue(spriteNames.Contains("prompt_fleur_bottom"), "Missing prompt_fleur_bottom slice.");
            Assert.IsTrue(spriteNames.Contains("prompt_key_circle"), "Missing prompt_key_circle slice.");

            GameObject promptPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/WorldPromptMarker.prefab");
            Assert.IsNotNull(promptPrefab, "Missing Assets/Prefabs/UI/WorldPromptMarker.prefab");

            GameObject instance = Object.Instantiate(promptPrefab);
            spawnedObjects.Add(instance);
            PromptMarker marker = instance.GetComponent<PromptMarker>();
            Assert.IsNotNull(marker, "WorldPromptMarker.prefab must have PromptMarker component.");

            marker.HideImmediate();
            Assert.IsFalse(marker.IsVisible);
            Assert.AreEqual(0f, marker.CurrentAlpha, 0.001f);

            marker.SetActionLabel("ENTER");
            marker.SetKeyLabel("W");
            marker.Show();
            Assert.IsTrue(marker.IsVisible);
            foreach (SpriteRenderer sr in instance.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Assert.IsTrue(sr.enabled, $"SpriteRenderer {sr.name} should be enabled on Show().");
            }

            marker.Hide();
            Assert.IsFalse(marker.IsVisible);
        }
    }
}
