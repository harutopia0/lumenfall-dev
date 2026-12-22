using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Lumenfall.Core;

namespace Lumenfall.Tests.EditMode
{
    public class BladeArtsAndPropsEditModeTests
    {
        [Test]
        public void AllSevenNewWorldPropAndOrbPrefabs_ExistWithExpectedComponents()
        {
            GameObject orb = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/LumenOrb_VFX.prefab");
            Assert.IsNotNull(orb, "Missing LumenOrb_VFX.prefab");
            Assert.IsNotNull(orb.GetComponent<PooledObject>());
            Assert.IsNotNull(orb.GetComponent<LumenOrb_Pickup>());

            GameObject totemFinite = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/LumenTotem_Finite.prefab");
            Assert.IsNotNull(totemFinite);
            Assert.IsFalse(totemFinite.GetComponent<LumenTotem>().IsInfinite);
            Assert.IsNotNull(totemFinite.GetComponent<PersistentBoolItem>());
            Assert.IsTrue(totemFinite.GetComponent<PersistentBoolItem>().semiPersistent);

            GameObject totemInf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/LumenTotem_Infinite.prefab");
            Assert.IsNotNull(totemInf);
            Assert.IsTrue(totemInf.GetComponent<LumenTotem>().IsInfinite);

            GameObject lever = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/ShortcutLever.prefab");
            Assert.IsNotNull(lever);
            Assert.IsNotNull(lever.GetComponent<ShortcutLever>());
            Assert.IsNotNull(lever.GetComponent<PersistentBoolItem>());

            GameObject gateVert = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/ShortcutGate_Vertical.prefab");
            Assert.IsNotNull(gateVert);
            Assert.IsNotNull(gateVert.GetComponent<ShortcutGate>());
            Assert.IsNotNull(gateVert.GetComponent<PersistentBoolItem>());

            GameObject hatchHoriz = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/OneWayHatch_Horizontal.prefab");
            Assert.IsNotNull(hatchHoriz);
            Assert.IsNotNull(hatchHoriz.GetComponent<ShortcutGate>());

            GameObject veilGate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/VeilGate.prefab");
            Assert.IsNotNull(veilGate);
            Assert.IsNotNull(veilGate.GetComponent<VeilGate>());
        }

        [Test]
        public void PlayerPrefabAndController_HaveBladeArtsAndBenchOverhaulWiring()
        {
            GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(player);

            Player_BladeArts ba = player.GetComponent<Player_BladeArts>();
            Assert.IsNotNull(ba, "Player.prefab must have Player_BladeArts");
            Assert.IsNotNull(player.transform.Find("BladeArt_Charge_VFX"));
            Assert.IsNotNull(player.transform.Find("BladeArt_Ready_VFX"));
            Assert.IsNotNull(player.transform.Find("SunderSlash_VFX"));
            Assert.IsNotNull(player.transform.Find("GaleRend_VFX"));
            Assert.IsNotNull(player.transform.Find("TempestWhirl_VFX"));

            SerializedObject audioSo = new SerializedObject(player.GetComponent<Player_Audio>());
            Assert.Greater(audioSo.FindProperty("benchRestCue").FindPropertyRelative("clips").arraySize, 0,
                "Player_Audio.benchRestCue must have Bench_Rest clip wired.");

            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/AnimatorControllers/Player.controller");
            Assert.IsNotNull(ctrl);
            string[] expectedParams = { "sunderSlash", "galeRend", "tempestWhirlStart", "tempestWhirlLoop", "tempestWhirlEnd", "sitFallAsleep", "sitAsleep" };
            foreach (string p in expectedParams)
            {
                bool found = false;
                foreach (var param in ctrl.parameters)
                {
                    if (param.name == p) { found = true; break; }
                }
                Assert.IsTrue(found, $"Player.controller missing parameter '{p}'");
            }
        }

        [Test]
        public void SceneData_GlobalBoolFlags_SaveReadAndResetCleanly()
        {
            SceneData.Instance.Reset();
            Assert.IsFalse(SceneData.Instance.GetGlobalBool("rh14_rh02_hatch"));
            SceneData.Instance.SetGlobalBool("rh14_rh02_hatch", true);
            Assert.IsTrue(SceneData.Instance.GetGlobalBool("rh14_rh02_hatch"));
            SceneData.Instance.Reset();
            Assert.IsFalse(SceneData.Instance.GetGlobalBool("rh14_rh02_hatch"));
        }

        [Test]
        public void BoneLiftAndCallChainPrefabs_ExistWithExpectedComponentsAndAudio()
        {
            GameObject liftPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/BoneLift.prefab");
            Assert.IsNotNull(liftPrefab, "Missing BoneLift.prefab");
            Assert.AreEqual(LayerMask.NameToLayer("Ground"), liftPrefab.layer);

            Rigidbody2D rb = liftPrefab.GetComponent<Rigidbody2D>();
            Assert.IsNotNull(rb);
            Assert.AreEqual(RigidbodyType2D.Kinematic, rb.bodyType);
            Assert.AreEqual(RigidbodyInterpolation2D.Interpolate, rb.interpolation);

            BoxCollider2D deckCol = liftPrefab.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(deckCol);
            Assert.IsFalse(deckCol.isTrigger);
            Assert.IsNotNull(liftPrefab.GetComponent<PersistentBoolItem>());

            BoneLift lift = liftPrefab.GetComponent<BoneLift>();
            Assert.IsNotNull(lift);
            Assert.AreEqual(24f, lift.RideSpeed, 0.01f);
            Assert.AreEqual(36f, lift.CallSpeed, 0.01f);

            SerializedObject liftSo = new SerializedObject(lift);
            Assert.Greater(liftSo.FindProperty("activateCue").FindPropertyRelative("clips").arraySize, 0,
                "BoneLift.activateCue must have BoneLift_Activate wired.");
            Assert.Greater(liftSo.FindProperty("arriveCue").FindPropertyRelative("clips").arraySize, 0,
                "BoneLift.arriveCue must have BoneLift_Arrive wired.");

            AudioSource loopSrc = liftPrefab.GetComponent<AudioSource>();
            Assert.IsNotNull(loopSrc);
            Assert.IsNotNull(loopSrc.clip, "BoneLift AudioSource must have BoneLift_MovingLoop wired.");

            Transform cabinChainTr = liftPrefab.transform.Find("CabinChain");
            Assert.IsNotNull(cabinChainTr, "BoneLift.prefab must include CabinChain child.");
            Assert.AreEqual(LayerMask.NameToLayer("Breakable"), cabinChainTr.gameObject.layer);
            BoxCollider2D cabinChainCol = cabinChainTr.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(cabinChainCol);
            Assert.IsTrue(cabinChainCol.isTrigger, "CabinChain collider must be trigger so player walks past freely.");
            BoneLiftChain cabinChain = cabinChainTr.GetComponent<BoneLiftChain>();
            Assert.IsNotNull(cabinChain);
            Assert.AreEqual(BoneLiftChain.ChainAction.ToggleCabin, cabinChain.Action);
            Assert.AreEqual(lift, cabinChain.TargetLift);

            GameObject callChainPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/BoneLift_CallChain.prefab");
            Assert.IsNotNull(callChainPrefab, "Missing BoneLift_CallChain.prefab");
            Assert.AreEqual(LayerMask.NameToLayer("Breakable"), callChainPrefab.layer);
            BoxCollider2D callCol = callChainPrefab.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(callCol);
            Assert.IsTrue(callCol.isTrigger);
            Assert.IsNotNull(callChainPrefab.GetComponent<BoneLiftChain>());
        }
    }
}
