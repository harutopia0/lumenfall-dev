using System.Collections;
using System.Collections.Generic;
using Lumenfall.Core;
using Lumenfall.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lumenfall.Tests.PlayMode
{
    public class AreaTitlePlayModeTests
    {
        private readonly List<GameObject> spawned = new();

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
                if (spawned[i] != null) Object.Destroy(spawned[i]);
            }
            spawned.Clear();
            yield return null;
        }

        private AreaAndBossTitleController CreateTestController()
        {
            AreaTitleCatalogSO catalog = AssetDatabase.LoadAssetAtPath<AreaTitleCatalogSO>("Assets/Data/UI/AreaTitleCatalog.asset");
            Assert.IsNotNull(catalog);

            Scene core = SceneManager.GetSceneByName("Core_Persistent");
            if (!core.isLoaded)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                    "Assets/Scenes/Core_Persistent.unity",
                    new LoadSceneParameters(LoadSceneMode.Additive));
            }

            AreaAndBossTitleController existing = Object.FindFirstObjectByType<AreaAndBossTitleController>();
            if (existing != null)
            {
                existing.SetCatalog(catalog);
                existing.SetTimingMultiplierForTests(0.01f);
                return existing;
            }

            GameObject go = new("AreaTitleTestHost");
            spawned.Add(go);
            AreaAndBossTitleController ctrl = go.AddComponent<AreaAndBossTitleController>();
            ctrl.SetCatalog(catalog);
            ctrl.SetTimingMultiplierForTests(0.01f);
            return ctrl;
        }

        [UnityTest]
        public IEnumerator AreaTitle_FirstVisit_ShowsLargeTitleAndFleurs_ThenRevisitShowsSmallCorner()
        {
            AreaAndBossTitleController ctrl = CreateTestController();
            yield return null;
            ctrl = Object.FindFirstObjectByType<AreaAndBossTitleController>();
            Assert.IsNotNull(ctrl);
            ctrl.SetTimingMultiplierForTests(0.01f);

            ctrl.ShowAreaTitleDirect(MapZone.GlowcapCaverns, true);
            Assert.IsTrue(ctrl.IsShowingLargeTitle);
            Assert.AreEqual("GLOWCAP CAVERNS", ctrl.CurrentTitleText);

            float timeout = Time.unscaledTime + 1f;
            while (!ctrl.FleursVisible && Time.unscaledTime < timeout) yield return null;
            Assert.IsTrue(ctrl.FleursVisible);

            timeout = Time.unscaledTime + 1f;
            while (ctrl.IsShowingLargeTitle && Time.unscaledTime < timeout) yield return null;
            Assert.IsFalse(ctrl.IsShowingLargeTitle);

            ctrl.ShowAreaTitleDirect(MapZone.GlowcapCaverns, false);
            Assert.IsTrue(ctrl.IsShowingSmallTitle);
            Assert.IsFalse(ctrl.FleursVisible);
            Assert.IsFalse(ctrl.IsBossTitleRightAligned);
        }

        [UnityTest]
        public IEnumerator BossTitle_AlignsRightWhenRequested_AndDismissesOnEvent()
        {
            AreaAndBossTitleController ctrl = CreateTestController();
            yield return null;
            ctrl = Object.FindFirstObjectByType<AreaAndBossTitleController>();
            Assert.IsNotNull(ctrl);
            ctrl.SetTimingMultiplierForTests(0.01f);

            EventBus.Publish(new BossEncounterStartedEvent("TS17_Boss_RingfallElder", "RINGFALL ELDER", true, true));
            yield return null;

            Assert.IsTrue(ctrl.IsShowingSmallTitle);
            Assert.IsTrue(ctrl.IsBossTitleRightAligned);
            Assert.AreEqual("RINGFALL ELDER", ctrl.CurrentTitleText);

            EventBus.Publish(new BossTitleDismissRequestedEvent("TS17_Boss_RingfallElder"));
            float timeout = Time.unscaledTime + 1f;
            while (ctrl.IsShowingSmallTitle && Time.unscaledTime < timeout) yield return null;

            Assert.IsFalse(ctrl.IsShowingSmallTitle);
        }

        [UnityTest]
        public IEnumerator BossTitle_NonBossDoesNotShow_AndPlayerDeathDismissesActiveTitle()
        {
            AreaAndBossTitleController ctrl = CreateTestController();
            yield return null;
            ctrl = Object.FindFirstObjectByType<AreaAndBossTitleController>();
            Assert.IsNotNull(ctrl);
            ctrl.SetTimingMultiplierForTests(0.01f);

            EventBus.Publish(new BossEncounterStartedEvent("RH04_Boss_MarrowDuelist", "MARROW DUELIST", false, false));
            yield return null;
            Assert.IsFalse(ctrl.IsShowingSmallTitle);
            Assert.IsFalse(ctrl.IsShowingLargeTitle);

            EventBus.Publish(new BossEncounterStartedEvent("TS17_Boss_RingfallElder", "RINGFALL ELDER", true, false));
            yield return null;
            Assert.IsTrue(ctrl.IsShowingSmallTitle);
            Assert.IsFalse(ctrl.IsBossTitleRightAligned);

            EventBus.Publish(new PlayerDeathEvent());
            float timeout = Time.unscaledTime + 1f;
            while (ctrl.IsShowingSmallTitle && Time.unscaledTime < timeout) yield return null;
            Assert.IsFalse(ctrl.IsShowingSmallTitle);
        }

        [UnityTest]
        public IEnumerator SecretMaskInverse_DualVisuals_FadeOppositeDirections()
        {
            GameObject inversePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/SecretMask_Inverse.prefab");
            GameObject soundPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/SecretSoundRegion.prefab");
            Assert.IsNotNull(inversePrefab);
            Assert.IsNotNull(soundPrefab);

            GameObject instance = Object.Instantiate(inversePrefab, Vector3.zero, Quaternion.identity);
            GameObject soundGo = Object.Instantiate(soundPrefab, Vector3.zero, Quaternion.identity);
            spawned.Add(instance);
            spawned.Add(soundGo);

            SecretRoomMask mask = instance.GetComponent<SecretRoomMask>();
            SecretSoundRegion soundRegion = soundGo.GetComponent<SecretSoundRegion>();
            SpriteRenderer maskSr = instance.transform.Find("MaskVisual")?.GetComponent<SpriteRenderer>();
            SpriteRenderer inverseSr = instance.transform.Find("Inverse Mask")?.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(mask);
            Assert.IsNotNull(soundRegion);
            Assert.IsNotNull(maskSr);
            Assert.IsNotNull(inverseSr);

            yield return null;
            Assert.AreEqual(0f, maskSr.color.a, 0.01f);
            Assert.AreEqual(1f, inverseSr.color.a, 0.01f);
            Assert.IsFalse(soundRegion.HasTriggered);

            GameObject probe = new("PlayerProbe");
            spawned.Add(probe);
            probe.tag = "Player";
            probe.transform.position = Vector3.zero;
            Rigidbody2D rb = probe.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            probe.AddComponent<BoxCollider2D>();

            float timeout = Time.time + 1.5f;
            while (mask.CurrentAlpha < 0.99f && Time.time < timeout)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.IsTrue(soundRegion.HasTriggered);

            Assert.AreEqual(1f, mask.CurrentAlpha, 0.05f);
            Assert.AreEqual(1f, maskSr.color.a, 0.05f);
            Assert.AreEqual(0f, inverseSr.color.a, 0.05f);

            probe.transform.position = new Vector3(50f, 0f, 0f);
            timeout = Time.time + 1.5f;
            while (mask.CurrentAlpha > 0.01f && Time.time < timeout)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.AreEqual(0f, mask.CurrentAlpha, 0.05f);
            Assert.AreEqual(0f, maskSr.color.a, 0.05f);
            Assert.AreEqual(1f, inverseSr.color.a, 0.05f);

            // Re-enter then publish SceneTransitionEvent (export_alt HERO LEAVE) -> exit must freeze mask
            probe.transform.position = Vector3.zero;
            timeout = Time.time + 1.5f;
            while (mask.CurrentAlpha < 0.99f && Time.time < timeout)
            {
                yield return new WaitForFixedUpdate();
            }

            EventBus.Publish(new SceneTransitionEvent());
            probe.transform.position = new Vector3(50f, 0f, 0f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, mask.TargetAlpha, 0.01f);
            Assert.AreEqual(1f, maskSr.color.a, 0.05f);
            Assert.AreEqual(0f, inverseSr.color.a, 0.05f);
        }
    }
}
