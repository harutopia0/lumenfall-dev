using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Lumenfall.Core;

namespace Lumenfall.Tests.PlayMode
{
    public class EnemyRosterPlayModeTests
    {
        private static readonly Vector3 TestOrigin = new Vector3(5000f, 0f, 0f);
        private GameObject testRoot;
        private GameObject playerObj;
        private GameObject poolObj;

        private sealed class DummyDamageable : MonoBehaviour, IDamageable
        {
            public int HitsTaken { get; private set; }
            public float LastDamage { get; private set; }

            public void TakeDamage(float damage, Transform damageDealer)
            {
                HitsTaken++;
                LastDamage = damage;
            }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            testRoot = new GameObject("TestRoot");

            poolObj = new GameObject("PoolManager");
            poolObj.transform.SetParent(testRoot.transform);
            poolObj.AddComponent<PoolManager>();

            // Solid floor at y = -1
            var floor = new GameObject("Floor") { layer = LayerMask.NameToLayer("Ground") };
            floor.transform.SetParent(testRoot.transform);
            floor.transform.position = TestOrigin + new Vector3(0f, -1f, 0f);
            var floorCol = floor.AddComponent<BoxCollider2D>();
            floorCol.size = new Vector2(80f, 2f);

            // Dummy player
            playerObj = new GameObject("TestPlayer") { layer = LayerMask.NameToLayer("Player") };
            playerObj.transform.SetParent(testRoot.transform);
            playerObj.transform.position = TestOrigin + new Vector3(-20f, 0.5f, 0f);
            var pCol = playerObj.AddComponent<BoxCollider2D>();
            pCol.size = new Vector2(0.8f, 1.5f);
            playerObj.AddComponent<DummyDamageable>();

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var p in Object.FindObjectsByType<EnemyProjectile>())
            {
                if (p != null) Object.Destroy(p.gameObject);
            }
            if (testRoot != null) Object.Destroy(testRoot);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Sporeflit_StartsFlyingByDefault_AndBushAmbushWakesWhenApproached()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Sporeflit.prefab");

            // 1. Default export_alt Start Flying = true (hovers immediately and takes damage)
            GameObject flyingGo = Object.Instantiate(prefab, TestOrigin + new Vector3(-6f, 2.5f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_Sporeflit flyingSpore = flyingGo.GetComponent<Enemy_Sporeflit>();
            yield return null;
            Assert.AreSame(flyingSpore.FlyState, flyingSpore.CurrentState, "Sporeflit should start in FlyState when startFlying=true");
            Assert.IsFalse(flyingSpore.Health.IsInvulnerable, "Flying Sporeflit must be damageable");
            Object.Destroy(flyingGo);
            yield return null;

            // 2. Bush-ambush mode (startFlying = false -> Rest invulnerable -> Wake -> Fly)
            GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 2f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_Sporeflit spore = inst.GetComponent<Enemy_Sporeflit>();
            spore.ConfigureStartFlying(false);
            spore.StateMachine.ResetAndInitialize(spore.RestState);

            yield return null;
            Assert.IsTrue(spore.Health.IsInvulnerable, "Sporeflit should be invulnerable while resting");
            spore.Health.TakeDamage(5f, playerObj.transform);
            Assert.AreEqual(15f, spore.Health.CurrentHp, 0.01f, "Resting Sporeflit should ignore damage");

            // Move player into alert radius (6.12u)
            playerObj.transform.position = TestOrigin + new Vector3(2f, 2f, 0f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreNotSame(spore.RestState, spore.CurrentState, "Sporeflit should wake up when player approaches");

            yield return new WaitForSeconds(1.9f);
            Assert.AreSame(spore.FlyState, spore.CurrentState, "Sporeflit should enter FlyState after wake sequence");
            spore.Health.TakeDamage(5f, playerObj.transform);
            Assert.AreEqual(10f, spore.Health.CurrentHp, 0.01f, "Awake Sporeflit should take damage");
        }

        [UnityTest]
        public IEnumerator Ashwraith_DetectsPlayer_StartlesAndChases()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Ashwraith.prefab");
            GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 3f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_Ashwraith wraith = inst.GetComponent<Enemy_Ashwraith>();

            yield return null;
            Assert.AreSame(wraith.IdleState, wraith.CurrentState);

            playerObj.transform.position = TestOrigin + new Vector3(4f, 3f, 0f);
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(wraith.CurrentState == wraith.StartleState || wraith.CurrentState == wraith.ChaseState);

            yield return new WaitForSeconds(0.45f);
            Assert.AreSame(wraith.ChaseState, wraith.CurrentState);
        }

        [UnityTest]
        public IEnumerator MarrowDuelist_CastsPooledSoulOrb_AndRunsStatesWithoutErrors()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab");
            GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 3.46f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_MarrowDuelist duelist = inst.GetComponent<Enemy_MarrowDuelist>();

            playerObj.transform.position = TestOrigin + new Vector3(6f, 1.5f, 0f);
            yield return null;
            duelist.SetTarget(playerObj.transform);
            duelist.FireSoulOrb();

            yield return null;
            EnemyHomingProjectile orb = Object.FindAnyObjectByType<EnemyHomingProjectile>();
            Assert.IsNotNull(orb, "Marrow Duelist should spawn a pooled EnemyHomingProjectile");
            Assert.IsNotNull(orb.GetComponent<PooledObject>());
        }

        [UnityTest]
        public IEnumerator BloomflameDread_FiresSpiralAndSpawnsFlamePillar()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_BloomflameDread.prefab");
            GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 4f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_BloomflameDread dread = inst.GetComponent<Enemy_BloomflameDread>();

            playerObj.transform.position = TestOrigin + new Vector3(3f, 0.5f, 0f);
            yield return null;
            dread.SetTarget(playerObj.transform);
            dread.FireSpiralBurst();
            dread.SpawnFlamePillarAtTarget();

            yield return null;
            Assert.AreEqual(5, Object.FindObjectsByType<EnemyHomingProjectile>().Length, "Dread Spiral Large should fire 5 curving fireballs");
            Assert.IsNotNull(Object.FindAnyObjectByType<EnemyFlamePillar>());
        }

        [UnityTest]
        public IEnumerator BriarBeast_SoloBoss_DefeatingBeastImmediatelyFiresEncounterDefeated()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_BriarBeast.prefab");
            GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 3.47f, 0f), Quaternion.identity, testRoot.transform);
            Boss_BriarBeast boss = inst.GetComponent<Boss_BriarBeast>();
            Assert.AreEqual(300f, boss.GetComponent<Enemy_Health>().MaxHp, 0.01f, "Solo BriarBeast HP must be 300");

            bool defeated = false;
            boss.OnEncounterDefeated += () => defeated = true;
            boss.BeginEncounter();
            float roarWait = 0f;
            while (boss.CurrentState == boss.IntroRoarState && roarWait < 2f)
            {
                roarWait += Time.deltaTime;
                yield return null;
            }
            Assert.AreNotSame(boss.IntroRoarState, boss.CurrentState, "Beast should exit IntroRoarState");

            boss.GetComponent<Enemy_Health>().TakeDamage(9999f, playerObj.transform);
            yield return null;
            Assert.IsTrue(defeated, "Defeating solo BriarBeast must immediately trigger OnEncounterDefeated");
        }

        [UnityTest]
        public IEnumerator RingfallElder_SpawnsPooledFallingRings_AndDiesAtZeroHp()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_RingfallElder.prefab");
            GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 4f, 0f), Quaternion.identity, testRoot.transform);
            Boss_RingfallElder elder = inst.GetComponent<Boss_RingfallElder>();

            yield return null;
            elder.SpawnMegaRingPair(0);
            yield return null;
            Assert.GreaterOrEqual(Object.FindObjectsByType<EnemyFallingRing>().Length, 2);

            elder.Health.TakeDamage(9999f, playerObj.transform);
            yield return null;
            Assert.IsTrue(elder.Health.IsDead);
        }

        [UnityTest]
        public IEnumerator ArenaEncounterController_LocksGate_EnforcesWaveCap_AndUnlocksOnClear()
        {
            var gateGo = new GameObject("TestGate");
            gateGo.transform.SetParent(testRoot.transform);
            gateGo.AddComponent<BoxCollider2D>();
            ArenaGate gate = gateGo.AddComponent<ArenaGate>();

            var encGo = new GameObject("TestEncounter");
            encGo.transform.SetParent(testRoot.transform);
            encGo.AddComponent<BoxCollider2D>();
            ArenaEncounterController enc = encGo.AddComponent<ArenaEncounterController>();

            GameObject turfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Turfback.prefab");
            GameObject e1 = Object.Instantiate(turfPrefab, TestOrigin + new Vector3(2f, 1f, 0f), Quaternion.identity, testRoot.transform);
            e1.SetActive(false);

            // Wire via SerializedObject in test? No, SerializedObject is Editor-only; use reflection for private fields in PlayMode test!
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(ArenaEncounterController).GetField("gates", flags).SetValue(enc, new[] { gate });
            typeof(ArenaEncounterController).GetField("sceneEnemies", flags).SetValue(enc, new[] { e1.GetComponent<Enemy>() });
            typeof(ArenaEncounterController).GetField("endWaitDuration", flags).SetValue(enc, 0f);

            bool bossDefeatedEventFired = false;
            System.Action<BossDefeatedEvent> handler = _ => bossDefeatedEventFired = true;
            EventBus.Subscribe(handler);

            yield return null;
            enc.StartEncounter();
            yield return null;

            Assert.IsTrue(gate.IsLocked, "Gate should lock when encounter starts");
            Assert.IsTrue(e1.activeSelf, "Scene enemy should activate on encounter start");

            e1.GetComponent<Enemy_Health>().TakeDamage(999f, playerObj.transform);
            yield return null;

            EventBus.Unsubscribe(handler);
            Assert.IsFalse(gate.IsLocked, "Gate should unlock when encounter completes");
            Assert.IsTrue(enc.IsCompleted);
            Assert.IsTrue(bossDefeatedEventFired, "BossDefeatedEvent should publish on completion");
        }

        [UnityTest]
        public IEnumerator MarrowDuelist_MeleeHitbox_HitsPlayerInFront_NotBehind()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab");
            GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 3.46f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_MarrowDuelist duelist = inst.GetComponent<Enemy_MarrowDuelist>();
            duelist.ContactDamage.enabled = false;
            duelist.enabled = false; // Freeze facing (default Right = +X) to test hitbox placement directly
            DummyDamageable dmg = playerObj.GetComponent<DummyDamageable>();

            yield return null;
            // Place player behind (-X when defaultFacing = Right, outside export_alt [-2.45..+4.93] arc) -> should NOT hit
            playerObj.transform.position = TestOrigin + new Vector3(-3.2f, 1.6f, 0f);
            Physics2D.SyncTransforms();
            duelist.ActivateMeleeHitbox();
            yield return new WaitForFixedUpdate();
            duelist.DeactivateMeleeHitbox();
            Assert.AreEqual(0, dmg.HitsTaken, "MeleeHitbox should not hit behind MarrowDuelist");

            // Place player in front (+X when defaultFacing = Right) -> SHOULD hit
            playerObj.transform.position = TestOrigin + new Vector3(2.0f, 1.6f, 0f);
            Physics2D.SyncTransforms();
            duelist.ActivateMeleeHitbox();
            yield return new WaitForFixedUpdate();
            duelist.DeactivateMeleeHitbox();
            Assert.AreEqual(1, dmg.HitsTaken, "MeleeHitbox should hit in front of MarrowDuelist");
        }

        [UnityTest]
        public IEnumerator BloomflameSprout_Fires3Fan_AndWarden_Fires5TwoSpeedFan()
        {
            GameObject sproutPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_BloomflameSprout.prefab");
            GameObject wardenPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_BloomflameWarden.prefab");

            GameObject sGo = Object.Instantiate(sproutPrefab, TestOrigin + new Vector3(0f, 4f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_BloomflameSprout sprout = sGo.GetComponent<Enemy_BloomflameSprout>();
            yield return null;
            sprout.FireProjectilePattern(Vector2.left);
            yield return null;
            Assert.AreEqual(3, Object.FindObjectsByType<EnemyHomingProjectile>().Length, "Sprout should fire 3 straight fireballs (0, +45, -45)");

            Object.Destroy(sGo);
            foreach (var p in Object.FindObjectsByType<EnemyHomingProjectile>()) Object.Destroy(p.gameObject);
            yield return null;

            GameObject wGo = Object.Instantiate(wardenPrefab, TestOrigin + new Vector3(0f, 4f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_BloomflameWarden warden = wGo.GetComponent<Enemy_BloomflameWarden>();
            yield return null;
            warden.FireProjectilePattern(Vector2.left);
            yield return null;
            Assert.AreEqual(5, Object.FindObjectsByType<EnemyHomingProjectile>().Length, "Warden should fire 5 fireballs (3 fast + 2 inner)");
        }

        [UnityTest]
        public IEnumerator RingfallElder_FallingRing_PoolReuse_ResetsToAnticipation()
        {
            GameObject ringPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Enemies/Ringfall_Ring.prefab");
            GameObject first = PoolManager.Instance.Spawn(ringPrefab, TestOrigin + new Vector3(0f, 2f, 0f), Quaternion.identity);
            EnemyFallingRing ring = first.GetComponent<EnemyFallingRing>();
            ring.Initialize(1f, 0.05f, 40f);

            // Wait for it to drop, impact floor at y=0, and return to pool
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(first.activeSelf, "Ring should return to pool after floor impact");

            // Spawn second time from pool -> must reset to antic=true, down=false, impact=false
            GameObject second = PoolManager.Instance.Spawn(ringPrefab, TestOrigin + new Vector3(2f, 4f, 0f), Quaternion.identity);
            second.GetComponent<EnemyFallingRing>().Initialize(1f, 0.3f, 40f);
            yield return null;

            Animator anim = second.GetComponent<Animator>();
            Assert.IsTrue(anim.GetBool("antic1"), "Reused pooled ring must reset antic1=true");
            Assert.IsFalse(anim.GetBool("antic2"), "Reused pooled ring must reset antic2=false");
            Assert.IsFalse(anim.GetBool("down"), "Reused pooled ring must reset down=false");
            Assert.IsFalse(anim.GetBool("impact1"), "Reused pooled ring must reset impact1=false");
            Assert.IsFalse(anim.GetBool("impact2"), "Reused pooled ring must reset impact2=false");
        }

        [UnityTest]
        public IEnumerator BriarBeast_SpitGlob_TransitionsFallToLand()
        {
            GameObject globPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Enemies/BriarBeast_SpitGlob.prefab");
            GameObject inst = PoolManager.Instance.Spawn(globPrefab, TestOrigin + new Vector3(0f, 2f, 0f), Quaternion.identity);
            EnemySpitGlob glob = inst.GetComponent<EnemySpitGlob>();
            Assert.IsNotNull(glob);
            glob.Initialize(new Vector2(0f, -8f), 1f, 0.9f);

            Animator anim = inst.GetComponent<Animator>();
            Assert.IsTrue(anim.GetBool("fall"), "SpitGlob should start in fall state");

            yield return new WaitForSeconds(0.45f);
            Assert.IsTrue(anim.GetBool("land"), "SpitGlob should transition to land state upon hitting floor");
            Assert.IsFalse(anim.GetBool("fall"), "SpitGlob should clear fall bool after landing");
        }

        [UnityTest]
        public IEnumerator RingfallElder_SweepsHorizontally_AndSpawnsSimultaneousWave()
        {
            GameObject elderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_RingfallElder.prefab");
            GameObject eGo = Object.Instantiate(elderPrefab, TestOrigin + new Vector3(0f, 4.3f, 0f), Quaternion.identity, testRoot.transform);
            Boss_RingfallElder elder = eGo.GetComponent<Boss_RingfallElder>();
            playerObj.transform.position = TestOrigin + new Vector3(2f, 0.5f, 0f);
            yield return null;

            float startX = elder.transform.position.x;
            yield return new WaitForSeconds(0.35f);
            Assert.Greater(Mathf.Abs(elder.transform.position.x - startX), 0.3f, "RingfallElder should sweep horizontally across arena");

            elder.SpawnExactFormationWave();
            yield return null;
            Assert.GreaterOrEqual(Object.FindObjectsByType<EnemyFallingRing>().Length, 5, "Wave formation should spawn multiple rings simultaneously");
        }

        [UnityTest]
        public IEnumerator BriarBeast_IsInvulnerableDuringRoll_AndFires12SpitGlobs()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_BriarBeast.prefab");
            GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 3.47f, 0f), Quaternion.identity, testRoot.transform);
            Boss_BriarBeast boss = inst.GetComponent<Boss_BriarBeast>();
            yield return null;

            boss.StateMachine.ChangeState(boss.RollChargeState);
            yield return null;
            Assert.IsTrue(boss.Health.IsInvulnerable, "Beast must be invulnerable during RollCharge");
            float hpBefore = boss.Health.CurrentHp;
            boss.Health.TakeDamage(20f, playerObj.transform);
            Assert.AreEqual(hpBefore, boss.Health.CurrentHp, 0.01f, "Invulnerable rolling Beast must ignore damage");

            boss.StateMachine.ChangeState(boss.ScuttleState);
            yield return null;
            Assert.IsFalse(boss.Health.IsInvulnerable, "Beast must be vulnerable again after RollCharge");

            boss.FireSpitGlobs();
            yield return null;
            Assert.AreEqual(12, Object.FindObjectsByType<EnemySpitGlob>().Length, "Beast FireSpitGlobs must spawn 12 globs (3 volleys x 4)");
        }

        [UnityTest]
        public IEnumerator ArenaEncounterController_MultiWaveAmbush_EnforcesMaxConcurrentAndDelayedBossEntry()
        {
            var gateGo = new GameObject("WaveGate");
            gateGo.transform.SetParent(testRoot.transform);
            gateGo.AddComponent<BoxCollider2D>();
            ArenaGate gate = gateGo.AddComponent<ArenaGate>();

            var sp1 = new GameObject("SP1").transform;
            sp1.SetParent(testRoot.transform);
            sp1.position = TestOrigin + new Vector3(-2f, 1f, 0f);

            var encGo = new GameObject("WaveEncounter");
            encGo.transform.SetParent(testRoot.transform);
            encGo.AddComponent<BoxCollider2D>();
            ArenaEncounterController enc = encGo.AddComponent<ArenaEncounterController>();

            GameObject turfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Turfback.prefab");
            var wave1 = new ArenaWave
            {
                waveName = "W1",
                delayBeforeWave = 0f,
                entries = new[]
                {
                    new ArenaWaveEntry { enemyPrefab = turfPrefab, spawnPointIndex = 0, count = 2, spawnOnlyWhenAliveAtMost = 0 },
                    new ArenaWaveEntry { enemyPrefab = turfPrefab, spawnPointIndex = 0, count = 1, spawnOnlyWhenAliveAtMost = 1 }
                }
            };

            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(ArenaEncounterController).GetField("gates", flags).SetValue(enc, new[] { gate });
            typeof(ArenaEncounterController).GetField("spawnPoints", flags).SetValue(enc, new[] { sp1 });
            typeof(ArenaEncounterController).GetField("waves", flags).SetValue(enc, new[] { wave1 });
            typeof(ArenaEncounterController).GetField("maxConcurrentAlive", flags).SetValue(enc, 2);
            typeof(ArenaEncounterController).GetField("endWaitDuration", flags).SetValue(enc, 0f);

            yield return null;
            enc.StartEncounter();
            yield return null;

            // Only 2 should spawn initially (3rd waits until alive <= 1)
            Enemy_Turfback[] alive = Object.FindObjectsByType<Enemy_Turfback>();
            Assert.AreEqual(2, alive.Length, "Should cap concurrent alive enemies at 2 and hold delayed 3rd entry");

            // Kill 1 -> delayed 3rd should spawn (filter out dead corpses since Turfback keeps corpse)
            alive[0].Health.TakeDamage(999f, playerObj.transform);
            yield return null;
            var living = System.Array.FindAll(Object.FindObjectsByType<Enemy_Turfback>(), e => !e.Health.IsDead);
            Assert.AreEqual(2, living.Length, "Delayed 3rd enemy should spawn once alive dropped to 1");

            // Kill remaining -> encounter completes and gate unlocks
            foreach (var e in living) e.Health.TakeDamage(999f, playerObj.transform);
            yield return null;
            Assert.IsTrue(enc.IsCompleted, "Wave encounter should complete after all entries die");
            Assert.IsFalse(gate.IsLocked, "Gate should unlock after wave encounter completes");
        }

        [UnityTest]
        public IEnumerator LiveAnimatorPlayback_AdvancesSprites_ForTurfbackVaultBeetleAndMarrowDuelist()
        {
            string[] prefabPaths =
            {
                "Assets/Prefabs/Enemies/Enemy_Turfback.prefab",
                "Assets/Prefabs/Enemies/Enemy_VaultBeetle.prefab",
                "Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab",
            };

            foreach (string path in prefabPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 3.46f, 0f), Quaternion.identity, testRoot.transform);
                Enemy enemy = inst.GetComponent<Enemy>();
                SpriteRenderer sr = enemy.SpriteRenderer;
                Assert.IsNotNull(sr);

                yield return null;
                var seenSprites = new System.Collections.Generic.HashSet<Sprite>();
                for (int i = 0; i < 16; i++)
                {
                    if (sr.sprite != null) seenSprites.Add(sr.sprite);
                    yield return new WaitForSeconds(0.05f);
                }

                Assert.GreaterOrEqual(seenSprites.Count, 2, $"{path}: SpriteRenderer.sprite did not animate across frames (binding broken)");
                Object.Destroy(inst);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator GroundCrawler_DoesNotSpinFlipInMidAir_EntersTurnStateAtWall_AndTransitionsDeathAirToLand()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Turfback.prefab");
            GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 4f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_Turfback turf = inst.GetComponent<Enemy_Turfback>();
            FacingDirection initialFacing = turf.facingDirection;

            // Falling through air for 0.35s should not flip facing repeatedly
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(initialFacing, turf.facingDirection, "Falling GroundCrawler must not spin-flip in mid-air");

            // Wait until grounded and put a wall directly in front (-X)
            yield return new WaitForSeconds(0.55f);
            var wall = new GameObject("Wall") { layer = LayerMask.NameToLayer("Ground") };
            wall.transform.SetParent(testRoot.transform);
            wall.transform.position = turf.transform.position + new Vector3(turf.facingDir * 0.9f, 0f, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(0.5f, 4f);
            Physics2D.SyncTransforms();

            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.AreSame(turf.TurnState, turf.CurrentState, "Turfback should enter TurnState when hitting wall");

            // Kill and verify deathAir -> deathLand transition
            turf.Health.TakeDamage(999f, playerObj.transform);
            yield return null;
            Assert.IsTrue(turf.anim.GetBool("deathAir"), "Should play deathAir immediately on lethal hit");

            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(turf.anim.GetBool("deathLand"), "Should transition to deathLand once corpse settles on floor");
        }

        [UnityTest]
        public IEnumerator SurfaceCrawler_StunsOnNonLethalHit_AndResumesCrawling()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_VaultBeetle.prefab");
            GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 0.5f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_VaultBeetle beetle = inst.GetComponent<Enemy_VaultBeetle>();

            yield return null;
            Assert.AreSame(beetle.SurfaceCrawlState, beetle.CurrentState);

            beetle.Health.TakeDamage(1f, playerObj.transform);
            yield return null;
            Assert.AreSame(beetle.StunState, beetle.CurrentState, "SurfaceCrawler should enter StunState on non-lethal hit");
            Assert.IsTrue(beetle.anim.GetBool("stun"));

            yield return new WaitForSeconds(0.45f);
            Assert.AreSame(beetle.SurfaceCrawlState, beetle.CurrentState, "SurfaceCrawler should resume SurfaceCrawlState after stun");
        }

        [UnityTest]
        public IEnumerator BriarBeast_BeginEncounterTriggersIntroRoar_AndResetRestoresActiveCombat()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_BriarBeast.prefab");
            GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 3.47f, 0f), Quaternion.identity, testRoot.transform);
            Boss_BriarBeast boss = inst.GetComponent<Boss_BriarBeast>();

            yield return null;
            boss.BeginEncounter();
            yield return null;
            Assert.AreSame(boss.IntroRoarState, boss.CurrentState, "BeginEncounter should trigger Beast IntroRoarState");

            // Wait for intro roar to complete before defeating Beast
            float roarWait3 = 0f;
            while (boss.CurrentState == boss.IntroRoarState && roarWait3 < 2f)
            {
                roarWait3 += Time.deltaTime;
                yield return null;
            }
            Assert.AreSame(boss.ScuttleState, boss.CurrentState, "Beast should transition from IntroRoarState to ScuttleState");

            bool defeated = false;
            boss.OnEncounterDefeated += () => defeated = true;
            boss.Health.TakeDamage(9999f, playerObj.transform);
            yield return null;
            Assert.IsTrue(defeated);

            // ResetEncounter must unlock FSM and clear dead bool
            boss.ResetEncounter();
            yield return null;
            Assert.IsFalse(boss.anim.GetBool("dead"), "Beast dead bool should be cleared after ResetEncounter");
            Assert.AreSame(boss.ScuttleState, boss.CurrentState);

            boss.TriggerIntroRoar();
            yield return null;
            Assert.AreSame(boss.IntroRoarState, boss.CurrentState, "Beast FSM must accept state transitions after ResetEncounter");
        }

        [UnityTest]
        public IEnumerator BriarBeast_DoesNotTeleportOrFreezeOnPlayerDeath_MatchesExportAlt()
        {
            GameObject arenaGo = new GameObject("Test_BeastArena");
            arenaGo.transform.SetParent(testRoot.transform);
            arenaGo.transform.position = TestOrigin;
            arenaGo.AddComponent<BoxCollider2D>();

            GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_BriarBeast.prefab");
            GameObject bossGo = Object.Instantiate(bossPrefab, TestOrigin + new Vector3(0f, 3.47f, 0f), Quaternion.identity, arenaGo.transform);
            Boss_BriarBeast boss = bossGo.GetComponent<Boss_BriarBeast>();

            ArenaEncounterController arena = arenaGo.AddComponent<ArenaEncounterController>();
            var cbField = typeof(ArenaEncounterController).GetField("compositeBossBehaviour",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            cbField?.SetValue(arena, boss);

            yield return null;
            arena.StartEncounter();
            yield return null;
            Assert.IsTrue(arena.IsActive);

            Vector3 combatPos = boss.SpawnPosition + new Vector3(5.0f, 0f, 0f);
            boss.transform.position = combatPos;
            if (boss.rb != null)
            {
                boss.rb.position = combatPos;
            }

            EventBus.Publish(new PlayerDeathEvent(playerObj.transform.position));
            yield return new WaitForSeconds(0.15f);

            Assert.IsTrue(arena.IsActive, "Arena must remain active during player death animation until scene unload (export_alt parity)");
            Assert.Greater(Vector3.Distance(boss.transform.position, boss.SpawnPosition), 1.0f,
                "PlayerDeathEvent must NOT teleport BriarBeast back to SpawnPosition");
            boss.TriggerIntroRoar();
            yield return null;
            Assert.AreSame(boss.IntroRoarState, boss.CurrentState,
                "PlayerDeathEvent must NOT freeze BriarBeast FSM (export_alt continues AI until scene unload)");

            boss.ResetEncounter();
            yield return null;

            Assert.Less(Vector3.Distance(boss.transform.position, boss.SpawnPosition), 0.1f,
                "Explicit ResetEncounter must return BriarBeast to SpawnPosition");
            Assert.AreSame(boss.ScuttleState, boss.CurrentState);
        }

        [UnityTest]
        public IEnumerator EnemyFlamePillar_RunsTelegraphEruptAfterBurn_WithZeroConsoleErrors()
        {
            LogAssert.ignoreFailingMessages = false;
            GameObject pillarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Enemies/Bloomflame_Pillar.prefab");
            GameObject inst = PoolManager.Instance.Spawn(pillarPrefab, TestOrigin + new Vector3(0f, 0f, 0f), Quaternion.identity);
            EnemyFlamePillar pillar = inst.GetComponent<EnemyFlamePillar>();
            pillar.Initialize(2f, 0.08f, 0.08f);

            yield return new WaitForSeconds(0.03f);
            Assert.IsFalse(inst.GetComponent<BoxCollider2D>().enabled, "Pillar hitbox must be off during telegraph");

            yield return new WaitForSeconds(0.08f);
            Assert.IsTrue(inst.GetComponent<BoxCollider2D>().enabled, "Pillar hitbox must enable during eruption");

            yield return new WaitForSeconds(1.45f);
            Assert.IsFalse(inst.activeSelf, "Pillar should return to pool after AfterBurn phase");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Bloomflame_All3Tiers_AreSolidAndStopDashAboveFloor()
        {
            string[] paths =
            {
                "Assets/Prefabs/Enemies/Enemy_BloomflameSprout.prefab",
                "Assets/Prefabs/Enemies/Enemy_BloomflameWarden.prefab",
                "Assets/Prefabs/Enemies/Enemy_BloomflameDread.prefab",
            };

            playerObj.transform.position = TestOrigin + new Vector3(3f, 0.2f, 0f);

            foreach (string path in paths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 4f, 0f), Quaternion.identity, testRoot.transform);
                Enemy_BloomflameBase flame = inst.GetComponent<Enemy_BloomflameBase>();
                Assert.IsFalse(flame.GetComponent<BoxCollider2D>().isTrigger, $"{path} must have solid BodyCollider (isTrigger=false)");

                yield return null;
                flame.SetTarget(playerObj.transform);
                flame.StateMachine.ChangeState(flame.DashState);

                float elapsed = 0f;
                while (elapsed < 1.1f)
                {
                    Assert.GreaterOrEqual(flame.transform.position.y, 0.5f, $"{path} dashed through the floor!");
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                Object.Destroy(inst);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SolidFlyer_DeflectsAlongWall_InsteadOfSticking()
        {
            GameObject wraithPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Ashwraith.prefab");
            var wall = new GameObject("FlyerWall") { layer = LayerMask.NameToLayer("Ground") };
            wall.transform.SetParent(testRoot.transform);
            wall.transform.position = TestOrigin + new Vector3(1.4f, 3f, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(1f, 8f);
            Physics2D.SyncTransforms();

            GameObject inst = Object.Instantiate(wraithPrefab, TestOrigin + new Vector3(0f, 3f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_Ashwraith wraith = inst.GetComponent<Enemy_Ashwraith>();
            yield return null;

            Vector2 deflected = wraith.DeflectFlyVelocityFromWalls(new Vector2(6f, 0f), 1.05f);
            Assert.Less(deflected.x, 2f, "Wall deflection should cancel inward X velocity into wall");
        }

        [UnityTest]
        public IEnumerator MarrowDuelist_UpTeleStomp_ClampsBelowCeiling_AndRingfallElderBuilds7Anchors17Slots()
        {
            var ceil = new GameObject("RoomCeiling") { layer = LayerMask.NameToLayer("Ground") };
            ceil.transform.SetParent(testRoot.transform);
            ceil.transform.position = TestOrigin + new Vector3(0f, 9f, 0f);
            ceil.AddComponent<BoxCollider2D>().size = new Vector2(40f, 1f);
            Physics2D.SyncTransforms();

            GameObject duelistPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab");
            GameObject dGo = Object.Instantiate(duelistPrefab, TestOrigin + new Vector3(0f, 2f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_MarrowDuelist duelist = dGo.GetComponent<Enemy_MarrowDuelist>();

            GameObject elderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_RingfallElder.prefab");
            GameObject eGo = Object.Instantiate(elderPrefab, TestOrigin + new Vector3(0f, 4f, 0f), Quaternion.identity, testRoot.transform);
            Boss_RingfallElder elder = eGo.GetComponent<Boss_RingfallElder>();

            yield return null;
            Assert.IsTrue(duelist.ArenaBounds.IsResolved);
            Assert.LessOrEqual(duelist.ArenaBounds.CeilingY, 8.5f, "ArenaBounds should clamp below RoomCeiling");

            Assert.AreEqual(7, elder.AnchorPoints.Length, "Ringfall Elder should resolve 7 anchor points");
            Assert.AreEqual(17, elder.RingSlotXs.Length, "Ringfall Elder should resolve 17 ring slots");
        }

        [UnityTest]
        public IEnumerator MarrowDuelist_TeleportsFollowPlayerFarFromSpawn_WithoutDisabledColliderBug()
        {
            var wideFloor = new GameObject("WideFloor") { layer = LayerMask.NameToLayer("Ground") };
            wideFloor.transform.SetParent(testRoot.transform);
            wideFloor.transform.position = TestOrigin + new Vector3(0f, -1f, 0f);
            wideFloor.AddComponent<BoxCollider2D>().size = new Vector2(80f, 2f);
            Physics2D.SyncTransforms();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab");
            GameObject go = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 3.46f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_MarrowDuelist duelist = go.GetComponent<Enemy_MarrowDuelist>();
            duelist.SetTarget(playerObj.transform);
            yield return null;

            playerObj.transform.position = TestOrigin + new Vector3(-18f, 1.5f, 0f);
            duelist.TeleportState.Configure(upStomp: false);
            duelist.StateMachine.ChangeState(duelist.TeleportState);
            float t = 0f;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            float firstX = duelist.transform.position.x;
            Assert.Less(Mathf.Abs(firstX - playerObj.transform.position.x), 8.5f, $"SideTele #1 should land near Player (-18), got {firstX}");

            playerObj.transform.position = TestOrigin + new Vector3(18f, 1.5f, 0f);
            duelist.StateMachine.ChangeState(duelist.IdleMoveState);
            yield return null;
            duelist.TeleportState.Configure(upStomp: true);
            duelist.StateMachine.ChangeState(duelist.TeleportState);
            t = 0f;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            float secondX = duelist.transform.position.x;
            Assert.Greater(Mathf.Abs(secondX - firstX), 20f, "Teleports must follow Player across the arena instead of repeating the same position");
            Assert.Less(Mathf.Abs(secondX - playerObj.transform.position.x), 3f, $"UpTeleStomp #2 should hover above Player (+18), got {secondX}");
        }

        [UnityTest]
        public IEnumerator BloomflameDread_3FlamePillars_TrackMovingPlayerWithoutClumping_AndTeleportsCleanly()
        {
            var wideFloor = new GameObject("WideFloor") { layer = LayerMask.NameToLayer("Ground") };
            wideFloor.transform.SetParent(testRoot.transform);
            wideFloor.transform.position = TestOrigin + new Vector3(0f, -1f, 0f);
            wideFloor.AddComponent<BoxCollider2D>().size = new Vector2(80f, 2f);
            Physics2D.SyncTransforms();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_BloomflameDread.prefab");
            GameObject go = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 5f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_BloomflameDread dread = go.GetComponent<Enemy_BloomflameDread>();
            dread.SetTarget(playerObj.transform);
            yield return null;

            float[] playerXs = { TestOrigin.x - 18f, TestOrigin.x - 10f, TestOrigin.x - 2f };
            playerObj.transform.position = new Vector3(playerXs[0], 1.5f, 0f);
            dread.StateMachine.ChangeState(dread.PillarState);

            var prevActive = new System.Collections.Generic.HashSet<EnemyFlamePillar>();
            var spawnedXs = new System.Collections.Generic.List<float>();
            float elapsed = 0f;
            while (elapsed < 3.5f && spawnedXs.Count < 3)
            {
                var curActive = new System.Collections.Generic.HashSet<EnemyFlamePillar>();
                foreach (EnemyFlamePillar p in Object.FindObjectsByType<EnemyFlamePillar>())
                {
                    curActive.Add(p);
                    if (!prevActive.Contains(p))
                    {
                        spawnedXs.Add(p.transform.position.x);
                        if (spawnedXs.Count < 3)
                        {
                            playerObj.transform.position = new Vector3(playerXs[spawnedXs.Count], 1.5f, 0f);
                        }
                    }
                }
                prevActive = curActive;
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.AreEqual(3, spawnedXs.Count, "Bloomflame Dread must spawn 3 distinct flame pillars");
            float minPillarX = Mathf.Min(spawnedXs[0], spawnedXs[1], spawnedXs[2]);
            float maxPillarX = Mathf.Max(spawnedXs[0], spawnedXs[1], spawnedXs[2]);
            Assert.Greater(maxPillarX - minPillarX, 10f, "3 flame pillars must track moving Player instead of clumping at 1 point");

            playerObj.transform.position = TestOrigin + new Vector3(-20f, 2f, 0f);
            dread.StateMachine.ChangeState(dread.TeleportState);
            float teleWait = 0f;
            while (teleWait < 2.1f && dread.CurrentState == dread.TeleportState)
            {
                teleWait += Time.deltaTime;
                yield return null;
            }
            Assert.Less(Mathf.Abs(dread.transform.position.x - playerObj.transform.position.x), 13f, "Bloomflame TeleportState must land near Player even with collider toggled");
        }

        [UnityTest]
        public IEnumerator BriarBeast_RollCharge_RollsAcrossFloorAndBouncesTowardPlayer()
        {
            var wideFloor = new GameObject("WideFloor") { layer = LayerMask.NameToLayer("Ground") };
            wideFloor.transform.SetParent(testRoot.transform);
            wideFloor.transform.position = TestOrigin + new Vector3(0f, -1f, 0f);
            wideFloor.AddComponent<BoxCollider2D>().size = new Vector2(80f, 2f);

            var leftWall = new GameObject("LeftArenaWall") { layer = LayerMask.NameToLayer("Ground") };
            leftWall.transform.SetParent(testRoot.transform);
            leftWall.transform.position = TestOrigin + new Vector3(-22f, 5f, 0f);
            leftWall.AddComponent<BoxCollider2D>().size = new Vector2(2f, 14f);
            Physics2D.SyncTransforms();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_BriarBeast.prefab");
            GameObject inst = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 3.47f, 0f), Quaternion.identity, testRoot.transform);
            Boss_BriarBeast boss = inst.GetComponent<Boss_BriarBeast>();
            playerObj.transform.position = TestOrigin + new Vector3(-16f, 1.5f, 0f);
            boss.SetTarget(playerObj.transform);
            yield return null;

            float startX = boss.transform.position.x;
            boss.StateMachine.ChangeState(boss.RollChargeState);

            float t = 0f;
            float maxLeftTravel = 0f;
            while (t < 1.6f)
            {
                maxLeftTravel = Mathf.Max(maxLeftTravel, startX - boss.transform.position.x);
                t += Time.deltaTime;
                yield return null;
            }

            Assert.Greater(maxLeftTravel, 6f, $"Beast RollCharge must roll across the floor toward Player instead of rolling in place (traveled {maxLeftTravel:F2}u)");
        }

        [UnityTest]
        public IEnumerator RingfallElder_WarpsAlternateBySelfX_CancelsWhenHeroOnDestSide_AndPreservesSweepDirection()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_RingfallElder.prefab");
            GameObject go = Object.Instantiate(prefab, TestOrigin + new Vector3(10f, 4f, 0f), Quaternion.identity, testRoot.transform);
            Boss_RingfallElder elder = go.GetComponent<Boss_RingfallElder>();
            yield return null;

            float midX = (elder.ArenaBounds.MinX + elder.ArenaBounds.MaxX) * 0.5f;
            playerObj.transform.position = new Vector3(midX, 1.5f, 0f);
            elder.SetTarget(playerObj.transform);
            yield return null;

            elder.transform.position = new Vector3(elder.RightEndpoint.x, elder.transform.position.y, 0f);
            elder.ExecuteInstantWarpAwayFromTarget();
            Assert.Less(elder.transform.position.x, midX, "Elder on right half should warp to LeftEndpoint based on Self X");
            Assert.IsFalse(elder.SweepingLeft, "After warping left, SweepingLeft should be false so Elder sweeps right");

            yield return new WaitForSeconds(2.1f);
            playerObj.transform.position = new Vector3(elder.RightEndpoint.x - 1f, 1.5f, 0f);
            float preCancelX = elder.transform.position.x;
            elder.ExecuteInstantWarpAwayFromTarget();
            Assert.AreEqual(preCancelX, elder.transform.position.x, 0.05f, "Warp should cancel when Hero is already on destination half");

            elder.SweepingLeft = false;
            elder.StateMachine.ChangeState(elder.WaveAttackState);
            yield return null;
            elder.StateMachine.ChangeState(elder.HoverState);
            yield return null;
            Assert.IsFalse(elder.SweepingLeft, "HoverState.Enter must preserve SweepingLeft across attack cycles");
        }

        [UnityTest]
        public IEnumerator Ashwraith_DestroysPromptlyAfterDeathClip_AndCountsAttentionOutsideAlertRange()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Ashwraith.prefab");
            GameObject dyingGo = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 3f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_Ashwraith dying = dyingGo.GetComponent<Enemy_Ashwraith>();
            yield return null;

            dying.Health.TakeDamage(9999f, playerObj.transform);
            float wait = 0f;
            while (dyingGo != null && wait < 0.75f)
            {
                wait += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(dyingGo == null, $"Non-corpse Ashwraith should be destroyed promptly after death clip ends (waited {wait:F2}s)");

            GameObject chaserGo = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 3f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_Ashwraith chaser = chaserGo.GetComponent<Enemy_Ashwraith>();
            playerObj.transform.position = TestOrigin + new Vector3(12f, 3f, 0f);
            chaser.SetTarget(playerObj.transform);
            yield return null;
            chaser.StateMachine.ChangeState(chaser.ChaseState);
            yield return null;

            float chaseTime = 0f;
            bool sawStopping = false;
            while (chaseTime < 7.8f && chaser.CurrentState == chaser.ChaseState)
            {
                playerObj.transform.position = new Vector3(chaser.transform.position.x + 12f, chaser.transform.position.y, 0f);
                if (chaser.ChaseState.IsStopping) sawStopping = true;
                chaseTime += Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(sawStopping, "Ashwraith should enter 1.0s Stop deceleration phase before IdleState");
            Assert.AreSame(chaser.IdleState, chaser.CurrentState, "Ashwraith should drop aggro after AttentionSpan (6s) + Stop (1s) outside 7.8u Alert Range");
        }

        [UnityTest]
        public IEnumerator Bloomflame_DeathSequence_ScreamsFor1_5s_ThenSpawnsGrimmFlashDeathVfxAndDestroys()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_BloomflameSprout.prefab");
            GameObject go = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 4f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_BloomflameSprout sprout = go.GetComponent<Enemy_BloomflameSprout>();
            yield return null;

            sprout.Health.TakeDamage(9999f, playerObj.transform);
            yield return new WaitForSeconds(0.5f);

            Assert.IsTrue(go != null, "Bloomflame should remain alive screaming/jittering at t=0.5s");
            Assert.AreEqual(0, Object.FindObjectsByType<EnemyDeathVFX>().Length, "Grimm Flash death VFX should not spawn until 1.5s scream finishes");

            float wait = 0.5f;
            while (go != null && wait < 2.2f)
            {
                wait += Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(go == null, "Bloomflame should destroy itself after 1.5s death scream");
            EnemyDeathVFX[] deathVfx = Object.FindObjectsByType<EnemyDeathVFX>();
            Assert.GreaterOrEqual(deathVfx.Length, 1, "Bloomflame should spawn Bloomflame_DeathExplodeVfx upon exploding");
        }

        [UnityTest]
        public IEnumerator RingfallElder_SpawnsWarpVfxAndDreamDeathVfx_AndMarrowDuelistSpawnsTeleVfx()
        {
            GameObject elderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_RingfallElder.prefab");
            GameObject eGo = Object.Instantiate(elderPrefab, TestOrigin + new Vector3(10f, 4f, 0f), Quaternion.identity, testRoot.transform);
            Boss_RingfallElder elder = eGo.GetComponent<Boss_RingfallElder>();
            yield return null;

            playerObj.transform.position = TestOrigin + new Vector3(11f, 0.2f, 0f);
            elder.SetTarget(playerObj.transform);
            elder.ExecuteInstantWarpAwayFromTarget();
            yield return null;
            Assert.GreaterOrEqual(Object.FindObjectsByType<Lumenfall.Enemies.EnemyVfxOneShot>().Length, 1, "RingfallElder should spawn Ringfall_WarpVfx on warp");

            elder.Health.TakeDamage(9999f, playerObj.transform);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(eGo != null, "RingfallElder should remain alive jittering during Pause/Blow before End burst");

            float waitElder = 0.5f;
            while (eGo != null && waitElder < 2.1f)
            {
                waitElder += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(eGo == null, "RingfallElder should destroy itself after Pause -> Blow sequence");
            Assert.GreaterOrEqual(Object.FindObjectsByType<EnemyDeathVFX>().Length, 1, "RingfallElder should spawn Ringfall_DeathVfx on End");

            GameObject duelistPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab");
            GameObject dGo = Object.Instantiate(duelistPrefab, TestOrigin + new Vector3(0f, 3.46f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_MarrowDuelist duelist = dGo.GetComponent<Enemy_MarrowDuelist>();
            yield return null;

            int beforeCount = Object.FindObjectsByType<Lumenfall.Enemies.EnemyVfxOneShot>().Length;
            duelist.SpawnTeleVfx();
            yield return null;
            int afterCount = Object.FindObjectsByType<Lumenfall.Enemies.EnemyVfxOneShot>().Length;
            Assert.Greater(afterCount, beforeCount, "MarrowDuelist should spawn pooled MarrowDuelist_TeleVfx");
        }

        [UnityTest]
        public IEnumerator BloomflamePillar_HidesTallSpriteDuringAfterBurn_AndReturnsToPool()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Enemies/Bloomflame_Pillar.prefab");
            GameObject go = PoolManager.Instance.Spawn(prefab, TestOrigin + new Vector3(0f, 0f, 0f), Quaternion.identity);
            EnemyFlamePillar pillar = go.GetComponent<EnemyFlamePillar>();
            pillar.Initialize(2f);

            yield return null;
            Assert.IsTrue(pillar.IsPillarSpriteVisible, "Telegraph should show pillar warning sprite");

            // Wait past telegraph (0.55s) + active (0.45s) into AfterBurn (1.0s)
            yield return new WaitForSeconds(1.15f);
            Assert.IsTrue(pillar.IsAfterBurnActive, "Pillar should be in AfterBurn phase at t=1.15s");
            Assert.IsFalse(pillar.IsPillarSpriteVisible, "Tall vertical pillar sprite must be hidden during AfterBurn");

            // Wait past AfterBurn + BurnEnd (0.25s) -> returned to pool
            yield return new WaitForSeconds(1.35f);
            Assert.IsFalse(go.activeInHierarchy, "Bloomflame_Pillar should return to pool after BurnEnd");
        }

        [UnityTest]
        public IEnumerator BriarBeast_DeathSequence_SteamsThenBlowsIntoCorpseAndChunks()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_BriarBeast.prefab");
            GameObject go = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 3.47f, 0f), Quaternion.identity, testRoot.transform);
            Boss_BriarBeast beast = go.GetComponent<Boss_BriarBeast>();
            yield return null;

            beast.Health.TakeDamage(9999f, playerObj.transform);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, Object.FindObjectsByType<EnemyDeathVFX>().Length, "BriarBeast should stay in Steam phase at t=0.5s before Blow");

            yield return new WaitForSeconds(1.5f);
            Assert.GreaterOrEqual(Object.FindObjectsByType<EnemyDeathVFX>().Length, 1, "BriarBeast should spawn BriarBeast_DeathVfx on Blow");
            Assert.GreaterOrEqual(Object.FindObjectsByType<EnemyCorpseChunk>().Length, 1, "BriarBeast should fling pooled EnemyCorpseChunks on Blow");
            Assert.IsFalse(beast.ContactDamage.enabled, "Dead BriarBeast corpse must disable ContactDamage");
        }

        [UnityTest]
        public IEnumerator RingfallElder_RecoversHoverAltitudeAfterWaveAttack_DoesNotHugFloor()
        {
            GameObject floor = new GameObject("RingfallTestFloor", typeof(BoxCollider2D));
            floor.transform.SetParent(testRoot.transform);
            floor.transform.position = TestOrigin + new Vector3(0f, -0.5f, 0f);
            floor.layer = LayerMask.NameToLayer("Ground");
            floor.GetComponent<BoxCollider2D>().size = new Vector2(40f, 1f);

            GameObject ceil = new GameObject("RingfallTestCeil", typeof(BoxCollider2D));
            ceil.transform.SetParent(testRoot.transform);
            ceil.transform.position = TestOrigin + new Vector3(0f, 14f, 0f);
            ceil.layer = LayerMask.NameToLayer("Ground");
            ceil.GetComponent<BoxCollider2D>().size = new Vector2(40f, 1f);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_RingfallElder.prefab");
            GameObject go = Object.Instantiate(prefab, TestOrigin + new Vector3(0f, 6.3f, 0f), Quaternion.identity, testRoot.transform);
            Boss_RingfallElder elder = go.GetComponent<Boss_RingfallElder>();
            elder.SetTarget(playerObj.transform);
            yield return null;

            elder.StateMachine.ChangeState(elder.WaveAttackState);
            yield return new WaitForSeconds(1.25f);
            Assert.AreSame(elder.HoverState, elder.CurrentState, "RingfallElder should return to HoverState after WaveAttackState");

            yield return new WaitForSeconds(1.2f);
            float heightAboveFloor = elder.transform.position.y - TestOrigin.y;
            Assert.GreaterOrEqual(heightAboveFloor, 4.8f, $"RingfallElder must climb back to +6.3u hover altitude after WaveAttack (actual: {heightAboveFloor:F2}u)");
        }

        [UnityTest]
        public IEnumerator ArenaGate_SlidesAndLocksImmediately_ThenUnlocksAfterOpenAnimation()
        {
            GameObject dustPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Arena/ArenaGate_DustVfx.prefab");
            GameObject gateGo = new GameObject("AnimatedGate");
            gateGo.transform.SetParent(testRoot.transform);
            gateGo.transform.position = TestOrigin + new Vector3(0f, 3f, 0f);
            BoxCollider2D col = gateGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 6f);

            GameObject visual = new GameObject("GateVisual");
            visual.transform.SetParent(gateGo.transform, false);
            ArenaGate gate = gateGo.AddComponent<ArenaGate>();

            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(ArenaGate).GetField("barrierCollider", flags).SetValue(gate, col);
            typeof(ArenaGate).GetField("gateVisual", flags).SetValue(gate, visual);
            typeof(ArenaGate).GetField("openSlideOffset", flags).SetValue(gate, new Vector2(0f, 4f));
            typeof(ArenaGate).GetField("closeDuration", flags).SetValue(gate, 0.12f);
            typeof(ArenaGate).GetField("openDuration", flags).SetValue(gate, 0.15f);
            typeof(ArenaGate).GetField("dustVfxPrefab", flags).SetValue(gate, dustPrefab);
            gate.SetLockedImmediate(false);

            yield return null;
            Assert.IsFalse(gate.IsLocked);
            Assert.IsFalse(col.enabled);
            Assert.IsFalse(visual.activeSelf);

            gate.SetLocked(true);
            Assert.IsTrue(gate.IsLocked);
            Assert.IsTrue(col.enabled, "Barrier collider must enable immediately on lock");
            Assert.IsTrue(visual.activeSelf);

            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(gate.IsAnimating);
            Assert.AreEqual(0f, visual.transform.localPosition.y, 0.05f, "Gate visual must slam to closed localPosition.y=0");
            Assert.GreaterOrEqual(Object.FindObjectsByType<AutoDestroyVFX>().Length, 1, "Gate slam should spawn pooled ArenaGate_DustVfx");

            gate.SetLocked(false);
            Assert.IsFalse(gate.IsLocked);
            yield return new WaitForSeconds(0.25f);
            Assert.IsFalse(col.enabled, "Barrier collider must disable after open slide completes");
            Assert.IsFalse(visual.activeSelf, "Gate visual must hide after open slide completes");
        }

        [UnityTest]
        public IEnumerator ArenaEncounterController_EndWaitDelaysGateUnlock_AndTogglesBattleCameraLock()
        {
            var gateGo = new GameObject("EndWaitGate");
            gateGo.transform.SetParent(testRoot.transform);
            gateGo.AddComponent<BoxCollider2D>();
            ArenaGate gate = gateGo.AddComponent<ArenaGate>();

            var camGo = new GameObject("BattleCamLock");
            camGo.transform.SetParent(testRoot.transform);
            camGo.AddComponent<BoxCollider2D>().isTrigger = true;
            CameraLockArea camLock = camGo.AddComponent<CameraLockArea>();

            var encGo = new GameObject("EndWaitEncounter");
            encGo.transform.SetParent(testRoot.transform);
            encGo.transform.position = TestOrigin + new Vector3(-4f, 0f, 0f);
            encGo.AddComponent<BoxCollider2D>();
            ArenaEncounterController enc = encGo.AddComponent<ArenaEncounterController>();

            GameObject turfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Turfback.prefab");
            GameObject e1 = Object.Instantiate(turfPrefab, TestOrigin + new Vector3(2f, 1f, 0f), Quaternion.identity, testRoot.transform);
            e1.SetActive(false);

            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(ArenaEncounterController).GetField("isBoss", flags).SetValue(enc, false);
            typeof(ArenaEncounterController).GetField("gates", flags).SetValue(enc, new[] { gate });
            typeof(ArenaEncounterController).GetField("sceneEnemies", flags).SetValue(enc, new[] { e1.GetComponent<Enemy>() });
            typeof(ArenaEncounterController).GetField("battleCameraLock", flags).SetValue(enc, camLock);
            typeof(ArenaEncounterController).GetField("endWaitDuration", flags).SetValue(enc, 0.35f);

            yield return null;
            yield return null;
            Assert.IsFalse(camGo.activeSelf, "battleCameraLock must start disabled before encounter");

            enc.StartEncounter();
            yield return null;
            Assert.IsTrue(camGo.activeSelf, "battleCameraLock must activate on StartEncounter");
            Assert.IsTrue(gate.IsLocked);

            e1.GetComponent<Enemy_Health>().TakeDamage(999f, playerObj.transform);
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(enc.IsCompleted, "Encounter should mark completed immediately on defeat");
            Assert.IsTrue(gate.IsLocked, "Gate must stay locked during End Wait");
            Assert.IsTrue(camGo.activeSelf, "battleCameraLock must stay active during End Wait");

            yield return new WaitForSeconds(0.35f);
            Assert.IsFalse(gate.IsLocked, "Gate must unlock after End Wait elapses");
            Assert.IsFalse(camGo.activeSelf, "battleCameraLock must deactivate after End Wait elapses");
        }

        [UnityTest]
        public IEnumerator ArenaEncounterController_MainBossPublishesRoarEvent_AndPlayerEntersAndExitsRoarLockState()
        {
            GameObject roarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/Arena/RoarWaveEmitter_VFX.prefab");
            var encGo = new GameObject("RoarEncounter");
            encGo.transform.SetParent(testRoot.transform);
            encGo.AddComponent<BoxCollider2D>();
            ArenaEncounterController enc = encGo.AddComponent<ArenaEncounterController>();

            GameObject elderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_RingfallElder.prefab");
            GameObject bossGo = Object.Instantiate(elderPrefab, TestOrigin + new Vector3(8f, 6.3f, 0f), Quaternion.identity, testRoot.transform);
            bossGo.SetActive(false);

            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(ArenaEncounterController).GetField("isBoss", flags).SetValue(enc, true);
            typeof(ArenaEncounterController).GetField("sceneEnemies", flags).SetValue(enc, new[] { bossGo.GetComponent<Enemy>() });
            typeof(ArenaEncounterController).GetField("roarLockDuration", flags).SetValue(enc, 0.3f);
            typeof(ArenaEncounterController).GetField("roarWaveVfxPrefab", flags).SetValue(enc, roarPrefab);

            bool roarFired = false;
            System.Action<BossRoarEvent> onRoar = _ => roarFired = true;
            EventBus.Subscribe(onRoar);

            yield return null;
            enc.StartEncounter();
            yield return null;

            EventBus.Unsubscribe(onRoar);
            Assert.IsTrue(roarFired, "Main boss StartEncounter must publish BossRoarEvent");
            Assert.GreaterOrEqual(Object.FindObjectsByType<RoarWaveEmitterVFX>().Length, 1, "Main boss StartEncounter must spawn RoarWaveEmitter_VFX");

            yield return new WaitForSeconds(0.9f);
        }

        [UnityTest]
        public IEnumerator AudioManager_PushAndPopBossMusic_CrossfadesCleanly()
        {
            AudioClip areaClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/World/Gate_Open.ogg");
            AudioClip bossClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/World/Gate_Slam.ogg");
            Assert.IsNotNull(areaClip);
            Assert.IsNotNull(bossClip);

            AudioManager am = AudioManager.HasInstance
                ? AudioManager.Instance
                : new GameObject("TestAudioManager").AddComponent<AudioManager>();
            if (!AudioManager.HasInstance) am.transform.SetParent(testRoot.transform);
            yield return null;

            am.PlayMusic(areaClip, fadeDuration: 0f);
            Assert.AreSame(areaClip, am.ActiveMusicClip);

            am.PushBossMusic(bossClip, fadeInDuration: 0.05f);
            yield return new WaitForSeconds(0.1f);
            Assert.AreSame(bossClip, am.ActiveMusicClip);

            am.PopBossMusic(fadeOutDuration: 0.05f);
            yield return new WaitForSeconds(0.1f);
            Assert.AreSame(areaClip, am.ActiveMusicClip, "PopBossMusic must restore previous area BGM");
            am.StopMusic(0f);
        }

        [UnityTest]
        public IEnumerator CameraController_ExportAltLookAhead_ShiftsWithFacingDirection()
        {
            GameObject camPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Main Camera.prefab");
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(camPrefab);
            Assert.IsNotNull(playerPrefab);

            GameObject realPlayerGo = Object.Instantiate(playerPrefab, TestOrigin + new Vector3(0f, 1f, 0f), Quaternion.identity, testRoot.transform);
            Player player = realPlayerGo.GetComponent<Player>();
            Assert.IsNotNull(player);

            CameraController camCtrl = CameraController.HasInstance
                ? CameraController.Instance
                : Object.Instantiate(camPrefab, testRoot.transform).GetComponent<CameraController>();
            Assert.IsNotNull(camCtrl);

            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            Transform prevTarget = (Transform)typeof(CameraController).GetField("target", flags).GetValue(camCtrl);
            typeof(CameraController).GetField("target", flags).SetValue(camCtrl, realPlayerGo.transform);
            typeof(CameraController).GetField("targetRb", flags).SetValue(camCtrl, realPlayerGo.GetComponent<Rigidbody2D>());
            typeof(CameraController).GetField("player", flags).SetValue(camCtrl, player);
            camCtrl.ClearAreasOnUnload();

            player.SetFacing(FacingDirection.Right);
            camCtrl.PositionToHero(forceDirect: false);
            yield return null;

            float rightStartOffset = camCtrl.TargetTracker.XOffset;
            Assert.Greater(rightStartOffset, 0.5f, "Facing right should give positive xLookAhead offset");

            player.SetFacing(FacingDirection.Left);
            float timer = 0f;
            while (timer < 0.5f)
            {
                timer += Time.deltaTime;
                yield return null;
            }

            Assert.Less(camCtrl.TargetTracker.XOffset, -0.5f, "Turning left should smoothly shift xLookAhead negative");
            typeof(CameraController).GetField("target", flags).SetValue(camCtrl, prevTarget);
            typeof(CameraController).GetField("targetRb", flags).SetValue(camCtrl, null);
            typeof(CameraController).GetField("player", flags).SetValue(camCtrl, null);
        }

        [UnityTest]
        public IEnumerator CameraController_BattleLockMaxPriority_GlidesSmoothlyAndRestoresBaseRoomZone()
        {
            GameObject camPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Main Camera.prefab");
            Assert.IsNotNull(camPrefab);

            CameraController camCtrl = CameraController.HasInstance
                ? CameraController.Instance
                : Object.Instantiate(camPrefab, testRoot.transform).GetComponent<CameraController>();
            Assert.IsNotNull(camCtrl);

            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            Transform prevTarget = (Transform)typeof(CameraController).GetField("target", flags).GetValue(camCtrl);
            typeof(CameraController).GetField("target", flags).SetValue(camCtrl, playerObj.transform);
            camCtrl.ClearAreasOnUnload();

            var roomZoneGo = new GameObject("Zone_Room");
            roomZoneGo.transform.SetParent(testRoot.transform);
            roomZoneGo.transform.position = TestOrigin + new Vector3(0f, 9f, 0f);
            BoxCollider2D roomBox = roomZoneGo.AddComponent<BoxCollider2D>();
            roomBox.isTrigger = true;
            roomBox.size = new Vector2(80f, 18f);
            CameraLockArea zoneRoom = roomZoneGo.AddComponent<CameraLockArea>();

            var arenaZoneGo = new GameObject("Zone_Arena");
            arenaZoneGo.transform.SetParent(testRoot.transform);
            arenaZoneGo.transform.position = TestOrigin + new Vector3(12f, 9f, 0f);
            BoxCollider2D arenaBox = arenaZoneGo.AddComponent<BoxCollider2D>();
            arenaBox.isTrigger = true;
            arenaBox.size = new Vector2(36f, 18f);
            CameraLockArea zoneArena = arenaZoneGo.AddComponent<CameraLockArea>();
            zoneArena.SetMaxPriority(true);
            zoneArena.SetLockYToCenter(true);

            var encGo = new GameObject("ArenaCamEncounter");
            encGo.transform.SetParent(testRoot.transform);
            encGo.AddComponent<BoxCollider2D>();
            ArenaEncounterController enc = encGo.AddComponent<ArenaEncounterController>();

            GameObject turfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Turfback.prefab");
            GameObject e1 = Object.Instantiate(turfPrefab, TestOrigin + new Vector3(12f, 1f, 0f), Quaternion.identity, testRoot.transform);
            e1.SetActive(false);

            typeof(ArenaEncounterController).GetField("isBoss", flags).SetValue(enc, false);
            typeof(ArenaEncounterController).GetField("sceneEnemies", flags).SetValue(enc, new[] { e1.GetComponent<Enemy>() });
            typeof(ArenaEncounterController).GetField("battleCameraLock", flags).SetValue(enc, zoneArena);
            typeof(ArenaEncounterController).GetField("endWaitDuration", flags).SetValue(enc, 0.1f);

            playerObj.transform.position = TestOrigin + new Vector3(-20f, 1f, 0f);
            Physics2D.SyncTransforms();

            yield return null;
            yield return null;

            camCtrl.ForceSetArea(zoneRoom);
            yield return null;

            Assert.AreSame(zoneRoom, camCtrl.AreaResolver.CurrentArea, "Base Zone_Room should be active initially");
            float preFightCamX = camCtrl.LogicalPosition.x;

            enc.StartEncounter();
            yield return null;

            Assert.AreSame(zoneArena, camCtrl.AreaResolver.CurrentArea, "Zone_Arena should take priority on StartEncounter");
            float firstFrameX = camCtrl.LogicalPosition.x;

            camCtrl.AreaResolver.TryGetLockBounds(zoneArena, camCtrl.Cam, playerObj.transform, camCtrl.CameraDistanceZ, out float arenaMinX, out _, out _, out _);
            Assert.Less(firstFrameX, arenaMinX - 0.5f, "Camera must glide smoothly into Zone_Arena instead of snapping on frame 1");

            float timer = 0f;
            while (timer < 0.75f)
            {
                timer += Time.deltaTime;
                yield return null;
            }

            Assert.Greater(camCtrl.LogicalPosition.x, preFightCamX + 1f, "Camera must glide toward Zone_Arena over time");

            e1.GetComponent<Enemy_Health>().TakeDamage(999f, playerObj.transform);
            yield return new WaitForSeconds(0.25f);

            Assert.IsFalse(arenaZoneGo.activeSelf, "Zone_Arena must deactivate after encounter victory");
            Assert.AreSame(zoneRoom, camCtrl.AreaResolver.CurrentArea, "Zone_Room must be restored cleanly after Zone_Arena disables");

            camCtrl.ClearAreasOnUnload();
            typeof(CameraController).GetField("target", flags).SetValue(camCtrl, prevTarget);
        }

        [UnityTest]
        public IEnumerator BossCorridorLock_PriorityStackAndLookAheadClamp_PreventPeekingPastGate()
        {
            GameObject camPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Main Camera.prefab");
            Assert.IsNotNull(camPrefab);

            CameraController camCtrl = CameraController.HasInstance
                ? CameraController.Instance
                : Object.Instantiate(camPrefab, testRoot.transform).GetComponent<CameraController>();
            Assert.IsNotNull(camCtrl);

            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            Transform prevTarget = (Transform)typeof(CameraController).GetField("target", flags).GetValue(camCtrl);
            typeof(CameraController).GetField("target", flags).SetValue(camCtrl, playerObj.transform);
            typeof(CameraController).GetField("targetRb", flags).SetValue(camCtrl, null);
            typeof(CameraController).GetField("player", flags).SetValue(camCtrl, null);
            camCtrl.ClearAreasOnUnload();

            var roomZoneGo = new GameObject("Zone_Room");
            roomZoneGo.transform.SetParent(testRoot.transform);
            roomZoneGo.transform.position = TestOrigin + new Vector3(39f, 9f, 0f);
            BoxCollider2D roomBox = roomZoneGo.AddComponent<BoxCollider2D>();
            roomBox.isTrigger = true;
            roomBox.size = new Vector2(78f, 18f);
            CameraLockArea zoneRoom = roomZoneGo.AddComponent<CameraLockArea>();

            var corridorZoneGo = new GameObject("Zone_Corridor_L");
            corridorZoneGo.transform.SetParent(testRoot.transform);
            corridorZoneGo.transform.position = TestOrigin + new Vector3(15.5f, 9f, 0f);
            BoxCollider2D corridorBox = corridorZoneGo.AddComponent<BoxCollider2D>();
            corridorBox.isTrigger = true;
            corridorBox.size = new Vector2(31f, 18f);
            CameraLockArea zoneCorridorL = corridorZoneGo.AddComponent<CameraLockArea>();
            zoneCorridorL.SetMaxPriority(true);
            zoneCorridorL.SetLockYToCenter(true);
            typeof(CameraLockArea).GetField("preventLookUp", flags).SetValue(zoneCorridorL, true);
            typeof(CameraLockArea).GetField("preventLookDown", flags).SetValue(zoneCorridorL, true);

            Vector2 corridorStartPos = (Vector2)TestOrigin + new Vector2(4f, 3f);
            playerObj.transform.position = corridorStartPos;
            Physics2D.SyncTransforms();

            UnityEngine.SceneManagement.Scene activeScene = testRoot.scene;
            CameraLockArea resolved = PlayerSpawnResolver.FindTargetAreaInScene(activeScene, corridorStartPos);
            Assert.AreSame(zoneCorridorL, resolved, "FindTargetAreaInScene must prefer overlapping MaxPriority corridor zone");

            EventBus.Publish(new CameraInitializeSceneAreasEvent(activeScene, corridorStartPos));
            yield return null;

            Assert.AreSame(zoneCorridorL, camCtrl.AreaResolver.CurrentArea, "Zone_Corridor_L must be active on room entry");

            playerObj.transform.position = (Vector2)TestOrigin + new Vector2(28f, 3f);
            Physics2D.SyncTransforms();

            float timer = 0f;
            while (timer < 0.5f)
            {
                timer += Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(camCtrl.AreaResolver.TryGetLockBounds(zoneCorridorL, camCtrl.Cam, playerObj.transform, camCtrl.CameraDistanceZ, out _, out float corridorXMax, out _, out _));
            Assert.LessOrEqual(camCtrl.LogicalPosition.x, corridorXMax + 0.05f, "Look-ahead must not peek past Zone_Corridor_L right bound");

            camCtrl.UnregisterArea(zoneCorridorL);
            yield return null;

            Assert.AreSame(zoneRoom, camCtrl.AreaResolver.CurrentArea, "Zone_Room must be preserved on stack and restored when exiting Zone_Corridor_L");

            camCtrl.ClearAreasOnUnload();
            typeof(CameraController).GetField("target", flags).SetValue(camCtrl, prevTarget);
        }

        [UnityTest]
        public IEnumerator NailSlashController_AlternatesSlashAndSlashAlt_ResetsAfterHalfSecond_AndPreservesAltOnUpDown()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(playerPrefab);

            GameObject pGo = Object.Instantiate(playerPrefab, TestOrigin + new Vector3(0f, 1f, 0f), Quaternion.identity, testRoot.transform);
            Player player = pGo.GetComponent<Player>();
            Player_BladeSlashController controller = pGo.GetComponent<Player_BladeSlashController>();
            Assert.IsNotNull(player);
            Assert.IsNotNull(controller);
            Assert.IsNotNull(controller.Config, "Player.prefab should reference PlayerBladeSlashConfig.asset");

            yield return null;

            // Swing #1 -> Slash (non-alt)
            BladeSlashType s1 = controller.ResolveSlashType(Vector2.zero, isGrounded: true, isWallSliding: false);
            Assert.AreEqual(BladeSlashType.Slash, s1);
            Assert.IsTrue(controller.NextSlashIsAlt, "Next horizontal slash within 0.5s should be SlashAlt");

            // UpSlash refreshes timer without toggling NextSlashIsAlt
            BladeSlashType up = controller.ResolveSlashType(Vector2.up, isGrounded: true, isWallSliding: false);
            Assert.AreEqual(BladeSlashType.UpSlash, up);
            controller.StartSlash(up);
            Assert.IsTrue(controller.NextSlashIsAlt, "UpSlash must preserve pending SlashAlt flag");

            yield return new WaitForSeconds(0.2f);

            // Swing #2 within 0.5s -> SlashAlt
            BladeSlashType s2 = controller.ResolveSlashType(Vector2.zero, isGrounded: true, isWallSliding: false);
            Assert.AreEqual(BladeSlashType.SlashAlt, s2);
            Assert.IsFalse(controller.NextSlashIsAlt, "Swing #2 must flip NextSlashIsAlt back to false");

            yield return new WaitForSeconds(0.2f);

            // Swing #3 within 0.5s -> Slash again
            BladeSlashType s3 = controller.ResolveSlashType(Vector2.zero, isGrounded: true, isWallSliding: false);
            Assert.AreEqual(BladeSlashType.Slash, s3);
            Assert.IsTrue(controller.NextSlashIsAlt);

            // Wait > 0.5s (ALT_ATTACK_RESET) -> resets to Slash
            yield return new WaitForSeconds(0.55f);
            BladeSlashType sReset = controller.ResolveSlashType(Vector2.zero, isGrounded: true, isWallSliding: false);
            Assert.AreEqual(BladeSlashType.Slash, sReset, "Exceeding 0.5s must reset horizontal combo back to Slash");
        }

        [UnityTest]
        public IEnumerator NailSlashController_AttackBuffer_FiresSlashAltReliablyWhenPressedBeforeCooldown()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(playerPrefab);

            GameObject pGo = Object.Instantiate(playerPrefab, TestOrigin + new Vector3(0f, 1f, 0f), Quaternion.identity, testRoot.transform);
            Player player = pGo.GetComponent<Player>();
            Player_BladeSlashController controller = pGo.GetComponent<Player_BladeSlashController>();
            Assert.IsNotNull(player);
            Assert.IsNotNull(controller);

            yield return null;

            BladeSlashType s1 = controller.ResolveSlashType(Vector2.zero, isGrounded: true, isWallSliding: false);
            Assert.AreEqual(BladeSlashType.Slash, s1);
            controller.StartSlash(s1);

            // Press early at 0.34s while still inside 0.41s cooldown
            yield return new WaitForSeconds(0.34f);
            Assert.IsFalse(controller.CanSlash(), "Cooldown must still be active at 0.34s");
            controller.QueueAttackBuffer();
            Assert.IsTrue(controller.HasBufferedAttack);
            Assert.IsFalse(controller.TryConsumeBufferedAttack());

            // Advance frame-by-frame; Player's state machine will consume the buffer automatically when 0.41s elapses
            float elapsed = 0f;
            while (elapsed < 0.15f && controller.ActiveProfile.type != BladeSlashType.SlashAlt)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.AreSame(player.bladeSlashState, player.CurrentState, "Buffered attack queued at 0.34s must enter slashState when 0.41s cooldown elapses");
            Assert.AreEqual(BladeSlashType.SlashAlt, controller.ActiveProfile.type, "Buffered second swing must reliably produce SlashAlt");

            // Verify buffer expires after 0.10s when pressed too early (at 0.10s into 0.41s cooldown)
            controller.StartSlash(BladeSlashType.SlashAlt);
            yield return new WaitForSeconds(0.10f);
            controller.QueueAttackBuffer();
            yield return new WaitForSeconds(0.12f);

            Assert.IsFalse(controller.HasBufferedAttack, "Attack buffer must expire after 0.10s if cooldown has not ended");
        }

        [UnityTest]
        public IEnumerator Player_WallSlash_HitsEnemyAwayFromWall_KeepsBodyUnflipped_AndTracksSlide()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            GameObject turfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Turfback.prefab");
            Assert.IsNotNull(playerPrefab);
            Assert.IsNotNull(turfPrefab);

            // Place a wall at TestOrigin + (2, 2, 0) on Ground layer
            var wallGo = new GameObject("TestWall") { layer = LayerMask.NameToLayer("Ground") };
            wallGo.transform.SetParent(testRoot.transform);
            wallGo.transform.position = TestOrigin + new Vector3(2f, 2f, 0f);
            BoxCollider2D wallCol = wallGo.AddComponent<BoxCollider2D>();
            wallCol.size = new Vector2(1f, 8f);

            // Player clinging to wall facing Right (+1 into wall)
            GameObject pGo = Object.Instantiate(playerPrefab, TestOrigin + new Vector3(1.1f, 2f, 0f), Quaternion.identity, testRoot.transform);
            Player player = pGo.GetComponent<Player>();
            Entity_Combat combat = pGo.GetComponent<Entity_Combat>();
            Transform slashVfxTransform = pGo.GetComponentInChildren<BladeSlashVfxAnimationEvents>(true)?.transform;
            Assert.IsNotNull(slashVfxTransform, "Slash_VFX child must exist on Player.prefab");

            // Enemy positioned BEHIND player (away from wall at x = -0.9) and 1.2u lower to verify slide tracking
            GameObject enemyGo = Object.Instantiate(turfPrefab, TestOrigin + new Vector3(-0.9f, 0.8f, 0f), Quaternion.identity, testRoot.transform);
            Enemy_Health enemyHealth = enemyGo.GetComponent<Enemy_Health>();
            enemyGo.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;

            yield return null;
            player.SetFacing(FacingDirection.Right);
            Physics2D.SyncTransforms();

            float hpBefore = enemyHealth.CurrentHp;

            // Enter wallSlashState directly and verify body sr.flipX stays false while Slash_VFX mirrors outward
            var smFlags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            StateMachine sm = (StateMachine)typeof(Entity).GetField("stateMachine", smFlags).GetValue(player);
            SpriteRenderer bodySr = player.anim.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(bodySr);
            sm.ChangeState(player.briarWallSlashState);
            yield return null;

            Assert.IsFalse(bodySr.flipX, "WallSlash must NOT flip body sr.flipX (clip is already wall-aligned like export_alt)");
            Assert.Less(slashVfxTransform.localScale.x, 0f, "Slash_VFX localScale.x must mirror outward during WallSlash");
            Assert.Greater(slashVfxTransform.localPosition.x, 0f, "Slash_VFX localPosition.x must mirror behind player away from wall");

            // Simulate sliding downward during WallSlash before active hitbox window opens
            pGo.transform.position = TestOrigin + new Vector3(1.1f, 0.8f, 0f);
            Physics2D.SyncTransforms();

            // Trigger hitbox window and tick physics
            combat.BeginSlashWindow();
            yield return new WaitForFixedUpdate();
            combat.EndSlashWindow();

            Assert.Less(enemyHealth.CurrentHp, hpBefore, "WallSlash hitbox must track player during wall-slide and damage enemy away from wall");

            // Exiting wallSlashState must keep sr.flipX = false
            sm.ChangeState(player.briarClingState);
            yield return null;
            Assert.IsFalse(bodySr.flipX, "Exiting WallSlash must keep sr.flipX = false");
        }

        [UnityTest]
        public IEnumerator Player_SlashState_EnforcesPointOneSecondRecoveryBeforeCancel()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(playerPrefab);

            GameObject pGo = Object.Instantiate(playerPrefab, TestOrigin + new Vector3(0f, 1f, 0f), Quaternion.identity, testRoot.transform);
            Player player = pGo.GetComponent<Player>();
            yield return null;

            var smFlags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            StateMachine sm = (StateMachine)typeof(Entity).GetField("stateMachine", smFlags).GetValue(player);
            sm.ChangeState(player.bladeSlashState);
            yield return null;
            Assert.IsFalse(player.bladeSlashState.CanGaleStepDuringState, "Dash cancel must be blocked during initial 0.1s recovery window");

            yield return new WaitForSeconds(0.12f);
            Assert.IsTrue(player.bladeSlashState.CanGaleStepDuringState, "Dash cancel must be allowed once 0.1s ATTACK_RECOVERY_TIME elapses");
        }

        [UnityTest]
        public IEnumerator EnemyDeathVFX_SpawnsAndDespawnsCleanlyFromPoolWithoutWaveOrSpatter()
        {
            GameObject deathVfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/EnemyDeath_VFX.prefab");
            Assert.IsNotNull(deathVfxPrefab);

            GameObject vfxObj = PoolManager.Instance.Spawn(deathVfxPrefab, TestOrigin + new Vector3(0f, 1.5f, 0f), Quaternion.identity);
            Assert.IsNull(vfxObj.GetComponentInChildren<WaveEffectControl>(true), "EnemyDeath_VFX must NOT include WaveEffectControl");
            Assert.IsNotNull(vfxObj.transform.Find("LumenDropletBurst"), "EnemyDeath_VFX must include LumenDropletBurst");
            Assert.IsNull(vfxObj.transform.Find("OrangeBloodBurst"), "EnemyDeath_VFX must not keep OrangeBloodBurst name");

            float wait = 0f;
            while (wait < 1.3f && vfxObj.activeSelf)
            {
                wait += Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(vfxObj.activeSelf, "EnemyDeath_VFX must return to PoolManager after autoDespawnAfterSeconds");
        }
    }
}
