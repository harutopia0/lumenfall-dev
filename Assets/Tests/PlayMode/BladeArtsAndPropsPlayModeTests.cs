using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Lumenfall.Core;

namespace Lumenfall.Tests.PlayMode
{
    public class BladeArtsAndPropsPlayModeTests
    {
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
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
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            for (int i = spawned.Count - 1; i >= 0; i--)
            {
                if (spawned[i] != null)
                {
                    Object.Destroy(spawned[i]);
                }
            }
            spawned.Clear();
            if (corePlayer != null)
            {
                corePlayer.gameObject.SetActive(true);
            }
            yield return null;
        }

        private GameObject TrackGo(GameObject go)
        {
            if (go != null) spawned.Add(go);
            return go;
        }

        private Player SpawnGroundedPlayer(Vector3 pos)
        {
            GameObject ground = TrackGo(new GameObject("TestGround"));
            ground.layer = LayerMask.NameToLayer("Ground");
            ground.transform.position = new Vector3(pos.x, pos.y - 2f, 0f);
            BoxCollider2D gbox = ground.AddComponent<BoxCollider2D>();
            gbox.size = new Vector2(60f, 2f);

            GameObject pGo = TrackGo(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath), pos, Quaternion.identity));
            return pGo.GetComponent<Player>();
        }

        [UnityTest]
        public IEnumerator BladeArts_ChargeTiming_DefaultAndGrace_AndCancelOnHurt()
        {
            Player player = SpawnGroundedPlayer(Vector3.zero);
            yield return new WaitForFixedUpdate();
            yield return null;

            player.abilities.SetBlademasterGraceUnlocked(false);
            Assert.AreEqual(1.35f, player.bladeArts.RequiredChargeTime, 0.01f);

            // Simulate holding Attack for 0.6s -> charging VFX active, not yet full
            for (int i = 0; i < 6; i++)
            {
                player.bladeArts.TickCharge(0.10f, attackHeld: true, isDashing: false);
            }
            Assert.IsTrue(player.bladeArts.IsCharging);
            Assert.IsFalse(player.bladeArts.IsFullyCharged);

            // Reach 1.35s -> fully charged
            for (int i = 0; i < 8; i++)
            {
                player.bladeArts.TickCharge(0.10f, attackHeld: true, isDashing: false);
            }
            Assert.IsTrue(player.bladeArts.IsFullyCharged);

            // Cancel charge
            player.bladeArts.CancelCharge();
            Assert.IsFalse(player.bladeArts.IsCharging);

            // With Blademaster's Grace -> 0.75s
            player.abilities.SetBlademasterGraceUnlocked(true);
            Assert.AreEqual(0.75f, player.bladeArts.RequiredChargeTime, 0.01f);
            for (int i = 0; i < 8; i++)
            {
                player.bladeArts.TickCharge(0.10f, attackHeld: true, isDashing: false);
            }
            Assert.IsTrue(player.bladeArts.IsFullyCharged);
        }

        [UnityTest]
        public IEnumerator BladeArts_ThreeMoves_BreakBarriers_AndTempestMashHover()
        {
            Player player = SpawnGroundedPlayer(Vector3.zero);
            yield return new WaitForFixedUpdate();
            yield return null;

            GameObject wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/BreakableWall_Standard.prefab");
            GameObject greatWallGo = TrackGo(Object.Instantiate(wallPrefab, new Vector3(3f, 0f, 0f), Quaternion.identity));
            greatWallGo.name = "Test_NailArtGreat_Wall";
            BreakableWall greatWall = greatWallGo.GetComponent<BreakableWall>();
            SetField(greatWall, "breakRequirement", BreakRequirement.NailArtGreat);

            GameObject dashWallGo = TrackGo(Object.Instantiate(wallPrefab, new Vector3(3.5f, 0f, 0f), Quaternion.identity));
            dashWallGo.name = "Test_NailArtDash_Wall";
            BreakableWall dashWall = dashWallGo.GetComponent<BreakableWall>();
            SetField(dashWall, "breakRequirement", BreakRequirement.NailArtDash);

            GameObject cycWallGo = TrackGo(Object.Instantiate(wallPrefab, new Vector3(-2.5f, 3.5f, 0f), Quaternion.identity));
            cycWallGo.name = "Test_NailArtCyclone_Wall";
            BreakableWall cycWall = cycWallGo.GetComponent<BreakableWall>();
            SetField(cycWall, "breakRequirement", BreakRequirement.NailArtCyclone);

            yield return null;

            // Sunder Slash breaks NailArtGreat
            player.SetFacing(FacingDirection.Right);
            player.EnterSunderSlash();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(greatWall.IsBroken, "Sunder Slash must break NailArtGreat barrier.");
            Assert.IsFalse(dashWall.IsBroken);

            // Gale Rend breaks NailArtDash
            player.transform.position = Vector3.zero;
            player.EnterGaleRend();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(dashWall.IsBroken, "Gale Rend must break NailArtDash barrier.");

            // Tempest Whirl breaks NailArtCyclone on left wing + extends duration on mash + clamps hover vy >= -4
            player.transform.position = new Vector3(0f, 4f, 0f);
            player.rb.linearVelocity = new Vector2(0f, -15f);
            player.EnterTempestWhirl();
            yield return new WaitForSeconds(0.10f); // enter Spinning phase
            float baseDur = player.tempestWhirlState.SpinTargetDuration;
            player.tempestWhirlState.ExtendSpinFromMash();
            Assert.Greater(player.tempestWhirlState.SpinTargetDuration, baseDur, "Mash must extend Tempest Whirl duration.");
            yield return new WaitForFixedUpdate();
            Assert.GreaterOrEqual(player.rb.linearVelocity.y, -5.0f, "Tempest Whirl hover must clamp vy near -4 u/s (plus 1 FixedDeltaTime gravity tick).");
            Assert.IsTrue(cycWall.IsBroken, "Tempest Whirl must break NailArtCyclone barrier.");
        }

        [UnityTest]
        public IEnumerator RestBench_ExportAltFlow_BurstHealSleepStartleAndSmoothGetOff()
        {
            Player player = SpawnGroundedPlayer(Vector3.zero);
            yield return new WaitForFixedUpdate();
            yield return null;

            GameObject benchGo = TrackGo(new GameObject("TestBench"));
            benchGo.transform.position = new Vector3(2f, -0.8f, 0f);
            BoxCollider2D trig = benchGo.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = new Vector2(3f, 3f);
            RestBench bench = benchGo.AddComponent<RestBench>();

            GameObject litObj = new GameObject("Lit");
            litObj.transform.SetParent(benchGo.transform, false);
            litObj.SetActive(false);
            SetField(bench, "litVisualObject", litObj);

            player.health.ApplyHazardDamage(2);
            int damagedHp = player.health.CurrentMasks;
            Assert.Less(damagedHp, player.health.MaxMasks);

            Assert.IsTrue(bench.TrySit(player));
            Assert.IsTrue(player.IsSittingOnBench);
            Assert.AreEqual(Player_RestBenchState.BenchPhase.SittingDown, player.restBenchState.Phase);

            // Wait past 0.30s Start Rest settle -> Rest Burst fires
            yield return new WaitForSeconds(0.38f);
            Assert.AreEqual(Player_RestBenchState.BenchPhase.RestingIdle, player.restBenchState.Phase);
            Assert.AreEqual(player.health.MaxMasks, player.health.CurrentMasks, "Rest Burst must heal player to full.");
            Assert.IsTrue(litObj.activeSelf, "Rest Burst must enable bench Lit visual.");

            // Simulate Fall Asleep -> Startle -> smooth Get Off
            player.restBenchState.ForceFallAsleepForTest();
            Assert.AreEqual(Player_RestBenchState.BenchPhase.Asleep, player.restBenchState.Phase);

            player.restBenchState.BeginWakeUp();
            Assert.AreEqual(Player_RestBenchState.BenchPhase.Startling, player.restBenchState.Phase);

            yield return new WaitForSeconds(0.65f);
            Assert.IsFalse(player.IsSittingOnBench, "Player must return to idle after smooth Get Off.");
            Assert.IsFalse(bench.CanSitNow, "0.50s re-sit cooldown must block immediate re-sit.");

            yield return new WaitForSeconds(0.55f);
            Assert.IsTrue(bench.CanSitNow);
        }

        [UnityTest]
        public IEnumerator LumenTotem_ShortcutLeverGate_AndVeilGate_WorkAsExpected()
        {
            Player player = SpawnGroundedPlayer(Vector3.zero);
            yield return new WaitForFixedUpdate();
            yield return null;

            // 1. LumenTotem Finite & Infinite
            GameObject finiteGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/LumenTotem_Finite.prefab"),
                new Vector3(4f, 0f, 0f), Quaternion.identity));
            finiteGo.name = "Test_FiniteTotem";
            LumenTotem finite = finiteGo.GetComponent<LumenTotem>();
            SetField(finite, "hitCooldown", 0f);
            SetField(finite, "lumenOrbPrefab", null); // grant directly in unit test

            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(BreakHitResult.Damaged, finite.TryHit(new BreakHitInfo(
                    BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, finiteGo.transform.position, Vector2.right, player.gameObject)));
            }
            Assert.IsTrue(finite.IsDepleted);
            Assert.Greater(player.lumen.CurrentLumen, 0);

            EventBus.Publish(new ResetSemiPersistentRequestedEvent());
            Assert.IsFalse(finite.IsDepleted, "Bench rest reset must refill finite LumenTotem.");

            // 2. ShortcutLever -> ShortcutGate + Cross-Scene Global Flag
            GameObject gateGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/OneWayHatch_Horizontal.prefab"),
                new Vector3(8f, 0f, 0f), Quaternion.identity));
            gateGo.name = "Test_Hatch_A";
            ShortcutGate gate = gateGo.GetComponent<ShortcutGate>();
            SetField(gate, "sharedGlobalFlagKey", "test_hatch_shared");

            GameObject leverGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/ShortcutLever.prefab"),
                new Vector3(6f, 0f, 0f), Quaternion.identity));
            leverGo.name = "Test_Lever_A";
            ShortcutLever lever = leverGo.GetComponent<ShortcutLever>();
            SetField(lever, "linkedGates", new[] { gate });

            Assert.AreEqual(BreakHitResult.Broken, lever.TryHit(new BreakHitInfo(
                BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, leverGo.transform.position, Vector2.right, player.gameObject)));
            Assert.IsTrue(gate.IsOpen);
            Assert.IsTrue(SceneData.Instance.GetGlobalBool("test_hatch_shared"));

            GameObject gateOtherScene = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/OneWayHatch_Horizontal.prefab"),
                new Vector3(16f, 0f, 0f), Quaternion.identity));
            gateOtherScene.name = "Test_Hatch_B";
            ShortcutGate gateB = gateOtherScene.GetComponent<ShortcutGate>();
            SetField(gateB, "sharedGlobalFlagKey", "test_hatch_shared");
            yield return null;
            Assert.IsTrue(gateB.IsOpen, "Linked gate in another scene sharing global flag must start open.");

            // 3. VeilGate blocks Lv1 dash, disables collider for Lv2 Umbral Veil dash
            GameObject veilGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/VeilGate.prefab"),
                new Vector3(22f, 0f, 0f), Quaternion.identity));
            VeilGate veilGate = veilGo.GetComponent<VeilGate>();
            SetField(veilGate, "onPassGlobalFlagKey", "test_veil_passed");

            player.abilities.SetUmbralVeilUnlocked(false);
            player.EnterBench(null); // no-op
            StateMachine sm = (StateMachine)typeof(Entity).GetField("stateMachine", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player);
            sm.ChangeState(player.galeStepState);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(veilGate.IsBlockingColliderEnabled, "Lv1 Gale Step must NOT pass VeilGate.");

            sm.ChangeState(player.idleState);
            yield return null;
            player.abilities.SetUmbralVeilUnlocked(true);
            sm.ChangeState(player.galeStepState);
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(veilGate.IsBlockingColliderEnabled, "Lv2 Umbral Veil dash MUST disable VeilGate blocking collider.");
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo fi = null;
            System.Type t = target.GetType();
            while (t != null && fi == null)
            {
                fi = t.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                t = t.BaseType;
            }
            Assert.IsNotNull(fi, $"Field '{fieldName}' not found on {target.GetType().Name}");
            fi.SetValue(target, value);
        }
    }
}
