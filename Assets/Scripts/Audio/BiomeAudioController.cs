using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lumenfall.Core
{
    /// <summary>
    /// Coordinates biome BGM, ambient loops, and boss encounter music push/pop via <see cref="EventBus"/>
    /// using <see cref="BiomeAudioCatalogSO"/> and <see cref="AudioManager"/>.
    /// </summary>
    public class BiomeAudioController : MonoBehaviour
    {
        [SerializeField] private BiomeAudioCatalogSO catalog;
        [SerializeField] private float bgmFadeDuration = 1.2f;
        [SerializeField] private float ambientFadeDuration = 1.0f;

        public BiomeAudioCatalogSO Catalog
        {
            get => catalog;
            set => catalog = value;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RoomFinishedEnteringEvent>(OnRoomFinishedEntering);
            EventBus.Subscribe<BossEncounterStartedEvent>(OnBossEncounterStarted);
            EventBus.Subscribe<BossDefeatedEvent>(OnBossDefeated);
            EventBus.Subscribe<PlayerDeathEvent>(OnPlayerDeath);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RoomFinishedEnteringEvent>(OnRoomFinishedEntering);
            EventBus.Unsubscribe<BossEncounterStartedEvent>(OnBossEncounterStarted);
            EventBus.Unsubscribe<BossDefeatedEvent>(OnBossDefeated);
            EventBus.Unsubscribe<PlayerDeathEvent>(OnPlayerDeath);
        }

        private void OnRoomFinishedEntering(RoomFinishedEnteringEvent evt)
        {
            ApplyRoomAudio(evt.TargetScene);
        }

        public void ApplyRoomAudio(Scene scene)
        {
            if (catalog == null || !AudioManager.HasInstance) return;

            RoomSceneSettings settings = FindRoomSettings(scene);
            if (settings == null)
            {
                if (scene.IsValid() && scene.name == SceneNames.MainMenu && catalog.mainMenuBgm != null)
                {
                    AudioManager.Instance.PlayMusic(catalog.mainMenuBgm, bgmFadeDuration, catalog.mainMenuBgmVolume);
                    AudioManager.Instance.StopAmbient(ambientFadeDuration);
                }
                return;
            }

            if (settings.sceneType == RoomSceneSettings.RoomSceneType.Menu)
            {
                if (catalog.mainMenuBgm != null)
                {
                    AudioManager.Instance.PlayMusic(catalog.mainMenuBgm, bgmFadeDuration, catalog.mainMenuBgmVolume);
                }
                AudioManager.Instance.StopAmbient(ambientFadeDuration);
                return;
            }

            if (settings.sceneType != RoomSceneSettings.RoomSceneType.Gameplay) return;

            catalog.TryGetBiome(settings.mapZone, out var entry);
            AudioClip bgm = settings.overrideBgmClip != null ? settings.overrideBgmClip : entry.explorationBgm;
            AudioClip amb = settings.overrideAmbientClip != null ? settings.overrideAmbientClip : entry.ambientLoop;
            float bgmVol = entry.bgmVolume > 0f ? entry.bgmVolume : 0.65f;
            float ambVol = entry.ambientVolume > 0f ? entry.ambientVolume : 0.45f;

            if (bgm != null)
            {
                AudioManager.Instance.PlayMusic(bgm, bgmFadeDuration, bgmVol);
            }
            if (amb != null)
            {
                AudioManager.Instance.PlayAmbient(amb, ambientFadeDuration, ambVol);
            }
        }

        private void OnBossEncounterStarted(BossEncounterStartedEvent _)
        {
            if (catalog == null || !AudioManager.HasInstance) return;

            string activeRoom = SceneTransitionManager.HasInstance
                ? SceneTransitionManager.Instance.CurrentLoadedRoomScene
                : SceneManager.GetActiveScene().name;

            AudioClip bossClip = catalog.ResolveBossBgm(activeRoom);
            if (bossClip != null)
            {
                AudioManager.Instance.PushBossMusic(bossClip, 0.6f, catalog.bossBgmVolume);
            }
        }

        private void OnBossDefeated(BossDefeatedEvent _)
        {
            if (!AudioManager.HasInstance) return;
            AudioManager.Instance.PopBossMusic(1.2f);
        }

        private void OnPlayerDeath(PlayerDeathEvent _)
        {
            if (!AudioManager.HasInstance) return;
            AudioManager.Instance.PopBossMusic(1.0f);
        }

        private static RoomSceneSettings FindRoomSettings(Scene scene)
        {
            if (scene.IsValid() && scene.isLoaded)
            {
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    RoomSceneSettings found = roots[i].GetComponentInChildren<RoomSceneSettings>(includeInactive: true);
                    if (found != null) return found;
                }
            }

            return FindAnyObjectByType<RoomSceneSettings>(FindObjectsInactive.Exclude);
        }
    }
}
