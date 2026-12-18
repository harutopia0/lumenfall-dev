using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Lumenfall.Core;

namespace Lumenfall.Tests.PlayMode
{
    public class GameplayParityPlayModeTests
    {
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";

        private InputTestFixture inputFixture;
        private Keyboard keyboard;
        private readonly List<GameObject> spawnedObjects = new List<GameObject>();
        private Scene initialTestScene;
        private Player corePlayer;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            initialTestScene = SceneManager.GetActiveScene();
            SceneData.Instance.Reset();

            if (SceneTransitionManager.HasInstance)
            {
                SceneTransitionManager.Instance.ResetTransitionState(skipOpeningIntro: true);
            }

            if (corePlayer == null)
            {
                corePlayer = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
            }
            if (corePlayer != null)
            {
                corePlayer.gameObject.SetActive(false);
            }

            inputFixture = new InputTestFixture();
            inputFixture.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            if (SceneTransitionManager.HasInstance)
            {
                SceneTransitionManager.Instance.ResetTransitionState();
            }

            for (int i = spawnedObjects.Count - 1; i >= 0; i--)
            {
                if (spawnedObjects[i] != null)
                {
                    Object.Destroy(spawnedObjects[i]);
                }
            }
            spawnedObjects.Clear();
            yield return null;

            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s.isLoaded &&
                    s != initialTestScene &&
                    s.name != SceneNames.PersistentCore &&
                    s.name != "DontDestroyOnLoad")
                {
                    AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(s);
                    while (unloadOp != null && !unloadOp.isDone)
                    {
                        yield return null;
                    }
                }
            }

            if (initialTestScene.IsValid() && initialTestScene.isLoaded)
            {
                SceneManager.SetActiveScene(initialTestScene);
            }

            if (corePlayer != null)
            {
                corePlayer.ResetSessionState();
                corePlayer.gameObject.SetActive(false);
            }

            SceneData.Instance.Reset();
            Time.timeScale = 1f;
            inputFixture?.TearDown();
        }

        [UnityTest]
        public IEnumerator HazardRespawnTrigger_UpdatesCheckpoint_AndRespawnsAtVisitedTriggerMarker()
        {
            CreateGroundFloor(new Vector2(0f, -2f), new Vector2(40f, 1.5f));
            Player player = SpawnPlayer(new Vector3(0f, 0f, 0f));
            yield return WaitForGroundDetection(player);

            HazardRespawnMarker markerCheckpoint = CreateMarker("Marker_Checkpoint", new Vector3(2f, 0f, 0f));
            CreateHazardTrigger("Trigger_Checkpoint", new Vector3(0f, 0f, 0f), new Vector2(4f, 4f), markerCheckpoint);

            // Closer decoy marker without a trigger around the spike hazard.
            CreateMarker("Marker_CloserDecoy", new Vector3(13f, 0f, 0f));
            SpikeHazard spike = CreateSpikeHazard("Spike_Pit", new Vector3(15f, 0f, 0f), new Vector2(2f, 3f));

            // Allow FixedUpdate trigger callback to record Marker_Checkpoint.
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(player.LastHazardRespawnPosition.HasValue, "Player should record HazardRespawnTrigger marker on overlap.");
            Assert.AreEqual(markerCheckpoint.RespawnPosition, player.LastHazardRespawnPosition.Value);

            // Move player into SpikeHazard; verify respawn lands back at Marker_Checkpoint rather than Marker_CloserDecoy.
            player.transform.position = spike.transform.position;
            player.rb.position = spike.transform.position;
            Physics2D.SyncTransforms();

            float timeout = 5f;
            bool enteredRespawn = false;
            while (timeout > 0f)
            {
                if (player.CurrentState == player.hazardRespawnState)
                {
                    enteredRespawn = true;
                    break;
                }
                timeout -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(enteredRespawn, "Player did not enter hazardRespawnState after touching SpikeHazard.");
            Assert.Less(Vector2.Distance(player.transform.position, markerCheckpoint.RespawnPosition), 0.1f,
                "Player should respawn at the visited HazardRespawnTrigger marker instead of the closer decoy marker.");
        }

        [UnityTest]
        public IEnumerator Focus_AtFullHealth_AllowedAndDrainsDiscreteTicks_StopsAfterOneCycle()
        {
            CreateGroundFloor(new Vector2(0f, -2f), new Vector2(30f, 1.5f));
            Player player = SpawnPlayer(new Vector3(0f, 0f, 0f));
            player.lumen.GainLumen(66);
            yield return WaitForGroundDetection(player);

            Assert.IsFalse(player.health.CanHeal(), "Precondition: player should start at full health.");
            Assert.AreEqual(66, player.lumen.CurrentLumen);

            inputFixture.Press(keyboard.eKey);
            yield return null;

            Assert.AreSame(player.lumenMendChargeState, player.CurrentState,
                "Focus should enter focusChargeState even at full health when SOUL >= FocusSoulCost.");

            // During 0.25s startup window, 0 SOUL should be drained.
            yield return new WaitForSeconds(0.12f);
            Assert.AreEqual(66, player.lumen.CurrentLumen, "Focus must not drain SOUL during the 0.25s startup grace period.");

            // Mid-channel past 0.25s startup: discrete ticks should be draining between 66 and 33.
            yield return new WaitForSeconds(0.28f);
            Assert.Less(player.lumen.CurrentLumen, 66, "Focus should begin ticking down SOUL after startup delay.");
            Assert.Greater(player.lumen.CurrentLumen, 33, "Focus should drain gradually tick-by-tick rather than all at once.");

            // Finish first Focus cycle (0.875s) + FocusGetOnce recovery (0.23s) while still holding Focus at Full HP.
            float timeout = 2.0f;
            while (timeout > 0f && player.CurrentState != player.idleState)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            inputFixture.Release(keyboard.eKey);
            Assert.AreSame(player.idleState, player.CurrentState,
                "Focus at full HP should exit to Idle after 1 cycle rather than looping a second mask.");
            Assert.AreEqual(33, player.lumen.CurrentLumen, "Exactly one Focus cost (33) should be consumed at full HP.");
        }

        [UnityTest]
        public IEnumerator Focus_ReleaseWithinFirstGraceWindow_RefundsDrainedSoul()
        {
            CreateGroundFloor(new Vector2(0f, -2f), new Vector2(30f, 1.5f));
            Player player = SpawnPlayer(new Vector3(0f, 0f, 0f));
            player.lumen.GainLumen(66);
            yield return WaitForGroundDetection(player);

            inputFixture.Press(keyboard.eKey);
            yield return null;
            Assert.AreSame(player.lumenMendChargeState, player.CurrentState);

            // Hold slightly past 0.25s startup (so ticks start draining), still inside 0.20s post-drain grace (0.25 + 0.20 = 0.45s).
            yield return new WaitForSeconds(0.32f);
            Assert.Less(player.lumen.CurrentLumen, 66, "Expected partial SOUL tick drain after 0.25s startup.");

            inputFixture.Release(keyboard.eKey);
            yield return null;

            Assert.AreEqual(66, player.lumen.CurrentLumen, "Releasing Focus inside First Grace Check window must refund partial SOUL ticks.");
            Assert.AreSame(player.lumenMendEndState, player.CurrentState);
        }

        [UnityTest]
        public IEnumerator SuperDash_WhenCharged_PulsesWhiteFlashAndStopsOnLaunch()
        {
            CreateGroundFloor(new Vector2(0f, -2f), new Vector2(30f, 1.5f));
            Player player = SpawnPlayer(new Vector3(0f, 0f, 0f));
            yield return WaitForGroundDetection(player);

            Assert.IsNotNull(player.vfx);
            Assert.IsFalse(player.vfx.IsAstralSurgeFlashing);
            Assert.AreEqual(0f, player.vfx.CurrentFlashAmount, 0.001f);

            inputFixture.Press(keyboard.cKey);
            yield return null;
            Assert.AreSame(player.astralSurgeChargeState, player.CurrentState);
            Assert.IsFalse(player.vfx.IsAstralSurgeFlashing, "Flash must not activate before charge completes.");

            // Wait until astralSurgeChargeTime completes (~0.8s).
            float chargeWait = player.astralSurgeChargeTime + 0.05f;
            float elapsed = 0f;
            float maxObservedFlash = 0f;
            while (elapsed < chargeWait + 0.25f)
            {
                yield return null;
                elapsed += Time.deltaTime;
                if (player.vfx.IsAstralSurgeFlashing)
                {
                    maxObservedFlash = Mathf.Max(maxObservedFlash, player.vfx.CurrentFlashAmount);
                }
            }

            Assert.IsTrue(player.vfx.IsAstralSurgeFlashing, "Entity_VFX should be pulsing white once Super Dash is fully charged.");
            Assert.GreaterOrEqual(maxObservedFlash, 0.5f, "Super Dash flash should pulse up toward amount=0.7.");

            // Observe decay down on the downward half of the 0.21s pulse cycle.
            float minObservedDuringHold = player.vfx.CurrentFlashAmount;
            float decayWindow = 0.15f;
            while (decayWindow > 0f)
            {
                minObservedDuringHold = Mathf.Min(minObservedDuringHold, player.vfx.CurrentFlashAmount);
                decayWindow -= Time.deltaTime;
                yield return null;
            }
            Assert.Less(minObservedDuringHold, 0.35f, "Super Dash flash should oscillate up and down repeatedly while held.");

            // Release to launch Super Dash -> flash stops cleanly.
            inputFixture.Release(keyboard.cKey);
            yield return null;

            Assert.AreSame(player.astralSurgeState, player.CurrentState);
            Assert.IsFalse(player.vfx.IsAstralSurgeFlashing, "Super Dash flash must stop immediately upon launch.");
            Assert.AreEqual(0f, player.vfx.CurrentFlashAmount, 0.001f);
        }

        private Player SpawnPlayer(Vector3 position)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.IsNotNull(prefab, $"Could not load {PlayerPrefabPath}");

            GameObject go = Object.Instantiate(prefab, position, Quaternion.identity);
            spawnedObjects.Add(go);
            Player player = go.GetComponent<Player>();
            Assert.IsNotNull(player);

            // Disable DebugTools hotkey polling during test frames so simulated keyboard devices never conflict.
            Player_DebugTools debugTools = go.GetComponent<Player_DebugTools>();
            if (debugTools != null) debugTools.enabled = false;
            return player;
        }

        private GameObject CreateGroundFloor(Vector2 center, Vector2 size)
        {
            GameObject floor = new GameObject("TestGround");
            floor.layer = 6; // Ground
            floor.transform.position = center;
            BoxCollider2D box = floor.AddComponent<BoxCollider2D>();
            box.size = size;
            spawnedObjects.Add(floor);
            return floor;
        }

        private HazardRespawnMarker CreateMarker(string name, Vector3 position)
        {
            GameObject go = new GameObject(name);
            go.transform.position = position;
            spawnedObjects.Add(go);
            return go.AddComponent<HazardRespawnMarker>();
        }

        private HazardRespawnTrigger CreateHazardTrigger(string name, Vector3 position, Vector2 size, HazardRespawnMarker marker)
        {
            GameObject go = new GameObject(name);
            go.transform.position = position;
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            HazardRespawnTrigger trigger = go.AddComponent<HazardRespawnTrigger>();
            trigger.Configure(marker, triggerOnce: false);
            spawnedObjects.Add(go);
            return trigger;
        }

        private SpikeHazard CreateSpikeHazard(string name, Vector3 position, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.layer = 9; // Spikes
            go.transform.position = position;
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            spawnedObjects.Add(go);
            return go.AddComponent<SpikeHazard>();
        }

        private static IEnumerator WaitForGroundDetection(Player player)
        {
            Physics2D.SyncTransforms();
            float timeout = 1.5f;
            while (timeout > 0f && !player.groundDetected)
            {
                timeout -= Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(player.groundDetected, "Test setup error: Player did not detect test ground floor.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TransitionPoint_HorizontalWalkAndPushbackGuard_TransitionsAndGuardsCleanly()
        {
            PrepareCoreTransitionTest(out SceneTransitionManager manager, out Player player);
            yield return LoadRoomAndWait(manager, "Glowcap_Caverns_01", "Spawn_Default");

            TransitionPoint leftGate = PlayerSpawnResolver.FindTransitionPointInScene(
                SceneManager.GetSceneByName("Glowcap_Caverns_01"), "left1");
            Assert.IsNotNull(leftGate, "Glowcap_Caverns_01 must contain left1 TransitionPoint.");

            // Wrong facing (facing Right into a Left gate) must push back and not transition.
            player.SetFacing(FacingDirection.Right);
            player.ZeroVelocity();
            player.transform.position = leftGate.transform.position;
            float beforeX = player.transform.position.x;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(manager.IsTransitioning, "Wrong-facing player must not trigger horizontal TransitionPoint.");
            Assert.Greater(player.transform.position.x, beforeX, "Left gate must push wrong-facing player back into room.");

            // Valid facing (facing Left) triggers transition to Glowcap_Caverns_02/right1.
            player.SetFacing(FacingDirection.Left);
            player.transform.position = leftGate.transform.position;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return WaitForTransitionComplete(manager, 6f);

            Assert.AreEqual("Glowcap_Caverns_02", manager.CurrentLoadedRoomScene);
            Assert.AreEqual(FacingDirection.Left, player.facingDirection);
            Assert.IsTrue(player.LastHazardRespawnPosition.HasValue);

            // Round-trip return: Glowcap_Caverns_02/right1 -> Glowcap_Caverns_01/left1 must land cleanly without bouncing back or replaying WakeUpGround.
            TransitionPoint returnGate = PlayerSpawnResolver.FindTransitionPointInScene(
                SceneManager.GetSceneByName("Glowcap_Caverns_02"), "right1");
            Assert.IsNotNull(returnGate, "Glowcap_Caverns_02 must contain right1 TransitionPoint.");

            player.SetFacing(FacingDirection.Right);
            player.transform.position = returnGate.transform.position;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return WaitForTransitionComplete(manager, 6f);

            Assert.AreEqual("Glowcap_Caverns_01", manager.CurrentLoadedRoomScene);
            Assert.AreNotSame(player.wakeUpGroundState, player.CurrentState, "Returning via gate must not replay opening intro.");
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual("Glowcap_Caverns_01", manager.CurrentLoadedRoomScene, "Player must clear left1 cleanly and stay in Glowcap_Caverns_01.");
            Assert.IsFalse(manager.IsTransitioning);
        }

        [UnityTest]
        public IEnumerator TransitionPoint_BottomPitEntry_LeapsUpFromPitAndLandsOnLedge()
        {
            PrepareCoreTransitionTest(out SceneTransitionManager manager, out Player player);
            yield return LoadRoomAndWait(manager, "Ribhaven_15", "Spawn_Default");

            EventBus.Publish(new SceneTransitionEvent("Ribhaven_02", "bot1", GatePosition.Top));
            bool observedImmediateUpwardLeap = false;
            yield return null;
            float timeout = 6f;
            while (timeout > 0f && manager.IsTransitioning)
            {
                if (manager.CurrentLoadedRoomScene == "Ribhaven_02" &&
                    (player.sceneTransitionState.Phase == Player_SceneTransitionState.HeroTransitionPhase.EnteringScene ||
                     player.sceneTransitionState.Phase == Player_SceneTransitionState.HeroTransitionPhase.DroppingDown))
                {
                    if (player.rb.linearVelocity.y > 0f && player.anim.GetBool("isMidAir"))
                    {
                        observedImmediateUpwardLeap = true;
                    }
                }
                timeout -= Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(manager.IsTransitioning, "Scene transition timed out.");
            Assert.IsTrue(observedImmediateUpwardLeap, "Bottom pit entry must leap upward with isMidAir animation immediately on fade-in.");

            Assert.AreEqual("Ribhaven_02", manager.CurrentLoadedRoomScene);
            Assert.AreEqual(FacingDirection.Right, player.facingDirection, "Ribhaven_02/bot1 enforces alwaysEnterRight.");
            Assert.IsTrue(player.groundDetected, "Player should land cleanly on the pit ledge after Bottom pit leap.");
            Assert.IsFalse(manager.IsTransitioning, "Player must not re-trigger bot1 after landing on ledge.");
        }

        [UnityTest]
        public IEnumerator TransitionPoint_TopDropAndHardLandOnExit_HidesSpriteAndTriggersHardLand()
        {
            PrepareCoreTransitionTest(out SceneTransitionManager manager, out Player player);
            yield return LoadRoomAndWait(manager, "Glowcap_Caverns_04", "Spawn_Default");

            void OnSceneCompleted(SceneTransitionCompletedEvent evt)
            {
                if (evt.TargetScene.name != "Glowcap_Caverns_05") return;
                TransitionPoint topGate = PlayerSpawnResolver.FindTransitionPointInScene(evt.TargetScene, "top1");
                if (topGate != null)
                {
                    topGate.hardLandOnExit = true;
                }
            }

            EventBus.Subscribe<SceneTransitionCompletedEvent>(OnSceneCompleted);
            bool sawHiddenSprite = false;
            bool sawHardLand = false;

            try
            {
                SpriteRenderer sr = player.GetComponentInChildren<SpriteRenderer>(true);
                EventBus.Publish(new SceneTransitionEvent("Glowcap_Caverns_05", "top1", GatePosition.Bottom));

                float timeout = 6f;
                while (timeout > 0f && (manager.IsTransitioning || !sawHardLand))
                {
                    if (sr != null && !sr.enabled) sawHiddenSprite = true;
                    if (player.CurrentState == player.hardLandState)
                    {
                        sawHardLand = true;
                        break;
                    }
                    timeout -= Time.deltaTime;
                    yield return null;
                }
            }
            finally
            {
                EventBus.Unsubscribe<SceneTransitionCompletedEvent>(OnSceneCompleted);
            }

            Assert.IsTrue(sawHiddenSprite, "Top gate entry must hide SpriteRenderer during pre-fade wait.");
            Assert.IsTrue(sawHardLand, "Top gate with hardLandOnExit=true must trigger hardLandState on landing.");
        }

        [UnityTest]
        public IEnumerator TransitionPoint_DoorEntry_RequiresInteractAndExitsCleanly()
        {
            PrepareCoreTransitionTest(out SceneTransitionManager manager, out Player player);
            yield return LoadRoomAndWait(manager, "Glowcap_Caverns_01", "Spawn_Default");
            yield return WaitForGroundDetection(player);

            GameObject doorGo = new GameObject("door1");
            spawnedObjects.Add(doorGo);
            doorGo.transform.position = player.transform.position;
            BoxCollider2D box = doorGo.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2f, 3f);
            TransitionPoint door = doorGo.AddComponent<TransitionPoint>();
            door.isADoor = true;
            door.dontWalkOutOfDoor = true;
            door.targetScene = "Glowcap_Caverns_02";
            door.entryPoint = "right1";
            Physics2D.SyncTransforms();

            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(manager.IsTransitioning, "isADoor TransitionPoint must not auto-trigger on overlap.");
            Assert.AreSame(door, player.CurrentDoor);

            Assert.IsTrue(player.CurrentDoor.TryTriggerDoor(player), "Door interact must trigger transition.");

            yield return WaitForTransitionComplete(manager, 6f);
            Assert.AreEqual("Glowcap_Caverns_02", manager.CurrentLoadedRoomScene);
        }

        [UnityTest]
        public IEnumerator TransitionPoint_SuperDashAndDiveCarryover_ContinueAcrossSceneTransition()
        {
            PrepareCoreTransitionTest(out SceneTransitionManager manager, out Player player);
            yield return LoadRoomAndWait(manager, "Glowcap_Caverns_01", "Spawn_Default");

            // SuperDash carryover across horizontal transition.
            player.FinishedEnteringScene(player.astralSurgeState, setHazardRespawn: false);
            yield return null;
            Assert.AreSame(player.astralSurgeState, player.CurrentState);

            EventBus.Publish(new SceneTransitionEvent("Glowcap_Caverns_02", "right1", GatePosition.Left));
            yield return null;
            Assert.IsTrue(player.ExitedAstralSurging, "Leaving scene during SuperDashState must set ExitedSuperDashing.");

            float timeout = 6f;
            bool resumedSuperDash = false;
            while (timeout > 0f)
            {
                if (!manager.IsTransitioning && player.CurrentState == player.astralSurgeState)
                {
                    resumedSuperDash = true;
                    break;
                }
                timeout -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(resumedSuperDash, "Player should resume SuperDashState after entering Glowcap_Caverns_02.");
            Assert.IsTrue(player.anim.GetBool("astralSurge"), "superDash animator bool must be true on carryover.");
            Assert.IsTrue(player.anim.GetCurrentAnimatorStateInfo(0).IsName("playerAstralSurge"),
                "Carryover SuperDash must play playerSuperDash animation, not playerIdle.");

            // DiveFall carryover across Bottom -> Top pit transition.
            player.transform.position += Vector3.up * 3f;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            player.FinishedEnteringScene(player.starfallPlungeState, setHazardRespawn: false);
            Assert.AreSame(player.starfallPlungeState, player.CurrentState);

            EventBus.Publish(new SceneTransitionEvent("Glowcap_Caverns_05", "top1", GatePosition.Bottom));
            yield return null;
            Assert.IsTrue(player.ExitedStarfall, "Leaving scene during DiveFallState must set ExitedDive.");

            timeout = 6f;
            bool resumedDive = false;
            while (timeout > 0f)
            {
                if (player.CurrentState == player.starfallPlungeState || player.CurrentState == player.starfallLandState)
                {
                    if (!manager.IsTransitioning)
                    {
                        resumedDive = true;
                        break;
                    }
                }
                timeout -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(resumedDive, "Player should resume DiveFallState (or land in DiveLandState) after entering Glowcap_Caverns_05/top1.");
        }

        [UnityTest]
        public IEnumerator RestBench_SceneDataAndDeathRespawn_PersistsWorldAndReloadsAtBench()
        {
            PrepareCoreTransitionTest(out SceneTransitionManager manager, out Player player);
            yield return LoadRoomAndWait(manager, "Glowcap_Caverns_03", "Spawn_Default");

            // Create permanent BreakableFloor and semi-persistent item in test.
            GameObject floorGo = new GameObject("TestBreakableFloor");
            spawnedObjects.Add(floorGo);
            floorGo.AddComponent<BoxCollider2D>();
            PersistentBoolItem floorPersist = floorGo.AddComponent<PersistentBoolItem>();
            floorPersist.persistentBoolData.sceneName = "Glowcap_Caverns_03";
            floorPersist.persistentBoolData.id = "test_floor";
            floorPersist.semiPersistent = false;
            BreakableFloor floor = floorGo.AddComponent<BreakableFloor>();

            GameObject enemyGo = new GameObject("TestSemiPersistentEnemy");
            enemyGo.SetActive(false);
            spawnedObjects.Add(enemyGo);
            PersistentBoolItem enemyPersist = enemyGo.AddComponent<PersistentBoolItem>();
            enemyPersist.persistentBoolData.sceneName = "Glowcap_Caverns_03";
            enemyPersist.persistentBoolData.id = "test_enemy";
            enemyPersist.semiPersistent = true;
            enemyPersist.persistentBoolData.semiPersistent = true;
            bool enemyDead = false;
            enemyPersist.OnGetSaveState += (ref bool val) => val = enemyDead;
            enemyPersist.OnSetSaveState += (bool val) => enemyDead = val;
            enemyGo.SetActive(true);

            yield return null;
            floor.Break(Vector2.zero, Vector2.down);
            enemyDead = true;
            EventBus.Publish(new SaveLevelStateRequestedEvent());

            Assert.IsTrue(SceneData.Instance.FindMyState(new PersistentBoolData { id = "test_floor", sceneName = "Glowcap_Caverns_03" }).activated);
            Assert.IsTrue(SceneData.Instance.FindMyState(new PersistentBoolData { id = "test_enemy", sceneName = "Glowcap_Caverns_03" }).activated);

            // Sit on RestBench in Glowcap_Caverns_03 -> full heal + bench respawn + reset semi-persistent enemy.
            RestBench bench = Object.FindAnyObjectByType<RestBench>(FindObjectsInactive.Include);
            Assert.IsNotNull(bench, "Glowcap_Caverns_03 must contain a RestBench.");

            player.health.TakeDamage(2f, null);
            Assert.Less(player.health.CurrentMasks, player.health.MaxMasks);
            Assert.IsTrue(bench.TrySit(player));
            yield return null;

            Assert.IsTrue(player.IsSittingOnBench);
            Assert.AreEqual(player.health.MaxMasks, player.health.CurrentMasks);
            Assert.AreEqual(1, SceneData.Instance.RespawnType);
            Assert.AreEqual("Glowcap_Caverns_03", SceneData.Instance.RespawnScene);
            Assert.IsFalse(SceneData.Instance.FindMyState(new PersistentBoolData { id = "test_enemy", sceneName = "Glowcap_Caverns_03" }).activated,
                "Sitting at RestBench must reset semi-persistent enemy data.");
            Assert.IsTrue(SceneData.Instance.FindMyState(new PersistentBoolData { id = "test_floor", sceneName = "Glowcap_Caverns_03" }).activated,
                "Permanent BreakableFloor data must persist after resting.");

            // Kill player -> Player_DeadState -> DeathRespawnRoutine reloads Glowcap_Caverns_03 at RestBench.
            player.FinishedEnteringScene(player.idleState, setHazardRespawn: false);
            yield return null;
            player.health.ApplyHazardDamage(player.health.MaxMasks);
            Assert.IsTrue(player.health.IsDead);

            float timeout = 8f;
            while (timeout > 0f && (player.health.IsDead || manager.IsTransitioning || !player.IsSittingOnBench))
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            Assert.IsFalse(player.health.IsDead, "Player should revive after death respawn reload.");
            Assert.AreEqual(player.health.MaxMasks, player.health.CurrentMasks);
            Assert.AreEqual("Glowcap_Caverns_03", manager.CurrentLoadedRoomScene);
            Assert.IsTrue(player.IsSittingOnBench, "Player should respawn sitting on the saved RestBench.");
            Assert.IsTrue(SceneData.Instance.FindMyState(new PersistentBoolData { id = "test_floor", sceneName = "Glowcap_Caverns_03" }).activated,
                "Permanent BreakableFloor must remain broken after death respawn.");
        }

        [UnityTest]
        public IEnumerator RestBench_OffCenterSit_AlignsTransformAndRigidbody_AndTogglesPrompt()
        {
            PrepareCoreTransitionTest(out SceneTransitionManager manager, out Player player);
            yield return LoadRoomAndWait(manager, "Glowcap_Caverns_03", "Spawn_Default");

            RestBench bench = Object.FindAnyObjectByType<RestBench>(FindObjectsInactive.Include);
            Assert.IsNotNull(bench, "Glowcap_Caverns_03 must contain a RestBench.");
            Assert.IsNotNull(bench.PromptMarker, "RestBench must have a wired PromptMarker.");
            Assert.IsFalse(bench.PromptMarker.IsVisible, "PromptMarker must start hidden.");

            // Place player off-center to the left of the bench inside its trigger.
            Vector3 offCenterPos = bench.transform.position + new Vector3(-0.9f, 0f, 0f);
            player.transform.position = offCenterPos;
            player.rb.position = offCenterPos;
            Physics2D.SyncTransforms();

            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(player.NearBench, "Player should detect NearBench when inside RestBench trigger.");
            Assert.IsTrue(bench.PromptMarker.IsVisible, "PromptMarker must appear when entering RestBench range.");

            Assert.IsTrue(bench.TrySit(player), "RestBench.TrySit must succeed.");
            Assert.IsFalse(bench.PromptMarker.IsVisible, "PromptMarker must hide as soon as player sits.");

            yield return new WaitForSeconds(0.35f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Vector3 expectedSitPos = bench.GetSitPosition(player);
            Assert.IsTrue(player.IsSittingOnBench, "Player must remain in restBenchState.");
            Assert.AreEqual(Player_RestBenchState.BenchPhase.RestingIdle, player.restBenchState.Phase,
                "Player should reach RestingIdle after sitting glide completes.");
            Assert.Less(Vector2.Distance(player.transform.position, expectedSitPos), 0.05f,
                "Player transform must align with bench GetSitPosition.");
            Assert.Less(Vector2.Distance(player.rb.position, expectedSitPos), 0.05f,
                "Player Rigidbody2D position must match bench GetSitPosition.");

            player.restBenchState.BeginWakeUp();
            yield return new WaitForSeconds(0.45f);
            yield return new WaitForFixedUpdate();

            Assert.IsFalse(player.IsSittingOnBench, "Player should exit bench after wake-up.");
            Assert.AreSame(player.idleState, player.CurrentState, "Player should return to idleState after wake-up.");
            Assert.AreEqual(player.defaultGravityScale, player.rb.gravityScale, 0.001f);
            Assert.Less(Vector2.Distance(player.transform.position, player.rb.position), 0.05f);
        }

        [UnityTest]
        public IEnumerator TransitionPoint_BottomPitLeap_LaunchesFromDeepPitAndLandsOnLedge()
        {
            PrepareCoreTransitionTest(out SceneTransitionManager manager, out Player player);
            yield return LoadRoomAndWait(manager, "Ribhaven_15", "Spawn_Default");

            EventBus.Publish(new SceneTransitionEvent("Ribhaven_02", "bot1", GatePosition.Top));
            yield return null;

            bool sawExportAltPitSpawn = false;
            bool sawVisibleSpriteOnEntry = false;
            float timeout = 8f;
            SpriteRenderer playerSr = player.GetComponentInChildren<SpriteRenderer>(true);

            while (timeout > 0f && manager.IsTransitioning)
            {
                if (manager.CurrentLoadedRoomScene == "Ribhaven_02" &&
                    player.sceneTransitionState.Phase == Player_SceneTransitionState.HeroTransitionPhase.WaitingToEnterLevel)
                {
                    if (player.transform.position.y >= 2.0f && player.transform.position.y <= 3.0f)
                    {
                        sawExportAltPitSpawn = true;
                    }
                    if (playerSr != null && playerSr.enabled)
                    {
                        sawVisibleSpriteOnEntry = true;
                    }
                }

                timeout -= Time.deltaTime;
                yield return null;
            }

            Assert.IsFalse(manager.IsTransitioning, "Bottom pit transition timed out.");
            Assert.AreEqual("Ribhaven_02", manager.CurrentLoadedRoomScene, "Player should end in Ribhaven_02.");
            Assert.IsTrue(sawExportAltPitSpawn, "Bottom pit entry must spawn player at gate.y + 3f (~2.5f) per export_alt.");
            Assert.IsTrue(sawVisibleSpriteOnEntry, "Bottom pit entry must keep sprite visible per export_alt.");
            Assert.IsFalse(player.IsInSceneTransition, "Player must exit sceneTransitionState after landing.");
            Assert.IsTrue(player.groundDetected, "Player must land grounded on the pit ledge.");
            Assert.GreaterOrEqual(player.transform.position.y, 2.0f, "Player must finish on top of the Ribhaven_02 pit ledge.");
        }

        [UnityTest]
        public IEnumerator CameraController_ExportAltParity_ZeroOffset_UncappedDiveAndFallStickTracking()
        {
            GameObject camPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Main Camera.prefab");
            Assert.IsNotNull(camPrefab, "Missing Assets/Prefabs/Main Camera.prefab");

            SerializedObject soPrefabCam = new SerializedObject(camPrefab.GetComponent<CameraController>());
            Assert.AreEqual(Vector2.zero, soPrefabCam.FindProperty("targetOffset").vector2Value,
                "Main Camera.prefab targetOffset must be (0, 0) per export_alt.");

            Player player = SpawnPlayer(new Vector3(0f, 30f, 0f));
            CameraController camCtrl;
            if (CameraController.HasInstance)
            {
                camCtrl = CameraController.Instance;
            }
            else
            {
                GameObject camGo = Object.Instantiate(camPrefab);
                spawnedObjects.Add(camGo);
                camCtrl = camGo.GetComponent<CameraController>();
            }
            Assert.IsNotNull(camCtrl);

            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            Transform prevTarget = (Transform)typeof(CameraController).GetField("target", flags).GetValue(camCtrl);
            typeof(CameraController).GetField("target", flags).SetValue(camCtrl, player.transform);
            typeof(CameraController).GetField("targetRb", flags).SetValue(camCtrl, player.rb);
            typeof(CameraController).GetField("player", flags).SetValue(camCtrl, player);

            try
            {
                yield return null;
                camCtrl.InitializeAreasForScene(player.gameObject.scene, player.transform.position, snap: true);
                Assert.AreEqual(0f, Vector2.Distance(camCtrl.LogicalPosition, player.transform.position), 0.15f);

                // 1. startLockedTimer makes immediate RegisterArea snap cleanly inside bounds
                GameObject lockGo = new GameObject("TestLockArea");
                spawnedObjects.Add(lockGo);
                lockGo.transform.position = new Vector3(15f, 30f, 0f);
                BoxCollider2D lockBox = lockGo.AddComponent<BoxCollider2D>();
                lockBox.isTrigger = true;
                lockBox.size = new Vector2(50f, 120f);
                CameraLockArea lockArea = lockGo.AddComponent<CameraLockArea>();
                camCtrl.RegisterArea(lockArea);
                Assert.AreEqual(CameraTarget.TargetMode.LockZone, camCtrl.TargetTracker.Mode);

                // 2. High-speed Starfall plunge (-50 u/s) tracks 1:1 without maxVelocity=30 lag
                player.SetVelocity(0f, -50f);
                player.FinishedEnteringScene(player.starfallPlungeState, setHazardRespawn: false);
                for (int i = 0; i < 8; i++)
                {
                    player.SetVelocity(0f, -50f);
                    yield return new WaitForFixedUpdate();
                    yield return null;
                }
                Assert.LessOrEqual(Mathf.Abs(camCtrl.LogicalPosition.y - player.transform.position.y), 1.0f,
                    "CameraController must track Starfall plunge (-50 u/s) without falling behind.");

                // 3. Freefall FallCatcher / FallStick catches up and sticks within ~1.6s without SmoothDamp fighting it
                player.FinishedEnteringScene(player.fallState, setHazardRespawn: false);
                float fallElapsed = 0f;
                while (fallElapsed < 1.6f)
                {
                    player.SetVelocity(0f, -20f);
                    fallElapsed += Time.deltaTime;
                    yield return null;
                }
                Assert.IsTrue(camCtrl.TargetTracker.FallStick, "FallStick should engage after sustained freefall.");
                Assert.LessOrEqual(Mathf.Abs(camCtrl.LogicalPosition.y - player.transform.position.y), 0.5f,
                    "CameraController FallCatcher/FallStick must keep camera caught up during fast freefall.");
            }
            finally
            {
                camCtrl.ClearAreasOnUnload();
                typeof(CameraController).GetField("target", flags).SetValue(camCtrl, prevTarget);
                typeof(CameraController).GetField("targetRb", flags).SetValue(camCtrl, prevTarget != null ? prevTarget.GetComponentInParent<Rigidbody2D>(true) : null);
                typeof(CameraController).GetField("player", flags).SetValue(camCtrl, prevTarget != null ? prevTarget.GetComponentInParent<Player>(true) : null);
            }
        }

        [UnityTest]
        public IEnumerator CameraLockArea_ExplicitPerEdgeBounds_LocksBottomOnlyAndInheritsOuterRoomX()
        {
            GameObject camPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Main Camera.prefab");
            Assert.IsNotNull(camPrefab, "Missing Assets/Prefabs/Main Camera.prefab");

            CreateGroundFloor(new Vector2(40f, 19.5f), new Vector2(40f, 1.5f));
            Player player = SpawnPlayer(new Vector3(40f, 21.5f, 0f));
            yield return WaitForGroundDetection(player);
            CameraController camCtrl = CameraController.HasInstance
                ? CameraController.Instance
                : Object.Instantiate(camPrefab).GetComponent<CameraController>();
            if (camCtrl.gameObject.scene != player.gameObject.scene && !CameraController.HasInstance)
            {
                spawnedObjects.Add(camCtrl.gameObject);
            }
            Assert.IsNotNull(camCtrl);

            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            Transform prevTarget = (Transform)typeof(CameraController).GetField("target", flags).GetValue(camCtrl);
            typeof(CameraController).GetField("target", flags).SetValue(camCtrl, player.transform);
            typeof(CameraController).GetField("targetRb", flags).SetValue(camCtrl, player.rb);
            typeof(CameraController).GetField("player", flags).SetValue(camCtrl, player);

            try
            {
                var roomGo = new GameObject("Zone_Room");
                spawnedObjects.Add(roomGo);
                roomGo.transform.position = new Vector3(50f, 40f, 0f);
                BoxCollider2D roomBox = roomGo.AddComponent<BoxCollider2D>();
                roomBox.isTrigger = true;
                roomBox.size = new Vector2(100f, 80f);
                CameraLockArea zoneRoom = roomGo.AddComponent<CameraLockArea>();

                var thinGo = new GameObject("Lock_ThinFloor");
                spawnedObjects.Add(thinGo);
                thinGo.transform.position = new Vector3(40f, 24f, 0f);
                BoxCollider2D thinBox = thinGo.AddComponent<BoxCollider2D>();
                thinBox.isTrigger = true;
                thinBox.size = new Vector2(40f, 8f);
                CameraLockArea lockThinFloor = thinGo.AddComponent<CameraLockArea>();
                lockThinFloor.ConfigureExplicitBounds(xMin: -1f, xMax: -1f, yMin: 26.5f, yMax: -1f);
                lockThinFloor.SetPreventLookDown(true);

                yield return null;
                camCtrl.ForceSetArea(zoneRoom);
                camCtrl.AreaResolver.TryGetLockBounds(zoneRoom, camCtrl.Cam, player.transform, camCtrl.CameraDistanceZ,
                    out float roomXMin, out float roomXMax, out _, out float roomYMax);

                camCtrl.RegisterArea(lockThinFloor);
                Assert.AreSame(lockThinFloor, camCtrl.AreaResolver.CurrentArea,
                    "Tier-1 explicit CameraLockArea must override Tier-0 base room zone.");

                Assert.IsTrue(camCtrl.AreaResolver.TryGetLockBounds(lockThinFloor, camCtrl.Cam, player.transform, camCtrl.CameraDistanceZ,
                    out float thinXMin, out float thinXMax, out float thinYMin, out float thinYMax));
                Assert.AreEqual(roomXMin, thinXMin, 0.01f, "cameraXMin = -1 must inherit outer room XMin.");
                Assert.AreEqual(roomXMax, thinXMax, 0.01f, "cameraXMax = -1 must inherit outer room XMax.");
                Assert.AreEqual(26.5f, thinYMin, 0.01f, "Explicit cameraYMin must lock bottom edge at 26.5.");
                Assert.AreEqual(roomYMax, thinYMax, 0.01f, "cameraYMax = -1 must inherit outer room YMax.");

                float wait = 0f;
                while (wait < 1.2f)
                {
                    wait += Time.deltaTime;
                    yield return null;
                }
                Assert.GreaterOrEqual(camCtrl.LogicalPosition.y, 26.4f,
                    "Camera must glide up to explicit cameraYMin = 26.5 so player sits low and thin floor underside stays hidden.");

                camCtrl.UnregisterArea(lockThinFloor);
                Assert.AreSame(zoneRoom, camCtrl.AreaResolver.CurrentArea,
                    "Exiting explicit sub-zone must restore base Zone_Room.");
            }
            finally
            {
                camCtrl.ClearAreasOnUnload();
                typeof(CameraController).GetField("target", flags).SetValue(camCtrl, prevTarget);
                typeof(CameraController).GetField("targetRb", flags).SetValue(camCtrl, prevTarget != null ? prevTarget.GetComponentInParent<Rigidbody2D>(true) : null);
                typeof(CameraController).GetField("player", flags).SetValue(camCtrl, prevTarget != null ? prevTarget.GetComponentInParent<Player>(true) : null);
            }
        }

        private void PrepareCoreTransitionTest(out SceneTransitionManager manager, out Player player)
        {
            Assert.IsTrue(SceneTransitionManager.HasInstance, "Core_Persistent SceneTransitionManager must be active.");
            manager = SceneTransitionManager.Instance;
            manager.ResetTransitionState(fadeDurationOverride: 0.08f, skipOpeningIntro: true);

            if (corePlayer == null)
            {
                corePlayer = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
            }
            Assert.IsNotNull(corePlayer, "Core_Persistent Player must exist.");
            corePlayer.gameObject.SetActive(true);
            corePlayer.ResetSessionState();
            corePlayer.FinishedEnteringScene(corePlayer.idleState, setHazardRespawn: false);

            Player_DebugTools debugTools = corePlayer.GetComponent<Player_DebugTools>();
            if (debugTools != null) debugTools.enabled = false;
            player = corePlayer;
        }

        private static IEnumerator LoadRoomAndWait(SceneTransitionManager manager, string sceneName, string spawnName)
        {
            EventBus.Publish(new SceneTransitionEvent(sceneName, spawnName));
            yield return WaitForTransitionComplete(manager, 6f);
        }

        private static IEnumerator WaitForTransitionComplete(SceneTransitionManager manager, float timeoutSeconds)
        {
            yield return null;
            float remaining = timeoutSeconds;
            while (remaining > 0f && manager.IsTransitioning)
            {
                remaining -= Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(manager.IsTransitioning, "Scene transition timed out.");
        }
    }
}
