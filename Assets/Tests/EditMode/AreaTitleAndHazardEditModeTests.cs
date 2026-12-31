using System.IO;
using Lumenfall.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Lumenfall.Tests.EditMode
{
    public class AreaTitleAndHazardEditModeTests
    {
        private static readonly string[] ExpectedMainBossIds =
        {
            "GC05_Boss_BriarTamer",
            "RH10_Boss_LumenDouble",
            "RH11_Echo_DashSlash",
            "RH15_Echo_CycloneSlash",
            "TS02_Echo_GreatSlash",
            "TS17_Boss_RingfallElder",
            "TS19_Boss_LumenDouble"
        };

        private static readonly string[] ExpectedDisabledBossIds =
        {
            "RH04_Boss_MarrowDuelist",
            "RH08_Boss_Ambush",
            "TS05_Boss_BloomflameSprout",
            "TS13_Boss_BloomflameWarden",
            "TS14_Boss_BloomflameDread"
        };

        private static readonly string[] PaintedSpikeScenePaths =
        {
            "Assets/Scenes/Glowcap_Caverns_02.unity",
            "Assets/Scenes/Glowcap_Caverns_04.unity",
            "Assets/Scenes/Glowcap_Caverns_05.unity",
            "Assets/Scenes/Glowcap_Caverns_07.unity",
            "Assets/Scenes/Trefoil_Sanctum_01.unity",
            "Assets/Scenes/Trefoil_Sanctum_04.unity",
            "Assets/Scenes/Trefoil_Sanctum_05.unity",
            "Assets/Scenes/Trefoil_Sanctum_06.unity",
            "Assets/Scenes/Trefoil_Sanctum_08.unity",
            "Assets/Scenes/Trefoil_Sanctum_12.unity",
            "Assets/Scenes/Trefoil_Sanctum_13.unity",
            "Assets/Scenes/Trefoil_Sanctum_15.unity"
        };

        [Test]
        public void AreaTitleCatalog_Has3Zones_7MainBosses_And5DisabledNonBosses()
        {
            AreaTitleCatalogSO catalog = AssetDatabase.LoadAssetAtPath<AreaTitleCatalogSO>("Assets/Data/UI/AreaTitleCatalog.asset");
            Assert.IsNotNull(catalog, "AreaTitleCatalog.asset should exist at Assets/Data/UI/AreaTitleCatalog.asset");

            Assert.AreEqual(3, catalog.Areas.Count);
            Assert.IsTrue(catalog.TryGetArea(MapZone.GlowcapCaverns, out AreaTitleEntry gc));
            Assert.AreEqual("GLOWCAP CAVERNS", gc.mainTitle);
            Assert.IsTrue(string.IsNullOrEmpty(gc.subTitle));

            Assert.IsTrue(catalog.TryGetArea(MapZone.Ribhaven, out AreaTitleEntry rh));
            Assert.AreEqual("RIBHAVEN", rh.mainTitle);
            Assert.IsTrue(string.IsNullOrEmpty(rh.subTitle));

            Assert.IsTrue(catalog.TryGetArea(MapZone.TrefoilSanctum, out AreaTitleEntry ts));
            Assert.AreEqual("TREFOIL SANCTUM", ts.mainTitle);
            Assert.IsTrue(string.IsNullOrEmpty(ts.subTitle));

            Assert.AreEqual(12, catalog.Bosses.Count);

            foreach (string id in ExpectedMainBossIds)
            {
                Assert.IsTrue(catalog.TryGetBoss(id, out BossTitleEntry boss), $"Missing boss {id}");
                Assert.IsTrue(boss.showTitle, $"Main boss {id} should have showTitle = true");
                Assert.IsTrue(string.IsNullOrEmpty(boss.subTitle), $"Boss {id} should have empty subTitle");
            }

            foreach (string id in ExpectedDisabledBossIds)
            {
                Assert.IsTrue(catalog.TryGetBoss(id, out BossTitleEntry nonBoss), $"Missing non-boss {id}");
                Assert.IsFalse(nonBoss.showTitle, $"Non-boss {id} should have showTitle = false");
            }
        }

        [Test]
        public void CorePersistent_HasCanvasAreaTitle_WithNoGraphicRaycaster()
        {
            Scene loadedScene = EditorSceneManager.OpenScene("Assets/Scenes/Core_Persistent.unity", OpenSceneMode.Additive);
            try
            {
                GameObject canvasGo = null;
                foreach (GameObject root in loadedScene.GetRootGameObjects())
                {
                    if (root.name == "Canvas_AreaTitle")
                    {
                        canvasGo = root;
                        break;
                    }
                }

                Assert.IsNotNull(canvasGo, "Canvas_AreaTitle should exist in Core_Persistent.unity");
                Canvas canvas = canvasGo.GetComponent<Canvas>();
                Assert.IsNotNull(canvas);
                Assert.AreEqual(55, canvas.sortingOrder);
                Assert.IsNull(canvasGo.GetComponent<GraphicRaycaster>(), "Canvas_AreaTitle should not block pointer raycasts");
                Assert.IsNotNull(canvasGo.GetComponent<AreaAndBossTitleController>());

                foreach (Graphic graphic in canvasGo.GetComponentsInChildren<Graphic>(true))
                {
                    Assert.IsFalse(graphic.raycastTarget, $"{graphic.name} should have raycastTarget = false");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(loadedScene, true);
            }
        }

        [Test]
        public void SecretPrefabs_HaveExpectedDualInverseHierarchy_AndAudioVolume1()
        {
            GameObject soundPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/SecretSoundRegion.prefab");
            GameObject unmaskPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/SecretMask_Unmasker.prefab");
            GameObject remaskPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/SecretMask_Remasker.prefab");
            GameObject inversePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Breakables/SecretMask_Inverse.prefab");

            Assert.IsNotNull(soundPrefab);
            Assert.IsNotNull(unmaskPrefab);
            Assert.IsNotNull(remaskPrefab);
            Assert.IsNotNull(inversePrefab);

            SecretSoundRegion soundRegion = soundPrefab.GetComponent<SecretSoundRegion>();
            SerializedObject soundSo = new(soundRegion);
            Assert.AreEqual(1f, soundSo.FindProperty("secretDiscoveredCue").FindPropertyRelative("volume").floatValue, 0.001f);

            SecretRoomMask unmask = unmaskPrefab.GetComponent<SecretRoomMask>();
            SerializedObject unmaskSo = new(unmask);
            Assert.AreEqual(1f, unmaskSo.FindProperty("secretDiscoveredCue").FindPropertyRelative("volume").floatValue, 0.001f);
            Assert.AreEqual(-5f, unmask.transform.Find("MaskVisual").localPosition.z, 0.001f);

            SecretRoomMask remask = remaskPrefab.GetComponent<SecretRoomMask>();
            Assert.AreEqual(-5f, remask.transform.Find("MaskVisual").localPosition.z, 0.001f);

            SecretRoomMask inverse = inversePrefab.GetComponent<SecretRoomMask>();
            Assert.AreEqual(SecretRoomMask.SecretMaskMode.InverseRemasker, inverse.Mode);
            Assert.IsNotNull(inverse.InverseVisualRoot, "SecretMask_Inverse.prefab should wire inverseVisualRoot");

            SpriteRenderer maskSr = inverse.transform.Find("MaskVisual")?.GetComponent<SpriteRenderer>();
            SpriteRenderer inverseSr = inverse.transform.Find("Inverse Mask")?.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(maskSr);
            Assert.IsNotNull(inverseSr);
            Assert.AreEqual(-5f, maskSr.transform.localPosition.z, 0.001f);
            Assert.AreEqual(-5f, inverseSr.transform.localPosition.z, 0.001f);
            Assert.AreEqual(0f, maskSr.color.a, 0.001f);
            Assert.AreEqual(1f, inverseSr.color.a, 0.001f);
        }

        [Test]
        public void All12PaintedSpikeRooms_HaveHazardRespawnTriggersAndMarkers()
        {
            foreach (string scenePath in PaintedSpikeScenePaths)
            {
                Assert.IsTrue(File.Exists(scenePath), $"Missing scene {scenePath}");
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                try
                {
                    int triggerCount = 0;
                    int markerCount = 0;
                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        HazardRespawnTrigger[] triggers = root.GetComponentsInChildren<HazardRespawnTrigger>(true);
                        triggerCount += triggers.Length;
                        for (int i = 0; i < triggers.Length; i++)
                        {
                            Assert.IsNotNull(triggers[i].RespawnMarker, $"{scenePath} -> {triggers[i].name} missing RespawnMarker");
                        }
                        markerCount += root.GetComponentsInChildren<HazardRespawnMarker>(true).Length;
                    }

                    Assert.Greater(triggerCount, 0, $"{scenePath} missing HazardRespawnTrigger");
                    Assert.Greater(markerCount, 0, $"{scenePath} missing HazardRespawnMarker");
                }
                finally
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
    }
}
