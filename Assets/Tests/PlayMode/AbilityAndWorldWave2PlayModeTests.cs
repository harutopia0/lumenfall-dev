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

            float timeout = 8f;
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

            float returnTimeout = 4.0f;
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
        public IEnumerator TestWaveABMechanicsScene_HasBakedSolidGroundUnderSpawnAndHiddenTilemapGrid()
        {
            var loadOp = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Tests/Test_WaveAB_Mechanics.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
            while (!loadOp.isDone)
            {
                yield return null;
            }

            UnityEngine.SceneManagement.Scene testScene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Tests/Test_WaveAB_Mechanics.unity");
            Assert.IsTrue(testScene.IsValid() && testScene.isLoaded);

            GameObject spawnDefault = GameObject.Find("Spawn_Default");
            GameObject ground = GameObject.Find("Ground");
            Assert.IsNotNull(spawnDefault, "Missing Spawn_Default");
            Assert.IsNotNull(ground, "Missing Ground");

            UnityEngine.Tilemaps.TilemapRenderer tmr = ground.GetComponent<UnityEngine.Tilemaps.TilemapRenderer>();
            Assert.IsNotNull(tmr);
            Assert.IsFalse(tmr.enabled, "Ground TilemapRenderer must remain hidden in Play mode");

            yield return new WaitForFixedUpdate();
            int groundMask = 1 << LayerMask.NameToLayer("Ground");
            RaycastHit2D hit = Physics2D.Raycast(spawnDefault.transform.position, Vector2.down, 3f, groundMask);
            Assert.IsNotNull(hit.collider, "Spawn_Default must have solid baked Ground collider directly beneath it");

            var unloadOp = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(testScene);
            while (unloadOp != null && !unloadOp.isDone)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator LumenBolt_MagicalSpellAcquire_NeverFlipsAndRestoresResponsiveInputAfterPopup()
        {
            var unexpectedParams = new List<string>();
            void OnLog(string condition, string stackTrace, LogType type)
            {
                if (condition.Contains("Parameter '' does not exist"))
                {
                    unexpectedParams.Add(condition);
                }
            }
            Application.logMessageReceived += OnLog;
            try
            {
                AbilityAcquirePopupController popup = EnsurePopupController();
                // Place player slightly past pickup X (1.45 vs 1.2) while facing right to verify no backwards flip
                Player player = SpawnGroundedPlayer(new Vector3(1.45f, 0f, 0f));
                yield return null;

                player.abilities.SetLumenBoltTier(Player_Abilities.SpellTier.Locked);
                int initialFacing = player.facingDir;

                AbilityCatalogSO catalog = AssetDatabase.LoadAssetAtPath<AbilityCatalogSO>("Assets/Data/AbilityCatalog.asset");
                GameObject pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/AbilityPickup_Pedestal.prefab");
                GameObject pickupGo = TrackGo(Object.Instantiate(pickupPrefab, new Vector3(1.2f, 0f, 0f), Quaternion.identity));
                AbilityPickup pickup = pickupGo.GetComponent<AbilityPickup>();
                pickup.Configure(AbilityId.LumenBolt, catalog, enforcePrerequisite: false);
                yield return null;

                Assert.IsTrue(pickup.TryInteract(player));
                Assert.IsTrue(player.IsInputIgnored, "Input should be ignored while acquiring");
                Assert.IsFalse(pickup.GetComponent<Collider2D>().enabled, "Pickup trigger collider must disable immediately on interact");
                Assert.AreEqual(initialFacing, player.facingDir, "Player must not flip backwards when slightly past pickup X");

                float timeout = 8f;
                while (timeout > 0f && !player.abilities.HasAbility(AbilityId.LumenBolt))
                {
                    Assert.AreEqual(initialFacing, player.facingDir, "Player must not flip during MagicalSpell acquire/fall");
                    timeout -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(player.abilities.HasAbility(AbilityId.LumenBolt));
                if (popup != null && popup.IsOpen)
                {
                    popup.Dismiss(forceImmediate: true);
                }

                float returnTimeout = 2.0f;
                while (returnTimeout > 0f && player.IsAcquiringAbility)
                {
                    returnTimeout -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsFalse(player.IsAcquiringAbility, "Player should return to idle after CollectNormal3");
                Assert.IsFalse(player.IsInputIgnored, "Player input must be restored after popup");
                Assert.AreEqual(initialFacing, player.facingDir, "Player facing must remain unchanged after landing & standing");
                Assert.AreEqual(player.idleState, GetStateMachine(player).currentState);
                Assert.AreEqual(0, unexpectedParams.Count, "No Animator empty parameter warnings may occur");
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
            }
        }

        [UnityTest]
        public IEnumerator CorePersistentPopup_ShowsSquareAndWideKeycapsWithoutTmpExceptions()
        {
            var errors = new List<string>();
            void OnLog(string condition, string stackTrace, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || condition.Contains("IndexOutOfRangeException"))
                {
                    errors.Add(condition);
                }
            }
            Application.logMessageReceived += OnLog;

            try
            {
                System.Type tmpType = System.Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
                Assert.IsNotNull(tmpType, "Unable to resolve TMPro.TextMeshProUGUI");
                PropertyInfo fontProp = tmpType.GetProperty("font");
                PropertyInfo styleProp = tmpType.GetProperty("fontStyle");

                Object trajanSdf = AssetDatabase.LoadAssetAtPath<Object>("Assets/Fonts/AbilityPopup/TrajanPro-Bold SDF.asset");
                Object perpetuaSdf = AssetDatabase.LoadAssetAtPath<Object>("Assets/Fonts/AbilityPopup/Perpetua SDF.asset");
                Object liberationSdf = AssetDatabase.LoadAssetAtPath<Object>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                Sprite ribbonKeycap = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Graphics/UI/AbilityPopup/UI_Ribbon_Keycap.png");

                Assert.IsNotNull(trajanSdf);
                Assert.IsNotNull(perpetuaSdf);
                Assert.IsNotNull(liberationSdf);
                Assert.IsNotNull(ribbonKeycap);

                GameObject canvasGo = TrackGo(new GameObject("Test_AbilityPopupCanvas", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler)));
                canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                GameObject contentRoot = new GameObject("ContentRoot", typeof(RectTransform));
                contentRoot.transform.SetParent(canvasGo.transform, false);

                GameObject bgGo = new GameObject("DimOverlay", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(CanvasGroup));
                bgGo.transform.SetParent(contentRoot.transform, false);
                GameObject ribbonGo = new GameObject("RibbonBand", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(CanvasGroup));
                ribbonGo.transform.SetParent(contentRoot.transform, false);
                GameObject topBorderGo = new GameObject("TopBorder", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                topBorderGo.transform.SetParent(ribbonGo.transform, false);
                GameObject botBorderGo = new GameObject("BottomBorder", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                botBorderGo.transform.SetParent(ribbonGo.transform, false);
                GameObject emblemGo = new GameObject("EmblemGroup", typeof(RectTransform), typeof(CanvasGroup));
                emblemGo.transform.SetParent(ribbonGo.transform, false);
                GameObject glowGo = new GameObject("EmblemGlow", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                glowGo.transform.SetParent(emblemGo.transform, false);
                GameObject frameGo = new GameObject("EmblemFrame", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                frameGo.transform.SetParent(emblemGo.transform, false);
                GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                iconGo.transform.SetParent(emblemGo.transform, false);

                GameObject textGo = new GameObject("TextGroup", typeof(RectTransform), typeof(CanvasGroup));
                textGo.transform.SetParent(ribbonGo.transform, false);
                GameObject msg2GroupGo = new GameObject("Msg2Group", typeof(RectTransform), typeof(CanvasGroup));
                msg2GroupGo.transform.SetParent(ribbonGo.transform, false);
                GameObject stopGroupGo = new GameObject("StopGroup", typeof(RectTransform), typeof(CanvasGroup));
                stopGroupGo.transform.SetParent(ribbonGo.transform, false);

                Component AddTmp(string goName, Transform parent, Object fontAsset, int fontStyle)
                {
                    GameObject go = new GameObject(goName, typeof(RectTransform));
                    go.transform.SetParent(parent, false);
                    Component c = go.AddComponent(tmpType);
                    fontProp.SetValue(c, fontAsset);
                    styleProp.SetValue(c, System.Enum.ToObject(styleProp.PropertyType, fontStyle));
                    return c;
                }

                GameObject catDotGo = new GameObject("CategoryDot", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                catDotGo.transform.SetParent(textGo.transform, false);
                Component catLbl = AddTmp("CategoryLabel", textGo.transform, liberationSdf, 0);
                Component title = AddTmp("ItemName", textGo.transform, trajanSdf, 32);
                GameObject divGo = new GameObject("Divider", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                divGo.transform.SetParent(textGo.transform, false);

                GameObject promptRowGo = new GameObject("PromptRow", typeof(RectTransform));
                promptRowGo.transform.SetParent(textGo.transform, false);
                Component press = AddTmp("Press", promptRowGo.transform, perpetuaSdf, 0);

                GameObject btnGo = new GameObject("Button", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.LayoutElement));
                btnGo.transform.SetParent(promptRowGo.transform, false);
                btnGo.GetComponent<UnityEngine.UI.Image>().sprite = ribbonKeycap;
                Component keyLbl = AddTmp("Label", btnGo.transform, liberationSdf, 0);
                Component msg1 = AddTmp("Msg1", promptRowGo.transform, perpetuaSdf, 0);

                Component msg2 = AddTmp("Msg2", msg2GroupGo.transform, perpetuaSdf, 0);
                GameObject stopDotGo = new GameObject("Stop", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                stopDotGo.transform.SetParent(stopGroupGo.transform, false);
                Component contLbl = AddTmp("ContinueLabel", stopGroupGo.transform, liberationSdf, 0);

                AbilityAcquirePopupController popup = canvasGo.AddComponent<AbilityAcquirePopupController>();
                MethodInfo cfgMethod = typeof(AbilityAcquirePopupController).GetMethod("ConfigureRibbonReferences");
                cfgMethod.Invoke(popup, new object[]
                {
                    bgGo.GetComponent<CanvasGroup>(),
                    contentRoot,
                    ribbonGo.GetComponent<CanvasGroup>(),
                    ribbonGo.GetComponent<RectTransform>(),
                    ribbonGo.GetComponent<UnityEngine.UI.Image>(),
                    topBorderGo.GetComponent<UnityEngine.UI.Image>(),
                    botBorderGo.GetComponent<UnityEngine.UI.Image>(),
                    emblemGo.GetComponent<CanvasGroup>(),
                    glowGo.GetComponent<UnityEngine.UI.Image>(),
                    frameGo.GetComponent<UnityEngine.UI.Image>(),
                    iconGo.GetComponent<UnityEngine.UI.Image>(),
                    textGo.GetComponent<CanvasGroup>(),
                    catDotGo.GetComponent<UnityEngine.UI.Image>(),
                    catLbl,
                    title,
                    divGo.GetComponent<UnityEngine.UI.Image>(),
                    promptRowGo.GetComponent<RectTransform>(),
                    press,
                    btnGo.GetComponent<RectTransform>(),
                    btnGo.GetComponent<UnityEngine.UI.LayoutElement>(),
                    btnGo.GetComponent<UnityEngine.UI.Image>(),
                    keyLbl,
                    msg1,
                    msg2GroupGo.GetComponent<CanvasGroup>(),
                    msg2,
                    stopGroupGo.GetComponent<CanvasGroup>(),
                    stopDotGo.GetComponent<UnityEngine.UI.Image>(),
                    contLbl,
                    null
                });

                AbilityCatalogSO catalog = AssetDatabase.LoadAssetAtPath<AbilityCatalogSO>("Assets/Data/AbilityCatalog.asset");
                foreach (AbilityId id in new[] { AbilityId.GaleStep, AbilityId.EclipseLance, AbilityId.AstralWail })
                {
                    popup.Show(id, catalog.GetEntryOrDefault(id));
                    yield return null;
                    Assert.IsTrue(popup.IsOpen);
                    float expectedW = catalog.GetEntryOrDefault(id).keycapLabel.Length > 1 ? 92f : 52f;
                    Assert.GreaterOrEqual(btnGo.GetComponent<RectTransform>().sizeDelta.x, expectedW);
                    popup.Dismiss(forceImmediate: true);
                    yield return null;
                }

                Assert.AreEqual(0, errors.Count, "No TMP or EventBus errors may occur when showing popup: " + string.Join(" | ", errors));
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
            }
        }
    }
}
