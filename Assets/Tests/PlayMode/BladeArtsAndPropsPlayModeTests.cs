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

            GameObject cycWallGo = TrackGo(Object.Instantiate(wallPrefab, new Vector3(-2.5f, 3.5f, 0f), Quaternion.identity));
            cycWallGo.name = "Test_NailArtCyclone_Wall";
            BreakableWall cycWall = cycWallGo.GetComponent<BreakableWall>();
            SetField(cycWall, "breakRequirement", BreakRequirement.NailArtCyclone);

            yield return null;

            // Sunder Slash has 0.117s wind-up before hitbox activates (export_alt Great Slash frame 7..18) and zero lunge
            MethodInfo canBufferMethod = typeof(Player).GetMethod("CanBufferAttackInCurrentState", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(canBufferMethod);

            player.SetFacing(FacingDirection.Right);
            player.EnterSunderSlash();
            Assert.IsFalse((bool)canBufferMethod.Invoke(player, null), "CanBufferAttackInCurrentState must be false during SunderSlash.");
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0f, player.transform.position.x, 0.05f, "Sunder Slash must NOT lunge horizontally (export_alt G Slash SetVelocity2d(0,0)).");
            Assert.IsFalse(greatWall.IsBroken, "Sunder Slash must not break barrier before 0.117s wind-up.");
            yield return new WaitForSeconds(0.14f);
            Assert.IsTrue(greatWall.IsBroken, "Sunder Slash must break NailArtGreat barrier after wind-up.");
            yield return new WaitForSeconds(0.30f);

            // Spawn Gale Rend barrier after Sunder Slash finishes (export_alt parity allows any Blade Art to one-shot breakable walls)
            GameObject dashWallGo = TrackGo(Object.Instantiate(wallPrefab, new Vector3(3.5f, 0f, 0f), Quaternion.identity));
            dashWallGo.name = "Test_NailArtDash_Wall";
            BreakableWall dashWall = dashWallGo.GetComponent<BreakableWall>();
            SetField(dashWall, "breakRequirement", BreakRequirement.NailArtDash);
            yield return null;

            // Gale Rend breaks NailArtDash and decelerates immediately (export_alt Dash Slash)
            player.transform.position = Vector3.zero;
            player.EnterGaleRend();
            Assert.IsFalse((bool)canBufferMethod.Invoke(player, null), "CanBufferAttackInCurrentState must be false during GaleRend.");
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(dashWall.IsBroken, "Gale Rend must break NailArtDash barrier.");
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Less(Mathf.Abs(player.rb.linearVelocity.x), 15f, "Gale Rend must decelerate immediately from 20 u/s (DecelerateXY 0.75).");
            yield return new WaitForSeconds(0.28f);

            // Tempest Whirl: 0.10s Starting -> Spinning -> ExtendSpinFromMash clamps vy >= -4 for 0.25s hover window
            player.transform.position = new Vector3(0f, 4f, 0f);
            player.rb.linearVelocity = new Vector2(0f, -15f);
            player.EnterTempestWhirl();
            Assert.IsFalse((bool)canBufferMethod.Invoke(player, null), "CanBufferAttackInCurrentState must be false during TempestWhirl.");
            yield return new WaitForSeconds(0.12f); // enter Spinning phase past 0.10s Starting
            float baseDur = player.tempestWhirlState.SpinTargetDuration;
            player.tempestWhirlState.ExtendSpinFromMash();
            Assert.Greater(player.tempestWhirlState.SpinTargetDuration, baseDur, "Mash must extend Tempest Whirl duration.");
            Assert.IsTrue(player.tempestWhirlState.IsHovering, "Mash must activate 0.25s Cyclone Hover window.");
            yield return new WaitForFixedUpdate();
            Assert.GreaterOrEqual(player.rb.linearVelocity.y, -5.0f, "Tempest Whirl hover must clamp vy near -4 u/s (plus 1 FixedDeltaTime gravity tick).");
            Assert.IsTrue(cycWall.IsBroken, "Tempest Whirl must break NailArtCyclone barrier.");

            yield return new WaitForSeconds(0.28f);
            Assert.IsFalse(player.tempestWhirlState.IsHovering, "Cyclone Hover must expire after 0.25s if player stops mashing.");
        }

        [UnityTest]
        public IEnumerator GaleRend_ReleasedMidDash_QueuesDashSlashReady_AndTriggersOnDashEnd()
        {
            Player player = SpawnGroundedPlayer(Vector3.zero);
            yield return new WaitForFixedUpdate();
            yield return null;

            player.abilities.SetGaleRendUnlocked(true);
            StateMachine sm = (StateMachine)typeof(Entity).GetField("stateMachine", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player);
            sm.ChangeState(player.galeStepState);
            yield return null;

            SetField(player.bladeArts, "isCharging", true);
            SetField(player.bladeArts, "chargeTimer", 1.5f);
            player.bladeArts.TickCharge(0.016f, attackHeld: false, isDashing: true);

            Assert.IsTrue(player.IsGaleStepping, "Releasing Attack mid-dash must NOT cancel active Gale Step (export_alt Dash Slash Ready).");
            Assert.IsTrue(player.bladeArts.IsGaleRendPending, "Gale Rend must be queued until dash finishes.");

            yield return new WaitForSeconds(0.30f);
            Assert.IsTrue(player.IsUsingBladeArt, "Gale Rend must fire automatically when Gale Step ends.");
            GameObject galeVfx = player.transform.Find("GaleRend_VFX").gameObject;
            Assert.IsTrue(galeVfx.activeSelf, "GaleRend_VFX must be active.");

            // After 0.25s player anim ends, detached 0.35s VFX must still be playing
            yield return new WaitForSeconds(0.28f);
            Assert.IsFalse(player.IsUsingBladeArt, "Player must exit GaleRendState after 0.25s.");
            Assert.IsTrue(galeVfx.activeSelf, "Detached GaleRend_VFX must continue until 0.35s.");

            yield return new WaitForSeconds(0.12f);
            Assert.IsFalse(galeVfx.activeSelf, "Detached GaleRend_VFX must deactivate after 0.35s.");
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

            yield return new WaitForSeconds(1.25f);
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

        [UnityTest]
        public IEnumerator BreakableSurfaceBase_SharedGlobalFlag_UnlocksLinkedGateAndOtherBreakableCrossScene()
        {
            const string flagKey = "test_ts07_ts04_exit_broken";
            GameObject wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/BreakableWall_Standard.prefab");

            GameObject wall1Go = TrackGo(Object.Instantiate(wallPrefab, new Vector3(0f, 0f, 0f), Quaternion.identity));
            wall1Go.name = "Test_Breakable_Source";
            BreakableWall wall1 = wall1Go.GetComponent<BreakableWall>();
            SetField(wall1, "sharedGlobalFlagKey", flagKey);
            SetField(wall1, "hitsToBreak", 1);
            SetField(wall1, "remainingHits", 1);
            yield return null;

            Assert.AreEqual(BreakHitResult.Broken, wall1.TryHit(new BreakHitInfo(
                BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, wall1Go.transform.position, Vector2.right)));
            Assert.IsTrue(wall1.IsBroken);
            Assert.IsTrue(SceneData.Instance.GetGlobalBool(flagKey));

            GameObject gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/ShortcutGate_Vertical.prefab");
            GameObject gateGo = TrackGo(Object.Instantiate(gatePrefab, new Vector3(12f, 0f, 0f), Quaternion.identity));
            gateGo.name = "Test_LinkedGate_OtherScene";
            ShortcutGate gate = gateGo.GetComponent<ShortcutGate>();
            SetField(gate, "sharedGlobalFlagKey", flagKey);

            GameObject wall2Go = TrackGo(Object.Instantiate(wallPrefab, new Vector3(16f, 0f, 0f), Quaternion.identity));
            wall2Go.name = "Test_LinkedBreakable_OtherScene";
            BreakableWall wall2 = wall2Go.GetComponent<BreakableWall>();
            SetField(wall2, "sharedGlobalFlagKey", flagKey);

            yield return null;
            Assert.IsTrue(gate.IsOpen, "Linked ShortcutGate in another scene must start open when breakable global flag is set.");
            Assert.IsTrue(wall2.IsBroken, "Linked BreakableWall sharing global flag must also start broken.");
        }

        [UnityTest]
        public IEnumerator BoneLift_CabinAndCallChains_CarryPlayerUpDownWithoutReparenting_AndUnlockTopGate()
        {
            const string topFlag = "test_rh03_gc03_lift_grate";

            GameObject liftGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/BoneLift.prefab"),
                new Vector3(0f, 0f, 0f), Quaternion.identity));
            liftGo.name = "Test_BoneLift_Main";
            BoneLift lift = liftGo.GetComponent<BoneLift>();
            SetField(lift, "travelDistance", 12f);
            SetField(lift, "rideSpeed", 24f);
            SetField(lift, "callSpeed", 36f);
            SetField(lift, "easeDuration", 0.06f);
            SetField(lift, "startDelay", 0.02f);
            SetField(lift, "arrivalPauseDuration", 0.03f);
            SetField(lift, "onReachTopGlobalFlagKey", topFlag);

            GameObject gateGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/OneWayHatch_Horizontal.prefab"),
                new Vector3(-12f, 15f, 0f), Quaternion.identity));
            gateGo.name = "Test_RH03_Grate_T";
            ShortcutGate topGate = gateGo.GetComponent<ShortcutGate>();
            SetField(topGate, "sharedGlobalFlagKey", topFlag);
            SetField(lift, "linkedGatesOnReachTop", new[] { topGate });

            GameObject topCallGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/BoneLift_CallChain.prefab"),
                new Vector3(-10f, 12f, 0f), Quaternion.identity));
            topCallGo.name = "Test_CallChain_Top";
            BoneLiftChain topCall = topCallGo.GetComponent<BoneLiftChain>();
            SetField(topCall, "targetLift", lift);
            SetField(topCall, "action", BoneLiftChain.ChainAction.CallToTop);
            SetField(topCall, "hitCooldown", 0f);

            GameObject botCallGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/BoneLift_CallChain.prefab"),
                new Vector3(10f, 0f, 0f), Quaternion.identity));
            botCallGo.name = "Test_CallChain_Bottom";
            BoneLiftChain botCall = botCallGo.GetComponent<BoneLiftChain>();
            SetField(botCall, "targetLift", lift);
            SetField(botCall, "action", BoneLiftChain.ChainAction.CallToBottom);
            SetField(botCall, "hitCooldown", 0f);

            GameObject pGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath),
                new Vector3(0f, 1.3f, 0f), Quaternion.identity));
            Player player = pGo.GetComponent<Player>();
            Transform originalParent = player.transform.parent;

            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsTrue(lift.IsAtBottom);
            Assert.IsFalse(topGate.IsOpen);

            // 1. Player nail combat overlap must hit trigger-based CabinChain on Layer 12 and ride UP
            BoneLiftChain cabinChain = liftGo.transform.Find("CabinChain").GetComponent<BoneLiftChain>();
            Transform cabinBaseVisual = liftGo.transform.Find("CabinChain/ChainVisual");
            SpriteRenderer tiledShaft = lift.TiledShaftChainRenderer;
            Assert.IsNotNull(tiledShaft);
            float initialShaftHeight = tiledShaft.size.y;
            float initialShaftTopWorldY = tiledShaft.transform.position.y + initialShaftHeight * 0.5f;

            SetField(cabinChain, "hitCooldown", 0f);
            player.SetFacing(FacingDirection.Right);
            Entity_Combat combat = player.GetComponent<Entity_Combat>();
            SetField(combat, "currentAttackDir", Entity_Combat.AttackDirection.Up);
            combat.PerformAttack();

            float hitWait = 1.0f;
            while (!lift.IsMoving && hitWait > 0f)
            {
                hitWait -= Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsTrue(lift.IsMoving, "PerformAttack(Up) must hit CabinChain and start moving lift UP.");

            // Busy hit while moving must be ignored and must never flip base scale
            yield return new WaitForSeconds(0.12f);
            Assert.Greater(cabinChain.CurrentArmAngle, 20f, "Cabin lever arm must stay engaged (+angle) while riding UP.");
            Assert.Greater(cabinBaseVisual.localScale.x, 0f, "Lever base must NEVER flip horizontally.");
            Assert.AreEqual(BreakHitResult.Ignored, cabinChain.TryHit(new BreakHitInfo(
                BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, cabinChain.transform.position, Vector2.right, player.gameObject)),
                "Slashing cabin lever while lift is moving must be Ignored.");

            float timeout = 3f;
            while (!lift.IsAtTop && timeout > 0f)
            {
                if (lift.IsMoving)
                {
                    Assert.AreSame(lift.transform, player.transform.parent, "HeroPlatformStick must parent Player to BoneLift while riding UP.");
                    Assert.AreEqual(RigidbodyInterpolation2D.None, player.rb.interpolation, "HeroPlatformStick must set Interpolation=None while riding.");
                }
                Assert.LessOrEqual(Mathf.Abs(player.GetFeetPosition().y - lift.transform.position.y), 0.12f,
                    "Player feet must stay glued to lift deck while riding UP with zero floating.");
                timeout -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(lift.IsAtTop, "Lift must reach top stop after slashing CabinChain.");
            Assert.Less(tiledShaft.size.y, initialShaftHeight - 10f, "TiledShaftChain must shrink smoothly as cabin climbs.");
            Assert.AreEqual(initialShaftTopWorldY, tiledShaft.transform.position.y + tiledShaft.size.y * 0.5f, 0.05f,
                "TiledShaftChain top anchor in ceiling must stay fixed while climbing.");
            Assert.Greater(player.transform.position.y, 11.5f, "Player must be carried smoothly to the top stop.");
            Assert.IsTrue(topGate.IsOpen, "Reaching top must open linked RH03 Grate T.");
            Assert.IsTrue(SceneData.Instance.GetGlobalBool(topFlag), "Reaching top must set global flag for GC03 B.");

            // Wait past arrival pause + lever returnDuration, verify cabin lever springs back to ~0 deg, then slash DOWN
            yield return new WaitForSeconds(0.28f);
            Assert.AreEqual(0f, cabinChain.CurrentArmAngle, 1.5f, "Cabin lever arm must return to neutral 0 deg on arrival.");
            Assert.AreEqual(BreakHitResult.Damaged, cabinChain.TryHit(new BreakHitInfo(
                BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, cabinChain.transform.position, Vector2.right, player.gameObject)));
            yield return new WaitForSeconds(0.12f);
            Assert.Less(cabinChain.CurrentArmAngle, -20f, "Cabin lever arm must hold negative engaged angle while riding DOWN.");

            timeout = 3f;
            while (!lift.IsAtBottom && timeout > 0f)
            {
                Assert.AreSame(lift.transform, player.transform.parent, "HeroPlatformStick must keep Player parented while riding DOWN.");
                Assert.LessOrEqual(Mathf.Abs(player.GetFeetPosition().y - lift.transform.position.y), 0.12f,
                    "Player feet must stay glued to lift deck while riding DOWN (no mid-air levitation).");
                timeout -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(lift.IsAtBottom, "Lift must return to bottom stop.");
            Assert.AreEqual(initialShaftHeight, tiledShaft.size.y, 0.05f, "TiledShaftChain must re-extend to full height at bottom.");
            Assert.Less(player.transform.position.y, 2.5f, "Player must be carried smoothly down to bottom stop.");

            // 2. Move player off cabin and test Top & Bottom CallChains
            player.rb.position = new Vector2(-12f, 1.3f);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.AreSame(originalParent, player.transform.parent, "Leaving BoneLift must detach Player back to original root.");
            Assert.AreEqual(RigidbodyInterpolation2D.Interpolate, player.rb.interpolation, "Leaving BoneLift must restore Interpolate.");
            yield return new WaitForSeconds(0.06f);
            Assert.AreEqual(BreakHitResult.Ignored, botCall.TryHit(new BreakHitInfo(
                BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, botCall.transform.position, Vector2.right, player.gameObject)),
                "Bottom CallChain must return Ignored when lift is already at bottom.");

            Assert.AreEqual(BreakHitResult.Damaged, topCall.TryHit(new BreakHitInfo(
                BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, topCall.transform.position, Vector2.right, player.gameObject)));
            yield return new WaitForSeconds(0.06f);
            Assert.Less(topCall.CurrentArmAngle, -10f, "Top CallChain must swing arm toward hit direction.");
            timeout = 3f;
            while (!lift.IsAtTop && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(lift.IsAtTop, "Top CallChain must summon lift to top.");
            yield return new WaitForSeconds(0.40f);
            Assert.AreEqual(0f, topCall.CurrentArmAngle, 1.5f, "CallChain arm must spring back to neutral 0 deg.");

            // 3. Persist Top state via PersistentBoolItem and verify fresh instance restores at Top
            EventBus.Publish(new SaveLevelStateRequestedEvent());
            GameObject liftRestoredGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/BoneLift.prefab"),
                new Vector3(30f, 0f, 0f), Quaternion.identity));
            liftRestoredGo.name = "Test_BoneLift_Main";
            BoneLift liftRestored = liftRestoredGo.GetComponent<BoneLift>();
            SetField(liftRestored, "travelDistance", 12f);
            yield return null;
            Assert.IsTrue(liftRestored.IsAtTop, "Reloaded BoneLift must restore saved Top stop position.");

            yield return new WaitForSeconds(0.06f);
            Assert.AreEqual(BreakHitResult.Damaged, botCall.TryHit(new BreakHitInfo(
                BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, botCall.transform.position, Vector2.right, player.gameObject)));
            timeout = 3f;
            while (!lift.IsAtBottom && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(lift.IsAtBottom, "Bottom CallChain must summon lift back to bottom.");
        }

        [UnityTest]
        public IEnumerator BoneLift_JumpWhileRising_AndStationaryShaftChains_CleanLandingNoDangle()
        {
            GameObject shaftParentGo = TrackGo(new GameObject("Test_ShaftChainsParent"));
            Transform[] links = new Transform[6];
            for (int i = 0; i < links.Length; i++)
            {
                GameObject linkGo = new GameObject($"Chain_{i}");
                linkGo.transform.SetParent(shaftParentGo.transform, false);
                linkGo.transform.position = new Vector3(0f, 10f + i * 5f, 0f);
                links[i] = linkGo.transform;
            }

            GameObject liftGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/BoneLift.prefab"),
                new Vector3(0f, 0f, 0f), Quaternion.identity));
            liftGo.name = "Test_BoneLift_JumpAndChains";
            BoneLift lift = liftGo.GetComponent<BoneLift>();
            SetField(lift, "travelDistance", 30f);
            SetField(lift, "rideSpeed", 10f);
            SetField(lift, "easeDuration", 0.05f);
            SetField(lift, "startDelay", 0.01f);
            SetField(lift, "arrivalPauseDuration", 0.02f);
            SetField(lift, "tiledShaftChainRenderer", null);
            SetField(lift, "shaftChainsParent", shaftParentGo.transform);

            GameObject pGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath),
                new Vector3(0f, 1.3f, 0f), Quaternion.identity));
            Player player = pGo.GetComponent<Player>();

            yield return new WaitForFixedUpdate();
            yield return null;

            BoneLiftChain cabinChain = liftGo.transform.Find("CabinChain").GetComponent<BoneLiftChain>();
            SetField(cabinChain, "hitCooldown", 0f);
            Assert.AreEqual(BreakHitResult.Damaged, cabinChain.TryHit(new BreakHitInfo(
                BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, cabinChain.transform.position, Vector2.right, player.gameObject)));

            // Wait until cabin is actively rising around y = 6..10
            float waitStart = 1.5f;
            while (lift.transform.position.y < 6f && waitStart > 0f)
            {
                waitStart -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(lift.IsMoving && !lift.IsAtTop, "Lift must still be rising when testing jump recovery.");

            // Trigger JumpState while lift is rising at +10 u/s (export_alt RuinsLift parity)
            FieldInfo smField = typeof(Entity).GetField("stateMachine", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(smField);
            StateMachine sm = (StateMachine)smField.GetValue(player);
            sm.ChangeState(player.jumpState);
            yield return new WaitForSeconds(0.6f);

            Assert.IsFalse(lift.IsAtTop, "Lift should still be rising to verify mid-ride landing.");
            Assert.AreNotEqual(player.jumpState, player.CurrentState, "Player must NOT stay stuck in JumpState while lift is rising.");
            Assert.AreNotEqual(player.fallState, player.CurrentState, "Player must land cleanly on the rising lift instead of falling.");

            // Wait for arrival at top (y = 30 -> hideBelowY = 37.5 -> all 6 links at y=10..35 hidden)
            float waitTop = 4f;
            while (!lift.IsAtTop && waitTop > 0f)
            {
                waitTop -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(lift.IsAtTop, "Lift must reach top stop.");
            for (int i = 0; i < links.Length; i++)
            {
                Assert.IsFalse(links[i].gameObject.activeSelf, $"Stationary shaft chain link {i} below cabin hook must be hidden at top.");
            }

            // Ride back down: fallTimer must stay < 0.1f and never trigger hardLandState
            yield return new WaitForSeconds(0.05f);
            Assert.AreEqual(BreakHitResult.Damaged, cabinChain.TryHit(new BreakHitInfo(
                BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, cabinChain.transform.position, Vector2.right, player.gameObject)));

            float waitBottom = 4f;
            while (!lift.IsAtBottom && waitBottom > 0f)
            {
                Assert.LessOrEqual(Mathf.Abs(player.GetFeetPosition().y - lift.transform.position.y), 0.12f,
                    "Player feet must stay glued to lift deck while riding down.");
                Assert.Less(player.fallTimer, 0.1f, "Riding down on BoneLift must not accumulate fallTimer.");
                Assert.AreNotEqual(player.hardLandState, player.CurrentState, "Riding down on BoneLift must never trigger HardLandState.");
                waitBottom -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(lift.IsAtBottom, "Lift must return to bottom stop.");
            Assert.IsTrue(links[links.Length - 1].gameObject.activeSelf, "Upper shaft chain links must reappear when lift returns to bottom.");
        }

        [UnityTest]
        public IEnumerator BladeArts_DamageAndMultiHitCadence_MatchExportAlt()
        {
            Player player = SpawnGroundedPlayer(Vector3.zero);
            yield return new WaitForFixedUpdate();
            yield return null;

            GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Ashmite.prefab");
            Assert.IsNotNull(enemyPrefab, "Missing Enemy_Ashmite.prefab for damage test.");
            GameObject enemyGo = TrackGo(Object.Instantiate(enemyPrefab, new Vector3(2f, 0f, 0f), Quaternion.identity));
            Enemy enemy = enemyGo.GetComponent<Enemy>();
            Enemy_Health enemyHealth = enemyGo.GetComponent<Enemy_Health>();
            Assert.IsNotNull(enemyHealth);
            enemyHealth.InitializeDefaultHp(200f);
            if (enemy != null && enemy.rb != null)
            {
                enemy.rb.bodyType = RigidbodyType2D.Kinematic;
                enemy.rb.linearVelocity = Vector2.zero;
            }
            yield return null;

            // 1. Sunder Slash: RoundToInt(5 * 2.5f) = 12 damage
            player.SetFacing(FacingDirection.Right);
            player.EnterSunderSlash();
            yield return new WaitForSeconds(0.18f);
            Assert.AreEqual(188f, enemyHealth.CurrentHp, 0.01f, "Sunder Slash must deal exactly 12 damage (RoundToInt(5 * 2.5)).");
            yield return new WaitForSeconds(0.28f);

            // 2. Gale Rend: RoundToInt(5 * 2.5f) = 12 damage
            player.transform.position = Vector3.zero;
            enemyGo.transform.position = new Vector3(2.5f, 0f, 0f);
            player.EnterGaleRend();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(176f, enemyHealth.CurrentHp, 0.01f, "Gale Rend must deal exactly 12 damage (RoundToInt(5 * 2.5)).");
            yield return new WaitForSeconds(0.30f);

            // 3. Base Tempest Whirl (0.45s spin, 0.20s Enemy_Health evasion): 3 hits * 6 = 18 damage & 33 Lumen
            int lumenBefore = player.lumen.CurrentLumen;
            player.transform.position = Vector3.zero;
            enemyGo.transform.position = new Vector3(2f, 0f, 0f);
            player.EnterTempestWhirl();
            yield return new WaitForSeconds(0.72f); // 0.10s start + 0.45s spin + 0.10s end + margin
            Assert.AreEqual(158f, enemyHealth.CurrentHp, 0.01f, "Base Tempest Whirl must land 3 hits * 6 = 18 damage.");
            Assert.AreEqual(lumenBefore + 33, player.lumen.CurrentLumen, "Tempest Whirl must grant 3 * 11 = 33 Lumen (no phantom hits during evasion).");

            // 4. Mid-dash release when HasGaleRend == false must cancel cleanly without firing TempestWhirl
            player.abilities.SetGaleRendUnlocked(false);
            StateMachine sm = (StateMachine)typeof(Entity).GetField("stateMachine", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player);
            sm.ChangeState(player.galeStepState);
            yield return null;
            SetField(player.bladeArts, "isCharging", true);
            SetField(player.bladeArts, "chargeTimer", 1.5f);
            player.bladeArts.TickCharge(0.016f, attackHeld: false, isDashing: true);
            Assert.IsFalse(player.bladeArts.IsGaleRendPending, "Must not queue GaleRend when HasGaleRend is false.");
            Assert.IsFalse(player.IsUsingBladeArt, "Must not fire TempestWhirl mid-dash when HasGaleRend is false.");
        }

        [UnityTest]
        public IEnumerator ShortcutGate_StartOpen_CloseOnPlayerTrigger_SealsAndPersists()
        {
            const string flagKey = "test_ts19_finale_hatch";
            GameObject hatchGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/OneWayHatch_Horizontal.prefab"),
                new Vector3(0f, 5f, 0f), Quaternion.identity));
            hatchGo.name = "Test_TS19_FinaleHatch";
            ShortcutGate hatch = hatchGo.GetComponent<ShortcutGate>();
            hatch.ConfigureStartOpen(true);
            SetField(hatch, "sharedGlobalFlagKey", flagKey);
            SetField(hatch, "closeDuration", 0.05f);

            GameObject trigGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/ShortcutGate_CloseTrigger.prefab"),
                new Vector3(0f, 0f, 0f), Quaternion.identity));
            ShortcutGateTrigger trig = trigGo.GetComponent<ShortcutGateTrigger>();
            trig.Configure(ShortcutGateTrigger.GateTriggerAction.Close, new[] { hatch }, once: true);

            yield return null;
            Assert.IsTrue(hatch.IsOpen, "StartOpen hatch must begin open.");
            Assert.IsFalse(hatchGo.GetComponent<Collider2D>().enabled, "StartOpen hatch collider must begin disabled.");

            Player player = SpawnGroundedPlayer(new Vector3(-10f, 0f, 0f));
            yield return new WaitForFixedUpdate();
            player.rb.position = Vector2.zero;
            yield return new WaitForFixedUpdate();
            yield return new WaitForSeconds(0.10f);

            Assert.IsTrue(trig.HasTriggered, "Player entering trigger must activate ShortcutGateTrigger.");
            Assert.IsFalse(hatch.IsOpen, "Hatch must slam shut when player enters close trigger.");
            Assert.IsTrue(hatchGo.GetComponent<Collider2D>().enabled, "Closed hatch collider must be enabled.");
            Assert.IsTrue(SceneData.Instance.GetGlobalBool(flagKey), "Closing startOpen hatch must write sharedGlobalFlagKey.");
            Assert.AreEqual(Vector3.zero, hatchGo.transform.Find("Visual").localPosition, "Closed hatch visual must return to closedLocalPos.");

            // Save and reload fresh instance -> must persist closed
            EventBus.Publish(new SaveLevelStateRequestedEvent());
            GameObject hatchReloadedGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/OneWayHatch_Horizontal.prefab"),
                new Vector3(20f, 5f, 0f), Quaternion.identity));
            hatchReloadedGo.name = "Test_TS19_FinaleHatch";
            ShortcutGate hatchReloaded = hatchReloadedGo.GetComponent<ShortcutGate>();
            hatchReloaded.ConfigureStartOpen(true);
            SetField(hatchReloaded, "sharedGlobalFlagKey", flagKey);
            yield return null;
            Assert.IsFalse(hatchReloaded.IsOpen, "Reloaded startOpen hatch must stay sealed after trigger closed it.");
            Assert.IsTrue(hatchReloadedGo.GetComponent<Collider2D>().enabled);
        }

        [UnityTest]
        public IEnumerator PrismBeamTimedHazard_Prefab_TransitionsToFireAndPlaysImpactParticlesWithoutCrash()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/PrismBeam_TimedHazard.prefab");
            Assert.IsNotNull(prefab, "Missing PrismBeam_TimedHazard.prefab");

            GameObject wall = TrackGo(new GameObject("TestLaserWall"));
            wall.layer = LayerMask.NameToLayer("Ground");
            wall.transform.position = new Vector3(-6f, 0f, 0f);
            BoxCollider2D wallCol = wall.AddComponent<BoxCollider2D>();
            wallCol.size = new Vector2(1f, 6f);

            GameObject hazardGo = TrackGo(Object.Instantiate(prefab, Vector3.zero, Quaternion.identity));
            PrismBeamEmitter emitter = hazardGo.GetComponent<PrismBeamEmitter>();
            Assert.IsNotNull(emitter);

            int groundLayer = LayerMask.NameToLayer("Ground");
            emitter.Configure(
                PrismBeamEmitter.PrismBeamMode.TimedHazard,
                Vector2.left,
                1 << groundLayer,
                0,
                chargeSec: 0.10f,
                fireSec: 0.30f,
                cooldownSec: 0.20f,
                phaseOffset: 0f);

            float elapsed = 0f;
            while (emitter.CurrentHazardPhase != PrismBeamEmitter.HazardPhase.Fire && elapsed < 1.0f)
            {
                elapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }

            Assert.AreEqual(PrismBeamEmitter.HazardPhase.Fire, emitter.CurrentHazardPhase, "PrismBeamEmitter must enter Fire phase.");
            yield return new WaitForFixedUpdate();
            yield return null;

            ParticleSystem impactPs = hazardGo.transform.Find("ImpactParticles")?.GetComponent<ParticleSystem>();
            Assert.IsNotNull(impactPs);
            Assert.IsTrue(impactPs.isPlaying, "ImpactParticles must play cleanly in Fire phase without crashing.");
        }

        [UnityTest]
        public IEnumerator BoneLift_CrossSceneRemoteCallChain_OverridesSavedStopAndSummonsLift()
        {
            const string topFlag = "test_rh03_gc03_lift_grate";
            const string liftStateFlag = "test_rh03_bone_lift_at_top";

            GameObject liftGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/BoneLift.prefab"),
                new Vector3(0f, 0f, 0f), Quaternion.identity));
            liftGo.name = "Test_RH03_BoneLift";
            BoneLift lift = liftGo.GetComponent<BoneLift>();
            SetField(lift, "travelDistance", 10f);
            SetField(lift, "rideSpeed", 30f);
            SetField(lift, "callSpeed", 36f);
            SetField(lift, "easeDuration", 0.04f);
            SetField(lift, "startDelay", 0.01f);
            SetField(lift, "arrivalPauseDuration", 0.02f);
            SetField(lift, "onReachTopGlobalFlagKey", topFlag);
            SetField(lift, "liftStateGlobalFlagKey", liftStateFlag);

            yield return null;
            Assert.IsTrue(lift.IsAtBottom);
            Assert.IsTrue(SceneData.Instance.TryGetGlobalBool(liftStateFlag, out bool initAtTop) && !initAtTop);

            // Ride to top -> sets both global state true and local PersistentBoolItem true
            Assert.IsTrue(lift.RequestToggle());
            float timeout = 3f;
            while (!lift.IsAtTop && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(lift.IsAtTop);
            Assert.IsTrue(SceneData.Instance.GetGlobalBool(liftStateFlag));
            Assert.IsTrue(SceneData.Instance.GetGlobalBool(topFlag));
            EventBus.Publish(new SaveLevelStateRequestedEvent());

            // Simulate RH02 remote BoneLiftChain (targetLift == null) calling lift to Bottom
            GameObject remoteChainGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/BoneLift_CallChain.prefab"),
                new Vector3(-12f, 0f, 0f), Quaternion.identity));
            BoneLiftChain remoteChain = remoteChainGo.GetComponent<BoneLiftChain>();
            SetField(remoteChain, "targetLift", null);
            SetField(remoteChain, "action", BoneLiftChain.ChainAction.CallToBottom);
            SetField(remoteChain, "targetLiftStateGlobalFlagKey", liftStateFlag);
            SetField(remoteChain, "hitCooldown", 0f);

            Assert.AreEqual(BreakHitResult.Damaged, remoteChain.TryHit(new BreakHitInfo(
                BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, remoteChainGo.transform.position, Vector2.right)));
            Assert.IsTrue(SceneData.Instance.TryGetGlobalBool(liftStateFlag, out bool recalledAtTop) && !recalledAtTop,
                "Remote RH02 call chain must set liftStateGlobalFlagKey to false (Bottom).");

            // Load fresh BoneLift with same name (stale local PersistentBoolItem == true): global flag must win and place lift at Bottom
            GameObject liftReloadedGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/BoneLift.prefab"),
                new Vector3(15f, 0f, 0f), Quaternion.identity));
            liftReloadedGo.name = "Test_RH03_BoneLift";
            BoneLift liftReloaded = liftReloadedGo.GetComponent<BoneLift>();
            SetField(liftReloaded, "travelDistance", 10f);
            SetField(liftReloaded, "onReachTopGlobalFlagKey", topFlag);
            SetField(liftReloaded, "liftStateGlobalFlagKey", liftStateFlag);
            yield return null;

            Assert.IsTrue(liftReloaded.IsAtBottom, "Remote cross-scene CallToBottom must override stale local PersistentBoolItem.");
            Assert.IsTrue(SceneData.Instance.GetGlobalBool(topFlag), "Top grate flag must remain unlocked after summoning lift down.");
        }

        [UnityTest]
        public IEnumerator PrismBeamEmitter_ImpactFlare_OrientsAlongHitSurfaceNormal()
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            GameObject floorGo = TrackGo(new GameObject("Test_PrismFloor"));
            floorGo.layer = groundLayer;
            floorGo.transform.position = new Vector3(0f, -2f, 0f);
            BoxCollider2D floorCol = floorGo.AddComponent<BoxCollider2D>();
            floorCol.size = new Vector2(12f, 1f);

            GameObject rightWallGo = TrackGo(new GameObject("Test_PrismRightWall"));
            rightWallGo.layer = groundLayer;
            rightWallGo.transform.position = new Vector3(4f, 4f, 0f);
            BoxCollider2D rightWallCol = rightWallGo.AddComponent<BoxCollider2D>();
            rightWallCol.size = new Vector2(1f, 8f);

            GameObject leftWallGo = TrackGo(new GameObject("Test_PrismLeftWall"));
            leftWallGo.layer = groundLayer;
            leftWallGo.transform.position = new Vector3(-4f, 4f, 0f);
            BoxCollider2D leftWallCol = leftWallGo.AddComponent<BoxCollider2D>();
            leftWallCol.size = new Vector2(1f, 8f);

            GameObject hazardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/PrismBeam_TimedHazard.prefab");
            Assert.IsNotNull(hazardPrefab, "Missing PrismBeam_TimedHazard.prefab");
            GameObject hazardGo = TrackGo(Object.Instantiate(hazardPrefab, new Vector3(0f, 4f, 0f), Quaternion.identity));
            PrismBeamEmitter emitter = hazardGo.GetComponent<PrismBeamEmitter>();
            Assert.IsNotNull(emitter);

            // 1. Downward beam hitting floor (normal = +Y -> 90 deg, flare -X sprite rotates to -90 deg / 270 deg)
            emitter.Configure(
                PrismBeamEmitter.PrismBeamMode.TimedHazard,
                Vector2.down,
                1 << groundLayer,
                0,
                chargeSec: 0f,
                fireSec: 1f,
                cooldownSec: 0.2f,
                phaseOffset: 0.05f);

            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(PrismBeamEmitter.HazardPhase.Fire, emitter.CurrentHazardPhase);
            Assert.IsNotNull(emitter.ImpactFlareVisual);
            Assert.IsNotNull(emitter.ImpactParticles);
            Assert.AreEqual(0f, Mathf.DeltaAngle(emitter.ImpactFlareVisual.eulerAngles.z, -90f), 1.0f,
                "Downward laser hitting floor must orient ImpactFlare upward (-90 deg).");
            Assert.AreEqual(-1.5f, emitter.ImpactFlareVisual.position.y, 0.02f,
                "Downward laser ImpactFlare must sit directly on the floor hit point (-1.5f) with zero surface lift.");
            Assert.Greater(emitter.ImpactFlareVisual.localScale.x, emitter.ImpactFlareVisual.localScale.y,
                "ImpactFlare width scale must exceed height scale to match wide splash sprite proportions.");
            Assert.AreEqual(0f, Mathf.DeltaAngle(emitter.ImpactParticles.transform.eulerAngles.z, 90f), 1.0f,
                "Downward laser hitting floor must orient ImpactParticles along floor normal (+90 deg).");

            // 2. Rightward beam hitting right wall (normal = -X -> 180 deg, flare -X sprite rotates to 0 deg)
            emitter.Configure(
                PrismBeamEmitter.PrismBeamMode.TimedHazard,
                Vector2.right,
                1 << groundLayer,
                0,
                chargeSec: 0f,
                fireSec: 1f,
                cooldownSec: 0.2f,
                phaseOffset: 0.05f);

            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.AreEqual(0f, Mathf.DeltaAngle(emitter.ImpactFlareVisual.eulerAngles.z, 0f), 1.0f,
                "Rightward laser hitting right wall must orient ImpactFlare left (0 deg).");

            // 3. Leftward beam hitting left wall (normal = +X -> 0 deg, flare -X sprite rotates to -180 deg)
            emitter.Configure(
                PrismBeamEmitter.PrismBeamMode.TimedHazard,
                Vector2.left,
                1 << groundLayer,
                0,
                chargeSec: 0f,
                fireSec: 1f,
                cooldownSec: 0.2f,
                phaseOffset: 0.05f);

            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.AreEqual(0f, Mathf.DeltaAngle(emitter.ImpactFlareVisual.eulerAngles.z, -180f), 1.0f,
                "Leftward laser hitting left wall must orient ImpactFlare right (-180 deg).");
        }

        [UnityTest]
        public IEnumerator PrismBeamEmitter_FirePhase_DoesNotDamageEnemy_MatchesExportAlt()
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            int enemyLayer = LayerMask.NameToLayer("Enemy");

            GameObject wallGo = TrackGo(new GameObject("Test_LaserStopWall"));
            wallGo.layer = groundLayer;
            wallGo.transform.position = new Vector3(8f, 0f, 0f);
            BoxCollider2D wallCol = wallGo.AddComponent<BoxCollider2D>();
            wallCol.size = new Vector2(1f, 6f);

            GameObject enemyGo = TrackGo(new GameObject("Test_LaserTargetEnemy"));
            enemyGo.layer = enemyLayer;
            enemyGo.transform.position = new Vector3(4f, 0f, 0f);
            Rigidbody2D enemyRb = enemyGo.AddComponent<Rigidbody2D>();
            enemyRb.gravityScale = 0f;
            BoxCollider2D enemyCol = enemyGo.AddComponent<BoxCollider2D>();
            enemyCol.size = new Vector2(1.5f, 1.5f);
            Enemy_Health enemyHealth = enemyGo.AddComponent<Enemy_Health>();
            enemyHealth.InitializeDefaultHp(50f);

            GameObject hazardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/PrismBeam_TimedHazard.prefab");
            GameObject hazardGo = TrackGo(Object.Instantiate(hazardPrefab, Vector3.zero, Quaternion.identity));
            PrismBeamEmitter emitter = hazardGo.GetComponent<PrismBeamEmitter>();
            emitter.Configure(
                PrismBeamEmitter.PrismBeamMode.TimedHazard,
                Vector2.right,
                1 << groundLayer,
                0,
                chargeSec: 0f,
                fireSec: 1f,
                cooldownSec: 0.2f,
                phaseOffset: 0.05f);

            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(PrismBeamEmitter.HazardPhase.Fire, emitter.CurrentHazardPhase);
            Assert.AreEqual(50f, enemyHealth.CurrentHp, 0.001f,
                "Laser hazard must NOT damage enemies per export_alt Mines_05 Beam (DamageHero only).");
        }

        [UnityTest]
        public IEnumerator SpikeHazard_DamagesEnemy50Generic_UpwardKnockback_NoLumen_AndRespectsImmunity()
        {
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int spikeLayer = LayerMask.NameToLayer("Spikes");

            GameObject pGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath),
                new Vector3(-20f, 0f, 0f), Quaternion.identity));
            Player player = pGo.GetComponent<Player>();
            int initialLumen = player.lumen != null ? player.lumen.CurrentLumen : 0;

            GameObject spikeGo = TrackGo(new GameObject("Test_CaveSpikes"));
            spikeGo.layer = spikeLayer;
            spikeGo.transform.position = Vector3.zero;
            BoxCollider2D spikeCol = spikeGo.AddComponent<BoxCollider2D>();
            spikeCol.isTrigger = true;
            spikeCol.size = new Vector2(6f, 2f);
            spikeGo.AddComponent<SpikeHazard>();

            GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Sporeflit.prefab");
            Assert.IsNotNull(enemyPrefab, "Missing Enemy_Sporeflit.prefab");
            GameObject enemyGo = TrackGo(Object.Instantiate(enemyPrefab, new Vector3(0f, 0.25f, 0f), Quaternion.identity));
            enemyGo.layer = enemyLayer;
            Enemy enemy = enemyGo.GetComponent<Enemy>();
            Enemy_Health health = enemyGo.GetComponent<Enemy_Health>();
            health.InitializeDefaultHp(80f);
            if (enemy.rb != null)
            {
                enemy.rb.gravityScale = 0f;
                enemy.rb.linearVelocity = Vector2.zero;
            }

            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(30f, health.CurrentHp, 0.001f,
                "SpikeHazard must deal 50 Generic damage to overlapping enemy per export_alt Cave Spikes.");
            Assert.Greater(enemy.rb.linearVelocity.y, 0.1f,
                "SpikeHazard must knock enemy upward (direction = 90) per export_alt Cave Spikes.");
            if (player.lumen != null)
            {
                Assert.AreEqual(initialLumen, player.lumen.CurrentLumen,
                    "Environmental SpikeHazard damage (AttackTypes.Generic) must NOT grant Lumen/Soul to Player.");
            }

            // Wait past 0.25s cooldown and ensure enemy still overlapping spikes takes second 50 dmg -> dies
            yield return new WaitForSeconds(0.28f);
            enemyGo.transform.position = new Vector3(0f, 0.25f, 0f);
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsTrue(health.IsDead, "Second spike hit after 0.25s cooldown must kill 30-HP enemy.");

            // Immune enemy must ignore SpikeHazard
            GameObject immuneGo = TrackGo(Object.Instantiate(enemyPrefab, new Vector3(1.5f, 0.25f, 0f), Quaternion.identity));
            immuneGo.layer = enemyLayer;
            Enemy_Health immuneHealth = immuneGo.GetComponent<Enemy_Health>();
            immuneHealth.InitializeDefaultHp(80f);
            immuneHealth.SetImmuneToSpikeHazards(true);
            if (immuneGo.GetComponent<Rigidbody2D>() != null)
            {
                immuneGo.GetComponent<Rigidbody2D>().gravityScale = 0f;
            }

            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(80f, immuneHealth.CurrentHp, 0.001f,
                "Enemy with ImmuneToSpikeHazards=true must ignore SpikeHazard damage.");
        }

        [UnityTest]
        public IEnumerator BladeArts_CannotParryEnemyMelee_ButTriggersSpikeTink_MatchesExportAlt()
        {
            int spikeLayer = LayerMask.NameToLayer("Spikes");

            GameObject pGo = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath),
                Vector3.zero, Quaternion.identity));
            Player player = pGo.GetComponent<Player>();
            Entity_Combat combat = pGo.GetComponent<Entity_Combat>();
            Player_BladeArts bladeArts = pGo.GetComponent<Player_BladeArts>();

            GameObject hitboxGo = TrackGo(new GameObject("Test_ParryableEnemyMelee"));
            hitboxGo.transform.position = new Vector3(1.4f, 0.5f, 0f);
            BoxCollider2D hbCol = hitboxGo.AddComponent<BoxCollider2D>();
            hbCol.isTrigger = true;
            hbCol.size = new Vector2(3f, 3f);
            EnemyMeleeHitbox meleeHitbox = hitboxGo.AddComponent<EnemyMeleeHitbox>();
            meleeHitbox.SetCanBeParried(true);

            GameObject spikeGo = TrackGo(new GameObject("Test_SpikeWall"));
            spikeGo.layer = spikeLayer;
            spikeGo.transform.position = new Vector3(2.0f, 0.5f, 0f);
            BoxCollider2D spikeCol = spikeGo.AddComponent<BoxCollider2D>();
            spikeCol.isTrigger = true;
            spikeCol.size = new Vector2(2f, 3f);

            int parryCount = 0;
            int spikeTinkCount = 0;
            void OnParry(NailParryEvent _) => parryCount++;
            void OnThunk(TerrainThunkEvent evt)
            {
                if (evt.Attacker == pGo && evt.IsSpikeOrBlock) spikeTinkCount++;
            }

            EventBus.Subscribe<NailParryEvent>(OnParry);
            EventBus.Subscribe<TerrainThunkEvent>(OnThunk);
            try
            {
                yield return new WaitForFixedUpdate();
                meleeHitbox.Activate(1f, 1f);
                yield return new WaitForFixedUpdate();

                var hitEnemies = new HashSet<IDamageable>();
                var hitBreakables = new HashSet<IBreakable>();
                bladeArts.EvaluateHitbox(
                    new Vector2(1.4f, 0.5f),
                    bladeArts.SunderSlashBoxSize,
                    bladeArts.SunderSlashMultiplier,
                    BreakAttackSource.NailArtGreat,
                    Vector2.right,
                    hitEnemies,
                    hitBreakables,
                    bladeArts.SunderSlashKnockbackMult);

                Assert.IsFalse(combat.IsParryWindowActive, "Blade Art evaluation must NOT open basic slash parry window.");
                Assert.AreEqual(0, parryCount, "Nail Arts must NOT parry enemy melee attacks (export_alt Layer 16 Tinker is basic slash only).");
                Assert.AreEqual(1, spikeTinkCount, "Nail Arts overlapping Spikes must trigger TinkEffect (TerrainThunkEvent IsSpikeOrBlock=true).");

                // Immediate repeat within 0.25s must be throttled per export_alt TinkEffect repeatDelay
                bladeArts.EvaluateHitbox(
                    new Vector2(1.4f, 0.5f),
                    bladeArts.SunderSlashBoxSize,
                    bladeArts.SunderSlashMultiplier,
                    BreakAttackSource.NailArtGreat,
                    Vector2.right,
                    hitEnemies,
                    hitBreakables,
                    bladeArts.SunderSlashKnockbackMult);
                Assert.AreEqual(1, spikeTinkCount, "Nail Art Spike Tink must respect 0.25s repeat delay.");
            }
            finally
            {
                EventBus.Unsubscribe<NailParryEvent>(OnParry);
                EventBus.Unsubscribe<TerrainThunkEvent>(OnThunk);
            }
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
