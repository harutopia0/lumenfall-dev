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

            GameObject closeTrigger = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/ShortcutGate_CloseTrigger.prefab");
            Assert.IsNotNull(closeTrigger, "Missing ShortcutGate_CloseTrigger.prefab");
            BoxCollider2D trigBox = closeTrigger.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(trigBox);
            Assert.IsTrue(trigBox.isTrigger, "ShortcutGate_CloseTrigger BoxCollider2D must be trigger");
            ShortcutGateTrigger gateTrig = closeTrigger.GetComponent<ShortcutGateTrigger>();
            Assert.IsNotNull(gateTrig);
            Assert.AreEqual(ShortcutGateTrigger.GateTriggerAction.Close, gateTrig.Action);
        }

        [Test]
        public void PlayerPrefabAndController_HaveBladeArtsAndBenchOverhaulWiring()
        {
            GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(player);

            Player_BladeArts ba = player.GetComponent<Player_BladeArts>();
            Assert.IsNotNull(ba, "Player.prefab must have Player_BladeArts");
            Transform sunderVfx = player.transform.Find("SunderSlash_VFX");
            Transform galeVfx = player.transform.Find("GaleRend_VFX");
            Transform tempestVfx = player.transform.Find("TempestWhirl_VFX");
            Transform chargeVfx = player.transform.Find("BladeArt_Charge_VFX");
            Transform readyVfx = player.transform.Find("BladeArt_Ready_VFX");
            Transform flashVfx = player.transform.Find("BladeArt_Flash_VFX");
            Transform chargeCompleteFlash = player.transform.Find("BladeArt_ChargeCompleteFlash_VFX");
            Transform tempestAudio = player.transform.Find("BladeArt_TempestAudio");

            Assert.IsNotNull(chargeVfx);
            Assert.IsNotNull(readyVfx);
            Assert.IsNotNull(sunderVfx);
            Assert.IsNotNull(galeVfx);
            Assert.IsNotNull(tempestVfx);
            Assert.IsNotNull(flashVfx);
            Assert.IsNotNull(chargeCompleteFlash);
            Assert.IsNotNull(tempestAudio);

            AudioSource tempestAudioSrc = tempestAudio.GetComponent<AudioSource>();
            Assert.IsNotNull(tempestAudioSrc);
            Assert.IsNotNull(tempestAudioSrc.clip);
            Assert.IsTrue(tempestAudioSrc.clip.name.Contains("TempestWhirl_Long"), $"Unexpected tempest clip: {tempestAudioSrc.clip.name}");

            // Idle-aligned export_alt VFX local positions (Player 001-idle centered at 0,0 vs export_alt Knight Idle at +0.0547, -0.3906)
            Assert.AreEqual(-0.426f, sunderVfx.localPosition.x, 0.01f);
            Assert.AreEqual(0.668f, sunderVfx.localPosition.y, 0.01f);
            Assert.AreEqual(-0.724f, galeVfx.localPosition.x, 0.01f);
            Assert.AreEqual(0.246f, galeVfx.localPosition.y, 0.01f);
            Assert.AreEqual(-0.258f, tempestVfx.localPosition.x, 0.01f);
            Assert.AreEqual(0.028f, tempestVfx.localPosition.y, 0.01f);
            Assert.AreEqual(0.002f, chargeVfx.localPosition.x, 0.01f);
            Assert.AreEqual(0.656f, chargeVfx.localPosition.y, 0.01f);
            Assert.AreEqual(-0.031f, readyVfx.localPosition.x, 0.01f);
            Assert.AreEqual(-0.241f, readyVfx.localPosition.y, 0.01f);
            Assert.AreEqual(0.705f, flashVfx.localPosition.x, 0.01f);
            Assert.AreEqual(-0.101f, flashVfx.localPosition.y, 0.01f);
            Assert.AreEqual(0f, chargeCompleteFlash.localPosition.x, 0.01f);
            Assert.AreEqual(0.391f, chargeCompleteFlash.localPosition.y, 0.01f);

            Assert.AreEqual(1.5044f, chargeVfx.localScale.x, 0.01f);
            Assert.AreEqual(1.5044f, readyVfx.localScale.x, 0.01f);
            Assert.AreEqual(0.791f, readyVfx.GetComponent<SpriteRenderer>().color.a, 0.01f);

            AssertSheetNormalizedPivot("Assets/Graphics/Player/Knight/103-na-big-slash.png", 0.702f, 0.5193f);
            AssertSheetNormalizedPivot("Assets/Graphics/Player/Knight/150-na-dash-slash.png", 0.707f, 0.4881f);
            AssertSheetNormalizedPivot("Assets/Graphics/Player/Knight/110-na-cyclone-start.png", 0.409f, 0.5322f);
            AssertSheetNormalizedPivot("Assets/Graphics/Player/Knight/108-na-cyclone.png", 0.5386f, 0.5116f);
            AssertSheetNormalizedPivot("Assets/Graphics/Player/Knight/109-na-cyclone-end.png", 0.5089f, 0.5323f);

            Material screenMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/VFX/Spell_Screen_Mat.mat");
            Assert.AreEqual(screenMat, flashVfx.GetComponent<SpriteRenderer>().sharedMaterial, "BladeArt_Flash_VFX must use Spell_Screen_Mat.");
            Assert.IsNotNull(flashVfx.GetComponent<Animator>(), "BladeArt_Flash_VFX must have Animator for 4-frame Sharp Flash.");
            SpriteRenderer ccSr = chargeCompleteFlash.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(ccSr);
            Assert.IsNotNull(ccSr.sprite);
            Assert.IsTrue(ccSr.sprite.name.Contains("HUD_white_light"), $"Expected HUD_white_light sprite, got {ccSr.sprite.name}");
            Assert.AreEqual(0.312f, ccSr.color.a, 0.01f);

            AssertClipTiming("Assets/Animations/Player/playerSunderSlash.anim", 20f, 0.40f, loop: false);
            AssertClipTiming("Assets/Animations/VFX/sunderSlashVfx.anim", 40f, 0.40f, loop: false);
            AssertClipTiming("Assets/Animations/Player/playerGaleRend.anim", 20f, 0.25f, loop: false);
            AssertClipTiming("Assets/Animations/VFX/galeRendVfx.anim", 20f, 0.35f, loop: false);
            AssertClipTiming("Assets/Animations/Player/playerTempestWhirlStart.anim", 30f, 0.10f, loop: false);
            AssertClipTiming("Assets/Animations/Player/playerTempestWhirlLoop.anim", 20f, 0.25f, loop: true);
            AssertClipTiming("Assets/Animations/Player/playerTempestWhirlEnd.anim", 30f, 0.10f, loop: false);
            AssertClipTiming("Assets/Animations/VFX/tempestWhirlVfx.anim", 20f, 0.25f, loop: true);
            AssertClipTiming("Assets/Animations/VFX/tempestWhirlVfxEnd.anim", 20f, 0.05f, loop: false);
            AssertClipTiming("Assets/Animations/VFX/bladeArtCharge.anim", 20f, 0.45f, loop: true);
            AssertClipTiming("Assets/Animations/VFX/bladeArtReadyStart.anim", 20f, 0.25f, loop: false);
            AssertClipTiming("Assets/Animations/VFX/bladeArtReady.anim", 20f, 0.25f, loop: true);
            AssertClipTiming("Assets/Animations/VFX/bladeArtSharpFlash.anim", 30f, 0.1333f, loop: false);

            AssertClipSpriteNames("Assets/Animations/Player/playerGaleRend.anim",
                "150-na-dash-slash_0", "150-na-dash-slash_1", "150-na-dash-slash_2", "150-na-dash-slash_3", "150-na-dash-slash_4");
            AssertClipSpriteNames("Assets/Animations/VFX/galeRendVfx.anim",
                "151-na-dash-slash-effect_0", "151-na-dash-slash-effect_1", "151-na-dash-slash-effect_2", "151-na-dash-slash-effect_3", "151-na-dash-slash-effect_4", "151-na-dash-slash-effect_5", "151-na-dash-slash-effect_6");
            AssertClipSpriteNames("Assets/Animations/Player/playerTempestWhirlLoop.anim",
                "108-na-cyclone_0", "108-na-cyclone_1", "108-na-cyclone_2", "108-na-cyclone_3", "108-na-cyclone_4");
            AssertClipSpriteNames("Assets/Animations/VFX/bladeArtReadyStart.anim",
                "106-na-charged-effect_0", "106-na-charged-effect_1", "106-na-charged-effect_2", "106-na-charged-effect_3", "106-na-charged-effect_4");
            AssertClipSpriteNames("Assets/Animations/VFX/bladeArtReady.anim",
                "106-na-charged-effect_5", "106-na-charged-effect_6", "106-na-charged-effect_7", "106-na-charged-effect_8", "106-na-charged-effect_9");
            AssertClipSpriteNames("Assets/Animations/VFX/bladeArtSharpFlash.anim",
                "022-sharp-flash_0", "022-sharp-flash_1", "022-sharp-flash_2", "022-sharp-flash_3");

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

            AssertStateHasDirectTransition(ctrl, "playerTempestWhirlStart", "playerTempestWhirlLoop");
            AssertStateHasDirectTransition(ctrl, "playerTempestWhirlLoop", "playerTempestWhirlEnd");
        }

        [Test]
        public void SceneData_GlobalBoolFlags_SaveReadAndResetCleanly()
        {
            SceneData.Instance.Reset();
            Assert.IsFalse(SceneData.Instance.GetGlobalBool("rh14_rh02_hatch"));
            Assert.IsFalse(SceneData.Instance.TryGetGlobalBool("rh14_rh02_hatch", out bool unsetVal));
            Assert.IsFalse(unsetVal);

            SceneData.Instance.SetGlobalBool("rh14_rh02_hatch", false);
            Assert.IsTrue(SceneData.Instance.TryGetGlobalBool("rh14_rh02_hatch", out bool explicitFalse));
            Assert.IsFalse(explicitFalse);

            SceneData.Instance.SetGlobalBool("rh14_rh02_hatch", true);
            Assert.IsTrue(SceneData.Instance.GetGlobalBool("rh14_rh02_hatch"));
            Assert.IsTrue(SceneData.Instance.TryGetGlobalBool("rh14_rh02_hatch", out bool explicitTrue));
            Assert.IsTrue(explicitTrue);

            SceneData.Instance.Reset();
            Assert.IsFalse(SceneData.Instance.GetGlobalBool("rh14_rh02_hatch"));
            Assert.IsFalse(SceneData.Instance.TryGetGlobalBool("rh14_rh02_hatch", out _));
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
            Assert.AreEqual(RigidbodyInterpolation2D.None, rb.interpolation);
            Assert.IsNotNull(liftPrefab.GetComponent<HeroPlatformStick>());

            BoxCollider2D deckCol = liftPrefab.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(deckCol);
            Assert.IsFalse(deckCol.isTrigger);
            Assert.IsNotNull(liftPrefab.GetComponent<PersistentBoolItem>());

            BoneLift lift = liftPrefab.GetComponent<BoneLift>();
            Assert.IsNotNull(lift);
            Assert.AreEqual(10f, lift.RideSpeed, 0.01f);
            Assert.AreEqual(18f, lift.CallSpeed, 0.01f);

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

            SpriteRenderer cabinLeverSr = cabinChainTr.Find("ChainVisual")?.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(cabinLeverSr);
            Assert.IsNotNull(cabinLeverSr.sprite);
            Assert.AreEqual("BoneLift_Lever_Base", cabinLeverSr.sprite.name, "Cabin lever base must use BoneLift_Lever_Base sprite.");
            Assert.AreEqual("Gameplay", cabinLeverSr.sortingLayerName);
            Assert.AreEqual(0, cabinLeverSr.sortingOrder);

            Transform cabinArmTr = cabinChainTr.Find("LeverArmPivot");
            Assert.IsNotNull(cabinArmTr, "CabinChain must have LeverArmPivot child.");
            Assert.Greater(cabinArmTr.localPosition.z, cabinLeverSr.transform.localPosition.z, "LeverArmPivot must tuck behind base rim via Z.");
            SpriteRenderer cabinArmSr = cabinArmTr.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(cabinArmSr);
            Assert.AreEqual("BoneLift_Lever_Arm", cabinArmSr.sprite.name);
            Assert.AreEqual("Gameplay", cabinArmSr.sortingLayerName);
            Assert.AreEqual(0, cabinArmSr.sortingOrder);
            Assert.AreEqual(cabinArmTr, cabinChain.LeverArmPivot);

            SpriteRenderer shaftChainSr = liftPrefab.transform.Find("Visual/ShaftChainTiled")?.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(shaftChainSr, "BoneLift.prefab must have Visual/ShaftChainTiled.");
            Assert.AreEqual(SpriteDrawMode.Tiled, shaftChainSr.drawMode);
            Assert.AreEqual(SpriteTileMode.Continuous, shaftChainSr.tileMode);
            Assert.AreEqual("RH_Hang_Censer_01_ChainRepeat", shaftChainSr.sprite.name);
            Assert.AreEqual("Gameplay", shaftChainSr.sortingLayerName);
            Assert.AreEqual(0, shaftChainSr.sortingOrder);
            Assert.AreEqual(shaftChainSr, lift.TiledShaftChainRenderer);

            SpriteRenderer callLeverSr = callChainPrefab.transform.Find("Visual")?.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(callLeverSr);
            Assert.IsNotNull(callLeverSr.sprite);
            Assert.AreEqual("BoneLift_Lever_Base", callLeverSr.sprite.name, "Call lever base must use BoneLift_Lever_Base sprite.");
            Assert.AreEqual("Gameplay", callLeverSr.sortingLayerName);
            Assert.AreEqual(0, callLeverSr.sortingOrder);

            Transform callArmTr = callChainPrefab.transform.Find("LeverArmPivot");
            Assert.IsNotNull(callArmTr, "BoneLift_CallChain.prefab must have LeverArmPivot child.");
            Assert.Greater(callArmTr.localPosition.z, callLeverSr.transform.localPosition.z, "Call LeverArmPivot must tuck behind base rim via Z.");
            SpriteRenderer callArmSr = callArmTr.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(callArmSr);
            Assert.AreEqual("BoneLift_Lever_Arm", callArmSr.sprite.name);
            Assert.AreEqual("Gameplay", callArmSr.sortingLayerName);
            Assert.AreEqual(0, callArmSr.sortingOrder);
            Assert.AreEqual(callArmTr, callChainPrefab.GetComponent<BoneLiftChain>().LeverArmPivot);
        }

        [Test]
        public void BreakableInteractables_Totems_Orbs_SecretMasks_AndBoneLiftArt_HaveValidSetup()
        {
            int breakableLayer = LayerMask.NameToLayer("Breakable");
            string[] slashableInteractables =
            {
                "Assets/Prefabs/World/Interactables/WorldChest.prefab",
                "Assets/Prefabs/World/Interactables/FountainLockSwitch.prefab",
            };
            foreach (string path in slashableInteractables)
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(go, $"Missing {path}");
                Assert.AreEqual(breakableLayer, go.layer, $"{path} must be on Breakable (Layer 12) so nail & Blade Arts can hit it.");
            }

            GameObject chest = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/WorldChest.prefab");
            BoxCollider2D chestCol = chest.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(chestCol);
            Assert.IsFalse(chestCol.isTrigger, "WorldChest collider must be solid while closed (export_alt Chest parity).");
            Assert.IsNotNull(chest.transform.Find("IdleGlow"), "WorldChest must have IdleGlow child.");
            Transform closedVis = chest.transform.Find("ClosedVisual");
            Transform openedVis = chest.transform.Find("OpenedVisual");
            Assert.LessOrEqual(closedVis.localPosition.y, -0.8f, "WorldChest ClosedVisual must sit flush on floor.");
            Assert.AreEqual(0, closedVis.GetComponent<SpriteRenderer>().sortingOrder, "WorldChest ClosedVisual must use SortingOrder 0 (Z-depth sorting).");
            Assert.AreEqual(0, openedVis.GetComponent<SpriteRenderer>().sortingOrder, "WorldChest OpenedVisual must use SortingOrder 0 (Z-depth sorting).");
            Assert.Greater(closedVis.localPosition.z, 0f, "WorldChest ClosedVisual must use positive Z-depth behind Player/map foreground.");
            Assert.Greater(openedVis.localPosition.z, 0f, "WorldChest OpenedVisual must use positive Z-depth behind Player/map foreground.");

            GameObject prismHazard = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/PrismBeam_TimedHazard.prefab");
            Assert.IsNotNull(prismHazard, "Missing PrismBeam_TimedHazard.prefab");
            Transform emitterVis = prismHazard.transform.Find("EmitterVisual");
            Assert.IsNotNull(emitterVis, "PrismBeam_TimedHazard must have EmitterVisual child.");
            SpriteRenderer emitterSr = emitterVis.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(emitterSr.sprite);
            Assert.IsTrue(AssetDatabase.GetAssetPath(emitterSr.sprite).Contains("PrismEmitter_Turret"), "PrismBeam_TimedHazard must use PrismEmitter_Turret sprite.");
            Assert.IsNotNull(emitterVis.Find("BeamOrigin"), "PrismBeam_TimedHazard EmitterVisual must have BeamOrigin child.");
            Assert.IsNotNull(emitterVis.Find("ChargeGlow"), "PrismBeam_TimedHazard EmitterVisual must have ChargeGlow child.");
            Transform glowBeam = prismHazard.transform.Find("GlowBeam");
            Assert.IsNotNull(glowBeam, "PrismBeam_TimedHazard must have GlowBeam child.");
            Assert.IsNotNull(glowBeam.GetComponent<LineRenderer>(), "GlowBeam must have LineRenderer.");
            Transform impactPs = prismHazard.transform.Find("ImpactParticles");
            Assert.IsNotNull(impactPs, "PrismBeam_TimedHazard must have ImpactParticles child.");
            Assert.IsNotNull(impactPs.GetComponent<ParticleSystemRenderer>().sharedMaterial, "ImpactParticles must have a valid material.");

            string[] breakableFloors =
            {
                "Assets/Prefabs/World/Breakables/BreakableFloor_Glass_T1.prefab",
                "Assets/Prefabs/World/Breakables/BreakableFloor_Stone_T1.prefab",
                "Assets/Prefabs/World/Breakables/BreakableFloor_Stone_T2.prefab",
            };
            foreach (string bfPath in breakableFloors)
            {
                GameObject bf = AssetDatabase.LoadAssetAtPath<GameObject>(bfPath);
                Assert.IsNotNull(bf, $"Missing {bfPath}");
                Transform ptRocks = bf.transform.Find("Pt Rocks");
                Assert.IsNotNull(ptRocks, $"{bfPath} missing Pt Rocks");
                ParticleSystemRenderer psr = ptRocks.GetComponent<ParticleSystemRenderer>();
                Assert.IsNotNull(psr);
                Assert.IsNotNull(psr.sharedMaterial, $"{bfPath} Pt Rocks material must not be null (magenta squares).");
            }

            string[] totems =
            {
                "Assets/Prefabs/World/Interactables/LumenTotem_Finite.prefab",
                "Assets/Prefabs/World/Interactables/LumenTotem_Infinite.prefab",
            };
            foreach (string path in totems)
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(go);
                SpriteRenderer rootSr = go.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(rootSr);
                Assert.IsNotNull(rootSr.sprite);
                Assert.IsTrue(AssetDatabase.GetAssetPath(rootSr.sprite).Contains("LumenTotem_"), $"{path} must use real LumenTotem sprite.");

                Transform glower = go.transform.Find("Glower");
                Assert.IsNotNull(glower);
                SpriteRenderer glowerSr = glower.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(glowerSr);
                Assert.IsNotNull(glowerSr.sprite);
                Assert.IsTrue(AssetDatabase.GetAssetPath(glowerSr.sprite).Contains("LumenTotem_"), $"{path} Glower must use rune glow sprite.");

                Transform ambient = go.transform.Find("AmbientParticles");
                Assert.IsNotNull(ambient);
                ParticleSystemRenderer psr = ambient.GetComponent<ParticleSystemRenderer>();
                Assert.IsNotNull(psr);
                Assert.IsNotNull(psr.sharedMaterial, $"{path} AmbientParticles material must not be null (magenta squares).");
            }

            GameObject orb = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/LumenOrb_VFX.prefab");
            Assert.IsNotNull(orb.GetComponent<Rigidbody2D>(), "LumenOrb_VFX must have Rigidbody2D for export_alt SoulOrb drag.");
            SpriteRenderer orbSr = orb.GetComponentInChildren<SpriteRenderer>();
            Assert.IsNotNull(orbSr, "LumenOrb_VFX must have a SpriteRenderer.");
            Assert.IsNotNull(orbSr.sprite);
            Assert.IsTrue(AssetDatabase.GetAssetPath(orbSr.sprite).Contains("soul_orb"), "LumenOrb_VFX must use soul_orb sprite.");
            Assert.Less(orbSr.transform.localPosition.z, 0f, "LumenOrb_VFX visual child must use negative Z-depth in front of Player.");
            Transform orbGet = orb.transform.Find("OrbGetParticles");
            Assert.IsNotNull(orbGet, "LumenOrb_VFX must have OrbGetParticles child.");
            Assert.IsNotNull(orbGet.GetComponent<ParticleSystemRenderer>().sharedMaterial);

            string[] masks =
            {
                "Assets/Prefabs/World/Breakables/SecretMask_Unmasker.prefab",
                "Assets/Prefabs/World/Breakables/SecretMask_Remasker.prefab",
                "Assets/Prefabs/World/Breakables/SecretMask_Inverse.prefab",
            };
            foreach (string path in masks)
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(go, $"Missing {path}");
                Transform mv = go.transform.Find("MaskVisual");
                Assert.IsNotNull(mv);
                SpriteRenderer sr = mv.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(sr.sprite);
                Assert.IsTrue(AssetDatabase.GetAssetPath(sr.sprite).Contains("SecretMask_Soft"), $"{path} must use feathered SecretMask_Soft sprite.");
            }

            GameObject lift = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/BoneLift.prefab");
            Transform visual = lift.transform.Find("Visual");
            Assert.IsNotNull(visual);
            Assert.IsNull(visual.Find("DeckPlaceholder"), "BoneLift must not use squished DeckPlaceholder.");
            Assert.IsNotNull(visual.Find("Deck_0"));
            Assert.IsNotNull(visual.Find("FrameLeft"));
            Assert.IsNotNull(visual.Find("CenterHook"));
        }

        [Test]
        public void AllPrefabsInProject_HaveValidNonErrorMaterials()
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
            Assert.Greater(prefabGuids.Length, 0);

            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Failed to load prefab {path}");

                foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.GetType().Name.Contains("TextMeshPro")) continue;
                    Material mat = r.sharedMaterial;
                    Assert.IsNotNull(mat, $"Null material on {path} -> {r.gameObject.name} ({r.GetType().Name})");
                    Assert.IsNotNull(mat.shader, $"Null shader on {path} -> {r.gameObject.name}");
                    Assert.AreNotEqual("Hidden/InternalErrorShader", mat.shader.name, $"Error shader on {path} -> {r.gameObject.name}");
                    if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer)
                    {
                        Assert.AreNotEqual("Lumenfall/Sprite-Unlit-LinearDodge", mat.shader.name,
                            $"{r.GetType().Name} on {path} -> {r.gameObject.name} must not use Sprite-only LinearDodge shader");
                        Assert.AreNotEqual("Particles/Standard Unlit", mat.shader.name,
                            $"{r.GetType().Name} on {path} -> {r.gameObject.name} must use URP particle material");
                    }
                }
            }
        }

        [Test]
        public void AllWorldPrefabs_UseGameplayLayerZeroOrder_ForZDepthSorting()
        {
            var paths = new System.Collections.Generic.List<string>();
            string[] worldGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/World" });
            foreach (string guid in worldGuids)
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }
            paths.Add("Assets/Prefabs/VFX/LumenOrb_VFX.prefab");
            paths.Add("Assets/Prefabs/VFX/SpellGetOrb_VFX.prefab");

            foreach (string path in paths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing prefab at {path}");
                foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    Object src = PrefabUtility.GetCorrespondingObjectFromSource(r);
                    if (src != null && AssetDatabase.GetAssetPath(src) == "Assets/Prefabs/UI/WorldPromptMarker.prefab")
                        continue;

                    Assert.AreEqual("Gameplay", r.sortingLayerName, $"{path} renderer {r.name} must be on Gameplay sorting layer.");
                    Assert.AreEqual(0, r.sortingOrder, $"{path} renderer {r.name} must use sortingOrder 0 (Z-depth sorting).");
                }
            }
        }

        private static void AssertClipTiming(string path, float expectedFps, float expectedDuration, bool loop)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            Assert.IsNotNull(clip, $"Missing clip: {path}");
            Assert.AreEqual(expectedFps, clip.frameRate, 0.1f, $"FPS mismatch on {path}");
            Assert.AreEqual(expectedDuration, clip.length, 0.02f, $"Duration mismatch on {path}");
            Assert.AreEqual(loop, AnimationUtility.GetAnimationClipSettings(clip).loopTime, $"Loop mismatch on {path}");
        }

        private static void AssertClipSpriteNames(string path, params string[] expectedNames)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            Assert.IsNotNull(clip, $"Missing clip: {path}");
            EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            Assert.Greater(bindings.Length, 0, $"No sprite bindings in {path}");
            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
            Assert.AreEqual(expectedNames.Length, keys.Length, $"Keyframe count mismatch on {path}");
            for (int i = 0; i < expectedNames.Length; i++)
            {
                Sprite sp = keys[i].value as Sprite;
                Assert.IsNotNull(sp, $"Null sprite at frame {i} in {path}");
                Assert.AreEqual(expectedNames[i], sp.name, $"Frame {i} sprite mismatch in {path}");
            }
        }

        private static void AssertSheetNormalizedPivot(string assetPath, float expectedPx, float expectedPy)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            int spriteCount = 0;
            foreach (Object obj in assets)
            {
                if (obj is Sprite sp)
                {
                    spriteCount++;
                    float nx = sp.pivot.x / sp.rect.width;
                    float ny = sp.pivot.y / sp.rect.height;
                    Assert.AreEqual(expectedPx, nx, 0.01f, $"Pivot X mismatch on {sp.name}");
                    Assert.AreEqual(expectedPy, ny, 0.01f, $"Pivot Y mismatch on {sp.name}");
                }
            }
            Assert.Greater(spriteCount, 0, $"No sprites found at {assetPath}");
        }

        private static void AssertStateHasDirectTransition(AnimatorController ctrl, string fromState, string toState)
        {
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState src = null;
            foreach (var child in sm.states)
            {
                if (child.state.name == fromState) { src = child.state; break; }
            }
            Assert.IsNotNull(src, $"Missing AnimatorState {fromState}");
            bool hasDirect = false;
            foreach (var t in src.transitions)
            {
                if (t.destinationState != null && t.destinationState.name == toState)
                {
                    hasDirect = true;
                    break;
                }
            }
            Assert.IsTrue(hasDirect, $"Player.controller missing direct transition {fromState} -> {toState}");
        }

        [Test]
        public void AllPrefabs_ParticleSystems_UseUnity6SerializedVersion8()
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
            Assert.Greater(prefabGuids.Length, 0);

            var legacyPattern = new System.Text.RegularExpressions.Regex(
                @"--- !u!198 &\d+\s*\nParticleSystem:[\s\S]*?serializedVersion:\s*(\d+)");

            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string yaml = System.IO.File.ReadAllText(path);
                foreach (System.Text.RegularExpressions.Match m in legacyPattern.Matches(yaml))
                {
                    Assert.AreEqual("8", m.Groups[1].Value,
                        $"{path} contains legacy ParticleSystem serializedVersion {m.Groups[1].Value} (must be 8 for Unity 6).");
                }
            }
        }

        [Test]
        public void WorldPromptMarkers_OnPickupsAndEchoBosses_SerializeExpectedEditModeLabels()
        {
            AssertPromptText("Assets/Prefabs/World/Interactables/AbilityPickup_Pedestal.prefab", "INSPECT");
            AssertPromptText("Assets/Prefabs/World/Interactables/MaxMaskPickup_DeathMask.prefab", "INSPECT");
            AssertPromptText("Assets/Prefabs/Enemies/Boss_LumenDouble_EchoDash.prefab", "CHALLENGE");
            AssertPromptText("Assets/Prefabs/Enemies/Boss_LumenDouble_EchoGreat.prefab", "CHALLENGE");
            AssertPromptText("Assets/Prefabs/Enemies/Boss_LumenDouble_EchoCyclone.prefab", "CHALLENGE");
        }

        [Test]
        public void DiveMegaWavePrefabs_MatchExportAltOffsets()
        {
            string[] paths =
            {
                "Assets/Prefabs/Cataclysm_MegaWave.prefab",
                "Assets/Prefabs/VFX/LumenDouble/GoldenKnight/DiveMegaWave.prefab",
                "Assets/Prefabs/VFX/LumenDouble/LittleRadiance/DiveMegaWave.prefab",
                "Assets/Prefabs/VFX/LumenDouble/PrayingRabbit/DiveMegaWave.prefab",
                "Assets/Prefabs/VFX/LumenDouble/WindElfWendy/DiveMegaWave.prefab",
                "Assets/Prefabs/VFX/LumenDouble/ZSmallBriquette/DiveMegaWave.prefab",
            };

            foreach (string path in paths)
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(go, $"Missing {path}");
                Transform pillar = go.transform.Find("Pillar_VFX");
                Transform mega = go.transform.Find("Mega_VFX");
                Assert.IsNotNull(pillar, $"{path} missing Pillar_VFX");
                Assert.IsNotNull(mega, $"{path} missing Mega_VFX");
                Assert.AreEqual(new Vector3(-0.14f, -4.27f, -0.0005f), pillar.localPosition, $"{path} Pillar_VFX must match export_alt offset.");
                Assert.AreEqual(new Vector3(0f, -0.55f, -0.0014f), mega.localPosition, $"{path} Mega_VFX must match export_alt offset.");
            }
        }

        [Test]
        public void Physics2D_EnemyAndSpikesLayers_CollideEnabled()
        {
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int spikesLayer = LayerMask.NameToLayer("Spikes");
            Assert.GreaterOrEqual(enemyLayer, 0, "Enemy layer must exist.");
            Assert.GreaterOrEqual(spikesLayer, 0, "Spikes layer must exist.");
            Assert.IsFalse(Physics2D.GetIgnoreLayerCollision(enemyLayer, spikesLayer),
                "Enemy (Layer 8) and Spikes (Layer 9) must collide so environmental spikes damage enemies per export_alt Cave Spikes.");
        }

        [Test]
        public void SpikeHazard_Defaults_MatchExportAltCaveSpikes()
        {
            GameObject go = new GameObject("TempSpikeHazard");
            try
            {
                SpikeHazard hazard = go.AddComponent<SpikeHazard>();
                Assert.IsTrue(hazard.DamageEnemies, "SpikeHazard must damage enemies by default per export_alt.");
                Assert.AreEqual(50f, hazard.EnemyDamage, 0.001f, "SpikeHazard enemy damage must default to 50 per export_alt Cave Spikes.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void EnemyDeathVfxPrefabs_HavePooledObject_GameplaySortingOrderZero_AndNoWaveOrSpatter()
        {
            string[] paths =
            {
                "Assets/Prefabs/VFX/EnemyDeath_VFX.prefab",
                "Assets/Prefabs/VFX/Enemies/BriarBeast_DeathVfx.prefab",
                "Assets/Prefabs/VFX/Enemies/Ringfall_DeathVfx.prefab",
                "Assets/Prefabs/VFX/Enemies/Bloomflame_DeathExplodeVfx.prefab"
            };

            foreach (string path in paths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing prefab: {path}");
                Assert.IsNotNull(prefab.GetComponent<Lumenfall.Core.PooledObject>(), $"{path} missing PooledObject");

                foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    Assert.AreEqual("Gameplay", r.sortingLayerName, $"{path}/{r.name} must use SortingLayer Gameplay");
                    Assert.AreEqual(0, r.sortingOrder, $"{path}/{r.name} must use sortingOrder == 0");
                }
            }

            foreach (string noWavePath in new[]
            {
                "Assets/Prefabs/VFX/EnemyDeath_VFX.prefab",
                "Assets/Prefabs/VFX/Enemies/BriarBeast_DeathVfx.prefab",
                "Assets/Prefabs/VFX/Enemies/Ringfall_DeathVfx.prefab"
            })
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(noWavePath);
                Assert.IsNull(p.GetComponentInChildren<WaveEffectControl>(true), $"{noWavePath} must NOT have WaveEffectControl");
            }

            foreach (string burstOwnerPath in new[]
            {
                "Assets/Prefabs/VFX/EnemyDeath_VFX.prefab",
                "Assets/Prefabs/VFX/Enemies/BriarBeast_DeathVfx.prefab"
            })
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(burstOwnerPath);
                Assert.IsNotNull(p.GetComponent<EnemyDeathVFX>(), $"{burstOwnerPath} missing EnemyDeathVFX");
                Assert.IsNotNull(p.transform.Find("LumenDropletBurst"), $"{burstOwnerPath} missing LumenDropletBurst");
                Assert.IsNull(p.transform.Find("OrangeBloodBurst"), $"{burstOwnerPath} must not keep OrangeBloodBurst name");
            }
        }

        private static void AssertPromptText(string prefabPath, string expected)
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(go, $"Missing {prefabPath}");
            PromptMarker pm = go.GetComponentInChildren<PromptMarker>(true);
            Assert.IsNotNull(pm, $"{prefabPath} missing PromptMarker");
            SerializedObject soPm = new SerializedObject(pm);
            Object actionLabelObj = soPm.FindProperty("actionLabelText").objectReferenceValue;
            Assert.IsNotNull(actionLabelObj, $"{prefabPath} PromptMarker missing actionLabelText");
            SerializedObject soTmp = new SerializedObject(actionLabelObj);
            Assert.AreEqual(expected, soTmp.FindProperty("m_text").stringValue,
                $"{prefabPath} must serialize '{expected}' in EditMode (not 'REST').");
        }
    }
}
