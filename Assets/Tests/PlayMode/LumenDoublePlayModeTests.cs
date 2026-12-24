using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Lumenfall.Core;

namespace Lumenfall.Tests.PlayMode
{
    public class LumenDoublePlayModeTests
    {
        private static readonly Vector3 Origin = new Vector3(6000f, 0f, 0f);
        private GameObject testRoot;
        private GameObject poolObj;
        private Player player;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            testRoot = new GameObject("LumenDoubleTestRoot");

            poolObj = new GameObject("PoolManager");
            poolObj.transform.SetParent(testRoot.transform);
            poolObj.AddComponent<PoolManager>();

            var floor = new GameObject("Floor") { layer = LayerMask.NameToLayer("Ground") };
            floor.transform.SetParent(testRoot.transform);
            floor.transform.position = Origin + new Vector3(0f, -2f, 0f);
            var fc = floor.AddComponent<BoxCollider2D>();
            fc.size = new Vector2(80f, 2f);

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            GameObject pGo = Object.Instantiate(playerPrefab, Origin, Quaternion.identity);
            pGo.transform.SetParent(testRoot.transform);
            player = pGo.GetComponent<Player>();
            if (player.health != null) player.health.ResetToFullForNewSession();

            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (testRoot != null) Object.Destroy(testRoot);
            yield return null;
        }

        private EnemyMeleeHitbox CreateTestHitbox(Vector3 worldPos, Vector2 size, bool canBeParried, float damage = 1f)
        {
            var go = new GameObject("TestEnemyHitbox") { layer = LayerMask.NameToLayer("Enemy") };
            go.transform.SetParent(testRoot.transform);
            go.transform.position = worldPos;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;
            var hb = go.AddComponent<EnemyMeleeHitbox>();
            hb.SetCanBeParried(canBeParried);
            hb.Activate(damage);
            return hb;
        }

        [UnityTest]
        public IEnumerator Parry_Grants025sIFrames_BlocksCombatHit_NotSpikes_PublishesFreezeMoment3_AndResetsCooldownNextFrame()
        {
            int parryEvents = 0;
            HitStopRequestedEvent lastHitStop = default;
            int hitStopCount = 0;
            CameraShakeEvent lastShake = default;
            int shakeCount = 0;

            void OnParry(NailParryEvent e) => parryEvents++;
            void OnHitStop(HitStopRequestedEvent e) { hitStopCount++; lastHitStop = e; }
            void OnShake(CameraShakeEvent e) { shakeCount++; lastShake = e; }

            EventBus.Subscribe<NailParryEvent>(OnParry);
            EventBus.Subscribe<HitStopRequestedEvent>(OnHitStop);
            EventBus.Subscribe<CameraShakeEvent>(OnShake);

            try
            {
                Entity_Combat combat = player.GetComponent<Entity_Combat>();
                combat.currentAttackDir = Entity_Combat.AttackDirection.Side;
                Vector3 sidePos = combat.GetCurrentCheckTransform(Entity_Combat.AttackDirection.Side).position;
                EnemyMeleeHitbox hb = CreateTestHitbox(sidePos, new Vector2(2f, 2f), true);
                Physics2D.SyncTransforms();

                combat.ArmSlashWindow();
                combat.BeginSlashWindow();
                combat.TickSlashWindow();

                Assert.AreEqual(1, parryEvents, "Parry must fire NailParryEvent");
                Assert.IsTrue(player.health.IsParryInvincible, "Parry must grant 0.25s parryInvulnTimer");
                Assert.AreEqual(1, hitStopCount);
                Assert.AreEqual(0.25f, lastHitStop.Duration, 0.001f);
                Assert.AreEqual(0.01f, lastHitStop.RampDownDuration, 0.001f);
                Assert.AreEqual(0.10f, lastHitStop.RampUpDuration, 0.001f);
                Assert.GreaterOrEqual(shakeCount, 1);
                Assert.AreEqual(CameraShakeCue.EnemyKill, lastShake.Cue);

                // Combat TakeDamage blocked during 0.25s parry i-frames
                int beforeMasks = player.health.CurrentMasks;
                player.health.TakeDamage(1f, hb.transform);
                Assert.AreEqual(beforeMasks, player.health.CurrentMasks, "Combat damage must be blocked during parry i-frames");

                // Environmental hazard STILL deals damage during parry i-frames (hazardType != 1)
                bool survived = player.health.ApplyHazardDamage(1);
                Assert.IsTrue(survived);
                Assert.AreEqual(beforeMasks - 1, player.health.CurrentMasks, "Spikes/hazards must bypass parry i-frames");

                // Next frame NailParryRecover resets cooldown for chain-parry
                yield return null;
                Assert.IsTrue(player.bladeSlash.CanSlash(), "NailParryRecover must reset slash cooldown on next frame");

                // 0.15s lockout prevents immediate double-parry on same hitbox
                combat.ArmSlashWindow();
                combat.BeginSlashWindow();
                combat.TickSlashWindow();
                Assert.AreEqual(1, parryEvents, "0.15s lockout must prevent double-parry on same hitbox");

                yield return new WaitForSeconds(0.17f);
                combat.ArmSlashWindow();
                combat.BeginSlashWindow();
                combat.TickSlashWindow();
                Assert.AreEqual(2, parryEvents, "Chain parry must succeed after 0.15s lockout");
            }
            finally
            {
                EventBus.Unsubscribe<NailParryEvent>(OnParry);
                EventBus.Unsubscribe<HitStopRequestedEvent>(OnHitStop);
                EventBus.Unsubscribe<CameraShakeEvent>(OnShake);
            }
        }

        [UnityTest]
        public IEnumerator DownSlashParry_TriggersPogoBounce_And_NonParryableHitboxDealsDamage()
        {
            Entity_Combat combat = player.GetComponent<Entity_Combat>();
            combat.currentAttackDir = Entity_Combat.AttackDirection.Down;
            Vector3 downPos = combat.GetCurrentCheckTransform(Entity_Combat.AttackDirection.Down).position;
            EnemyMeleeHitbox parryHb = CreateTestHitbox(downPos, new Vector2(2f, 2f), true);
            Physics2D.SyncTransforms();

            combat.ArmSlashWindow();
            combat.BeginSlashWindow();
            combat.TickSlashWindow();

            Assert.IsTrue(player.IsPogoBouncing || player.rb.linearVelocity.y > 0f, "Down-slash parry must trigger pogo bounce");
            parryHb.Deactivate();

            // Non-parryable hitbox (e.g. Dive/Wail/BriarBeast) must NOT parry and must deal damage after parry i-frames expire
            player.health.ClearParryInvulnerability();
            int masksBefore = player.health.CurrentMasks;
            EnemyMeleeHitbox nonParryHb = CreateTestHitbox(player.transform.position, new Vector2(2.5f, 2.5f), false, 2f);
            Physics2D.SyncTransforms();

            combat.currentAttackDir = Entity_Combat.AttackDirection.Side;
            combat.ArmSlashWindow();
            combat.BeginSlashWindow();
            combat.TickSlashWindow();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(masksBefore - 2, player.health.CurrentMasks, "Non-parryable 2-mask hitbox must deal 2 damage");
        }

        [UnityTest]
        public IEnumerator EchoChallenge_Flow_Standby_Interact_Victory_And_DeathReset()
        {
            GameObject echoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_LumenDouble_EchoDash.prefab");
            GameObject bossGo = Object.Instantiate(echoPrefab, Origin + new Vector3(5f, 0f, 0f), Quaternion.identity);
            bossGo.transform.SetParent(testRoot.transform);
            Boss_LumenDouble boss = bossGo.GetComponent<Boss_LumenDouble>();
            EchoChallengeInteractable echoInteract = bossGo.GetComponentInChildren<EchoChallengeInteractable>(true);

            var gateGo = new GameObject("TestGate");
            gateGo.transform.SetParent(testRoot.transform);
            gateGo.AddComponent<BoxCollider2D>();
            var gate = gateGo.AddComponent<ArenaGate>();

            var rewardObj = new GameObject("RewardPedestal");
            rewardObj.transform.SetParent(testRoot.transform);
            rewardObj.SetActive(false);

            var arenaGo = new GameObject("EchoArena");
            arenaGo.transform.SetParent(testRoot.transform);
            arenaGo.transform.position = Origin + new Vector3(2.5f, 0f, 0f);
            var arenaCol = arenaGo.AddComponent<BoxCollider2D>();
            arenaCol.isTrigger = true;
            arenaCol.size = new Vector2(20f, 8f);
            var arena = arenaGo.AddComponent<ArenaEncounterController>();

            SerializedObject aso = new SerializedObject(arena);
            aso.FindProperty("startOnTriggerEnter").boolValue = false;
            aso.FindProperty("compositeBossBehaviour").objectReferenceValue = boss;
            aso.FindProperty("endWaitDuration").floatValue = 0f;
            aso.FindProperty("enableIntroRoarLock").boolValue = false;
            var gatesProp = aso.FindProperty("gates");
            gatesProp.arraySize = 1;
            gatesProp.GetArrayElementAtIndex(0).objectReferenceValue = gate;
            var victoryProp = aso.FindProperty("onVictoryActivate");
            victoryProp.arraySize = 1;
            victoryProp.GetArrayElementAtIndex(0).objectReferenceValue = rewardObj;
            aso.ApplyModifiedPropertiesWithoutUndo();

            echoInteract.BindArenaEncounter(arena);

            yield return null;
            yield return null;

            Assert.AreSame(boss.ChallengeIdleState, boss.StateMachine.currentState, "Echo must start in ChallengeIdleState");
            Assert.IsTrue(boss.Health.IsInvulnerable, "Echo must be invulnerable in Challenge standby");
            Assert.IsFalse(boss.ContactDamage.enabled, "Echo must not deal contact damage in Challenge standby");
            Assert.IsFalse(arena.IsActive, "startOnTriggerEnter=false must not auto-start arena");

            // Interact -> starts encounter
            Assert.IsTrue(echoInteract.TryInteract(player));
            Assert.IsTrue(arena.IsActive, "Arena must become active on Challenge interact");
            Assert.AreSame(boss.NeutralState, boss.StateMachine.currentState);
            Assert.IsFalse(boss.Health.IsInvulnerable);

            // Simulate player death -> resets Echo back to Challenge standby
            EventBus.Publish(new PlayerDeathEvent(player.transform.position));
            yield return null;
            Assert.IsFalse(arena.IsActive);
            Assert.AreSame(boss.ChallengeIdleState, boss.StateMachine.currentState, "Player death must reset Echo to ChallengeIdleState");
            Assert.IsTrue(echoInteract.CanInteract(player), "Challenge prompt must re-enable after player death");

            // Start again and defeat Echo -> activates reward pedestal
            Assert.IsTrue(echoInteract.TryInteract(player));
            boss.Health.TakeDamage(9999f, player.transform);
            yield return null;
            yield return null;
            Assert.IsTrue(arena.IsCompleted);
            Assert.IsTrue(rewardObj.activeSelf, "Defeating Echo must activate reward pedestal");
        }

        [UnityTest]
        public IEnumerator BossFocusState_AbortsImmediatelyWhenHit_AndFinaleDiveDeals2Masks()
        {
            GameObject finalePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_LumenDouble_Finale.prefab");
            GameObject bossGo = Object.Instantiate(finalePrefab, Origin + new Vector3(4f, 0f, 0f), Quaternion.identity);
            bossGo.transform.SetParent(testRoot.transform);
            Boss_LumenDouble boss = bossGo.GetComponent<Boss_LumenDouble>();
            yield return null;

            boss.Health.TakeDamage(100f, player.transform);
            float hpBeforeFocus = boss.Health.CurrentHp;
            boss.StateMachine.ChangeState(boss.FocusState);
            yield return null;
            Assert.AreSame(boss.FocusState, boss.StateMachine.currentState);

            // Wait past 0.2s evasion window, then hit boss -> Focus must abort with 0 heal
            yield return new WaitForSeconds(0.25f);
            boss.Health.TakeDamage(10f, player.transform);
            yield return null;
            Assert.AreSame(boss.NeutralState, boss.StateMachine.currentState, "Hitting boss during Focus must abort to NeutralState");
            Assert.AreEqual(hpBeforeFocus - 10f, boss.Health.CurrentHp, 0.01f, "Interrupted Focus must not heal");
            Assert.AreEqual(0, boss.FocusHealsUsed);

            // Finale Void T2 Dive damage = 2 masks
            Assert.AreEqual(2f, boss.Profile.diveDamage);
            Assert.AreEqual(2f, boss.Profile.wailDamage);
            Assert.IsFalse(boss.DiveShockwaveHitbox.CanBeParried);
            Assert.IsFalse(boss.WailHitbox.CanBeParried);
        }

        [UnityTest]
        public IEnumerator ArenaManagedBoss_WaitsInStandbyUntilBeginEncounter_ThenResetsToStandbyOnDeath()
        {
            GameObject guardianPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_LumenDouble_Guardian.prefab");
            GameObject bossGo = Object.Instantiate(guardianPrefab, Origin + new Vector3(28f, 0f, 0f), Quaternion.identity);
            bossGo.transform.SetParent(testRoot.transform);
            Boss_LumenDouble boss = bossGo.GetComponent<Boss_LumenDouble>();

            var arenaGo = new GameObject("BossArena");
            arenaGo.transform.SetParent(testRoot.transform);
            arenaGo.transform.position = Origin + new Vector3(25f, 0f, 0f);
            var arenaCol = arenaGo.AddComponent<BoxCollider2D>();
            arenaCol.isTrigger = true;
            arenaCol.size = new Vector2(16f, 8f);
            var arena = arenaGo.AddComponent<ArenaEncounterController>();

            SerializedObject aso = new SerializedObject(arena);
            aso.FindProperty("startOnTriggerEnter").boolValue = true;
            aso.FindProperty("compositeBossBehaviour").objectReferenceValue = boss;
            aso.FindProperty("endWaitDuration").floatValue = 0f;
            aso.FindProperty("enableIntroRoarLock").boolValue = false;
            aso.ApplyModifiedPropertiesWithoutUndo();

            yield return null;
            yield return null;

            Assert.AreSame(boss.ChallengeIdleState, boss.StateMachine.currentState, "Arena-managed Boss must wait in ChallengeIdleState before encounter starts");
            Assert.IsTrue(boss.Health.IsInvulnerable, "Arena-managed Boss must be invulnerable in standby");
            Assert.IsFalse(boss.ContactDamage.enabled, "Arena-managed Boss must not deal contact damage in standby");

            arena.StartEncounter();
            yield return null;
            Assert.IsTrue(arena.IsActive);
            Assert.AreSame(boss.NeutralState, boss.StateMachine.currentState, "StartEncounter must transition Boss to NeutralState");
            Assert.IsFalse(boss.Health.IsInvulnerable);
            Assert.IsTrue(boss.ContactDamage.enabled);

            EventBus.Publish(new PlayerDeathEvent(player.transform.position));
            yield return null;
            Assert.IsFalse(arena.IsActive);
            Assert.AreSame(boss.ChallengeIdleState, boss.StateMachine.currentState, "PlayerDeathEvent must reset arena-managed Boss to ChallengeIdleState");
            Assert.IsTrue(boss.Health.IsInvulnerable);
        }
    }
}
