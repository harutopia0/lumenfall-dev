using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Lumenfall.Core;

namespace Lumenfall.Tests.PlayMode
{
    public class DoorAndBenchParityPlayModeTests
    {
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";

        private InputTestFixture inputFixture;
        private Keyboard keyboard;
        private readonly List<GameObject> spawned = new List<GameObject>();
        private Player corePlayer;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            SceneData.Instance.Reset();
            corePlayer = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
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
            for (int i = spawned.Count - 1; i >= 0; i--)
            {
                if (spawned[i] != null) Object.Destroy(spawned[i]);
            }
            spawned.Clear();
            yield return null;

            if (corePlayer != null)
            {
                corePlayer.ResetSessionState();
                corePlayer.gameObject.SetActive(false);
            }
            SceneData.Instance.Reset();
            Time.timeScale = 1f;
            inputFixture?.TearDown();
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        private void CreateGround(Vector2 pos, Vector2 size)
        {
            var go = Track(new GameObject("TestGround"));
            go.layer = LayerMask.NameToLayer("Ground");
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private Player SpawnPlayer(Vector3 pos)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            var go = Track(Object.Instantiate(prefab, pos, Quaternion.identity));
            var p = go.GetComponent<Player>();
            p.StateMachineChangeForTest(p.idleState);
            return p;
        }

        private IEnumerator WaitForGrounded(Player p)
        {
            float t = 2f;
            while (t > 0f && !p.groundDetected)
            {
                t -= Time.deltaTime;
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(p.groundDetected, "Player failed to detect ground.");
        }

        [UnityTest]
        public IEnumerator DoorEntry_PlaysExitDoorToIdleWithZeroVx_WhenWalkOutEnabled()
        {
            CreateGround(new Vector2(0f, -2f), new Vector2(30f, 1.5f));
            Player p = SpawnPlayer(new Vector3(0f, 0f, 0f));
            yield return WaitForGrounded(p);

            var gateGo = Track(new GameObject("DoorGate"));
            gateGo.transform.position = new Vector3(0f, 0f, 0f);
            var gate = gateGo.AddComponent<TransitionPoint>();
            gate.isADoor = true;
            gate.dontWalkOutOfDoor = false;

            p.StateMachineChangeForTest(p.sceneTransitionState);
            p.sceneTransitionState.PlaceAtGate(gate);

            EntityState finishedNext = null;
            bool finished = false;
            p.StartCoroutine(p.sceneTransitionState.ExecuteEnterRoutine(
                gate,
                0f,
                null,
                (next, _) => { finishedNext = next; finished = true; }));

            yield return new WaitForSeconds(Player_SceneTransitionState.PreFadeWait + Player_SceneTransitionState.DoorEnterDelay + 0.05f);
            Assert.IsTrue(p.anim.GetBool("exitDoor"), "Door entry must set exitDoor = true.");
            Assert.IsTrue(p.anim.GetCurrentAnimatorStateInfo(0).IsName("playerExitDoorToIdle"),
                "Animator must immediately enter playerExitDoorToIdle.");
            Assert.AreEqual(0f, p.rb.linearVelocity.x, 0.01f, "Door entry must keep horizontal velocity zero.");

            float timeout = 2f;
            while (!finished && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(finished);
            Assert.AreSame(p.idleState, finishedNext);
        }

        [UnityTest]
        public IEnumerator DoorEntry_KeepsIdle_WhenDontWalkOutOfDoor()
        {
            CreateGround(new Vector2(0f, -2f), new Vector2(30f, 1.5f));
            Player p = SpawnPlayer(new Vector3(0f, 0f, 0f));
            yield return WaitForGrounded(p);

            var gateGo = Track(new GameObject("DoorGateStatic"));
            gateGo.transform.position = new Vector3(0f, 0f, 0f);
            var gate = gateGo.AddComponent<TransitionPoint>();
            gate.isADoor = true;
            gate.dontWalkOutOfDoor = true;

            p.StateMachineChangeForTest(p.sceneTransitionState);
            p.sceneTransitionState.PlaceAtGate(gate);

            EntityState finishedNext = null;
            bool finished = false;
            p.StartCoroutine(p.sceneTransitionState.ExecuteEnterRoutine(
                gate,
                0f,
                null,
                (next, _) => { finishedNext = next; finished = true; }));

            yield return new WaitForSeconds(Player_SceneTransitionState.PreFadeWait + Player_SceneTransitionState.DoorEnterDelay + 0.05f);
            Assert.IsFalse(p.anim.GetBool("exitDoor"), "dontWalkOutOfDoor must not trigger exitDoor.");
            Assert.IsTrue(p.anim.GetBool("idle"), "dontWalkOutOfDoor must stay in idle.");
            Assert.AreEqual(0f, p.rb.linearVelocity.x, 0.01f);

            float timeout = 2f;
            while (!finished && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(finished);
            Assert.AreSame(p.idleState, finishedNext);
        }

        [UnityTest]
        public IEnumerator RestBench_Sit_Sleep_LeftInputTurn_WakeToSit_GetOff_IdlePause_MatchesExportAlt()
        {
            CreateGround(new Vector2(0f, -2f), new Vector2(30f, 1.5f));
            Player p = SpawnPlayer(new Vector3(0f, 0f, 0f));
            yield return WaitForGrounded(p);

            var benchGo = Track(new GameObject("TestBench"));
            benchGo.transform.position = new Vector3(0f, 0f, 0f);
            var col = benchGo.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2f, 2f);
            var bench = benchGo.AddComponent<RestBench>();

            Assert.IsTrue(bench.TrySit(p));
            Assert.IsTrue(p.anim.GetCurrentAnimatorStateInfo(0).IsName("playerSit"));

            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(Player_RestBenchState.BenchPhase.RestingIdle, p.restBenchState.Phase);
            Assert.IsTrue(p.anim.GetCurrentAnimatorStateInfo(0).IsName("playerSitIdle"));

            p.restBenchState.ForceFallAsleepForTest();
            yield return null;
            Assert.AreEqual(Player_RestBenchState.BenchPhase.Asleep, p.restBenchState.Phase);
            Assert.IsTrue(p.anim.GetCurrentAnimatorStateInfo(0).IsName("playerSitAsleep"));

            // Press Left to wake up facing Left (export_alt Get Left -> FaceLeft -> Wake? -> Startle)
            inputFixture.Press(keyboard.aKey);
            yield return null;
            inputFixture.Release(keyboard.aKey);

            Assert.AreEqual(-1, p.facingDir, "Waking with Left input must face Left.");
            Assert.AreEqual(Player_RestBenchState.BenchPhase.Startling, p.restBenchState.Phase);
            Assert.IsTrue(p.anim.GetCurrentAnimatorStateInfo(0).IsName("playerSitWakeToSit"));

            yield return new WaitForSeconds(Player_RestBenchState.StartleDuration + 0.03f);
            Assert.AreEqual(Player_RestBenchState.BenchPhase.GettingOff, p.restBenchState.Phase);
            Assert.IsTrue(p.anim.GetCurrentAnimatorStateInfo(0).IsName("playerSitGetOff"));

            yield return new WaitForSeconds(Player_RestBenchState.GetOffTotalDuration + 0.03f);
            Assert.AreEqual(Player_RestBenchState.BenchPhase.IdlePause, p.restBenchState.Phase);
            Assert.IsTrue(p.anim.GetCurrentAnimatorStateInfo(0).IsName("playerIdle"));

            yield return new WaitForSeconds(Player_RestBenchState.IdlePauseDuration + 0.03f);
            Assert.AreSame(p.idleState, p.CurrentState, "Bench must return to idleState after IdlePause.");
            Assert.IsFalse(bench.CanSitNow, "0.50s re-sit cooldown must block immediate re-sit.");
        }

        [UnityTest]
        public IEnumerator RestBench_RespawnResting_Sleeps120s_ThenStartlesToRestingIdle_WithImmediateExit()
        {
            CreateGround(new Vector2(0f, -2f), new Vector2(30f, 1.5f));
            Player p = SpawnPlayer(new Vector3(0f, 0f, 0f));
            yield return WaitForGrounded(p);

            var benchGo = Track(new GameObject("TestBenchRespawn"));
            benchGo.transform.position = new Vector3(0f, 0f, 0f);
            var col = benchGo.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2f, 2f);
            var bench = benchGo.AddComponent<RestBench>();

            p.EnterBench(bench, respawnResting: true);
            yield return null;
            Assert.AreEqual(Player_RestBenchState.BenchPhase.RespawnSleeping, p.restBenchState.Phase);
            Assert.IsTrue(p.anim.GetCurrentAnimatorStateInfo(0).IsName("playerSitFallAsleep"));

            yield return new WaitForSeconds(Player_RestBenchState.RespawnInitSleepDuration + 0.05f);
            Assert.AreEqual(Player_RestBenchState.BenchPhase.Startling, p.restBenchState.Phase);
            Assert.IsTrue(p.anim.GetCurrentAnimatorStateInfo(0).IsName("playerSitWakeToSit"));

            yield return new WaitForSeconds(Player_RestBenchState.StartleDuration + 0.05f);
            Assert.AreEqual(Player_RestBenchState.BenchPhase.RestingIdle, p.restBenchState.Phase);
            Assert.IsTrue(p.anim.GetCurrentAnimatorStateInfo(0).IsName("playerSitIdle"));

            // After respawn startle, player can exit immediately (no 0.50s Resting Init delay)
            inputFixture.Press(keyboard.spaceKey);
            yield return null;
            inputFixture.Release(keyboard.spaceKey);
            Assert.AreEqual(Player_RestBenchState.BenchPhase.GettingOff, p.restBenchState.Phase);
        }
    }
}
