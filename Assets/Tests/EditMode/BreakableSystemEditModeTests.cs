using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Lumenfall.Tests.EditMode
{
    public class BreakableSystemEditModeTests
    {
        private static readonly string[] ExpectedPrefabNames =
        {
            "BreakableWall_Standard",
            "BreakableWall_LumenBolt_T1",
            "BreakableWall_EclipseLance_T2",
            "BreakableCeiling_AstralWail_T1",
            "BreakableCeiling_VoidTempest_T2",
            "BreakableFloor_Stone_T1",
            "BreakableFloor_Stone_T2",
            "BreakableFloor_Glass_T1",
            "SecretMask_Unmasker",
            "SecretMask_Remasker",
            "SecretMask_Inverse",
            "SecretSoundRegion"
        };

        [Test]
        public void BreakRequirementUtility_MatchesExpectedSourceAndTierMatrix()
        {
            Assert.IsTrue(BreakRequirementUtility.Matches(BreakRequirement.AnyNailOrSpell, BreakAttackSource.Nail, Player_Abilities.SpellTier.Base));
            Assert.IsTrue(BreakRequirementUtility.Matches(BreakRequirement.AnyNailOrSpell, BreakAttackSource.LumenBolt, Player_Abilities.SpellTier.Base));

            Assert.IsTrue(BreakRequirementUtility.Matches(BreakRequirement.NailOnly, BreakAttackSource.Nail, Player_Abilities.SpellTier.Base));
            Assert.IsFalse(BreakRequirementUtility.Matches(BreakRequirement.NailOnly, BreakAttackSource.LumenBolt, Player_Abilities.SpellTier.Upgraded));

            Assert.IsTrue(BreakRequirementUtility.Matches(BreakRequirement.StarfallT1OrHigher, BreakAttackSource.StarfallPlunge, Player_Abilities.SpellTier.Base));
            Assert.IsTrue(BreakRequirementUtility.Matches(BreakRequirement.StarfallT1OrHigher, BreakAttackSource.StarfallShockwave, Player_Abilities.SpellTier.Upgraded));
            Assert.IsFalse(BreakRequirementUtility.Matches(BreakRequirement.StarfallT1OrHigher, BreakAttackSource.Nail, Player_Abilities.SpellTier.Base));

            Assert.IsFalse(BreakRequirementUtility.Matches(BreakRequirement.StarfallT2Only, BreakAttackSource.StarfallPlunge, Player_Abilities.SpellTier.Base));
            Assert.IsTrue(BreakRequirementUtility.Matches(BreakRequirement.StarfallT2Only, BreakAttackSource.StarfallPlunge, Player_Abilities.SpellTier.Upgraded));
            Assert.IsTrue(BreakRequirementUtility.Matches(BreakRequirement.StarfallT2Only, BreakAttackSource.StarfallShockwave, Player_Abilities.SpellTier.Upgraded));

            Assert.IsTrue(BreakRequirementUtility.Matches(BreakRequirement.AstralWailT1OrHigher, BreakAttackSource.AstralWail, Player_Abilities.SpellTier.Base));
            Assert.IsFalse(BreakRequirementUtility.Matches(BreakRequirement.AstralWailT2Only, BreakAttackSource.AstralWail, Player_Abilities.SpellTier.Base));
            Assert.IsTrue(BreakRequirementUtility.Matches(BreakRequirement.AstralWailT2Only, BreakAttackSource.AstralWail, Player_Abilities.SpellTier.Upgraded));

            Assert.IsTrue(BreakRequirementUtility.Matches(BreakRequirement.LumenBoltT1OrHigher, BreakAttackSource.LumenBolt, Player_Abilities.SpellTier.Base));
            Assert.IsFalse(BreakRequirementUtility.Matches(BreakRequirement.LumenBoltT2Only, BreakAttackSource.LumenBolt, Player_Abilities.SpellTier.Base));
            Assert.IsTrue(BreakRequirementUtility.Matches(BreakRequirement.LumenBoltT2Only, BreakAttackSource.LumenBolt, Player_Abilities.SpellTier.Upgraded));

            Assert.IsTrue(BreakRequirementUtility.Matches(BreakRequirement.NailArtAny, BreakAttackSource.NailArtGreat, Player_Abilities.SpellTier.Base));
            Assert.IsTrue(BreakRequirementUtility.Matches(BreakRequirement.NailArtDash, BreakAttackSource.NailArtDash, Player_Abilities.SpellTier.Base));
            Assert.IsFalse(BreakRequirementUtility.Matches(BreakRequirement.NailArtDash, BreakAttackSource.NailArtCyclone, Player_Abilities.SpellTier.Base));
        }

        [Test]
        public void BreakRequirementUtility_MatchesDirectionFlagsCorrectly()
        {
            Assert.IsTrue(BreakRequirementUtility.MatchesDirection(BreakAllowedDirection.Any, Vector2.right));
            Assert.IsTrue(BreakRequirementUtility.MatchesDirection(BreakAllowedDirection.FromLeft, Vector2.right));
            Assert.IsFalse(BreakRequirementUtility.MatchesDirection(BreakAllowedDirection.FromLeft, Vector2.left));
            Assert.IsTrue(BreakRequirementUtility.MatchesDirection(BreakAllowedDirection.FromRight, Vector2.left));
            Assert.IsTrue(BreakRequirementUtility.MatchesDirection(BreakAllowedDirection.FromBelow, Vector2.up));
            Assert.IsTrue(BreakRequirementUtility.MatchesDirection(BreakAllowedDirection.FromAbove, Vector2.down));
            Assert.IsFalse(BreakRequirementUtility.MatchesDirection(BreakAllowedDirection.None, Vector2.right));
        }

        [Test]
        public void AllTwelveBreakableAndMaskPrefabs_ExistAndAreWiredCleanly()
        {
            int breakableLayer = LayerMask.NameToLayer("Breakable");
            Assert.GreaterOrEqual(breakableLayer, 0, "Layer 'Breakable' must exist.");

            foreach (string prefabName in ExpectedPrefabNames)
            {
                string path = $"Assets/Prefabs/World/Breakables/{prefabName}.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing prefab: {path}");

                Collider2D col = prefab.GetComponent<Collider2D>();
                Assert.IsNotNull(col, $"{prefabName} is missing Collider2D");

                if (prefabName.StartsWith("Breakable"))
                {
                    Assert.AreEqual(breakableLayer, prefab.layer, $"{prefabName} must be on Breakable layer.");
                    Assert.IsFalse(col.isTrigger, $"{prefabName} collider must start solid (isTrigger=false).");
                    Assert.IsNotNull(prefab.GetComponent<PersistentBoolItem>(), $"{prefabName} must have PersistentBoolItem.");

                    BreakableSurfaceBase surface = prefab.GetComponent<BreakableSurfaceBase>();
                    Assert.IsNotNull(surface, $"{prefabName} must have BreakableSurfaceBase.");

                    Transform active = prefab.transform.Find("Active");
                    Transform inactive = prefab.transform.Find("Inactive");
                    Assert.IsNotNull(active, $"{prefabName} missing Active child.");
                    Assert.IsNotNull(inactive, $"{prefabName} missing Inactive child.");
                    Assert.IsTrue(active.gameObject.activeSelf, $"{prefabName} Active child must start enabled.");
                    Assert.IsFalse(inactive.gameObject.activeSelf, $"{prefabName} Inactive child must start disabled.");
                }
                else
                {
                    Assert.AreEqual(0, prefab.layer, $"{prefabName} must be on Default layer.");
                    Assert.IsTrue(col.isTrigger, $"{prefabName} collider must be a trigger.");
                }
            }
        }

        [Test]
        public void PlayerAndSpellPrefabs_HaveBreakableLayerMaskAndCorrectSpellTiers()
        {
            int breakableBit = 1 << LayerMask.NameToLayer("Breakable");

            GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(player);
            SerializedObject playerCombatSo = new SerializedObject(player.GetComponent<Entity_Combat>());
            Assert.AreNotEqual(0, playerCombatSo.FindProperty("whatIsBreakable").intValue & breakableBit,
                "Player Entity_Combat.whatIsBreakable must include Breakable layer.");

            AssertSpellPrefab("Assets/Prefabs/LumenBolt_Projectile.prefab", typeof(LumenBolt_Projectile), breakableBit, Player_Abilities.SpellTier.Base);
            AssertSpellPrefab("Assets/Prefabs/EclipseLance_Projectile.prefab", typeof(LumenBolt_Projectile), breakableBit, Player_Abilities.SpellTier.Upgraded);
            AssertSpellPrefab("Assets/Prefabs/AstralWail_Burst.prefab", typeof(AstralWail_Burst), breakableBit, Player_Abilities.SpellTier.Base);
            AssertSpellPrefab("Assets/Prefabs/VoidTempest_Burst.prefab", typeof(AstralWail_Burst), breakableBit, Player_Abilities.SpellTier.Upgraded);
            AssertSpellPrefab("Assets/Prefabs/Starfall_Shockwave.prefab", typeof(Starfall_Shockwave), breakableBit, Player_Abilities.SpellTier.Base);
            AssertSpellPrefab("Assets/Prefabs/Cataclysm_Shockwave.prefab", typeof(Starfall_Shockwave), breakableBit, Player_Abilities.SpellTier.Upgraded);
            AssertSpellPrefab("Assets/Prefabs/Cataclysm_MegaWave.prefab", typeof(Starfall_Shockwave), breakableBit, Player_Abilities.SpellTier.Upgraded);
        }

        private static void AssertSpellPrefab(string path, System.Type componentType, int breakableBit, Player_Abilities.SpellTier expectedTier)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, $"Missing spell prefab {path}");
            Component comp = prefab.GetComponent(componentType);
            Assert.IsNotNull(comp, $"Missing {componentType.Name} on {path}");

            SerializedObject so = new SerializedObject(comp);
            Assert.AreNotEqual(0, so.FindProperty("whatIsBreakable").intValue & breakableBit,
                $"{path} must include Breakable layer in whatIsBreakable.");
            Assert.AreEqual((int)expectedTier, so.FindProperty("spellTier").intValue,
                $"{path} must have spellTier == {expectedTier}.");
        }
    }
}
