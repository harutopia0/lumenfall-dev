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
    public class BreakableSystemPlayModeTests
    {
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        private readonly List<GameObject> spawned = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            SceneData.Instance.Reset();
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
            yield return null;
        }

        private T Track<T>(T obj) where T : Component
        {
            if (obj != null) spawned.Add(obj.gameObject);
            return obj;
        }

        private GameObject TrackGo(GameObject go)
        {
            if (go != null) spawned.Add(go);
            return go;
        }

        [UnityTest]
        public IEnumerator BreakableWall_MultiHit_UncoversMask_DisablesCameraLock_AndPersists()
        {
            GameObject wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/BreakableWall_Standard.prefab");
            GameObject maskPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/SecretMask_Unmasker.prefab");
            Assert.IsNotNull(wallPrefab);
            Assert.IsNotNull(maskPrefab);

            GameObject wallGo = TrackGo(Object.Instantiate(wallPrefab, Vector3.zero, Quaternion.identity));
            wallGo.name = "Test_BreakableWall_Persist_01";
            BreakableWall wall = wallGo.GetComponent<BreakableWall>();

            GameObject maskGo = TrackGo(Object.Instantiate(maskPrefab, new Vector3(4f, 0f, 0f), Quaternion.identity));
            maskGo.name = "Test_SecretMask_Persist_01";
            SecretRoomMask mask = maskGo.GetComponent<SecretRoomMask>();

            GameObject camLockGo = TrackGo(new GameObject("Test_CamLock"));
            BoxCollider2D camBox = camLockGo.AddComponent<BoxCollider2D>();
            camBox.isTrigger = true;
            CameraLockArea camLock = camLockGo.AddComponent<CameraLockArea>();
            Assert.IsNotNull(camLock);

            SetField(wall, "linkedMasks", new[] { mask });
            SetField(wall, "cameraLocksToDisable", new[] { camLockGo });

            yield return null;

            Assert.IsFalse(wall.IsBroken);
            Assert.AreEqual(4, wall.RemainingHits);
            Assert.AreEqual(1f, mask.CurrentAlpha, 0.01f);

            for (int i = 0; i < 3; i++)
            {
                BreakHitResult res = wall.TryHit(new BreakHitInfo(
                    BreakAttackSource.Nail,
                    Player_Abilities.SpellTier.Base,
                    5f,
                    Vector2.zero,
                    Vector2.right));
                Assert.AreEqual(BreakHitResult.Damaged, res);
                Assert.IsFalse(wall.IsBroken);
            }

            BreakHitResult finalRes = wall.TryHit(new BreakHitInfo(
                BreakAttackSource.Nail,
                Player_Abilities.SpellTier.Base,
                5f,
                Vector2.zero,
                Vector2.right));
            Assert.AreEqual(BreakHitResult.Broken, finalRes);
            Assert.IsTrue(wall.IsBroken);
            Assert.IsFalse(wall.GetComponent<Collider2D>().enabled);
            Assert.IsFalse(wall.transform.Find("Active").gameObject.activeSelf);
            Assert.IsTrue(wall.transform.Find("Inactive").gameObject.activeSelf);
            Assert.IsFalse(camLockGo.activeSelf);
            Assert.IsTrue(mask.IsUncovered);

            float elapsed = 0f;
            while (mask.CurrentAlpha > 0.01f && elapsed < 1.2f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(0f, mask.CurrentAlpha, 0.02f);

            // Persist into SceneData and verify a fresh instance restores broken + uncovered immediately
            wall.GetComponent<PersistentBoolItem>().SaveState();
            mask.GetComponent<PersistentBoolItem>().SaveState();

            GameObject wallReloaded = TrackGo(Object.Instantiate(wallPrefab, Vector3.zero, Quaternion.identity));
            wallReloaded.name = "Test_BreakableWall_Persist_01";
            GameObject maskReloaded = TrackGo(Object.Instantiate(maskPrefab, new Vector3(4f, 0f, 0f), Quaternion.identity));
            maskReloaded.name = "Test_SecretMask_Persist_01";

            yield return null;

            Assert.IsTrue(wallReloaded.GetComponent<BreakableWall>().IsBroken);
            Assert.IsFalse(wallReloaded.GetComponent<Collider2D>().enabled);
            Assert.AreEqual(0f, maskReloaded.GetComponent<SecretRoomMask>().CurrentAlpha, 0.01f);
        }

        [UnityTest]
        public IEnumerator BreakableWall_DirectionalFilter_AndSpellOneShot()
        {
            GameObject wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/BreakableWall_Standard.prefab");
            GameObject wallGo = TrackGo(Object.Instantiate(wallPrefab, Vector3.zero, Quaternion.identity));
            wallGo.name = "Test_BreakableWall_OneWay";
            BreakableWall wall = wallGo.GetComponent<BreakableWall>();
            SetField(wall, "allowedHitDirections", BreakAllowedDirection.FromLeft);

            yield return null;

            BreakHitResult wrongSide = wall.TryHit(new BreakHitInfo(
                BreakAttackSource.Nail,
                Player_Abilities.SpellTier.Base,
                5f,
                Vector2.zero,
                Vector2.left));
            Assert.AreEqual(BreakHitResult.Rejected, wrongSide);
            Assert.IsFalse(wall.IsBroken);

            BreakHitResult spellFromLeft = wall.TryHit(new BreakHitInfo(
                BreakAttackSource.LumenBolt,
                Player_Abilities.SpellTier.Base,
                15f,
                Vector2.zero,
                Vector2.right));
            Assert.AreEqual(BreakHitResult.Broken, spellFromLeft);
            Assert.IsTrue(wall.IsBroken);
        }

        [UnityTest]
        public IEnumerator BreakableFloor_WalkShake_AndPlungeThrough_T1_vs_T2()
        {
            GameObject floorT1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/BreakableFloor_Stone_T1.prefab");
            GameObject floorT2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/BreakableFloor_Stone_T2.prefab");
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.IsNotNull(floorT1Prefab);
            Assert.IsNotNull(floorT2Prefab);
            Assert.IsNotNull(playerPrefab);

            GameObject floorT1Go = TrackGo(Object.Instantiate(floorT1Prefab, new Vector3(0f, 0f, 0f), Quaternion.identity));
            floorT1Go.name = "Test_Floor_T1";
            BreakableFloor floorT1 = floorT1Go.GetComponent<BreakableFloor>();

            GameObject floorT2Go = TrackGo(Object.Instantiate(floorT2Prefab, new Vector3(12f, 0f, 0f), Quaternion.identity));
            floorT2Go.name = "Test_Floor_T2";
            BreakableFloor floorT2 = floorT2Go.GetComponent<BreakableFloor>();

            // Solid catch floor below T1 to ensure plunging player falls cleanly past broken floor
            GameObject catchGround = TrackGo(new GameObject("Test_CatchGround"));
            catchGround.layer = LayerMask.NameToLayer("Ground");
            catchGround.transform.position = new Vector3(0f, -8f, 0f);
            BoxCollider2D catchBox = catchGround.AddComponent<BoxCollider2D>();
            catchBox.size = new Vector2(20f, 1f);

            GameObject playerGo = TrackGo(Object.Instantiate(playerPrefab, new Vector3(0f, 2f, 0f), Quaternion.identity));
            Player player = playerGo.GetComponent<Player>();
            player.abilities.SetStarfallSlamTier(Player_Abilities.SpellTier.Base);
            player.abilities.SetLumenBoltTier(Player_Abilities.SpellTier.Base);

            yield return new WaitForFixedUpdate();
            yield return null;

            // Walk on T1 floor -> triggers walk shake
            player.rb.position = new Vector2(0f, 1.8f);
            player.rb.linearVelocity = new Vector2(4f, 0f);
            for (int i = 0; i < 6; i++)
            {
                player.rb.linearVelocity = new Vector2(4f, player.rb.linearVelocity.y);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(floorT1.IsShaking, "Walking across BreakableFloor should trigger walk shake.");

            // Stop moving -> walk shake stops after cooldown
            player.rb.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.25f);
            Assert.IsFalse(floorT1.IsShaking, "Stopping on BreakableFloor should stop walk shake.");

            // T1 Plunge: T1 floor becomes Transient, T2 stays Solid; player plunges straight through T1
            player.rb.position = new Vector2(0f, 3.5f);
            player.transform.position = new Vector3(0f, 3.5f, 0f);
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();

            player.spells.TryConsumeSpell(new Vector2(0f, -1f), out _, out _);
            StateMachine sm = (StateMachine)typeof(Entity)
                .GetField("stateMachine", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(player);
            sm.ChangeState(player.starfallPlungeState);
            yield return null;

            Assert.IsTrue(floorT1.IsTransient, "T1 floor must become Transient during T1 Starfall plunge.");
            Assert.IsFalse(floorT2.IsTransient, "T2 floor must remain Solid during T1 Starfall plunge.");

            float timeout = 0f;
            while (!floorT1.IsBroken && timeout < 1.5f)
            {
                timeout += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }

            Assert.IsTrue(floorT1.IsBroken, "Plunging through T1 BreakableFloor must shatter it.");
            Assert.IsTrue(Player_StarfallPlungeState.IsAnyPlayerPlunging, "Player must remain in StarfallPlungeState immediately after shattering floor.");

            // Wait a few frames of continued plunge to verify player falls straight through past Y=0
            yield return new WaitForSeconds(0.1f);
            Assert.Less(player.transform.position.y, 0.5f, "Player must plunge through BreakableFloor rather than stopping on top.");

            // T1 shockwave must NOT break T2 floor; T2 shockwave MUST break T2 floor
            Assert.AreEqual(BreakHitResult.Rejected, floorT2.TryHit(new BreakHitInfo(
                BreakAttackSource.StarfallShockwave,
                Player_Abilities.SpellTier.Base,
                20f,
                floorT2.transform.position,
                Vector2.down)));
            Assert.IsFalse(floorT2.IsBroken);

            Assert.AreEqual(BreakHitResult.Broken, floorT2.TryHit(new BreakHitInfo(
                BreakAttackSource.StarfallShockwave,
                Player_Abilities.SpellTier.Upgraded,
                35f,
                floorT2.transform.position,
                Vector2.down)));
            Assert.IsTrue(floorT2.IsBroken);
        }

        [UnityTest]
        public IEnumerator BreakableWallsAndCeilings_MatchExportAlt_BreakWithNailOrSpell()
        {
            GameObject boltWallT1 = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/BreakableWall_LumenBolt_T1.prefab"),
                Vector3.zero, Quaternion.identity));
            GameObject boltWallT2 = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/BreakableWall_EclipseLance_T2.prefab"),
                new Vector3(5f, 0f, 0f), Quaternion.identity));
            GameObject wailCeilT1 = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/BreakableCeiling_AstralWail_T1.prefab"),
                new Vector3(10f, 0f, 0f), Quaternion.identity));
            GameObject wailCeilT2 = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/BreakableCeiling_VoidTempest_T2.prefab"),
                new Vector3(15f, 0f, 0f), Quaternion.identity));
            GameObject staleOverrideWall = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/BreakableWall_Standard.prefab"),
                new Vector3(20f, 0f, 0f), Quaternion.identity));
            SetField(staleOverrideWall.GetComponent<BreakableWall>(), "breakRequirement", BreakRequirement.LumenBoltT1OrHigher);

            yield return null;

            BreakableWall w1 = boltWallT1.GetComponent<BreakableWall>();
            BreakableWall w2 = boltWallT2.GetComponent<BreakableWall>();
            BreakableWall c1 = wailCeilT1.GetComponent<BreakableWall>();
            BreakableWall c2 = wailCeilT2.GetComponent<BreakableWall>();
            BreakableWall stale = staleOverrideWall.GetComponent<BreakableWall>();

            // export_alt parity: ALL breakable walls/ceilings accept regular Nail hits (only Dive floors are spell-gated)
            BreakHitResult rw1 = w1.TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, Vector2.zero, Vector2.right));
            BreakHitResult rw2 = w2.TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, Vector2.zero, Vector2.right));
            BreakHitResult rc1 = c1.TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, Vector2.zero, Vector2.up));
            BreakHitResult rc2 = c2.TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, Vector2.zero, Vector2.up));
            BreakHitResult rstale = stale.TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, Vector2.zero, Vector2.right));
            Assert.IsTrue(rw1 == BreakHitResult.Damaged || rw1 == BreakHitResult.Broken);
            Assert.IsTrue(rw2 == BreakHitResult.Damaged || rw2 == BreakHitResult.Broken);
            Assert.IsTrue(rc1 == BreakHitResult.Damaged || rc1 == BreakHitResult.Broken);
            Assert.IsTrue(rc2 == BreakHitResult.Damaged || rc2 == BreakHitResult.Broken);
            Assert.IsTrue(rstale == BreakHitResult.Damaged || rstale == BreakHitResult.Broken);

            // Spells still one-shot fresh walls/ceilings cleanly
            GameObject boltWallT1Spell = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/BreakableWall_LumenBolt_T1.prefab"),
                new Vector3(25f, 0f, 0f), Quaternion.identity));
            GameObject wailCeilT1Spell = TrackGo(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/BreakableCeiling_AstralWail_T1.prefab"),
                new Vector3(30f, 0f, 0f), Quaternion.identity));
            yield return null;
            Assert.AreEqual(BreakHitResult.Broken, boltWallT1Spell.GetComponent<BreakableWall>().TryHit(new BreakHitInfo(BreakAttackSource.LumenBolt, Player_Abilities.SpellTier.Base, 15f, Vector2.zero, Vector2.right)));
            Assert.AreEqual(BreakHitResult.Broken, wailCeilT1Spell.GetComponent<BreakableWall>().TryHit(new BreakHitInfo(BreakAttackSource.AstralWail, Player_Abilities.SpellTier.Base, 13f, Vector2.zero, Vector2.up)));
        }

        [UnityTest]
        public IEnumerator SecretRoomMask_Remasker_Inverse_And_SecretSoundRegion()
        {
            GameObject remaskPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/SecretMask_Remasker.prefab");
            GameObject inversePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/SecretMask_Inverse.prefab");
            GameObject soundPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/SecretSoundRegion.prefab");

            GameObject remaskGo = TrackGo(Object.Instantiate(remaskPrefab, Vector3.zero, Quaternion.identity));
            BoxCollider2D extraBox = remaskGo.AddComponent<BoxCollider2D>();
            extraBox.isTrigger = true;
            extraBox.offset = new Vector2(5f, 0f);
            extraBox.size = new Vector2(6f, 4f);
            SecretRoomMask remask = remaskGo.GetComponent<SecretRoomMask>();

            GameObject inverseGo = TrackGo(Object.Instantiate(inversePrefab, new Vector3(20f, 0f, 0f), Quaternion.identity));
            SecretRoomMask inverse = inverseGo.GetComponent<SecretRoomMask>();

            GameObject soundGo = TrackGo(Object.Instantiate(soundPrefab, new Vector3(30f, 0f, 0f), Quaternion.identity));
            soundGo.name = "Test_SecretSoundRegion_01";
            SecretSoundRegion soundRegion = soundGo.GetComponent<SecretSoundRegion>();

            // Dummy Player collider (start outside all masks at X = -20)
            GameObject dummyPlayer = TrackGo(new GameObject("DummyPlayer"));
            dummyPlayer.transform.position = new Vector3(-20f, 0f, 0f);
            dummyPlayer.tag = "Player";
            dummyPlayer.layer = LayerMask.NameToLayer("Player");
            Rigidbody2D prb = dummyPlayer.AddComponent<Rigidbody2D>();
            prb.bodyType = RigidbodyType2D.Kinematic;
            dummyPlayer.AddComponent<BoxCollider2D>();

            yield return null;

            Assert.AreEqual(1f, remask.CurrentAlpha, 0.01f);
            Assert.AreEqual(0f, inverse.CurrentAlpha, 0.01f);
            Assert.IsFalse(soundRegion.HasTriggered);

            // Enter box 1 of Remasker -> cross into overlap with box 2 -> exit box 1 (still in box 2) -> stays uncovered!
            dummyPlayer.transform.position = new Vector3(-1f, 0f, 0f);
            yield return new WaitForFixedUpdate();
            dummyPlayer.transform.position = new Vector3(2.5f, 0f, 0f);
            yield return new WaitForFixedUpdate();
            dummyPlayer.transform.position = new Vector3(5.5f, 0f, 0f);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0f, remask.TargetAlpha, 0.01f, "Remasker must remain uncovered while inside second overlapping trigger.");

            // Exit completely -> fades back to 1
            dummyPlayer.transform.position = new Vector3(12f, 0f, 0f);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(1f, remask.TargetAlpha, 0.01f);

            // Enter InverseRemasker -> fades to 1; exit -> fades to 0
            dummyPlayer.transform.position = new Vector3(20f, 0f, 0f);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(1f, inverse.TargetAlpha, 0.01f);
            dummyPlayer.transform.position = new Vector3(26f, 0f, 0f);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0f, inverse.TargetAlpha, 0.01f);

            // Enter SecretSoundRegion -> triggers and persists
            dummyPlayer.transform.position = new Vector3(30f, 0f, 0f);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(soundRegion.HasTriggered);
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
