using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Lumenfall.Core;

namespace Lumenfall.Tests.EditMode
{
    public class LumenDoubleEditModeTests
    {
        private static readonly string[] BossPrefabs =
        {
            "Assets/Prefabs/Enemies/Boss_LumenDouble_EchoDash.prefab",
            "Assets/Prefabs/Enemies/Boss_LumenDouble_Guardian.prefab",
            "Assets/Prefabs/Enemies/Boss_LumenDouble_EchoCyclone.prefab",
            "Assets/Prefabs/Enemies/Boss_LumenDouble_EchoGreat.prefab",
            "Assets/Prefabs/Enemies/Boss_LumenDouble_Finale.prefab",
        };

        [Test]
        public void All5BossPrefabs_Exist_WithValidComponents_Colliders_And_ZDepthSorting()
        {
            foreach (string path in BossPrefabs)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing boss prefab: {path}");
                Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(prefab), $"Missing script on {path}");

                Boss_LumenDouble boss = prefab.GetComponent<Boss_LumenDouble>();
                Assert.IsNotNull(boss, $"Missing Boss_LumenDouble on {path}");
                Assert.IsNotNull(boss.Profile, $"Missing LumenDoubleProfileSO on {path}");

                CapsuleCollider2D cap = prefab.GetComponent<CapsuleCollider2D>();
                Assert.IsNotNull(cap, $"Missing CapsuleCollider2D on {path}");
                Assert.AreEqual(0f, cap.offset.x, 0.001f);
                Assert.AreEqual(-0.2685f, cap.offset.y, 0.001f);
                Assert.AreEqual(0.8494f, cap.size.x, 0.001f);
                Assert.AreEqual(1.953f, cap.size.y, 0.001f);

                SpriteRenderer bodySr = prefab.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(bodySr, $"Missing body SpriteRenderer on {path}");
                Assert.AreEqual("Gameplay", bodySr.sortingLayerName, $"{path} body must use Gameplay sorting layer");
                Assert.AreEqual(0, bodySr.sortingOrder, $"{path} body must have Sorting Order 0");
                Assert.IsNotNull(bodySr.sharedMaterial, $"{path} body material must not be null");
                Assert.IsNotNull(bodySr.sprite, $"{path} body initial sprite must not be null");
                Assert.AreEqual(0f, prefab.transform.localPosition.z, 0.0001f);

                foreach (SpriteRenderer sr in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr.GetComponentInParent<PromptMarker>(true) != null) continue;
                    Assert.AreEqual("Gameplay", sr.sortingLayerName, $"Child {sr.name} on {path} must use Gameplay");
                    Assert.AreEqual(0, sr.sortingOrder, $"Child {sr.name} on {path} must have Sorting Order 0");
                    Assert.IsNotNull(sr.sharedMaterial, $"Child {sr.name} on {path} has null material");
                }

                // Parryable vs non-parryable hitbox verification
                Assert.IsTrue(boss.SideSlashHitbox.CanBeParried, $"{path} SideSlash must be parryable");
                Assert.IsTrue(boss.UpSlashHitbox.CanBeParried, $"{path} UpSlash must be parryable");
                Assert.IsTrue(boss.DownSlashHitbox.CanBeParried, $"{path} DownSlash must be parryable");
                Assert.IsTrue(boss.DashSlashHitbox.CanBeParried, $"{path} DashSlash must be parryable");
                Assert.IsTrue(boss.GreatSlashHitbox.CanBeParried, $"{path} GreatSlash must be parryable");
                Assert.IsTrue(boss.CycloneSlashHitbox.CanBeParried, $"{path} CycloneSlash must be parryable");
                Assert.IsFalse(boss.DiveShockwaveHitbox.CanBeParried, $"{path} Dive must NOT be parryable");
                Assert.IsFalse(boss.WailHitbox.CanBeParried, $"{path} Wail must NOT be parryable");
                Assert.IsFalse(boss.SuperDashHitbox.CanBeParried, $"{path} SuperDash must NOT be parryable");
            }
        }

        [Test]
        public void All5Profiles_MatchExactHp_EchoFlags_AndSkillLocks()
        {
            var echoDash = AssetDatabase.LoadAssetAtPath<LumenDoubleProfileSO>("Assets/Data/Bosses/LumenDouble/Profile_EchoDash.asset");
            Assert.IsNotNull(echoDash);
            Assert.AreEqual(150f, echoDash.maxHp);
            Assert.IsTrue(echoDash.isEchoChallenge);
            Assert.IsTrue(echoDash.allowDashSlash);
            Assert.IsFalse(echoDash.allowCycloneSlash);
            Assert.IsFalse(echoDash.allowGreatSlash);
            Assert.IsFalse(echoDash.allowDive);
            Assert.IsFalse(echoDash.allowWail);
            Assert.AreEqual(1, echoDash.maxFocusHeals);

            var guardian = AssetDatabase.LoadAssetAtPath<LumenDoubleProfileSO>("Assets/Data/Bosses/LumenDouble/Profile_Guardian.asset");
            Assert.IsNotNull(guardian);
            Assert.AreEqual(380f, guardian.maxHp);
            Assert.IsFalse(guardian.isEchoChallenge);
            Assert.IsTrue(guardian.allowDashSlash);
            Assert.IsFalse(guardian.allowCycloneSlash);
            Assert.IsFalse(guardian.allowGreatSlash);
            Assert.AreEqual(2, guardian.maxFocusHeals);

            var echoCyclone = AssetDatabase.LoadAssetAtPath<LumenDoubleProfileSO>("Assets/Data/Bosses/LumenDouble/Profile_EchoCyclone.asset");
            Assert.IsNotNull(echoCyclone);
            Assert.AreEqual(220f, echoCyclone.maxHp);
            Assert.IsTrue(echoCyclone.isEchoChallenge);
            Assert.IsFalse(echoCyclone.allowDashSlash);
            Assert.IsTrue(echoCyclone.allowCycloneSlash);
            Assert.IsFalse(echoCyclone.allowGreatSlash);
            Assert.IsTrue(echoCyclone.allowDive);
            Assert.IsTrue(echoCyclone.allowWail);
            Assert.AreEqual(Player_Abilities.SpellTier.Base, echoCyclone.diveTier);
            Assert.AreEqual(1, echoCyclone.maxFocusHeals);
            Assert.IsTrue(echoCyclone.fireballProjectilePrefab.name.Contains("FireballBolt") && AssetDatabase.GetAssetPath(echoCyclone.fireballProjectilePrefab).Contains("ZSmallBriquette"));

            var echoGreat = AssetDatabase.LoadAssetAtPath<LumenDoubleProfileSO>("Assets/Data/Bosses/LumenDouble/Profile_EchoGreat.asset");
            Assert.IsNotNull(echoGreat);
            Assert.AreEqual(300f, echoGreat.maxHp);
            Assert.IsTrue(echoGreat.isEchoChallenge);
            Assert.IsTrue(echoGreat.allowWallCling);
            Assert.IsFalse(echoGreat.allowDashSlash);
            Assert.IsFalse(echoGreat.allowCycloneSlash);
            Assert.IsTrue(echoGreat.allowGreatSlash);
            Assert.AreEqual(1, echoGreat.maxFocusHeals);
            Assert.IsTrue(echoGreat.fireballProjectilePrefab.name.Contains("FireballBolt") && AssetDatabase.GetAssetPath(echoGreat.fireballProjectilePrefab).Contains("TheNovelist"));

            var finale = AssetDatabase.LoadAssetAtPath<LumenDoubleProfileSO>("Assets/Data/Bosses/LumenDouble/Profile_Finale.asset");
            Assert.IsNotNull(finale);
            Assert.AreEqual(700f, finale.maxHp);
            Assert.IsFalse(finale.isEchoChallenge);
            Assert.IsTrue(finale.allowWallCling);
            Assert.IsTrue(finale.allowShadowDash);
            Assert.IsTrue(finale.allowSuperDash);
            Assert.IsTrue(finale.allowDashSlash);
            Assert.IsTrue(finale.allowCycloneSlash);
            Assert.IsTrue(finale.allowGreatSlash);
            Assert.AreEqual(Player_Abilities.SpellTier.Upgraded, finale.fireballTier);
            Assert.AreEqual(Player_Abilities.SpellTier.Upgraded, finale.diveTier);
            Assert.AreEqual(Player_Abilities.SpellTier.Upgraded, finale.wailTier);
            Assert.AreEqual(2f, finale.diveDamage);
            Assert.AreEqual(2f, finale.wailDamage);
            Assert.AreEqual(2, finale.maxFocusHeals);
        }

        [Test]
        public void All45LumenDoubleVfxPrefabs_HavePooledObject_GameplayOrder0_AndValidMaterial()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/VFX/LumenDouble" });
            Assert.AreEqual(45, guids.Length, "Expected 9 pooled VFX/projectile prefabs per 5 skins = 45 prefabs.");

            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(p);
                Assert.IsNotNull(p.GetComponent<PooledObject>(), $"Missing PooledObject on {path}");
                SpriteRenderer sr = p.GetComponentInChildren<SpriteRenderer>(true);
                Assert.IsNotNull(sr, $"Missing SpriteRenderer on {path}");
                Assert.AreEqual("Gameplay", sr.sortingLayerName, $"Wrong sorting layer on {path}");
                Assert.AreEqual(0, sr.sortingOrder, $"Non-zero sorting order on {path}");
                Assert.IsNotNull(sr.sharedMaterial, $"Null material on {path}");
                Assert.IsNotNull(sr.sprite, $"Null initial sprite on {path}");
            }
        }

        [Test]
        public void ParryWiring_OnPlayer_MarrowDuelist_And_BriarBeast_MatchesExportAlt()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(playerPrefab);
            Player_VFX pvfx = playerPrefab.GetComponent<Player_VFX>();
            Player_Audio paudio = playerPrefab.GetComponent<Player_Audio>();
            Assert.IsNotNull(pvfx);
            Assert.IsNotNull(paudio);

            SerializedObject vfxSo = new SerializedObject(pvfx);
            Assert.IsNotNull(vfxSo.FindProperty("nailClashVfxPrefab").objectReferenceValue, "Player_VFX missing nailClashVfxPrefab");

            SerializedObject audioSo = new SerializedObject(paudio);
            SerializedProperty parryClips = audioSo.FindProperty("parryCue").FindPropertyRelative("clips");
            Assert.Greater(parryClips.arraySize, 0, "Player_Audio missing parryCue clip");
            Assert.IsNotNull(parryClips.GetArrayElementAtIndex(0).objectReferenceValue);

            GameObject duelist = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_MarrowDuelist.prefab");
            Assert.IsNotNull(duelist);
            EnemyMeleeHitbox[] duelistHbs = duelist.GetComponentsInChildren<EnemyMeleeHitbox>(true);
            Assert.GreaterOrEqual(duelistHbs.Length, 2);
            foreach (EnemyMeleeHitbox hb in duelistHbs)
            {
                Assert.IsTrue(hb.CanBeParried, $"MarrowDuelist hitbox {hb.name} must be parryable");
            }

            GameObject beast = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss_BriarBeast.prefab");
            Assert.IsNotNull(beast);
            foreach (EnemyMeleeHitbox hb in beast.GetComponentsInChildren<EnemyMeleeHitbox>(true))
            {
                Assert.IsFalse(hb.CanBeParried, $"BriarBeast hitbox {hb.name} must NOT be parryable");
            }
        }
    }
}
