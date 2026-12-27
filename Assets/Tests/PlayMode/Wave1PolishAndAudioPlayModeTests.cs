using System.Collections;
using System.Collections.Generic;
using Lumenfall.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Lumenfall.Tests.PlayMode
{
    public class Wave1PolishAndAudioPlayModeTests
    {
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";

        private InputTestFixture inputFixture;
        private Keyboard keyboard;
        private readonly List<GameObject> spawned = new List<GameObject>();
        private Player corePlayer;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            SceneData.Instance.Reset();
            if (SceneTransitionManager.HasInstance)
            {
                SceneTransitionManager.Instance.ResetTransitionState(skipOpeningIntro: true);
            }
            corePlayer = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
            if (corePlayer != null)
            {
                corePlayer.gameObject.SetActive(false);
            }

            inputFixture = new InputTestFixture();
            inputFixture.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        private Keyboard EnsureKeyboard()
        {
            if (keyboard == null || !keyboard.added)
            {
                keyboard = InputSystem.AddDevice<Keyboard>();
            }
            return keyboard;
        }

        private Mouse EnsureMouse()
        {
            Mouse m = Mouse.current;
            if (m == null || !m.added)
            {
                m = InputSystem.AddDevice<Mouse>();
            }
            return m;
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

            if (corePlayer != null)
            {
                corePlayer.ResetSessionState();
                corePlayer.gameObject.SetActive(false);
            }
            if (AudioManager.HasInstance)
            {
                AudioManager.Instance.StopMusic(0f);
                AudioManager.Instance.StopAmbient(0f);
            }
            SceneData.Instance.Reset();
            Time.timeScale = 1f;
            inputFixture?.TearDown();
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        private void CreateGround(Vector2 pos, Vector2 size)
        {
            var go = Track(new GameObject("TestGround"));
            go.layer = LayerMask.NameToLayer("Ground");
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private Player SpawnPlayer(Vector3 pos)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            var go = Track(Object.Instantiate(prefab, pos, Quaternion.identity));
            var p = go.GetComponent<Player>();
            p.StateMachineChangeForTest(p.idleState);
            return p;
        }

        private IEnumerator WaitForGrounded(Player p)
        {
            Physics2D.SyncTransforms();
            float t = 2f;
            while (t > 0f && !p.groundDetected)
            {
                t -= Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(p.groundDetected);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LumenMend_MultiHeal_GoesDirectlyChargeToGet_ThenGetOnceAtEnd()
        {
            CreateGround(new Vector2(0f, -2f), new Vector2(30f, 1.5f));
            Player p = SpawnPlayer(new Vector3(0f, 0f, 0f));
            p.health.ApplyHazardDamage(2);
            p.lumen.GainLumen(99);
            yield return WaitForGrounded(p);

            int startHp = p.health.CurrentMasks;
            Keyboard kb = EnsureKeyboard();
            inputFixture.Press(kb.eKey);
            yield return null;
            Assert.AreSame(p.lumenMendChargeState, p.CurrentState);

            // Wait for 1st Focus heal (0.25s + 0.891s = 1.141s)
            yield return new WaitForSeconds(1.22f);
            Assert.AreEqual(startHp + 1, p.health.CurrentMasks, "1st Focus heal must complete via MP drain.");
            Assert.AreSame(p.lumenMendGetState, p.CurrentState,
                "When holding Focus with more HP to heal, must enter lumenMendGetState directly (not GetOnce).");

            // Wait for 2nd Focus heal (0.20s + 0.891s = 1.091s) -> now Full HP -> GetOnce -> Idle
            yield return new WaitForSeconds(1.18f);
            Assert.AreEqual(startHp + 2, p.health.CurrentMasks);
            Assert.IsTrue(p.CurrentState == p.lumenMendGetOnceState || p.CurrentState == p.idleState,
                "When Full HP after 2nd heal, must transition through GetOnce into Idle.");

            yield return new WaitForSeconds(0.30f);
            inputFixture.Release(kb.eKey);
            Assert.AreSame(p.idleState, p.CurrentState);
        }

        [UnityTest]
        public IEnumerator BreakableProp_ShattersWithoutRecoil_AndBecomesInertOutsideZThresholds()
        {
            CreateGround(new Vector2(0f, -2f), new Vector2(30f, 1.5f));
            Player p = SpawnPlayer(new Vector3(0f, 0f, 0f));
            p.SetFacing(FacingDirection.Right);
            yield return WaitForGrounded(p);

            GameObject propPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/Map/Glowcap Caverns/Props/GC_Prop_BreakBonePillar_01.prefab");
            Vector3 pPos = p.transform.position;
            GameObject activePropGo = Track(Object.Instantiate(propPrefab, new Vector3(pPos.x + 1.5f, pPos.y, 0f), Quaternion.identity));
            BreakableProp activeProp = activePropGo.GetComponent<BreakableProp>();

            GameObject bgPropGo = Track(Object.Instantiate(propPrefab, new Vector3(pPos.x + 1.5f, pPos.y, 2.5f), Quaternion.identity));
            BreakableProp bgProp = bgPropGo.GetComponent<BreakableProp>();
            yield return null;

            Assert.IsTrue(bgProp.IsInert, "Prop at Z=2.5 must automatically become inert.");
            Assert.IsFalse(bgPropGo.GetComponent<BoxCollider2D>().enabled);

            Mouse mouse = EnsureMouse();
            inputFixture.Press(mouse.leftButton);
            yield return null;
            inputFixture.Release(mouse.leftButton);
            yield return new WaitForSeconds(0.08f);

            Assert.IsTrue(activeProp.IsBroken, "Slashing BreakableProp at Z=0 must break it.");
            Assert.IsTrue(activePropGo.transform.Find("Remnant").gameObject.activeSelf, "Remnant must appear on break.");
            Assert.IsFalse(bgProp.IsBroken, "Background prop at Z=2.5 must never break.");
            Assert.GreaterOrEqual(p.rb.linearVelocity.x, -0.05f, "Decorative prop must NOT push player backward with recoil.");
        }

        [UnityTest]
        public IEnumerator PlayerAudio_ActivatesLowHealthHeartbeat_OnlyAtOneMask()
        {
            CreateGround(new Vector2(0f, -2f), new Vector2(30f, 1.5f));
            Player p = SpawnPlayer(new Vector3(0f, 0f, 0f));
            yield return WaitForGrounded(p);

            Assert.IsFalse(p.playerAudio.IsLowHealthHeartbeatActive);

            int toOne = p.health.CurrentMasks - 1;
            p.health.ApplyHazardDamage(toOne);
            yield return null;
            Assert.IsTrue(p.playerAudio.IsLowHealthHeartbeatActive, "1 mask remaining must enable low health heartbeat.");

            p.health.HealToFull();
            yield return null;
            Assert.IsFalse(p.playerAudio.IsLowHealthHeartbeatActive, "Healing above 1 mask must stop heartbeat.");
        }

        [UnityTest]
        public IEnumerator AudioManager_CrossfadesAmbientAndBiomeMusic_AndPushPopsBossMusic()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeAudioCatalogSO>("Assets/Data/Audio/BiomeAudioCatalog.asset");
            Assert.IsNotNull(catalog);
            Assert.IsTrue(AudioManager.HasInstance);

            catalog.TryGetBiome(MapZone.GlowcapCaverns, out var gc);
            catalog.TryGetBiome(MapZone.Ribhaven, out var rh);

            AudioManager.Instance.PlayMusic(gc.explorationBgm, 0f, 0.5f);
            AudioManager.Instance.PlayAmbient(gc.ambientLoop, 0f, 0.4f);
            yield return null;
            Assert.AreSame(gc.explorationBgm, AudioManager.Instance.ActiveMusicClip);
            Assert.AreSame(gc.ambientLoop, AudioManager.Instance.ActiveAmbientClip);

            AudioManager.Instance.PushBossMusic(catalog.bossStandardBgm, 0f, 0.7f);
            yield return null;
            Assert.AreSame(catalog.bossStandardBgm, AudioManager.Instance.ActiveMusicClip);

            AudioManager.Instance.PopBossMusic(0f);
            yield return null;
            Assert.AreSame(gc.explorationBgm, AudioManager.Instance.ActiveMusicClip);

            AudioManager.Instance.PlayMusic(rh.explorationBgm, 0f, 0.5f);
            AudioManager.Instance.PlayAmbient(rh.ambientLoop, 0f, 0.4f);
            yield return null;
            Assert.AreSame(rh.explorationBgm, AudioManager.Instance.ActiveMusicClip);
            Assert.AreSame(rh.ambientLoop, AudioManager.Instance.ActiveAmbientClip);
        }
    }
}
