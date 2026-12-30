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

            if (!PoolManager.HasInstance)
            {
                poolObj = new GameObject("PoolManager");
                poolObj.transform.SetParent(testRoot.transform);
                poolObj.AddComponent<PoolManager>();
            }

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
            Time.timeScale = 1f;
            SceneData.Instance.Reset();
            foreach (MaxMaskPickup stray in Object.FindObjectsByType<MaxMaskPickup>(FindObjectsInactive.Include))
            {
                if (stray != null) Object.Destroy(stray.gameObject);
            }
            if (testRoot != null) Object.Destroy(testRoot);
            yield return null;
        }

        private sealed class TestPolygonTarget : MonoBehaviour, IDamageable
        {
            public float TotalDamage { get; private set; }
            public void TakeDamage(float damage, Transform damageDealer) => TotalDamage += damage;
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

            // Simulate player death -> arena & Echo remain active without teleporting or freezing (export_alt parity)
            Vector3 midFightPos = boss.SpawnPosition + new Vector3(4.5f, 0f, 0f);
            boss.transform.position = midFightPos;
            EventBus.Publish(new PlayerDeathEvent(player.transform.position));
            yield return null;
            Assert.IsTrue(arena.IsActive, "Arena must stay active during player death animation until scene unload");
            Assert.Greater(Vector3.Distance(boss.transform.position, boss.SpawnPosition), 1.0f,
                "PlayerDeathEvent must NOT teleport Echo back to SpawnPosition");
            Assert.IsTrue(boss.StateMachine.canChangeState, "Echo FSM must NOT freeze during player death animation");

            // Defeat still-active Echo -> activates reward pedestal
            boss.Health.TakeDamage(9999f, player.transform);
            yield return null;
            yield return null;
            Assert.IsTrue(arena.IsCompleted);
            Assert.IsTrue(rewardObj.activeSelf, "Defeating Echo must activate reward pedestal");

            // Explicit ResetEncounter restores Challenge standby
            boss.ResetEncounter();
            yield return null;
            Assert.AreSame(boss.ChallengeIdleState, boss.StateMachine.currentState, "ResetEncounter must restore Echo to ChallengeIdleState");
            Assert.Less(Vector3.Distance(boss.transform.position, boss.SpawnPosition), 0.05f);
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
            Assert.IsFalse(boss.ContactDamage.enabled, "LumenDouble must NEVER deal contact damage");

            Vector3 midFightPos = boss.SpawnPosition + new Vector3(4.5f, 0f, 0f);
            boss.transform.position = midFightPos;
            EventBus.Publish(new PlayerDeathEvent(player.transform.position));
            yield return null;
            Assert.IsTrue(arena.IsActive, "Arena must remain active during player death animation (export_alt parity)");
            Assert.Greater(Vector3.Distance(boss.transform.position, boss.SpawnPosition), 1.0f,
                "PlayerDeathEvent must NOT teleport arena-managed Boss to SpawnPosition");
            Assert.IsTrue(boss.StateMachine.canChangeState);

            boss.ResetEncounter();
            yield return null;
            Assert.AreSame(boss.ChallengeIdleState, boss.StateMachine.currentState, "ResetEncounter must restore arena-managed Boss to ChallengeIdleState");
            Assert.Less(Vector3.Distance(boss.transform.position, boss.SpawnPosition), 0.05f);
            Assert.IsTrue(boss.Health.IsInvulnerable);
        }

        [UnityTest]
        public IEnumerator LumenDouble_ZeroContactDamage_ForwardAttacksHitInBothDirections_HurtFeedback_AndDeathHidesBody()
        {
            GameObject guardianPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_LumenDouble_Guardian.prefab");
            GameObject bossGo = Object.Instantiate(guardianPrefab, Origin + new Vector3(12f, 0f, 0f), Quaternion.identity);
            bossGo.transform.SetParent(testRoot.transform);
            Boss_LumenDouble boss = bossGo.GetComponent<Boss_LumenDouble>();
            boss.SetDeathDurationForTest(0.12f);
            yield return null;

            Assert.IsFalse(boss.ContactDamage.enabled, "ContactDamage must remain disabled in NeutralState");
            boss.StateMachine.ChangeState(boss.DashState);
            yield return null;
            Assert.IsFalse(boss.ContactDamage.enabled, "ContactDamage must remain disabled even during DashState");
            boss.StateMachine.ChangeState(boss.NeutralState);
            yield return null;

            // FireballBolt flies toward & hits Player in right facing AND matches LumenBolt_Projectile scale sign (+X Right, -X Left)
            player.health.ResetToFullForNewSession();
            if (player.rb != null) player.rb.linearVelocity = Vector2.zero;
            boss.FaceDirection(1);
            GameObject boltGo = PoolManager.Instance.Spawn(boss.Profile.fireballProjectilePrefab, boss.FireballOrigin.position, Quaternion.identity);
            var bolt = boltGo.GetComponent<LumenDouble_BoltProjectile>();
            player.transform.position = boss.FireballOrigin.position + new Vector3(1.5f, 0f, 0f);
            Physics2D.SyncTransforms();
            bolt.Launch(1, 1f);
            Assert.Greater(bolt.transform.localScale.x, 0f, "Right-flying FireballBolt must have positive localScale.x (matching LumenBolt_Projectile)");
            yield return new WaitForSeconds(0.15f);
            Assert.Less(player.health.CurrentMasks, player.health.MaxMasks, "FireballBolt must hit Player when fired forward");

            // Left-flying FireballBolt must have negative localScale.x
            GameObject boltLeftGo = PoolManager.Instance.Spawn(boss.Profile.fireballProjectilePrefab, boss.FireballOrigin.position + new Vector3(-3f, 3f, 0f), Quaternion.identity);
            var boltLeft = boltLeftGo.GetComponent<LumenDouble_BoltProjectile>();
            boltLeft.Launch(-1, 1f);
            Assert.Less(boltLeft.transform.localScale.x, 0f, "Left-flying FireballBolt must have negative localScale.x");

            // Slash_VFX anchors to Player-matched localPositions (Side: -2, -0.25 | Up: 0, 2.5 | Down: 0, -3.0)
            boss.SlashState.Prepare(LumenDouble_SlashState.SlashVariant.Side);
            boss.StateMachine.ChangeState(boss.SlashState);
            yield return new WaitForSeconds(0.08f);
            Assert.AreEqual(-2.0f, boss.SlashVfxAnim.transform.localPosition.x, 0.05f, "Side Slash_VFX must anchor at local x = -2.0");
            Assert.AreEqual(-0.25f, boss.SlashVfxAnim.transform.localPosition.y, 0.05f, "Side Slash_VFX must anchor at local y = -0.25");
            boss.SlashState.Prepare(LumenDouble_SlashState.SlashVariant.Up);
            boss.StateMachine.ChangeState(boss.SlashState);
            yield return new WaitForSeconds(0.08f);
            Assert.AreEqual(2.5f, boss.SlashVfxAnim.transform.localPosition.y, 0.05f, "Up Slash_VFX must anchor at local y = 2.5");
            boss.StateMachine.ChangeState(boss.NeutralState);
            yield return null;

            // DashState faces Player BEFORE spawning DashEffect with Y-rotation 180 when facing Right
            boss.StateMachine.ChangeState(boss.NeutralState);
            boss.FaceDirection(-1);
            player.transform.position = boss.transform.position + new Vector3(6f, 0f, 0f);
            boss.DashState.Prepare(dashAway: false);
            boss.StateMachine.ChangeState(boss.DashState);
            yield return null;
            Assert.AreEqual(1, boss.facingDir, "DashState must face Player before spawning DashEffect");
            AutoDestroyVFX[] dashEffects = Object.FindObjectsByType<AutoDestroyVFX>(FindObjectsInactive.Exclude);
            bool foundRightRotatedDash = false;
            foreach (AutoDestroyVFX adv in dashEffects)
            {
                if (adv.name.Contains("DashEffect") && Mathf.Abs(Mathf.DeltaAngle(adv.transform.eulerAngles.y, 180f)) < 5f)
                {
                    foundRightRotatedDash = true;
                    break;
                }
            }
            Assert.IsTrue(foundRightRotatedDash, "Right-facing DashEffect must use Y-rotation 180 (matching Player_VFX.SpawnDirectionalVfx)");
            boss.StateMachine.ChangeState(boss.NeutralState);
            yield return null;

            // Forward SideSlashHitbox hits Player in BOTH Left (-1) and Right (+1) facing
            player.health.ResetToFullForNewSession();
            if (player.rb != null) player.rb.linearVelocity = Vector2.zero;
            player.health.ClearParryInvulnerability();
            boss.FaceDirection(-1);
            player.transform.position = boss.transform.position + new Vector3(-2.0f, -0.2f, 0f);
            Physics2D.SyncTransforms();
            int masksBefore = player.health.CurrentMasks;
            boss.SideSlashHitbox.Activate(1f);
            yield return new WaitForFixedUpdate();
            boss.SideSlashHitbox.Deactivate();
            Assert.Less(player.health.CurrentMasks, masksBefore, "Left-facing SideSlashHitbox must hit Player at negative X");

            yield return new WaitForSeconds(0.1f);
            player.health.ResetToFullForNewSession();
            if (player.rb != null) player.rb.linearVelocity = Vector2.zero;
            boss.FaceDirection(1);
            player.transform.position = boss.transform.position + new Vector3(2.0f, -0.2f, 0f);
            Physics2D.SyncTransforms();
            masksBefore = player.health.CurrentMasks;
            boss.SideSlashHitbox.Activate(1f);
            yield return new WaitForFixedUpdate();
            boss.SideSlashHitbox.Deactivate();
            Assert.Less(player.health.CurrentMasks, masksBefore, "Right-facing SideSlashHitbox must hit Player at positive X");

            // Hurt feedback spawns HurtCrack_VFX & reduces Boss HP
            float hpBefore = boss.Health.CurrentHp;
            boss.Health.TakeDamage(15f, player.transform);
            yield return null;
            Assert.AreEqual(hpBefore - 15f, boss.Health.CurrentHp, 0.01f);
            Assert.IsNotNull(Object.FindAnyObjectByType<AutoDestroyVFX>(), "Hitting Boss must spawn HurtCrack_VFX");

            // Killing Boss hides body cleanly after DeathAnimDuration (no frozen last frame)
            boss.Health.TakeDamage(9999f, player.transform, ignoreEvasion: true);
            yield return null;
            Assert.AreSame(boss.DeathState, boss.StateMachine.currentState);
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(bossGo.activeSelf, "Boss must hide/deactivate cleanly after DeathAnimDuration");
        }

        [UnityTest]
        public IEnumerator SharedArenaRewardLightStream_SpawnsAndConvergesIntoAbilityPickup_AndSkipsNonSkillArena()
        {
            var svcGo = new GameObject("ArenaPresentationService");
            svcGo.transform.SetParent(testRoot.transform);
            var svc = svcGo.AddComponent<ArenaPresentationService>();
            var svcSo = new SerializedObject(svc);
            svcSo.FindProperty("config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ArenaPresentationConfig>("Assets/Data/ArenaPresentationConfig.asset");
            svcSo.ApplyModifiedPropertiesWithoutUndo();

            // Arena A: real non-LumenDouble boss (MarrowDuelist) + AbilityPickup in onVictoryActivate -> spawns BossRewardLightStreamVFX
            GameObject duelistPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab");
            GameObject duelistAGo = Object.Instantiate(duelistPrefab, Origin + new Vector3(40f, 0f, 0f), Quaternion.identity);
            duelistAGo.transform.SetParent(testRoot.transform);
            Enemy duelistA = duelistAGo.GetComponent<Enemy>();

            var pickupGo = new GameObject("TestSkillPickup");
            pickupGo.transform.SetParent(testRoot.transform);
            pickupGo.transform.position = Origin + new Vector3(45f, 1f, 0f);
            pickupGo.AddComponent<BoxCollider2D>().isTrigger = true;
            pickupGo.AddComponent<AbilityPickup>();
            pickupGo.SetActive(false);

            var arenaAGo = new GameObject("SkillArenaA");
            arenaAGo.transform.SetParent(testRoot.transform);
            arenaAGo.transform.position = Origin + new Vector3(40f, 0f, 0f);
            arenaAGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var arenaA = arenaAGo.AddComponent<ArenaEncounterController>();

            SerializedObject soA = new SerializedObject(arenaA);
            soA.FindProperty("startOnTriggerEnter").boolValue = false;
            soA.FindProperty("enableIntroRoarLock").boolValue = false;
            soA.FindProperty("endWaitDuration").floatValue = 0.35f;
            var enemiesPropA = soA.FindProperty("sceneEnemies");
            enemiesPropA.arraySize = 1;
            enemiesPropA.GetArrayElementAtIndex(0).objectReferenceValue = duelistA;
            var victoryPropA = soA.FindProperty("onVictoryActivate");
            victoryPropA.arraySize = 1;
            victoryPropA.GetArrayElementAtIndex(0).objectReferenceValue = pickupGo;
            soA.ApplyModifiedPropertiesWithoutUndo();

            yield return null;
            arenaA.StartEncounter();
            duelistA.Health.TakeDamage(9999f, player.transform, ignoreEvasion: true);

            yield return new WaitForSeconds(0.1f);
            BossRewardLightStreamVFX[] streams = Object.FindObjectsByType<BossRewardLightStreamVFX>(FindObjectsInactive.Exclude);
            Assert.GreaterOrEqual(streams.Length, 1, "Skill-dropping Arena must spawn BossRewardLightStreamVFX");
            Assert.IsFalse(pickupGo.activeSelf, "AbilityPickup must stay hidden while light streams converge");

            yield return new WaitForSeconds(0.35f);
            Assert.IsTrue(arenaA.IsCompleted);
            Assert.IsTrue(pickupGo.activeSelf, "AbilityPickup must activate once light streams converge");

            // Arena B: NO AbilityPickup in onVictoryActivate -> must NOT spawn BossRewardLightStreamVFX
            GameObject duelistBGo = Object.Instantiate(duelistPrefab, Origin + new Vector3(60f, 0f, 0f), Quaternion.identity);
            duelistBGo.transform.SetParent(testRoot.transform);
            Enemy duelistB = duelistBGo.GetComponent<Enemy>();

            var nonSkillGate = new GameObject("NonSkillObj");
            nonSkillGate.transform.SetParent(testRoot.transform);
            nonSkillGate.SetActive(false);

            var arenaBGo = new GameObject("NonSkillArenaB");
            arenaBGo.transform.SetParent(testRoot.transform);
            arenaBGo.transform.position = Origin + new Vector3(60f, 0f, 0f);
            arenaBGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var arenaB = arenaBGo.AddComponent<ArenaEncounterController>();

            SerializedObject soB = new SerializedObject(arenaB);
            soB.FindProperty("startOnTriggerEnter").boolValue = false;
            soB.FindProperty("enableIntroRoarLock").boolValue = false;
            soB.FindProperty("endWaitDuration").floatValue = 0.25f;
            var enemiesPropB = soB.FindProperty("sceneEnemies");
            enemiesPropB.arraySize = 1;
            enemiesPropB.GetArrayElementAtIndex(0).objectReferenceValue = duelistB;
            var victoryPropB = soB.FindProperty("onVictoryActivate");
            victoryPropB.arraySize = 1;
            victoryPropB.GetArrayElementAtIndex(0).objectReferenceValue = nonSkillGate;
            soB.ApplyModifiedPropertiesWithoutUndo();

            yield return null;
            arenaB.StartEncounter();
            duelistB.Health.TakeDamage(9999f, player.transform, ignoreEvasion: true);

            yield return new WaitForSeconds(0.08f);
            BossRewardLightStreamVFX[] streamsB = Object.FindObjectsByType<BossRewardLightStreamVFX>(FindObjectsInactive.Exclude);
            Assert.AreEqual(0, streamsB.Length, "Non-skill Arena must NOT spawn BossRewardLightStreamVFX");
        }

        [UnityTest]
        public IEnumerator Boss_NeutralState_SetsSingleExclusiveAnimatorBool_And_Phase2ActivatesAtHalfHp()
        {
            GameObject guardianPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_LumenDouble_Guardian.prefab");
            GameObject bossGo = Object.Instantiate(guardianPrefab, Origin + new Vector3(12f, 0f, 0f), Quaternion.identity);
            bossGo.transform.SetParent(testRoot.transform);
            Boss_LumenDouble boss = bossGo.GetComponent<Boss_LumenDouble>();
            yield return null;

            Animator anim = boss.GetComponentInChildren<Animator>();
            for (int f = 0; f < 5; f++)
            {
                yield return new WaitForFixedUpdate();
                int activeCount = 0;
                foreach (AnimatorControllerParameter param in anim.parameters)
                {
                    if (param.type == AnimatorControllerParameterType.Bool && anim.GetBool(param.nameHash))
                    {
                        activeCount++;
                    }
                }
                Assert.LessOrEqual(activeCount, 1, "Boss Animator must never have >1 active bool simultaneously");
            }

            // Drop Guardian below 50% HP -> triggers Phase 2 + IntroRoarState
            Assert.IsFalse(boss.IsPhase2);
            boss.Health.TakeDamage(boss.Health.MaxHp * 0.55f, player.transform, ignoreEvasion: true);
            yield return null;
            Assert.IsTrue(boss.IsPhase2, "Guardian must enter Phase 2 at <= 50% HP");
            Assert.AreSame(boss.IntroRoarState, boss.StateMachine.currentState, "Phase 2 shift must enter IntroRoarState");
        }

        [UnityTest]
        public IEnumerator IntroRoarEvent_Locks_LumenDouble_MarrowDuelist_And_RingfallElder()
        {
            GameObject guardianPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_LumenDouble_Guardian.prefab");
            GameObject bossGo = Object.Instantiate(guardianPrefab, Origin + new Vector3(10f, 0f, 0f), Quaternion.identity);
            bossGo.transform.SetParent(testRoot.transform);
            Boss_LumenDouble boss = bossGo.GetComponent<Boss_LumenDouble>();

            GameObject duelistPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab");
            GameObject duelistGo = Object.Instantiate(duelistPrefab, Origin + new Vector3(18f, 0f, 0f), Quaternion.identity);
            duelistGo.transform.SetParent(testRoot.transform);
            Enemy_MarrowDuelist duelist = duelistGo.GetComponent<Enemy_MarrowDuelist>();

            GameObject elderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_RingfallElder.prefab");
            GameObject elderGo = Object.Instantiate(elderPrefab, Origin + new Vector3(26f, 4f, 0f), Quaternion.identity);
            elderGo.transform.SetParent(testRoot.transform);
            Boss_RingfallElder elder = elderGo.GetComponent<Boss_RingfallElder>();

            yield return null;
            EventBus.Publish(new BossRoarEvent(Origin, 0.25f, lockPlayer: true));
            yield return null;

            Assert.AreSame(boss.IntroRoarState, boss.StateMachine.currentState, "LumenDouble must enter IntroRoarState during BossRoarEvent");
            Assert.IsTrue(duelist.IsRoarLocked, "MarrowDuelist must lock during BossRoarEvent");
            Assert.IsTrue(elder.IsRoarLocked, "RingfallElder must lock during BossRoarEvent");

            yield return new WaitForSeconds(0.32f);
            Assert.AreSame(boss.NeutralState, boss.StateMachine.currentState, "LumenDouble must resume NeutralState after roar lock");
            Assert.IsFalse(duelist.IsRoarLocked, "MarrowDuelist must unlock after roar duration");
            Assert.IsFalse(elder.IsRoarLocked, "RingfallElder must unlock after roar duration");
        }

        [UnityTest]
        public IEnumerator ExportAltPolygonHitboxes_VoidTempestHitsGroundedEnemy_And_StarfallDomeExcludesOuterCorner()
        {
            GameObject dummyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab");
            GameObject groundedEnemyGo = Object.Instantiate(dummyPrefab, player.transform.position + new Vector3(2.0f, 0f, 0f), Quaternion.identity);
            groundedEnemyGo.transform.SetParent(testRoot.transform);
            Enemy_Health groundedHp = groundedEnemyGo.GetComponent<Enemy_Health>();
            float hpBefore = groundedHp.CurrentHp;

            GameObject voidTempestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VoidTempest_Burst.prefab");
            Vector3 vtPos = player.transform.position + new Vector3(0f, 4.74f, 0.001f);
            GameObject vtGo = PoolManager.Instance.Spawn(voidTempestPrefab, vtPos, Quaternion.identity);
            vtGo.transform.localScale = new Vector3(-2.48f, 2.34f, 1f);
            Physics2D.SyncTransforms();

            yield return new WaitForSeconds(0.08f);
            Assert.Less(groundedHp.CurrentHp, hpBefore, "VoidTempest_Burst polygon must hit grounded enemy beside Player");
            PoolManager.Instance.Despawn(vtGo);

            // Starfall_Shockwave dome polygon: hits grounded target at x=+6.5, y=+0.5, misses high outer corner x=+7.5, y=+3.0
            var domeEnemyGo = new GameObject("DomeTarget") { layer = LayerMask.NameToLayer("Enemy") };
            domeEnemyGo.transform.SetParent(testRoot.transform);
            domeEnemyGo.transform.position = Origin + new Vector3(6.5f, 0.5f, 0f);
            domeEnemyGo.AddComponent<BoxCollider2D>().size = new Vector2(0.6f, 0.6f);
            var domeTarget = domeEnemyGo.AddComponent<TestPolygonTarget>();

            var cornerEnemyGo = new GameObject("OuterCornerTarget") { layer = LayerMask.NameToLayer("Enemy") };
            cornerEnemyGo.transform.SetParent(testRoot.transform);
            cornerEnemyGo.transform.position = Origin + new Vector3(7.5f, 3.0f, 0f);
            cornerEnemyGo.AddComponent<BoxCollider2D>().size = new Vector2(0.6f, 0.6f);
            var cornerTarget = cornerEnemyGo.AddComponent<TestPolygonTarget>();

            GameObject starfallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Starfall_Shockwave.prefab");
            GameObject sfGo = PoolManager.Instance.Spawn(starfallPrefab, Origin, Quaternion.identity);
            Physics2D.SyncTransforms();
            sfGo.GetComponent<Starfall_Shockwave>().EnableHitbox();
            yield return null;

            Assert.Greater(domeTarget.TotalDamage, 0f, "Starfall_Shockwave polygon must hit grounded enemy inside dome");
            Assert.AreEqual(0f, cornerTarget.TotalDamage, 0.01f, "Starfall_Shockwave dome must NOT hit high outer rectangle corner");
            PoolManager.Instance.Despawn(sfGo);
        }

        [UnityTest]
        public IEnumerator ExportAltHeroDeath_SpawnsSettlingHead_HidesBodyAtShatter_AndRestoresOnPlayerRevive()
        {
            foreach (HeroDeathParticlesVFX stale in Object.FindObjectsByType<HeroDeathParticlesVFX>(FindObjectsSortMode.None))
            {
                if (PoolManager.HasInstance) PoolManager.Instance.Despawn(stale.gameObject);
                else Object.Destroy(stale.gameObject);
            }

            GameObject guardianPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_LumenDouble_Guardian.prefab");
            GameObject bossGo = Object.Instantiate(guardianPrefab, Origin + new Vector3(14f, 0f, 0f), Quaternion.identity);
            bossGo.transform.SetParent(testRoot.transform);
            Boss_LumenDouble boss = bossGo.GetComponent<Boss_LumenDouble>();
            boss.SetDeathDurationForTest(0.60f);
            yield return null;

            boss.Health.TakeDamage(9999f, player.transform, ignoreEvasion: true);
            HeroDeathParticlesVFX bossDeathVfx = Object.FindAnyObjectByType<HeroDeathParticlesVFX>();
            Assert.IsNotNull(bossDeathVfx, "Boss death must spawn HeroDeathParticlesVFX");
            Transform bossPermaLoop = bossDeathVfx.transform.Find("perma_death_looping_effects");
            Assert.IsNotNull(bossPermaLoop, "Boss HeroDeathParticlesVFX missing perma_death_looping_effects");
            Assert.IsFalse(bossPermaLoop.gameObject.activeSelf, "perma_death_looping_effects must stay inactive before blowTime");

            yield return new WaitForSeconds(0.22f); // past blowTime (~0.167s), well before shatterTime (~0.588s)
            Assert.IsTrue(bossPermaLoop.gameObject.activeSelf, "Boss death must activate Steel Soul perma_death_looping_effects at blowTime");

            yield return new WaitForSeconds(0.42f); // past 0.60s duration
            Assert.IsFalse(bossPermaLoop.gameObject.activeSelf, "Boss death must stop perma_death_looping_effects at shatter");
            // LumenDouble now dissolves into light streams -> floating Death Mask instead of dropping a rolling head on the ground
            Assert.IsNull(Object.FindAnyObjectByType<HeroDeathHeadVFX>(), "Boss_LumenDouble must not drop a ground rolling head; it dissolves into floating Death Mask");
            Assert.IsNull(GameObject.Find("HurtGhostDark_VFX(Clone)"), "Boss death must NOT spawn HurtGhostDark_VFX black slashes");
            PoolManager.Instance.Despawn(bossDeathVfx.gameObject);
            yield return null;

            // Player death -> shatter at 1.35s spawns HeroDeathHeadVFX & hides body, then respawns at 2.65s
            bool respawnFired = false;
            void OnRespawn(PlayerDeathRespawnRequestedEvent _) => respawnFired = true;
            EventBus.Subscribe<PlayerDeathRespawnRequestedEvent>(OnRespawn);
            bool prevTransitionEnabled = SceneTransitionManager.HasInstance && SceneTransitionManager.Instance.enabled;
            if (SceneTransitionManager.HasInstance)
            {
                SceneTransitionManager.Instance.enabled = false;
            }
            try
            {
                player.health.TakeDamage(99f, bossGo.transform);
                SpriteRenderer playerSr = player.anim.GetComponent<SpriteRenderer>();
                Assert.IsTrue(playerSr.enabled, "Player body must remain visible during death animation before shatter");
                HeroDeathParticlesVFX deathVfx = Object.FindAnyObjectByType<HeroDeathParticlesVFX>();
                Assert.IsNotNull(deathVfx, "Player death must spawn HeroDeathParticlesVFX");
                Transform deathCrack = deathVfx.transform.Find("Death Crack");
                Assert.IsNotNull(deathCrack);
                Assert.IsTrue(deathCrack.gameObject.activeSelf, "Death Crack must activate immediately on death");
                Transform playerPermaLoop = deathVfx.transform.Find("perma_death_looping_effects");
                Assert.IsNotNull(playerPermaLoop);
                Assert.IsFalse(playerPermaLoop.gameObject.activeSelf, "Normal Player death must NOT activate perma_death_looping_effects at t=0");
                Assert.IsNull(GameObject.Find("PlayerDeathCrack_VFX(Clone)"), "Player death must NOT spawn 024-crack PlayerDeathCrack_VFX");
                Assert.IsNull(GameObject.Find("HurtGhostDark_VFX(Clone)"), "Player death must NOT spawn HurtGhostDark_VFX black slashes");

                yield return new WaitForSecondsRealtime(0.55f);
                Assert.Greater(deathCrack.localScale.x, 3.0f, "Death Crack shockwave must expand cleanly");

                yield return new WaitForSeconds(1.45f);
                Assert.IsFalse(playerPermaLoop.gameObject.activeSelf, "Normal Player death must NOT activate perma_death_looping_effects after BlowTime (0.50s)");
                Assert.IsTrue(playerSr.enabled, "Player body must stay visible through full 18-frame clip before 1.80s shatter");

                yield return new WaitForSeconds(0.25f);
                Assert.IsFalse(playerSr.enabled, "Player body must hide at 1.80s shatter");
                HeroDeathHeadVFX playerHead = Object.FindAnyObjectByType<HeroDeathHeadVFX>();
                Assert.IsNotNull(playerHead, "Player death shatter must spawn HeroDeathHeadVFX");

                // Wait for CorpseHead to complete its ~2.0s arc and hit floor -> chips & swaps to 020-death-head-cracked, and DEATH_WAIT (2.85s) fires respawn
                float chipWait = 0f;
                while (chipWait < 2.6f && !playerHead.HasChipped)
                {
                    yield return null;
                    chipWait += Time.deltaTime;
                }
                Assert.IsTrue(playerHead.HasChipped, "HeroDeathHeadVFX must chip and swap to 020-death-head-cracked on ground impact");
                Assert.IsNotNull(Object.FindAnyObjectByType<HeroDeathChipVFX>(), "Chip impact must spawn HeroDeathChipVFX");

                float settleWait = 0f;
                while (settleWait < 2.0f && !playerHead.HasSettled)
                {
                    yield return null;
                    settleWait += Time.deltaTime;
                }
                Assert.IsTrue(playerHead.HasSettled, "HeroDeathHeadVFX must settle to rest and never roll forever");
                PoolManager.Instance.Despawn(playerHead.gameObject);

                float remainWait = Mathf.Max(0.15f, 2.95f - (1.90f + chipWait + settleWait));
                yield return new WaitForSeconds(remainWait);
                Assert.IsTrue(respawnFired, "PlayerDeathRespawnRequestedEvent must fire after ~2.85s");

                player.Revive();
                Assert.IsTrue(playerSr.enabled, "Player body must restore visibility on Revive()");
            }
            finally
            {
                Time.timeScale = 1f;
                EventBus.Unsubscribe<PlayerDeathRespawnRequestedEvent>(OnRespawn);
                if (SceneTransitionManager.HasInstance)
                {
                    SceneTransitionManager.Instance.enabled = prevTransitionEnabled;
                }
            }
        }

        [UnityTest]
        public IEnumerator StandbyChallengeBoss_SlashedByPlayer_GrantsZeroSoul_And_ZeroCombatHit()
        {
            GameObject echoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_LumenDouble_EchoDash.prefab");
            GameObject bossGo = Object.Instantiate(echoPrefab, Origin + new Vector3(1.2f, 0f, 0f), Quaternion.identity);
            bossGo.transform.SetParent(testRoot.transform);
            Boss_LumenDouble boss = bossGo.GetComponent<Boss_LumenDouble>();
            yield return null;

            Assert.IsTrue(boss.Health.IsInvulnerable, "Standby Echo boss must be invulnerable before Challenge");
            player.lumen.ClearLumen();
            int hitEvents = 0;
            void OnHit(CombatHitEvent _) => hitEvents++;
            EventBus.Subscribe<CombatHitEvent>(OnHit);

            try
            {
                float hpBefore = boss.Health.CurrentHp;
                Entity_Combat combat = player.GetComponent<Entity_Combat>();
                combat.currentAttackDir = Entity_Combat.AttackDirection.Side;
                Physics2D.SyncTransforms();

                combat.ArmSlashWindow();
                combat.BeginSlashWindow();
                combat.TickSlashWindow();

                Assert.AreEqual(hpBefore, boss.Health.CurrentHp, 0.001f);
                Assert.AreEqual(0, player.lumen.CurrentLumen, "Slashing standby Challenge boss must NOT grant Soul");
                Assert.AreEqual(0, hitEvents, "Slashing standby Challenge boss must NOT emit CombatHitEvent");
            }
            finally
            {
                EventBus.Unsubscribe<CombatHitEvent>(OnHit);
            }
        }

        [UnityTest]
        public IEnumerator LumenDoubleVictory_EchoSetsDeathMaskOnAbilityPickup_GuardianGrantsMaxMask_And_MiniBossSpawnsSoulOrbs()
        {
            // 1. Guardian -> spawns MaxMaskPickup, inspecting keeps player free, heals + adds +1 MaxMask
            var arenaGo = new GameObject("ArenaGuardian") { layer = LayerMask.NameToLayer("Default") };
            arenaGo.transform.SetParent(testRoot.transform);
            arenaGo.transform.position = Origin + new Vector3(12f, 0f, 0f);
            arenaGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var arena = arenaGo.AddComponent<ArenaEncounterController>();

            GameObject guardianPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_LumenDouble_Guardian.prefab");
            GameObject guardianGo = Object.Instantiate(guardianPrefab, Origin + new Vector3(12f, 0f, 0f), Quaternion.identity);
            guardianGo.transform.SetParent(testRoot.transform);
            Boss_LumenDouble guardian = guardianGo.GetComponent<Boss_LumenDouble>();
            guardian.SetDeathDurationForTest(0.15f);

            var aso = new SerializedObject(arena);
            aso.FindProperty("encounterId").stringValue = "TEST_GUARDIAN_MAXMASK";
            aso.FindProperty("isBoss").boolValue = true;
            aso.FindProperty("enableIntroRoarLock").boolValue = false;
            aso.FindProperty("endWaitDuration").floatValue = 0.25f;
            var enemiesProp = aso.FindProperty("sceneEnemies");
            enemiesProp.arraySize = 1;
            enemiesProp.GetArrayElementAtIndex(0).objectReferenceValue = guardian;
            aso.ApplyModifiedPropertiesWithoutUndo();

            yield return null;
            arena.StartEncounter();
            guardian.Health.TakeDamage(9999f, player.transform, ignoreEvasion: true);
            yield return new WaitForSeconds(0.45f);

            MaxMaskPickup[] maxPickups = Object.FindObjectsByType<MaxMaskPickup>(FindObjectsInactive.Exclude);
            Assert.AreEqual(1, maxPickups.Length, "Guardian defeat must spawn EXACTLY ONE MaxMaskPickup (no duplicate +2 MaxMask)");
            MaxMaskPickup maxPickup = maxPickups[0];

            player.health.ApplyHazardDamage(1);
            int beforeMax = player.health.MaxMasks;
            Assert.IsTrue(maxPickup.TryInteract(player));
            Assert.IsFalse(player.IsAcquiringAbility, "Inspecting MaxMaskPickup must NOT lock player movement");
            Assert.IsNotNull(Object.FindAnyObjectByType<DeathMaskDissolveVFX>(), "Inspecting Death Mask must spawn DeathMaskDissolveVFX");

            yield return new WaitForSeconds(1.35f);
            Assert.AreEqual(beforeMax + 1, player.health.MaxMasks, "MaxMaskPickup must grant +1 MaxMask");
            Assert.AreEqual(player.health.MaxMasks, player.health.CurrentMasks, "MaxMaskPickup must refill all masks");
            Assert.AreEqual(1, SceneData.Instance.BonusMaxMasks, "BonusMaxMasks must persist in SceneData");
            Object.Destroy(maxPickup.gameObject);

            // 2. Non-LumenDouble mini-boss without AbilityPickup -> bursts LumenOrb_Pickup + heals 1 mask
            var miniArenaGo = new GameObject("ArenaMiniBoss");
            miniArenaGo.transform.SetParent(testRoot.transform);
            miniArenaGo.transform.position = Origin + new Vector3(20f, 0f, 0f);
            miniArenaGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var miniArena = miniArenaGo.AddComponent<ArenaEncounterController>();

            GameObject duelistPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab");
            GameObject duelistGo = Object.Instantiate(duelistPrefab, Origin + new Vector3(20f, 0f, 0f), Quaternion.identity);
            duelistGo.transform.SetParent(testRoot.transform);
            Enemy duelist = duelistGo.GetComponent<Enemy>();

            var mso = new SerializedObject(miniArena);
            mso.FindProperty("encounterId").stringValue = "TEST_MINIBOSS_SOUL";
            mso.FindProperty("isBoss").boolValue = false;
            mso.FindProperty("enableIntroRoarLock").boolValue = false;
            mso.FindProperty("endWaitDuration").floatValue = 0.2f;
            var meProp = mso.FindProperty("sceneEnemies");
            meProp.arraySize = 1;
            meProp.GetArrayElementAtIndex(0).objectReferenceValue = duelist;
            mso.ApplyModifiedPropertiesWithoutUndo();

            yield return null;
            player.health.ApplyHazardDamage(1);
            int hpBeforeMini = player.health.CurrentMasks;
            miniArena.StartEncounter();
            duelist.Health.TakeDamage(9999f, player.transform, ignoreEvasion: true);
            float rewardWait = 1.2f;
            while (rewardWait > 0f &&
                   (Object.FindObjectsByType<LumenOrb_Pickup>(FindObjectsInactive.Exclude).Length < 12 ||
                    player.health.CurrentMasks < hpBeforeMini + 1))
            {
                rewardWait -= Time.deltaTime;
                yield return null;
            }

            LumenOrb_Pickup[] orbs = Object.FindObjectsByType<LumenOrb_Pickup>(FindObjectsInactive.Exclude);
            Assert.GreaterOrEqual(orbs.Length, 12, "Mini-boss without chest/ability must spawn 12 LumenOrb_Pickup rewards");
            Assert.AreEqual(hpBeforeMini + 1, player.health.CurrentMasks, "Mini-boss soul reward must heal 1 mask if damaged");

            // 3. Regular AbilityPickup orb -> shatters via DeathMaskDissolveVFX at OrbWorldPosition
            GameObject pedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/AbilityPickup_Pedestal.prefab");
            GameObject pedGo = Object.Instantiate(pedPrefab, Origin + new Vector3(4f, 0f, 0f), Quaternion.identity);
            pedGo.transform.SetParent(testRoot.transform);
            AbilityPickup pedPickup = pedGo.GetComponent<AbilityPickup>();
            pedPickup.Configure(AbilityId.GaleStep, player.AbilityCatalog, enforcePrerequisite: false);
            yield return null;
            Assert.IsTrue(pedPickup.TryInteract(player));
            DeathMaskDissolveVFX orbShatter = Object.FindAnyObjectByType<DeathMaskDissolveVFX>();
            Assert.IsNotNull(orbShatter, "Inspecting regular AbilityPickup must trigger orb shatter VFX");
            Assert.Less(Vector3.Distance(orbShatter.transform.position, pedPickup.OrbWorldPosition), 0.1f, "Orb shatter must spawn at OrbWorldPosition");
        }
    }
}
