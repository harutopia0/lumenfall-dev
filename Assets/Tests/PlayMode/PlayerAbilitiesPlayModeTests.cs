using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Lumenfall.Tests.PlayMode
{
    public class PlayerAbilitiesPlayModeTests
    {
        private GameObject playerObj;
        private GameObject groundObj;
        private GameObject wallObj;
        private GameObject enemyObj;

        private sealed class DummyEnemyHealth : Entity_Health
        {
            private float hp;
            public int HitCount { get; private set; }
            public float LastDamage { get; private set; }
            public float TotalDamage { get; private set; }

            public void Configure(float maxHp)
            {
                hp = maxHp;
                isDead = false;
            }

            protected override bool IsHeavyDamage(float damage) => false;

            protected override void ReduceHp(float damage)
            {
                hp -= damage;
                if (hp <= 0f)
                {
                    hp = 0f;
                    isDead = true;
                }
            }

            public override void TakeDamage(float damage, Transform damageDealer)
            {
                if (isDead) return;
                HitCount++;
                LastDamage = damage;
                TotalDamage += damage;
                ReduceHp(damage);
            }
        }

        private GameObject SpawnPlayerAt(Vector3 pos)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(prefab);
            playerObj = Object.Instantiate(prefab, pos, Quaternion.identity);
            Player p = playerObj.GetComponent<Player>();
            p.SetInputIgnored(true);
            return playerObj;
        }

        private GameObject CreateSolidFloor(Vector3 pos, Vector2 size)
        {
            groundObj = new GameObject("TestFloor");
            groundObj.layer = LayerMask.NameToLayer("Ground");
            groundObj.transform.position = pos;
            BoxCollider2D col = groundObj.AddComponent<BoxCollider2D>();
            col.size = size;
            return groundObj;
        }

        private GameObject CreateSolidWall(Vector3 pos, Vector2 size)
        {
            wallObj = new GameObject("TestWall");
            wallObj.layer = LayerMask.NameToLayer("Ground");
            wallObj.transform.position = pos;
            BoxCollider2D col = wallObj.AddComponent<BoxCollider2D>();
            col.size = size;
            return wallObj;
        }

        private DummyEnemyHealth CreateDummyEnemy(Vector3 pos, float hp = 200f)
        {
            enemyObj = new GameObject("DummyEnemy");
            enemyObj.layer = LayerMask.NameToLayer("Enemy");
            enemyObj.transform.position = pos;
            Rigidbody2D rb = enemyObj.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            BoxCollider2D col = enemyObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.5f, 2f);
            DummyEnemyHealth hpComp = enemyObj.AddComponent<DummyEnemyHealth>();
            hpComp.Configure(hp);
            return hpComp;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (playerObj != null) Object.Destroy(playerObj);
            if (groundObj != null) Object.Destroy(groundObj);
            if (wallObj != null) Object.Destroy(wallObj);
            if (enemyObj != null) Object.Destroy(enemyObj);
            yield return null;
        }

        [UnityTest]
        public IEnumerator UmbralVeil_IndependentCooldown_BlocksCombatDamage_AllowsHazard_AndExcludesEnemyLayer()
        {
            CreateSolidFloor(new Vector3(0f, -2f, 0f), new Vector2(30f, 1f));
            SpawnPlayerAt(new Vector3(0f, 0f, 0f));
            yield return null;

            Player player = playerObj.GetComponent<Player>();
            Player_Abilities abilities = playerObj.GetComponent<Player_Abilities>();
            Rigidbody2D rb = playerObj.GetComponent<Rigidbody2D>();
            abilities.SetUmbralVeilUnlocked(true);
            int enemyLayerBit = 1 << LayerMask.NameToLayer("Enemy");

            // 1. First dash -> Umbral Veil
            player.StateMachineChangeForTest(player.galeStepState);
            yield return null;
            Assert.IsTrue(player.IsUmbralVeilDashing, "First dash with Umbral Veil unlocked must be Umbral Veil.");
            Assert.IsTrue(player.health.IsUmbralVeilInvincible);
            Assert.IsTrue((rb.excludeLayers.value & enemyLayerBit) != 0, "Enemy layer must be excluded during Umbral Veil.");

            int startMasks = player.health.CurrentMasks;
            player.health.TakeDamage(1f, player.transform);
            Assert.AreEqual(startMasks, player.health.CurrentMasks, "Combat damage must be blocked during Umbral Veil.");

            // Hazard still damages
            bool survivedHazard = player.health.ApplyHazardDamage(1);
            Assert.IsTrue(survivedHazard);
            Assert.AreEqual(startMasks - 1, player.health.CurrentMasks, "Environmental hazard must bypass Umbral Veil i-frames.");

            // Wait for dash to finish (~0.25s)
            yield return new WaitForSeconds(0.32f);
            Assert.IsFalse(player.IsUmbralVeilDashing);
            Assert.IsFalse(player.health.IsUmbralVeilInvincible);
            Assert.AreEqual(0, rb.excludeLayers.value & enemyLayerBit, "Enemy layer exclusion must restore on dash exit.");

            // 2. Second dash at ~0.65s (< 1.5s) -> normal Gale Step
            yield return new WaitForSeconds(0.35f);
            player.StateMachineChangeForTest(player.galeStepState);
            yield return null;
            Assert.IsFalse(player.IsUmbralVeilDashing, "Dash before 1.5s recharge must be normal Gale Step.");
            Assert.IsFalse(player.health.IsUmbralVeilInvincible);

            // 3. Wait past 1.5s total -> Umbral Veil ready again
            yield return new WaitForSeconds(1.0f);
            Assert.IsTrue(player.IsUmbralVeilReady);
            player.StateMachineChangeForTest(player.galeStepState);
            yield return null;
            Assert.IsTrue(player.IsUmbralVeilDashing, "Dash after 1.5s cooldown must be Umbral Veil again.");
        }

        [UnityTest]
        public IEnumerator LumenBolt_Vs_EclipseLance_DamageHitOnceAndWallPierceParity()
        {
            SpawnPlayerAt(new Vector3(0f, 0f, 0f));
            CreateSolidWall(new Vector3(6f, 0f, 0f), new Vector2(1f, 6f));
            DummyEnemyHealth enemyBeforeWall = CreateDummyEnemy(new Vector3(3f, 0f, 0f), 200f);
            yield return null;

            // Lv1 Lumen Bolt: 15 dmg once, stops at wall
            GameObject lv1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LumenBolt_Projectile.prefab");
            GameObject boltObj = Object.Instantiate(lv1Prefab, new Vector3(1f, 0f, 0f), Quaternion.identity);
            LumenBolt_Projectile bolt = boltObj.GetComponent<LumenBolt_Projectile>();
            bolt.Initialize(1);

            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(1, enemyBeforeWall.HitCount, "Lv1 Lumen Bolt must hit each enemy at most once.");
            Assert.AreEqual(15f, enemyBeforeWall.TotalDamage, 0.01f, "Lv1 Lumen Bolt must deal 15 damage.");
            Assert.IsTrue(boltObj == null || !boltObj.activeSelf, "Lv1 Lumen Bolt must despawn when hitting solid wall.");

            // Lv2 Eclipse Lance: 30 dmg once, pierces wall at x=6 to hit enemy at x=9
            Object.Destroy(enemyObj);
            DummyEnemyHealth enemyBehindWall = CreateDummyEnemy(new Vector3(9f, 0f, 0f), 200f);
            GameObject lv2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EclipseLance_Projectile.prefab");
            GameObject lanceObj = Object.Instantiate(lv2Prefab, new Vector3(1f, 0f, 0f), Quaternion.identity);
            LumenBolt_Projectile lance = lanceObj.GetComponent<LumenBolt_Projectile>();
            lance.Initialize(1);

            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(1, enemyBehindWall.HitCount, "Lv2 Eclipse Lance must pierce wall and hit enemy once.");
            Assert.AreEqual(30f, enemyBehindWall.TotalDamage, 0.01f, "Lv2 Eclipse Lance must deal 30 damage.");

            if (lanceObj != null) Object.Destroy(lanceObj);
            if (boltObj != null) Object.Destroy(boltObj);
        }

        [UnityTest]
        public IEnumerator StarfallSlam_PostLandInvuln_And_AbyssalCataclysm_TwoWaveDamage()
        {
            CreateSolidFloor(new Vector3(0f, -2f, 0f), new Vector2(30f, 1f));
            SpawnPlayerAt(new Vector3(0f, 0f, 0f));
            DummyEnemyHealth enemy = CreateDummyEnemy(new Vector3(2f, -0.5f, 0f), 200f);
            yield return null;

            Player player = playerObj.GetComponent<Player>();
            Player_Abilities abilities = playerObj.GetComponent<Player_Abilities>();
            Player_Spells spells = playerObj.GetComponent<Player_Spells>();

            // Test Lv1 Starfall Slam shockwave (20) + post-exit 0.4s i-frames
            abilities.SetStarfallSlamTier(Player_Abilities.SpellTier.Base);
            player.lumen.GainLumen(99);
            Assert.IsTrue(spells.TryConsumeSpell(Vector2.down, out _, out _));
            player.StateMachineChangeForTest(player.starfallLandState);
            yield return null;
            Assert.AreEqual(0f, enemy.TotalDamage, 0.01f, "Lv1 Starfall hitbox must not activate before Frame 2 (0.10s).");
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(20f, enemy.TotalDamage, 0.01f, "Lv1 Starfall shockwave must deal 20 damage.");

            // Exit land state -> must grant 0.4s post-spell combat invulnerability
            player.StateMachineChangeForTest(player.idleState);
            yield return null;
            Assert.IsTrue(player.health.IsInvincible, "Post-exit 0.4s combat i-frames must remain active after leaving StarfallLandState.");
            int masksBefore = player.health.CurrentMasks;
            player.health.TakeDamage(1f, player.transform);
            Assert.AreEqual(masksBefore, player.health.CurrentMasks);

            yield return new WaitForSeconds(0.45f);
            Assert.IsFalse(player.health.IsInvincible, "Post-exit 0.4s combat i-frames must expire after 0.4s.");

            // Test Lv2 Abyssal Cataclysm: Wave 1 (35) + Frame 7 Wave 2 Mega (15) = 50 shockwave (+15 plunge = 65 total)
            enemy.Configure(200f);
            float prevTotal = enemy.TotalDamage;
            abilities.SetStarfallSlamTier(Player_Abilities.SpellTier.Upgraded);
            Assert.IsTrue(spells.TryConsumeSpell(Vector2.down, out _, out _));
            player.StateMachineChangeForTest(player.starfallLandState);
            yield return null;
            Assert.AreEqual(prevTotal, enemy.TotalDamage, 0.01f, "Cataclysm Wave 1 hitbox must not activate before Frame 2 (0.10s).");
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(prevTotal + 35f, enemy.TotalDamage, 0.01f, "Cataclysm Wave 1 must deal 35 damage.");

            yield return new WaitForSeconds(0.45f);
            Assert.AreEqual(prevTotal + 50f, enemy.TotalDamage, 0.01f, "Cataclysm Wave 1 (35) + Wave 2 Mega (15) must deal 50 shockwave damage.");
        }

        [UnityTest]
        public IEnumerator AstralWail_Vs_VoidTempest_MultiHitDamage_And_LockedFallback()
        {
            SpawnPlayerAt(new Vector3(0f, 0f, 0f));
            DummyEnemyHealth enemy = CreateDummyEnemy(new Vector3(0f, 2f, 0f), 300f);
            yield return null;

            Player_Abilities abilities = playerObj.GetComponent<Player_Abilities>();
            Player_Spells spells = playerObj.GetComponent<Player_Spells>();
            Player_Lumen lumen = playerObj.GetComponent<Player_Lumen>();

            // Lv1 Astral Wail: 13 * 3 = 39
            GameObject lv1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AstralWail_Burst.prefab");
            GameObject wailObj = Object.Instantiate(lv1Prefab, new Vector3(0f, 1.5f, 0f), Quaternion.identity);
            yield return new WaitForSeconds(0.55f);
            Assert.AreEqual(3, enemy.HitCount, "Lv1 Astral Wail must hit 3 times.");
            Assert.AreEqual(39f, enemy.TotalDamage, 0.01f, "Lv1 Astral Wail must deal 39 total damage.");
            if (wailObj != null) Object.Destroy(wailObj);

            // Lv2 Void Tempest: 20 * 4 = 80
            enemy.Configure(300f);
            GameObject lv2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VoidTempest_Burst.prefab");
            GameObject voidObj = Object.Instantiate(lv2Prefab, new Vector3(0f, 1.5f, 0f), Quaternion.identity);
            yield return new WaitForSeconds(0.55f);
            Assert.AreEqual(3 + 4, enemy.HitCount, "Lv2 Void Tempest must hit 4 times (7 cumulative).");
            Assert.AreEqual(39f + 80f, enemy.TotalDamage, 0.01f, "Lv2 Void Tempest must deal 80 total damage.");
            if (voidObj != null) Object.Destroy(voidObj);

            // Locked spell fallback parity
            lumen.GainLumen(99);
            abilities.SetStarfallSlamTier(Player_Abilities.SpellTier.Locked);
            abilities.SetAstralWailTier(Player_Abilities.SpellTier.Locked);
            abilities.SetLumenBoltTier(Player_Abilities.SpellTier.Upgraded);

            Assert.IsTrue(spells.TryConsumeSpell(Vector2.down, out Player_Spells.SpellCastType resolvedDown, out Player_Abilities.SpellTier tierDown));
            Assert.AreEqual(Player_Spells.SpellCastType.LumenBolt, resolvedDown);
            Assert.AreEqual(Player_Abilities.SpellTier.Upgraded, tierDown);

            abilities.SetLumenBoltTier(Player_Abilities.SpellTier.Locked);
            int beforeLocked = lumen.CurrentLumen;
            Assert.IsFalse(spells.TryConsumeSpell(Vector2.zero, out _, out _));
            Assert.AreEqual(beforeLocked, lumen.CurrentLumen, "Casting when all spells are Locked must consume 0 Lumen.");

            // Hero damaged cancels active Astral Wail / Void Tempest burst (export_alt Deactivate on Hit)
            Player player = playerObj.GetComponent<Player>();
            player.playerVfx.PlayAstralWailVfx(Player_Abilities.SpellTier.Upgraded);
            yield return null;
            AstralWail_Burst spawnedBurst = Object.FindAnyObjectByType<AstralWail_Burst>();
            Assert.IsNotNull(spawnedBurst, "Expected active VoidTempest_Burst after PlayAstralWailVfx.");
            player.health.TakeDamage(1f, player.transform);
            yield return null;
            Assert.IsTrue(spawnedBurst == null || !spawnedBurst.gameObject.activeInHierarchy, "Taking damage must deactivate active VoidTempest_Burst.");
        }

        [UnityTest]
        public IEnumerator WallCling_GaleStepAndLumenBolt_FlipOutwardLikeExportAlt()
        {
            CreateSolidFloor(new Vector3(0f, -2f, 0f), new Vector2(20f, 1f));
            CreateSolidWall(new Vector3(2f, 2f, 0f), new Vector2(1f, 8f));
            SpawnPlayerAt(new Vector3(1.1f, 1.5f, 0f));
            Player player = playerObj.GetComponent<Player>();
            Player_Lumen lumen = playerObj.GetComponent<Player_Lumen>();
            lumen.GainLumen(66);

            // Face right into the wall (+1) and enter BriarCling
            Physics2D.SyncTransforms();
            player.HandleFlip(1);
            player.RefreshWallDetection();
            Assert.IsTrue(player.wallDetected, "Initial player at x=1.1 must detect wall at x=1.5.");
            player.StateMachineChangeForTest(player.briarClingState);
            yield return null;

            // Dash from wall cling -> must flip outward (-1) and dash left
            player.StateMachineChangeForTest(player.galeStepState);
            yield return null;
            Assert.AreEqual(-1, player.facingDir, "Dash from right-side BriarCling must flip outward (-1).");
            Assert.AreEqual(-20f, player.rb.linearVelocity.x, 0.5f, "Gale Step speed must match export_alt DASH_SPEED (20 u/s).");

            // Reset to right-side BriarCling and cast Lumen Bolt -> must flip outward (-1) and apply 2.0 u/s recoil
            playerObj.transform.position = new Vector3(1.1f, 1.5f, 0f);
            Physics2D.SyncTransforms();
            player.HandleFlip(1);
            player.RefreshWallDetection();
            Assert.IsTrue(player.wallDetected, "Reset player at x=1.1 must detect wall at x=1.5.");
            player.StateMachineChangeForTest(player.briarClingState);
            yield return null;

            Assert.IsTrue(player.spells.TryConsumeSpell(Vector2.zero, out _, out _));
            player.StateMachineChangeForTest(player.lumenBoltState);
            yield return null;
            Assert.AreEqual(-1, player.facingDir, "Lumen Bolt from right-side BriarCling must flip outward (-1).");

            // Wait past 0.10s Antic -> instant cast + constant +2.0 u/s recoil (away from -1 facing)
            float wait = 0f;
            float observedRecoilX = 0f;
            while (wait < 0.18f)
            {
                yield return null;
                wait += Time.deltaTime;
                if (Mathf.Abs(player.rb.linearVelocity.x) > Mathf.Abs(observedRecoilX))
                {
                    observedRecoilX = player.rb.linearVelocity.x;
                }
            }
            Assert.AreEqual(2.0f, observedRecoilX, 0.25f, "Lumen Bolt recoil must match export_alt 2.0 u/s.");
        }
    }

    internal static class PlayerTestExtensions
    {
        public static void StateMachineChangeForTest(this Player player, EntityState nextState)
        {
            var field = typeof(Entity).GetField("stateMachine", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (field == null)
            {
                var prop = typeof(Entity).GetProperty("stateMachine", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                StateMachine sm = prop?.GetValue(player) as StateMachine;
                if (sm != null)
                {
                    sm.canChangeState = true;
                    sm.ChangeState(nextState);
                }
                return;
            }
            StateMachine fsm = field.GetValue(player) as StateMachine;
            if (fsm != null)
            {
                fsm.canChangeState = true;
                fsm.ChangeState(nextState);
            }
        }
    }
}
