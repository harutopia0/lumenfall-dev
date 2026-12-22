using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Lumenfall.Core;

namespace Lumenfall.Tests.EditMode
{
    public class AbilityAndWorldWave2EditModeTests
    {
        [Test]
        public void AbilityCatalog_HasAll14EntriesWithCustomFantasyIcons()
        {
            AbilityCatalogSO catalog = AssetDatabase.LoadAssetAtPath<AbilityCatalogSO>("Assets/Data/AbilityCatalog.asset");
            Assert.IsNotNull(catalog, "Missing Assets/Data/AbilityCatalog.asset");

            AbilityId[] expectedIds = Enum.GetValues(typeof(AbilityId))
                .Cast<AbilityId>()
                .Where(id => id != AbilityId.None)
                .ToArray();

            Assert.AreEqual(14, expectedIds.Length);
            foreach (AbilityId id in expectedIds)
            {
                Assert.IsTrue(catalog.TryGetEntry(id, out AbilityDisplayData data), $"Catalog missing {id}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(data.displayName), $"Empty displayName for {id}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(data.description), $"Empty description for {id}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(data.controlHint), $"Empty controlHint for {id}");
                Assert.IsNotNull(data.icon, $"Missing custom icon for {id}");

                string iconPath = AssetDatabase.GetAssetPath(data.icon);
                Assert.IsTrue(iconPath.StartsWith("Assets/Graphics/UI/AbilityIcons/"), $"Icon for {id} must be custom icon, got {iconPath}");
            }
        }

        [Test]
        public void CollectAnimations_ExistWithValidModdedFramesAndControllerStates()
        {
            var expected = new (string clipName, string stateName)[]
            {
                ("playerCollectNormal1", "CollectNormal1"),
                ("playerCollectNormal2", "CollectNormal2"),
                ("playerCollectNormal3", "CollectNormal3"),
                ("playerCollectStandToIdle", "CollectStandToIdle"),
                ("playerCollectMagical1", "CollectMagical1"),
                ("playerCollectMagical2", "CollectMagical2"),
                ("playerCollectMagical3", "CollectMagical3"),
                ("playerCollectMagical3b", "CollectMagical3b"),
                ("playerCollectMagicalFall", "CollectMagicalFall"),
                ("playerCollectMagicalLand", "CollectMagicalLand"),
                ("playerCollectSeraphLand", "CollectSeraphLand"),
                ("playerCollectSurge1", "CollectSurge1"),
                ("playerCollectSurge2", "CollectSurge2"),
                ("playerCollectSurge3", "CollectSurge3"),
                ("playerCollectSurge4", "CollectSurge4"),
                ("playerCollectVoidTempest", "CollectVoidTempest"),
            };

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/AnimatorControllers/Player.controller");
            Assert.IsNotNull(controller);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            foreach (var (clipName, stateName) in expected)
            {
                string clipPath = $"Assets/Animations/Player/{clipName}.anim";
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                Assert.IsNotNull(clip, $"Missing clip {clipPath}");

                EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                Assert.IsTrue(bindings.Length > 0, $"Clip {clipName} has no sprite bindings");
                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
                Assert.IsTrue(keys.Length > 0, $"Clip {clipName} has 0 keyframes");

                foreach (ObjectReferenceKeyframe k in keys)
                {
                    Assert.IsNotNull(k.value, $"Null sprite keyframe in {clipName}");
                    string spriteAssetPath = AssetDatabase.GetAssetPath(k.value);
                    Assert.IsFalse(spriteAssetPath.Contains("149-collect-shadow"), $"Unmodded 149-collect-shadow referenced in {clipName}");
                }

                AnimatorState state = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == stateName);
                Assert.IsNotNull(state, $"Missing AnimatorState {stateName} in Player.controller");
                Assert.AreEqual(clip, state.motion, $"State {stateName} motion mismatch");
            }
        }

        [Test]
        public void All15NewPrefabs_ExistWithExpectedComponentsAndExplicitPooledObject()
        {
            GameObject spellOrb = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/SpellGetOrb_VFX.prefab");
            Assert.IsNotNull(spellOrb);
            Assert.IsNotNull(spellOrb.GetComponent<PooledObject>());
            Assert.IsNotNull(spellOrb.GetComponent<SpellGetOrbVFX>());

            GameObject turretProj = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/PracticeTurret_Projectile.prefab");
            Assert.IsNotNull(turretProj);
            Assert.IsNotNull(turretProj.GetComponent<PooledObject>());
            Assert.IsNotNull(turretProj.GetComponent<PracticeTurretProjectile>());

            AssertWorldPrefab<AbilityPickup>("AbilityPickup_Pedestal.prefab");
            AssertWorldPrefab<AbilityGate>("AbilityGate.prefab");
            AssertWorldPrefab<FountainLockSwitch>("FountainLockSwitch.prefab");
            AssertWorldPrefab<FountainGate>("FountainGate.prefab");
            AssertWorldPrefab<PrismBeamEmitter>("PrismBeam_Puzzle.prefab");
            AssertWorldPrefab<PrismBeamEmitter>("PrismBeam_TimedHazard.prefab");
            AssertWorldPrefab<PrismMirror>("PrismMirror.prefab");
            AssertWorldPrefab<PrismMirrorBell>("PrismMirror_Bell.prefab");
            AssertWorldPrefab<PrismCrystalReceiver>("PrismCrystalReceiver.prefab");
            AssertWorldPrefab<PracticeTurret>("PracticeTurret.prefab");
            GameObject hedge = AssertWorldPrefab<VeilHedge>("VeilHedge.prefab");
            Assert.AreEqual(LayerMask.NameToLayer("Enemy"), hedge.layer);
            Assert.IsNull(hedge.GetComponent<Enemy_Health>());

            AssertWorldPrefab<WorldChest>("WorldChest.prefab");
            AssertWorldPrefab<NpcInteractable>("NpcInteractable.prefab");
        }

        [Test]
        public void PlayerPrefabAndCorePersistent_HaveAcquireAndDialogueWiring()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(playerPrefab);
            Player p = playerPrefab.GetComponent<Player>();
            Assert.IsNotNull(p);
            Assert.IsNotNull(p.AbilityCatalog, "Player.prefab must reference AbilityCatalog");
            Assert.IsNotNull(p.SpellGetOrbVfxPrefab, "Player.prefab must reference SpellGetOrb_VFX");

            // Preserve playtest defaults on Player.prefab
            Player_Abilities ab = playerPrefab.GetComponent<Player_Abilities>();
            Assert.IsTrue(ab.HasGaleStep);
            Assert.IsTrue(ab.HasBriarGrip);
            Assert.IsTrue(ab.HasSeraphWings);
            Assert.IsTrue(ab.HasAstralSurge);

            Scene coreScene = EditorSceneManager.OpenScene("Assets/Scenes/Core_Persistent.unity", OpenSceneMode.Additive);
            try
            {
                AbilityAcquirePopupController popup = coreScene.GetRootGameObjects()
                    .Select(g => g.GetComponentInChildren<AbilityAcquirePopupController>(true))
                    .FirstOrDefault(c => c != null);
                Assert.IsNotNull(popup, "Core_Persistent missing AbilityAcquirePopupController");

                DialogueBoxController dialogue = coreScene.GetRootGameObjects()
                    .Select(g => g.GetComponentInChildren<DialogueBoxController>(true))
                    .FirstOrDefault(c => c != null);
                Assert.IsNotNull(dialogue, "Core_Persistent missing DialogueBoxController");
            }
            finally
            {
                EditorSceneManager.CloseScene(coreScene, true);
            }
        }

        private static GameObject AssertWorldPrefab<T>(string fileName) where T : Component
        {
            string path = $"Assets/Prefabs/World/Interactables/{fileName}";
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(go, $"Missing prefab {path}");
            Assert.IsNotNull(go.GetComponent<T>(), $"Prefab {fileName} missing {typeof(T).Name}");
            return go;
        }
    }
}
