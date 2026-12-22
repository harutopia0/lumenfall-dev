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
    public class AbilityAndWorldWave2PlayModeTests
    {
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        private readonly List<GameObject> spawned = new List<GameObject>();
        private Player corePlayer;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            SceneData.Instance.Reset();
            corePlayer = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
            if (corePlayer != null)
            {
                corePlayer.gameObject.SetActive(false);
            }
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            for (int i = spawned.Count - 1; i >= 0; i--)
            {
                if (spawned[i] != null) Object.Destroy(spawned[i]);
            }
            spawned.Clear();
            if (corePlayer != null)
            {
                corePlayer.gameObject.SetActive(true);
            }
            yield return null;
        }

        private GameObject TrackGo(GameObject go)
        {
            if (go != null) spawned.Add(go);
            return go;
        }

        private static StateMachine GetStateMachine(Player player)
        {
            FieldInfo fi = typeof(Entity).GetField("stateMachine", BindingFlags.Instance | BindingFlags.NonPublic);
            return fi != null ? fi.GetValue(player) as StateMachine : null;
        }

        private Player SpawnGroundedPlayer(Vector3 pos)
        {
            GameObject ground = TrackGo(new GameObject("TestGround"));
            ground.layer = LayerMask.NameToLayer("Ground");
            ground.transform.position = new Vector3(pos.x, pos.y - 2f, 0f);
            BoxCollider2D gbox = ground.AddComponent<BoxCollider2D>();
            gbox.size = new Vector2(80f, 2f);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            GameObject playerGo = TrackGo(Object.Instantiate(prefab, pos, Quaternion.identity));
            return playerGo.GetComponent<Player>();
        }

        private AbilityAcquirePopupController EnsurePopupController()
        {
            AbilityAcquirePopupController existing = Object.FindAnyObjectByType<AbilityAcquirePopupController>(FindObjectsInactive.Include);
            if (existing != null) return existing;

            GameObject go = TrackGo(new GameObject("Test_AbilityAcquirePopup"));
            CanvasGroup cg = go.AddComponent<CanvasGroup>();
            GameObject content = new GameObject("Content");
            content.transform.SetParent(go.transform, false);
            AbilityAcquirePopupController ctrl = go.AddComponent<AbilityAcquirePopupController>();
            ctrl.ConfigureBasicForTest(cg, content);
            return ctrl;
        }

        private DialogueBoxController EnsureDialogueController()
        {
            DialogueBoxController existing = Object.FindAnyObjectByType<DialogueBoxController>(FindObjectsInactive.Include);
            if (existing != null) return existing;

            GameObject go = TrackGo(new GameObject("Test_DialogueBox"));
            CanvasGroup cg = go.AddComponent<CanvasGroup>();
            GameObject box = new GameObject("Box");
            box.transform.SetParent(go.transform, false);
            DialogueBoxController ctrl = go.AddComponent<DialogueBoxController>();
            ctrl.ConfigureBasicForTest(cg, box);
            return ctrl;
        }

        [UnityTest]
        public IEnumerator AbilityPickup_EnforcesPrerequisite_ThenAcquiresAndOpensAbilityGate()
        {
            AbilityAcquirePopupController popup = EnsurePopupController();
            Player player = SpawnGroundedPlayer(Vector3.zero);
            yield return null;

            player.abilities.SetLumenBoltTier(Player_Abilities.SpellTier.Locked);
            Assert.IsFalse(player.abilities.HasAbility(AbilityId.EclipseLance));

            AbilityCatalogSO catalog = AssetDatabase.LoadAssetAtPath<AbilityCatalogSO>("Assets/Data/AbilityCatalog.asset");
            GameObject pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/AbilityPickup_Pedestal.prefab");
            GameObject pickupGo = TrackGo(Object.Instantiate(pickupPrefab, new Vector3(1.2f, 0f, 0f), Quaternion.identity));
            AbilityPickup pickup = pickupGo.GetComponent<AbilityPickup>();
            pickup.Configure(AbilityId.EclipseLance, catalog, enforcePrerequisite: true);

            GameObject gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/AbilityGate.prefab");
            GameObject gateGo = TrackGo(Object.Instantiate(gatePrefab, new Vector3(5f, 0f, 0f), Quaternion.identity));
            AbilityGate gate = gateGo.GetComponent<AbilityGate>();
            gate.Configure(AbilityId.EclipseLance);
            yield return null;

            // Missing LumenBolt prerequisite -> rejected
            Assert.IsFalse(pickup.TryInteract(player));
            Assert.IsFalse(player.abilities.HasAbility(AbilityId.EclipseLance));
            Assert.IsFalse(gate.IsOpen);

            // Grant base LumenBolt -> now pickup succeeds
            player.abilities.SetLumenBoltTier(Player_Abilities.SpellTier.Base);
            Assert.IsTrue(pickup.TryInteract(player));
            Assert.IsTrue(player.IsAcquiringAbility);

            float timeout = 5f;
            while (timeout > 0f && !player.abilities.HasAbility(AbilityId.EclipseLance))
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(player.abilities.HasAbility(AbilityId.EclipseLance), "Ability should unlock after orb climax");
            Assert.IsTrue(gate.IsOpen, "AbilityGate must open upon unlock event");

            if (popup != null && popup.IsOpen)
            {
                popup.Dismiss(forceImmediate: true);
            }

            float returnTimeout = 2.5f;
            while (returnTimeout > 0f && player.IsAcquiringAbility)
            {
                returnTimeout -= Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(player.IsAcquiringAbility, "Player should return to idle after popup dismissal");
        }

        [UnityTest]
        public IEnumerator FountainLockSwitchAndFountainGate_ToggleBidirectionallyAcrossStateAAndB()
        {
            GameObject switchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/FountainLockSwitch.prefab");
            GameObject gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/FountainGate.prefab");

            GameObject swGo = TrackGo(Object.Instantiate(switchPrefab, Vector3.zero, Quaternion.identity));
            FountainLockSwitch sw = swGo.GetComponent<FountainLockSwitch>();

            GameObject gateAGo = TrackGo(Object.Instantiate(gatePrefab, new Vector3(4f, 0f, 0f), Quaternion.identity));
            FountainGate gateOpenInA = gateAGo.GetComponent<FountainGate>();
            gateOpenInA.Configure("fountain_lock_state_b", shouldOpenInStateB: false, new Vector3(0f, 4f, 0f));

            GameObject gateBGo = TrackGo(Object.Instantiate(gatePrefab, new Vector3(8f, 0f, 0f), Quaternion.identity));
            FountainGate gateOpenInB = gateBGo.GetComponent<FountainGate>();
            gateOpenInB.Configure("fountain_lock_state_b", shouldOpenInStateB: true, new Vector3(0f, 4f, 0f));

            yield return null;

            Assert.IsFalse(sw.IsStateB);
            Assert.IsTrue(gateOpenInA.IsOpen);
            Assert.IsFalse(gateOpenInB.IsOpen);

            BreakHitResult hit1 = sw.TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, Vector2.zero, Vector2.right));
            Assert.AreEqual(BreakHitResult.Damaged, hit1);
            yield return null;

            Assert.IsTrue(sw.IsStateB);
            Assert.IsTrue(SceneData.Instance.GetGlobalBool("fountain_lock_state_b"));
            Assert.IsFalse(gateOpenInA.IsOpen);
            Assert.IsTrue(gateOpenInB.IsOpen);

            sw.ToggleState(immediate: true);
            yield return null;
            Assert.IsFalse(sw.IsStateB);
            Assert.IsTrue(gateOpenInA.IsOpen);
            Assert.IsFalse(gateOpenInB.IsOpen);
        }

        [UnityTest]
        public IEnumerator PrismPuzzle_BouncingOffMirrorOpensCrystalGate_AndTimedHazardCyclesCleanly()
        {
            GameObject emitterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/PrismBeam_Puzzle.prefab");
            GameObject mirrorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/PrismMirror.prefab");
            GameObject bellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/PrismMirror_Bell.prefab");
            GameObject receiverPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/PrismCrystalReceiver.prefab");
            GameObject gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/ShortcutGate_Vertical.prefab");

            int interactiveMask = 1 << LayerMask.NameToLayer("Interactive");
            int groundMask = 1 << LayerMask.NameToLayer("Ground");

            GameObject mirrorGo = TrackGo(Object.Instantiate(mirrorPrefab, new Vector3(4f, 0f, 0f), Quaternion.identity));
            PrismMirror mirror = mirrorGo.GetComponent<PrismMirror>();
            mirror.ConfigureDirections(Vector2.up, Vector2.right, startStateB: false);

            GameObject bellGo = TrackGo(Object.Instantiate(bellPrefab, new Vector3(4f, -2f, 0f), Quaternion.identity));
            PrismMirrorBell bell = bellGo.GetComponent<PrismMirrorBell>();
            bell.Configure(mirror);

            GameObject gateGo = TrackGo(Object.Instantiate(gatePrefab, new Vector3(12f, 0f, 0f), Quaternion.identity));
            ShortcutGate gate = gateGo.GetComponent<ShortcutGate>();

            GameObject receiverGo = TrackGo(Object.Instantiate(receiverPrefab, new Vector3(8f, 0f, 0f), Quaternion.identity));
            PrismCrystalReceiver receiver = receiverGo.GetComponent<PrismCrystalReceiver>();
            receiver.Configure(new[] { gate }, chargeSeconds: 0.1f);

            GameObject emitterGo = TrackGo(Object.Instantiate(emitterPrefab, Vector3.zero, Quaternion.identity));
            PrismBeamEmitter emitter = emitterGo.GetComponent<PrismBeamEmitter>();
            emitter.Configure(PrismBeamEmitter.PrismBeamMode.ContinuousPuzzle, Vector2.right, groundMask, interactiveMask);

            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(receiver.IsSolved, "Before ringing bell, mirror reflects UP, not RIGHT");

            bell.TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, Vector2.zero, Vector2.right));

            float t = 1f;
            while (t > 0f && !receiver.IsSolved)
            {
                t -= Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(receiver.IsSolved, "Crystal receiver should solve once beam hits");
            Assert.IsTrue(gate.IsOpen, "Crystal receiver must open linked ShortcutGate");

            // TimedHazard phase & damage verification
            Player player = SpawnGroundedPlayer(new Vector3(0f, -10f, 0f));
            GameObject hazardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/PrismBeam_TimedHazard.prefab");
            GameObject hazardGo = TrackGo(Object.Instantiate(hazardPrefab, new Vector3(-4f, -10f, 0f), Quaternion.identity));
            PrismBeamEmitter hazard = hazardGo.GetComponent<PrismBeamEmitter>();
            hazard.Configure(PrismBeamEmitter.PrismBeamMode.TimedHazard, Vector2.right, groundMask, 0,
                chargeSec: 0.15f, fireSec: 0.35f, cooldownSec: 0.25f, phaseOffset: 0f);

            yield return null;
            Assert.AreEqual(PrismBeamEmitter.HazardPhase.Charge, hazard.CurrentHazardPhase);
            Assert.AreEqual(5, player.health.CurrentMasks, "Charge phase must deal 0 damage");

            float waitFire = 0.6f;
            while (waitFire > 0f && hazard.CurrentHazardPhase != PrismBeamEmitter.HazardPhase.Fire)
            {
                waitFire -= Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
            Assert.AreEqual(PrismBeamEmitter.HazardPhase.Fire, hazard.CurrentHazardPhase);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(4, player.health.CurrentMasks, "Fire phase must deal 1 damage to unshielded player");
        }

        [UnityTest]
        public IEnumerator PracticeTurretAndVeilHedge_BlockNormalAndAllowUmbralVeilPassThrough()
        {
            Player player = SpawnGroundedPlayer(new Vector3(-3f, 0f, 0f));
            yield return null;

            GameObject hedgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/VeilHedge.prefab");
            GameObject hedgeGo = TrackGo(Object.Instantiate(hedgePrefab, new Vector3(0f, 0f, 0f), Quaternion.identity));
            VeilHedge hedge = hedgeGo.GetComponent<VeilHedge>();
            hedge.Configure("ts18_veil_passed");

            Assert.AreEqual(BreakHitResult.Rejected, hedge.TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, Vector2.zero, Vector2.right)));
            Assert.IsTrue(hedge.IsBlockingColliderEnabled);

            GameObject turretPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/PracticeTurret.prefab");
            GameObject projPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/PracticeTurret_Projectile.prefab");
            GameObject turretGo = TrackGo(Object.Instantiate(turretPrefab, new Vector3(6f, 4f, 0f), Quaternion.identity));
            PracticeTurret turret = turretGo.GetComponent<PracticeTurret>();
            turret.Configure(PracticeTurret.TurretMode.FallingCurtain, projPrefab, Vector2.down, 10f, 0.4f, 12f, 0);
            PracticeTurretProjectile proj = turret.SpawnProjectile();
            Assert.IsNotNull(proj, "Turret should spawn pooled PracticeTurretProjectile");
            TrackGo(proj.gameObject);

            player.abilities.SetGaleStepUnlocked(true);
            player.abilities.SetUmbralVeilUnlocked(true);
            StateMachine sm = GetStateMachine(player);
            Assert.IsNotNull(sm);
            sm.ChangeState(player.galeStepState);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(player.IsUmbralVeilDashing);
            Assert.IsFalse(hedge.IsBlockingColliderEnabled, "VeilHedge must disable blocking collider during Umbral Veil dash");
        }

        [UnityTest]
        public IEnumerator WorldChest_OpensOnNailHit_HealsMask_AndSpawnsLumenOrbs()
        {
            Player player = SpawnGroundedPlayer(Vector3.zero);
            yield return null;

            player.health.TakeDamage(1, null);
            Assert.AreEqual(4, player.health.CurrentMasks);

            GameObject chestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/WorldChest.prefab");
            GameObject chestGo = TrackGo(Object.Instantiate(chestPrefab, new Vector3(1.5f, 0f, 0f), Quaternion.identity));
            WorldChest chest = chestGo.GetComponent<WorldChest>();

            BreakHitResult res = chest.TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, Vector2.zero, Vector2.right, player.gameObject));
            Assert.AreEqual(BreakHitResult.Broken, res);
            Assert.IsTrue(chest.IsOpened);
            Assert.AreEqual(5, player.health.CurrentMasks, "WorldChest should heal 1 mask if player is damaged");
            yield return null;
        }

        [UnityTest]
        public IEnumerator NpcInteractable_RunsDialogueAndCantorGrantsAstralWail()
        {
            AbilityAcquirePopupController popup = EnsurePopupController();
            DialogueBoxController dialogueBox = EnsureDialogueController();
            Player player = SpawnGroundedPlayer(Vector3.zero);
            yield return null;

            player.abilities.SetAstralWailTier(Player_Abilities.SpellTier.Locked);

            DialogueSequenceAsset cantorSeq = AssetDatabase.LoadAssetAtPath<DialogueSequenceAsset>("Assets/Data/Dialogues/Dialogue_RibhavenCantor.asset");
            Assert.IsNotNull(cantorSeq);

            GameObject npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/NpcInteractable.prefab");
            GameObject npcGo = TrackGo(Object.Instantiate(npcPrefab, new Vector3(1.5f, 0f, 0f), Quaternion.identity));
            NpcInteractable npc = npcGo.GetComponent<NpcInteractable>();
            npc.Configure("test_cantor", cantorSeq, cantorSeq, AbilityId.AstralWail);

            Assert.IsTrue(npc.TryInteract(player));
            Assert.IsTrue(player.IsInDialogue);
            Assert.IsTrue(dialogueBox.IsOpen);

            int safety = 12;
            while (dialogueBox.IsOpen && safety-- > 0)
            {
                dialogueBox.AdvanceOrClose();
                yield return null;
            }
            Assert.IsFalse(dialogueBox.IsOpen);
            Assert.IsTrue(npc.HasTalkedBefore);
            Assert.IsTrue(player.IsAcquiringAbility, "Cantor should chain into AstralWail acquire state");

            float timeout = 5f;
            while (timeout > 0f && player.abilities.AstralWailTier < Player_Abilities.SpellTier.Base)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(Player_Abilities.SpellTier.Base, player.abilities.AstralWailTier);

            if (popup != null && popup.IsOpen)
            {
                popup.Dismiss(forceImmediate: true);
            }
            yield return null;
        }
    }
}
