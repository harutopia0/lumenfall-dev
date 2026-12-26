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

                Transform animChild = prefab.transform.Find("Animator");
                Assert.IsNotNull(animChild, $"Missing child 'Animator' on {path}");
                Assert.AreEqual(1.25f, animChild.localScale.x, 0.001f, $"{path} Animator child scale.x must be 1.25");
                Assert.AreEqual(1.25f, animChild.localScale.y, 0.001f, $"{path} Animator child scale.y must be 1.25");

                SpriteRenderer bodySr = animChild.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(bodySr, $"Missing body SpriteRenderer on Animator child of {path}");
                Assert.AreEqual("Gameplay", bodySr.sortingLayerName, $"{path} body must use Gameplay sorting layer");
                Assert.AreEqual(0, bodySr.sortingOrder, $"{path} body must have Sorting Order 0");
                Assert.IsNotNull(bodySr.sharedMaterial, $"{path} body material must not be null");
                Assert.IsTrue(bodySr.sharedMaterial.name.Contains("Player_SpriteLitFlash_Mat"), $"{path} body must use Player_SpriteLitFlash_Mat");
                Assert.IsNotNull(bodySr.sprite, $"{path} body initial sprite must not be null");
                Assert.AreEqual(0f, prefab.transform.localPosition.z, 0.0001f);

                Animator bodyAnim = animChild.GetComponent<Animator>();
                Assert.IsNotNull(bodyAnim, $"Missing Animator on child 'Animator' of {path}");
                AnimatorOverrideController ov = bodyAnim.runtimeAnimatorController as AnimatorOverrideController;
                Assert.IsNotNull(ov, $"{path} Animator must use AnimatorOverrideController");
                var clipPairs = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
                ov.GetOverrides(clipPairs);
                Assert.Greater(clipPairs.Count, 30, $"{path} override controller must map all body clips");
                foreach (var pair in clipPairs)
                {
                    Assert.IsNotNull(pair.Value, $"{path} has null override clip for {pair.Key?.name}");
                }

                // Sensors, negative-X forward hitboxes, zero contact damage, hurt/death VFX & audio
                SerializedObject bossSo = new SerializedObject(boss);
                Transform groundCheck = bossSo.FindProperty("groundCheck").objectReferenceValue as Transform;
                Transform primaryWall = bossSo.FindProperty("primaryWallCheck").objectReferenceValue as Transform;
                Transform secondaryWall = bossSo.FindProperty("secondaryWallCheck").objectReferenceValue as Transform;
                Assert.IsNotNull(groundCheck, $"{path} missing groundCheck");
                Assert.IsNotNull(primaryWall, $"{path} missing primaryWallCheck");
                Assert.IsNotNull(secondaryWall, $"{path} missing secondaryWallCheck");
                Assert.AreEqual(0.5f, primaryWall.localPosition.y, 0.001f);
                Assert.AreEqual(-0.85f, secondaryWall.localPosition.y, 0.001f);

                Assert.Less(boss.SideSlashHitbox.transform.localPosition.x, 0f, $"{path} SideSlashHitbox must be at negative X");
                Assert.Less(boss.DashSlashHitbox.transform.localPosition.x, 0f, $"{path} DashSlashHitbox must be at negative X");
                Assert.Less(boss.GreatSlashHitbox.transform.localPosition.x, 0f, $"{path} GreatSlashHitbox must be at negative X");
                Assert.Less(boss.SuperDashHitbox.transform.localPosition.x, 0f, $"{path} SuperDashHitbox must be at negative X");
                Assert.Less(boss.FireballOrigin.localPosition.x, 0f, $"{path} FireballOrigin must be at negative X");

                Enemy_ContactDamage contactDmg = prefab.GetComponent<Enemy_ContactDamage>();
                Assert.IsNotNull(contactDmg);
                Assert.IsFalse(contactDmg.enabled, $"{path} ContactDamage must be disabled");
                Assert.AreEqual(0f, boss.Profile.contactDamage, 0.0001f, $"{path} profile.contactDamage must be 0");

                Assert.IsNotNull(bossSo.FindProperty("hurtCrackVfxPrefab").objectReferenceValue, $"{path} missing hurtCrackVfxPrefab");
                Assert.IsNotNull(bossSo.FindProperty("hurtGhostDarkVfxPrefab").objectReferenceValue, $"{path} missing hurtGhostDarkVfxPrefab");
                Assert.IsNotNull(bossSo.FindProperty("deathCrackVfxPrefab").objectReferenceValue, $"{path} missing deathCrackVfxPrefab");
                Assert.IsNotNull(boss.BladeArtReadyObj, $"{path} missing BladeArt_Ready_VFX");
                Assert.IsNotNull(boss.BladeArtFlashObj, $"{path} missing BladeArt_Flash_VFX");
                Assert.AreEqual("Spell_Screen_Mat", boss.FocusChargeObj.GetComponent<SpriteRenderer>().sharedMaterial.name, $"{path} Focus_Charge must use Spell_Screen_Mat");
                Assert.AreEqual("Spell_Screen_Mat", boss.DiveChargeObj.GetComponent<SpriteRenderer>().sharedMaterial.name, $"{path} Dive_Charge_VFX must use Spell_Screen_Mat");
                Assert.AreEqual("Spell_Additive_Mat", boss.WingsVfxAnim.GetComponent<SpriteRenderer>().sharedMaterial.name, $"{path} DoubleJump_Wings must use Spell_Additive_Mat");
                Assert.AreEqual("Spell_Screen_Mat", boss.BladeArtFlashObj.GetComponent<SpriteRenderer>().sharedMaterial.name, $"{path} BladeArt_Flash_VFX must use Spell_Screen_Mat");
                if (path.Contains("Finale"))
                {
                    Assert.AreEqual("Spell_UnlitAlpha_Mat", boss.DiveTrailObj.GetComponent<SpriteRenderer>().sharedMaterial.name);
                }
                else
                {
                    Assert.AreEqual("Spell_Screen_Mat", boss.DiveTrailObj.GetComponent<SpriteRenderer>().sharedMaterial.name);
                }

                Enemy_Audio ea = prefab.GetComponent<Enemy_Audio>();
                Assert.IsNotNull(ea, $"{path} missing Enemy_Audio");
                SerializedObject eaSo = new SerializedObject(ea);
                Assert.Greater(eaSo.FindProperty("hitCue").FindPropertyRelative("clips").arraySize, 0, $"{path} missing hitCue");
                Assert.Greater(eaSo.FindProperty("deathCue").FindPropertyRelative("clips").arraySize, 0, $"{path} missing deathCue");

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
                Assert.IsNotNull(boss.DiveMegaWaveHitbox, $"{path} missing DiveMegaWaveHitbox");
                Assert.IsFalse(boss.DiveMegaWaveHitbox.CanBeParried, $"{path} DiveMegaWave must NOT be parryable");
                Assert.IsFalse(boss.WailHitbox.CanBeParried, $"{path} Wail must NOT be parryable");
                Assert.IsFalse(boss.SuperDashHitbox.CanBeParried, $"{path} SuperDash must NOT be parryable");

                Rigidbody2D bossRb = prefab.GetComponent<Rigidbody2D>();
                Assert.IsNotNull(bossRb, $"{path} missing Rigidbody2D");
                Assert.AreEqual(RigidbodyInterpolation2D.Interpolate, bossRb.interpolation, $"{path} Rigidbody2D must use Interpolate");
                Assert.AreEqual(CollisionDetectionMode2D.Continuous, bossRb.collisionDetectionMode, $"{path} Rigidbody2D must use Continuous");

                PolygonCollider2D divePoly = boss.DiveShockwaveHitbox.GetComponent<PolygonCollider2D>();
                Assert.IsNotNull(divePoly, $"{path} DiveShockwaveHitbox must use PolygonCollider2D");
                PolygonCollider2D megaPoly = boss.DiveMegaWaveHitbox.GetComponent<PolygonCollider2D>();
                Assert.IsNotNull(megaPoly, $"{path} DiveMegaWaveHitbox must use PolygonCollider2D");
                PolygonCollider2D wailPoly = boss.WailHitbox.GetComponent<PolygonCollider2D>();
                Assert.IsNotNull(wailPoly, $"{path} WailHitbox must use PolygonCollider2D");

                Assert.IsNotNull(bossSo.FindProperty("deathHeadPrefab").objectReferenceValue, $"{path} missing deathHeadPrefab");
                Assert.IsNotNull(boss.Profile.deathMaskSprite, $"{path} profile missing deathMaskSprite");

                if (boss.Profile.isEchoChallenge)
                {
                    PromptMarker marker = prefab.GetComponentInChildren<PromptMarker>(true);
                    Assert.IsNotNull(marker, $"{path} Echo boss missing WorldPromptMarker");
                    Assert.GreaterOrEqual(marker.transform.localPosition.y, 2.7f, $"{path} Challenge prompt must be raised above player head");
                }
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
            Assert.IsTrue(echoGreat.fireballProjectilePrefab.name.Contains("FireballBolt") && AssetDatabase.GetAssetPath(echoGreat.fireballProjectilePrefab).Contains("GoldenKnight"));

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
        public void All50LumenDoubleVfxPrefabs_HavePooledObject_GameplayOrder0_AndExactPlayerMaterials()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/VFX/LumenDouble" });
            Assert.AreEqual(55, guids.Length, "Expected 11 pooled VFX/projectile/death-head prefabs per 5 skins = 55 prefabs.");

            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(p);
                Assert.IsNotNull(p.GetComponent<PooledObject>(), $"Missing PooledObject on {path}");
                SpriteRenderer[] srs = p.GetComponentsInChildren<SpriteRenderer>(true);
                Assert.GreaterOrEqual(srs.Length, 1, $"Missing SpriteRenderer on {path}");
                foreach (SpriteRenderer sr in srs)
                {
                    Assert.AreEqual("Gameplay", sr.sortingLayerName, $"Wrong sorting layer on {path} -> {sr.name}");
                    Assert.AreEqual(0, sr.sortingOrder, $"Non-zero sorting order on {path} -> {sr.name}");
                    Assert.IsNotNull(sr.sharedMaterial, $"Null material on {path} -> {sr.name}");
                    Assert.IsNotNull(sr.sprite, $"Null initial sprite on {path} -> {sr.name}");
                }

                bool isFinale = path.Contains("/WindElfWendy/");
                if (path.EndsWith("/FocusBurst.prefab"))
                {
                    Assert.AreEqual("Spell_Screen_Mat", srs[0].sharedMaterial.name);
                    Assert.AreEqual(2.5f, p.transform.localScale.x, 0.01f);
                }
                else if (path.EndsWith("/DashEffect.prefab"))
                {
                    Assert.AreEqual(-1.6f, p.transform.localScale.x, 0.01f);
                }
                else if (path.EndsWith("/FireballBolt.prefab") || path.EndsWith("/FireballMuzzle.prefab"))
                {
                    Assert.AreEqual(isFinale ? "Spell_UnlitAlpha_Mat" : "Spell_Screen_Mat", srs[0].sharedMaterial.name);
                }
                else if (path.EndsWith("/WailBurst.prefab"))
                {
                    Assert.AreEqual(isFinale ? "Spell_UnlitAlpha_Mat" : "Spell_Additive_Mat", srs[0].sharedMaterial.name);
                }
                else if (path.EndsWith("/DiveShockwave.prefab"))
                {
                    if (!isFinale)
                    {
                        Transform pillar = p.transform.Find("Pillar_VFX");
                        Assert.IsNotNull(pillar, $"T1 DiveShockwave missing Pillar_VFX: {path}");
                        Assert.AreEqual("Spell_Screen_Mat", pillar.GetComponent<SpriteRenderer>().sharedMaterial.name);
                    }
                    else
                    {
                        Transform blast = p.transform.Find("Blast_VFX");
                        Assert.IsNotNull(blast, $"T2 DiveShockwave missing Blast_VFX: {path}");
                        Assert.AreEqual("Spell_Screen_Mat", blast.GetComponent<SpriteRenderer>().sharedMaterial.name);
                    }
                }

                foreach (Animator vfxAnim in p.GetComponentsInChildren<Animator>(true))
                {
                    if (vfxAnim.runtimeAnimatorController != null)
                    {
                        foreach (AnimationClip c in vfxAnim.runtimeAnimatorController.animationClips)
                        {
                            Assert.IsNotNull(c, $"Null AnimationClip on VFX prefab {path}");
                        }
                    }
                }
            }
        }

        [Test]
        public void SharedBossRewardLightStream_PrefabAndArenaPresentationConfig_AreValid()
        {
            const string streamPath = "Assets/Prefabs/VFX/BossReward_LightStream.prefab";
            GameObject streamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(streamPath);
            Assert.IsNotNull(streamPrefab, $"Missing {streamPath}");
            Assert.IsNotNull(streamPrefab.GetComponent<PooledObject>(), "BossReward_LightStream missing PooledObject");
            Assert.IsNotNull(streamPrefab.GetComponent<BossRewardLightStreamVFX>(), "BossReward_LightStream missing BossRewardLightStreamVFX");

            SpriteRenderer sr = streamPrefab.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(sr);
            Assert.AreEqual("Gameplay", sr.sortingLayerName);
            Assert.AreEqual(0, sr.sortingOrder);
            Assert.IsNotNull(sr.sharedMaterial);
            Assert.IsNotNull(sr.sprite);

            TrailRenderer tr = streamPrefab.GetComponent<TrailRenderer>();
            Assert.IsNotNull(tr);
            Assert.AreEqual("Gameplay", tr.sortingLayerName);
            Assert.AreEqual(0, tr.sortingOrder);
            Assert.IsNotNull(tr.sharedMaterial);

            ArenaPresentationConfig cfg = AssetDatabase.LoadAssetAtPath<ArenaPresentationConfig>("Assets/Data/ArenaPresentationConfig.asset");
            Assert.IsNotNull(cfg, "Missing Assets/Data/ArenaPresentationConfig.asset");
            Assert.IsNotNull(cfg.defaultRewardLightStreamPrefab, "ArenaPresentationConfig missing defaultRewardLightStreamPrefab");
            Assert.IsNotNull(cfg.defaultRewardConvergeBurstPrefab, "ArenaPresentationConfig missing defaultRewardConvergeBurstPrefab");
            Assert.IsTrue(cfg.defaultRewardConvergeCue.IsValid, "ArenaPresentationConfig missing defaultRewardConvergeCue");
            Assert.IsNotNull(cfg.defaultMaxMaskPickupPrefab, "ArenaPresentationConfig missing defaultMaxMaskPickupPrefab");
            Assert.IsNotNull(cfg.defaultDeathMaskDissolveVfxPrefab, "ArenaPresentationConfig missing defaultDeathMaskDissolveVfxPrefab");
            Assert.IsNotNull(cfg.defaultSoulRewardOrbPrefab, "ArenaPresentationConfig missing defaultSoulRewardOrbPrefab");
            Assert.IsTrue(cfg.defaultHeartPieceCollectCue.IsValid, "ArenaPresentationConfig missing defaultHeartPieceCollectCue");
            Assert.IsTrue(cfg.defaultFinalHeartPieceCue.IsValid, "ArenaPresentationConfig missing defaultFinalHeartPieceCue");
            Assert.IsTrue(cfg.defaultHudMoverCue.IsValid, "ArenaPresentationConfig missing defaultHudMoverCue");

            GameObject dissolvePrefab = cfg.defaultDeathMaskDissolveVfxPrefab;
            Assert.IsNotNull(dissolvePrefab.GetComponent<PooledObject>());
            Assert.IsNotNull(dissolvePrefab.GetComponent<DeathMaskDissolveVFX>());
            Assert.IsNotNull(dissolvePrefab.transform.Find("InnerAuraRing"));
            Assert.IsNotNull(dissolvePrefab.transform.Find("OuterAuraRing"));
            Assert.IsNotNull(dissolvePrefab.transform.Find("InnerWaveRing"));
            Assert.IsNotNull(dissolvePrefab.transform.Find("OuterWaveRing"));
            Assert.IsNotNull(dissolvePrefab.transform.Find("AbsorbRing"));
            ParticleSystem shardsPs = dissolvePrefab.transform.Find("ShatterShardsPS")?.GetComponent<ParticleSystem>();
            Assert.IsNotNull(shardsPs, "DeathMaskDissolve_VFX must include ShatterShardsPS");
            ParticleSystemRenderer shardsPsr = shardsPs.GetComponent<ParticleSystemRenderer>();
            Assert.AreEqual("Gameplay", shardsPsr.sortingLayerName);
            Assert.AreEqual(0, shardsPsr.sortingOrder);
            foreach (SpriteRenderer dsr in dissolvePrefab.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Assert.AreEqual("Gameplay", dsr.sortingLayerName);
                Assert.AreEqual(0, dsr.sortingOrder);
            }

            GameObject maxMaskPrefab = cfg.defaultMaxMaskPickupPrefab;
            Assert.IsNotNull(maxMaskPrefab.GetComponent<MaxMaskPickup>());
            Transform mmActiveOrb = maxMaskPrefab.transform.Find("ActiveOrbVisual");
            Assert.IsNotNull(mmActiveOrb);
            Assert.IsFalse(mmActiveOrb.GetComponent<SpriteRenderer>().enabled, "MaxMaskPickup must disable ActiveOrbVisual center dot SpriteRenderer");
            Assert.IsFalse(mmActiveOrb.GetComponent<Animator>().enabled, "MaxMaskPickup must disable ActiveOrbVisual center dot Animator");
            Transform mmAuraRing = mmActiveOrb.Find("BossAuraRing");
            Assert.IsNotNull(mmAuraRing, "MaxMaskPickup must include hollow BossAuraRing");
            Assert.AreEqual("Gameplay", mmAuraRing.GetComponent<SpriteRenderer>().sortingLayerName);
            Assert.AreEqual(0, mmAuraRing.GetComponent<SpriteRenderer>().sortingOrder);
            Assert.IsNotNull(mmActiveOrb.Find("DeathMaskVisual"));
            Sprite waveSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Graphics/VFX/ShinyItem/ShinyItem_WhiteWave.png");
            Assert.IsNotNull(waveSprite);
            Assert.AreEqual(0.5f, waveSprite.pivot.x / waveSprite.rect.width, 0.01f, "ShinyItem_WhiteWave pivot.x must be centered (0.5)");
            Assert.AreEqual(0.5f, waveSprite.pivot.y / waveSprite.rect.height, 0.01f, "ShinyItem_WhiteWave pivot.y must be centered (0.5)");
            PromptMarker mmPrompt = maxMaskPrefab.GetComponentInChildren<PromptMarker>(true);
            Assert.IsNotNull(mmPrompt);
            Assert.GreaterOrEqual(mmPrompt.transform.localPosition.y, 3.5f, "MaxMaskPickup PromptMarker must sit high above mask & aura");
            GameObject pedestalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/Interactables/AbilityPickup_Pedestal.prefab");
            PromptMarker pedPrompt = pedestalPrefab.GetComponentInChildren<PromptMarker>(true);
            Assert.IsNotNull(pedPrompt);
            Assert.GreaterOrEqual(pedPrompt.transform.localPosition.y, 3.5f, "AbilityPickup PromptMarker must sit high above orb & aura");
            Sprite[] gkIdleSprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Graphics/Bosses/LumenDouble/GoldenKnight/Knight/001-idle.png")
                .OfType<Sprite>().ToArray();
            Assert.AreEqual(9, gkIdleSprites.Length, "GoldenKnight 001-idle must have 9 sliced frames");
            string ts14SceneText = File.ReadAllText("Assets/Scenes/Trefoil_Sanctum_14_Boss.unity");
            Assert.IsFalse(ts14SceneText.Contains("WorldChest"), "Trefoil_Sanctum_14_Boss.unity must not contain WorldChest");

            var profileNames = new[] { "Profile_EchoDash", "Profile_Guardian", "Profile_EchoCyclone", "Profile_EchoGreat", "Profile_Finale" };
            var primaryColors = new System.Collections.Generic.HashSet<Color>();
            foreach (string pn in profileNames)
            {
                LumenDoubleProfileSO prof = AssetDatabase.LoadAssetAtPath<LumenDoubleProfileSO>($"Assets/Data/Bosses/LumenDouble/{pn}.asset");
                Assert.IsNotNull(prof);
                primaryColors.Add(prof.deathMaskPrimaryColor);
                if (pn == "Profile_EchoDash" || pn == "Profile_Guardian" || pn == "Profile_EchoCyclone")
                {
                    Assert.Greater(Mathf.Abs(prof.deathMaskVisualOffset.y), 0.05f, $"{pn} must compensate off-center death mask bbox");
                }
            }
            Assert.AreEqual(5, primaryColors.Count, "All 5 LumenDouble profiles must have distinct 3-tone primary colors");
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

        [Test]
        public void PlayerSpellHitboxes_UseExportAltPolygonColliders_And_DeathHeadPrefabsAreValid()
        {
            var starfall = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Starfall_Shockwave.prefab");
            var cataclysm = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cataclysm_Shockwave.prefab");
            var megaWave = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cataclysm_MegaWave.prefab");
            var astralWail = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AstralWail_Burst.prefab");
            var voidTempest = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VoidTempest_Burst.prefab");

            Assert.IsNotNull(starfall.GetComponent<PolygonCollider2D>(), "Starfall_Shockwave must use PolygonCollider2D");
            Assert.IsNull(starfall.GetComponent<BoxCollider2D>(), "Starfall_Shockwave must not keep BoxCollider2D");
            Assert.IsNotNull(cataclysm.GetComponent<PolygonCollider2D>(), "Cataclysm_Shockwave must use PolygonCollider2D");
            Assert.IsNull(cataclysm.GetComponent<BoxCollider2D>(), "Cataclysm_Shockwave must not keep BoxCollider2D");
            Assert.IsNotNull(megaWave.GetComponent<PolygonCollider2D>(), "Cataclysm_MegaWave must use PolygonCollider2D");
            Assert.IsNull(megaWave.GetComponent<BoxCollider2D>(), "Cataclysm_MegaWave must not keep BoxCollider2D");
            Assert.IsNotNull(astralWail.GetComponent<PolygonCollider2D>(), "AstralWail_Burst must use PolygonCollider2D");
            Assert.IsNull(astralWail.GetComponent<BoxCollider2D>(), "AstralWail_Burst must not keep BoxCollider2D");
            PolygonCollider2D vtPoly = voidTempest.GetComponent<PolygonCollider2D>();
            Assert.IsNotNull(vtPoly, "VoidTempest_Burst must use PolygonCollider2D");
            Assert.IsNull(voidTempest.GetComponent<BoxCollider2D>(), "VoidTempest_Burst must not keep BoxCollider2D");

            // VoidTempest_Burst at spawn offset y=4.74 and scale y=2.34 must reach down to y <= -1.4 near Player feet
            float minWorldY = float.MaxValue;
            foreach (Vector2 pt in vtPoly.GetPath(0))
            {
                float wy = 4.74f + pt.y * 2.34f;
                if (wy < minWorldY) minWorldY = wy;
            }
            Assert.LessOrEqual(minWorldY, -1.4f, "VoidTempest_Burst bottom vertex must reach grounded enemies near Player feet");

            GameObject playerDeathHead = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/HeroDeathHead_Player.prefab");
            Assert.IsNotNull(playerDeathHead);
            Assert.IsNotNull(playerDeathHead.GetComponent<PooledObject>());
            HeroDeathHeadVFX playerHeadComp = playerDeathHead.GetComponent<HeroDeathHeadVFX>();
            Assert.IsNotNull(playerHeadComp);
            SpriteRenderer dhSr = playerDeathHead.GetComponent<SpriteRenderer>();
            Assert.AreEqual("Gameplay", dhSr.sortingLayerName);
            Assert.AreEqual(0, dhSr.sortingOrder);
            Assert.IsNotNull(dhSr.sprite);
            Assert.IsNotNull(dhSr.sharedMaterial);
            Assert.IsNotNull(playerDeathHead.GetComponent<PolygonCollider2D>(), "HeroDeathHead_Player must use PolygonCollider2D matching export_alt");
            Assert.IsNull(playerDeathHead.GetComponent<CircleCollider2D>(), "HeroDeathHead_Player must not use rolling CircleCollider2D");
            Assert.GreaterOrEqual(playerDeathHead.GetComponent<Rigidbody2D>().angularDamping, 0.5f);
            Assert.AreEqual(0f, playerDeathHead.GetComponent<PolygonCollider2D>().sharedMaterial.bounciness, 0.001f);
            SerializedObject dhSo = new SerializedObject(playerHeadComp);
            Assert.IsNotNull(dhSo.FindProperty("normalSprite").objectReferenceValue);
            Assert.IsNotNull(dhSo.FindProperty("crackedSprite").objectReferenceValue);
            Assert.IsNotNull(dhSo.FindProperty("chip1Prefab").objectReferenceValue);
            Assert.IsNotNull(dhSo.FindProperty("chip2Prefab").objectReferenceValue);

            GameObject deathParticles = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/HeroDeathParticles_VFX.prefab");
            Assert.IsNotNull(deathParticles);
            Assert.IsNotNull(deathParticles.GetComponent<PooledObject>());
            Assert.IsNotNull(deathParticles.GetComponent<HeroDeathParticlesVFX>());
            ParticleSystemRenderer[] psrs = deathParticles.GetComponentsInChildren<ParticleSystemRenderer>(true);
            Assert.AreEqual(3, psrs.Length, "HeroDeathParticles_VFX must contain Particle Wave + Shade Particles + black particle burst (no Ash L/R)");
            Assert.IsNull(deathParticles.transform.Find("Ash L"), "Ash L must be removed from HeroDeathParticles_VFX");
            Assert.IsNull(deathParticles.transform.Find("Ash R"), "Ash R must be removed from HeroDeathParticles_VFX");
            foreach (ParticleSystemRenderer psr in psrs)
            {
                Assert.AreEqual("Gameplay", psr.sortingLayerName);
                Assert.AreEqual(0, psr.sortingOrder);
                Assert.IsNotNull(psr.sharedMaterial);
                Assert.AreEqual(0f, psr.sharedMaterial.GetFloat("_Blend"), 0.01f, $"HeroDeath particle material {psr.sharedMaterial.name} must use Alpha Blend (not Additive)");
                Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, psr.sharedMaterial.GetFloat("_DstBlend"), 0.01f);
            }
            ParticleSystem wavePs = deathParticles.transform.Find("Particle Wave").GetComponent<ParticleSystem>();
            Assert.AreEqual(3000f, wavePs.emission.rateOverTime.constant, 1f);
            Assert.AreEqual(1.25f, wavePs.main.startLifetime.constantMax, 0.01f);
            Assert.AreEqual(7f, wavePs.main.startSpeed.constantMin, 0.1f);
            Assert.AreEqual(40f, wavePs.main.startSpeed.constantMax, 0.1f);
            Assert.AreEqual(ParticleSystemScalingMode.Shape, wavePs.main.scalingMode);
            Assert.IsTrue(wavePs.limitVelocityOverLifetime.enabled, "Particle Wave must enable ClampVelocityModule (limitVelocityOverLifetime) for roar-like ring");
            Assert.AreEqual(0f, wavePs.limitVelocityOverLifetime.limit.constant, 0.001f);
            Assert.AreEqual(0.1f, wavePs.limitVelocityOverLifetime.dampen, 0.001f);
            Assert.AreEqual(ParticleSystemSimulationSpace.World, wavePs.forceOverLifetime.space);
            Assert.AreEqual(2f, wavePs.forceOverLifetime.y.constantMin, 0.01f);
            Assert.AreEqual(10f, wavePs.forceOverLifetime.y.constantMax, 0.01f);
            Assert.AreEqual(ParticleSystemCurveMode.TwoCurves, wavePs.sizeOverLifetime.size.mode);

            ParticleSystem shadePs = deathParticles.transform.Find("Shade Particles").GetComponent<ParticleSystem>();
            Assert.AreEqual(ParticleSystemSimulationSpace.World, shadePs.forceOverLifetime.space);
            Assert.AreEqual(ParticleSystemScalingMode.Shape, shadePs.main.scalingMode);

            Transform deathCrackT = deathParticles.transform.Find("Death Crack");
            Assert.IsNotNull(deathCrackT, "HeroDeathParticles_VFX must contain Death Crack shockwave child");
            Assert.IsFalse(deathCrackT.gameObject.activeSelf, "Death Crack must rest inactive until BeginDeathSequence");
            SpriteRenderer deathCrackSr = deathCrackT.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(deathCrackSr);
            Assert.IsTrue(deathCrackSr.enabled, "Death Crack SpriteRenderer must be enabled on prefab");
            Assert.IsNotNull(deathCrackSr.sprite, "Death Crack must pre-assign frame 0 sprite");
            Assert.AreEqual("Gameplay", deathCrackSr.sortingLayerName);
            Assert.AreEqual(0, deathCrackSr.sortingOrder);
            Assert.IsNotNull(deathCrackT.GetComponent<Animator>()?.runtimeAnimatorController);

            Transform hitCrackT = deathParticles.transform.Find("Hit Crack");
            Assert.IsNotNull(hitCrackT, "HeroDeathParticles_VFX must contain Hit Crack child");
            Assert.IsFalse(hitCrackT.gameObject.activeSelf, "Hit Crack must rest inactive until BeginDeathSequence");
            SpriteRenderer hitCrackSr = hitCrackT.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(hitCrackSr);
            Assert.IsTrue(hitCrackSr.enabled, "Hit Crack SpriteRenderer must be enabled on prefab");
            Assert.IsNotNull(hitCrackSr.sprite, "Hit Crack must pre-assign frame 0 sprite");
            Assert.AreEqual("Gameplay", hitCrackSr.sortingLayerName);
            Assert.AreEqual(0, hitCrackSr.sortingOrder);
            Animator hitCrackAnim = hitCrackT.GetComponent<Animator>();
            Assert.IsNotNull(hitCrackAnim?.runtimeAnimatorController);
            Assert.AreEqual(0, hitCrackAnim.runtimeAnimatorController.animationClips[0].events.Length, "HeroDeath_HitCrack must have zero AnimationEvents");

            GameObject ghostDark = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/HurtGhostDark_VFX.prefab");
            Assert.IsNotNull(ghostDark);
            foreach (SpriteRenderer gSr in ghostDark.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Assert.AreEqual("Gameplay", gSr.sortingLayerName);
                Assert.AreEqual(0, gSr.sortingOrder, "HurtGhostDark_VFX must use sortingOrder = 0");
            }

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Assert.IsNotNull(playerPrefab);
            Transform leakT = playerPrefab.transform.Find("Knight Damage Leak");
            Assert.IsNotNull(leakT, "Player.prefab missing Knight Damage Leak child");
            Lumenfall.UI.HUD.LowHealthLeakController leakCtrl = leakT.GetComponent<Lumenfall.UI.HUD.LowHealthLeakController>();
            Assert.IsNotNull(leakCtrl);
            SerializedObject leakSo = new SerializedObject(leakCtrl);
            Assert.AreEqual(18f, leakSo.FindProperty("leakEmissionRate").floatValue, 0.01f, "Player Low Health Leak rate must match export_alt (18)");
            ParticleSystem leakPs = leakT.GetComponent<ParticleSystem>();
            Assert.IsNotNull(leakPs);
            Assert.AreEqual(ParticleSystemSimulationSpace.World, leakPs.main.simulationSpace);
            Assert.AreEqual(ParticleSystemScalingMode.Shape, leakPs.main.scalingMode);
            Assert.IsTrue(leakPs.forceOverLifetime.enabled);
            Assert.AreEqual(ParticleSystemSimulationSpace.World, leakPs.forceOverLifetime.space);
            Assert.GreaterOrEqual(leakPs.forceOverLifetime.y.constantMin, 0.49f);
            Assert.GreaterOrEqual(leakPs.forceOverLifetime.y.constantMax, 1.49f);
            ParticleSystemRenderer leakPsr = leakT.GetComponent<ParticleSystemRenderer>();
            Assert.AreEqual("Gameplay", leakPsr.sortingLayerName);
            Assert.AreEqual(0, leakPsr.sortingOrder);
            Assert.IsNotNull(leakPsr.sharedMaterial);
            Assert.AreEqual("HeroDeath_ShadeParticle_Mat", leakPsr.sharedMaterial.name);

            foreach (string chipPath in new[] { "Assets/Prefabs/VFX/HeroDeathChip1_VFX.prefab", "Assets/Prefabs/VFX/HeroDeathChip2_VFX.prefab" })
            {
                GameObject chip = AssetDatabase.LoadAssetAtPath<GameObject>(chipPath);
                Assert.IsNotNull(chip, $"Missing {chipPath}");
                Assert.IsNotNull(chip.GetComponent<PooledObject>());
                Assert.IsNotNull(chip.GetComponent<HeroDeathChipVFX>());
                SpriteRenderer csr = chip.GetComponent<SpriteRenderer>();
                Assert.AreEqual("Gameplay", csr.sortingLayerName);
                Assert.AreEqual(0, csr.sortingOrder);
                Assert.IsNotNull(csr.sprite);
                Assert.IsNotNull(csr.sharedMaterial);
            }

            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Graphics/Bosses/LumenDouble/ZSmallBriquette/Knight/019-death-head-normal.png"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Graphics/Bosses/LumenDouble/ZSmallBriquette/Knight/020-death-head-cracked.png"));

            GameObject deathCrack = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/PlayerDeathCrack_VFX.prefab");
            Assert.IsNotNull(deathCrack);
            SpriteRenderer dcSr = deathCrack.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(dcSr.sprite);
            Assert.AreEqual("Spell_UnlitAlpha_Mat", dcSr.sharedMaterial.name);

            GameObject heroDeathParticles = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/HeroDeathParticles_VFX.prefab");
            Assert.IsNotNull(heroDeathParticles, "Missing HeroDeathParticles_VFX.prefab");
            Transform permaLoopT = heroDeathParticles.transform.Find("perma_death_looping_effects");
            Assert.IsNotNull(permaLoopT, "Missing perma_death_looping_effects child");
            Assert.IsFalse(permaLoopT.gameObject.activeSelf, "perma_death_looping_effects must be inactive by default for Normal Player death");
            Assert.AreEqual(2.6617863f, permaLoopT.localScale.x, 0.001f);
            foreach (string childName in new[] { "double health hit", "double health hit spark", "double health hit ring" })
            {
                Transform c = permaLoopT.Find(childName);
                Assert.IsNotNull(c, $"Missing {childName} under perma_death_looping_effects");
                SpriteRenderer csr = c.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(csr);
                Assert.IsNotNull(csr.sprite, $"Missing sprite on {childName}");
                Assert.AreEqual(Color.black, csr.color, $"{childName} must be pure black");
                Assert.AreEqual("Gameplay", csr.sortingLayerName);
                Assert.AreEqual(0, csr.sortingOrder);
            }
            AnimationClip permaClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/VFX/HeroDeath_PermaLoop.anim");
            Assert.IsNotNull(permaClip, "Missing HeroDeath_PermaLoop.anim");
            Assert.IsTrue(permaClip.isLooping, "HeroDeath_PermaLoop.anim must loop");
            Assert.AreEqual(0.21666667f, permaClip.length, 0.01f);
            Transform permaBurstT = heroDeathParticles.transform.Find("black particle burst");
            Assert.IsNotNull(permaBurstT, "Missing black particle burst child");
            ParticleSystemRenderer permaBurstPsr = permaBurstT.GetComponent<ParticleSystemRenderer>();
            Assert.IsNotNull(permaBurstPsr);
            Assert.IsNotNull(permaBurstPsr.sharedMaterial);
            Assert.AreEqual("Gameplay", permaBurstPsr.sortingLayerName);
            Assert.AreEqual(0, permaBurstPsr.sortingOrder);

            var guardian = AssetDatabase.LoadAssetAtPath<LumenDoubleProfileSO>("Assets/Data/Bosses/LumenDouble/Profile_Guardian.asset");
            var finale = AssetDatabase.LoadAssetAtPath<LumenDoubleProfileSO>("Assets/Data/Bosses/LumenDouble/Profile_Finale.asset");
            var echoDash = AssetDatabase.LoadAssetAtPath<LumenDoubleProfileSO>("Assets/Data/Bosses/LumenDouble/Profile_EchoDash.asset");
            Assert.IsTrue(guardian.enablePhase2);
            Assert.IsTrue(finale.enablePhase2);
            Assert.IsFalse(echoDash.enablePhase2);
        }
    }
}
