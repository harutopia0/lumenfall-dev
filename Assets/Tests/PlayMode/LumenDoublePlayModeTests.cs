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
            Assert.IsFalse(boss.ContactDamage.enabled, "LumenDouble must NEVER deal contact damage");

            EventBus.Publish(new PlayerDeathEvent(player.transform.position));
            yield return null;
            Assert.IsFalse(arena.IsActive);
            Assert.AreSame(boss.ChallengeIdleState, boss.StateMachine.currentState, "PlayerDeathEvent must reset arena-managed Boss to ChallengeIdleState");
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
            boss.FaceDirection(-1);
            player.transform.position = boss.transform.position + new Vector3(6f, 0f, 0f);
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
    }
}
