using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Lumenfall.Core;

namespace Lumenfall.UI
{
    public class AreaAndBossTitleController : MonoBehaviour
    {
        public const float UnvisitedPauseSeconds = 2.0f;
        public const float VisitedPauseSeconds = 2.0f;

        public const float LargeTitlesUpDelaySeconds = 0.6f;
        public const float LargeFadeInSeconds = 3.0f;
        public const float LargeFleursUpHoldSeconds = 4.75f;
        public const float LargeFleurAnimSeconds = 0.45f;
        public const float LargeTitlesDownSeconds = 2.0f;
        public const float LargeFadeOutSeconds = 1.5f;

        public const float SmallFadeInSeconds = 1.5f;
        public const float SmallRevisitHoldSeconds = 6.0f;
        public const float SmallFadeOutSeconds = 1.5f;
        public const float BossQuickDisappearSeconds = 0.5f;
        public const float BossNpcFallbackMaxHoldSeconds = 8.0f;

        [Header("Catalog")]
        [SerializeField] private AreaTitleCatalogSO catalog;

        [Header("Title Large (Center, First Visit)")]
        [SerializeField] private CanvasGroup titleLargeGroup;
        [SerializeField] private TextMeshProUGUI largeUpperText;
        [SerializeField] private TextMeshProUGUI largeMainText;
        [SerializeField] private TextMeshProUGUI largeSubText;
        [SerializeField] private RectTransform fleurLeftRect;
        [SerializeField] private RectTransform fleurRightRect;
        [SerializeField] private Image fleurLeftImage;
        [SerializeField] private Image fleurRightImage;

        [Header("Title Small (Corner, Revisit & Boss)")]
        [SerializeField] private CanvasGroup titleSmallGroup;
        [SerializeField] private RectTransform titleSmallRect;
        [SerializeField] private TextMeshProUGUI smallUpperText;
        [SerializeField] private TextMeshProUGUI smallMainText;
        [SerializeField] private TextMeshProUGUI smallSubText;

        [Header("Corner Anchors")]
        [SerializeField] private Vector2 bottomLeftAnchoredPos = new(110f, 110f);
        [SerializeField] private Vector2 bottomRightAnchoredPos = new(-110f, 110f);

        private Coroutine activeRoutine;
        private Coroutine fadeRoutine;
        private bool isSubscribed;
        private bool introCompleted;
        private bool hasPendingIntroArea;
        private MapZone pendingIntroZone;
        private string activeBossEncounterId;
        private bool bossDismissRequested;
        private float timingMultiplier = 1f;

        public bool IsShowingLargeTitle { get; private set; }
        public bool IsShowingSmallTitle { get; private set; }
        public bool IsBossTitleRightAligned { get; private set; }
        public bool FleursVisible { get; private set; }
        public string CurrentTitleText { get; private set; } = string.Empty;

        private void Awake()
        {
            HideAllImmediate();
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
            StopActiveRoutine();
            HideAllImmediate();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        public void SetCatalog(AreaTitleCatalogSO catalogAsset)
        {
            catalog = catalogAsset;
        }

        public void SetTimingMultiplierForTests(float multiplier)
        {
            timingMultiplier = Mathf.Clamp(multiplier, 0.001f, 10f);
        }

        public void ShowAreaTitleDirect(MapZone zone, bool firstVisit)
        {
            if (catalog == null || !catalog.TryGetArea(zone, out AreaTitleEntry entry)) return;

            StopActiveRoutine();
            activeBossEncounterId = null;
            bossDismissRequested = false;

            if (firstVisit)
            {
                activeRoutine = StartCoroutine(TitleLargeRoutine(entry));
            }
            else
            {
                activeRoutine = StartCoroutine(TitleSmallAreaRoutine(entry));
            }
        }

        private void SubscribeEvents()
        {
            if (isSubscribed) return;
            isSubscribed = true;

            EventBus.Subscribe<RoomFinishedEnteringEvent>(OnRoomFinishedEntering);
            EventBus.Subscribe<IntroCompletedEvent>(OnIntroCompleted);
            EventBus.Subscribe<BossEncounterStartedEvent>(OnBossEncounterStarted);
            EventBus.Subscribe<BossTitleDismissRequestedEvent>(OnBossTitleDismissRequested);
            EventBus.Subscribe<BossDefeatedEvent>(OnBossDefeated);
            EventBus.Subscribe<PlayerDeathEvent>(OnPlayerDeath);
            EventBus.Subscribe<SceneTransitionEvent>(OnSceneTransition);
        }

        private void UnsubscribeEvents()
        {
            if (!isSubscribed) return;
            isSubscribed = false;

            EventBus.Unsubscribe<RoomFinishedEnteringEvent>(OnRoomFinishedEntering);
            EventBus.Unsubscribe<IntroCompletedEvent>(OnIntroCompleted);
            EventBus.Unsubscribe<BossEncounterStartedEvent>(OnBossEncounterStarted);
            EventBus.Unsubscribe<BossTitleDismissRequestedEvent>(OnBossTitleDismissRequested);
            EventBus.Unsubscribe<BossDefeatedEvent>(OnBossDefeated);
            EventBus.Unsubscribe<PlayerDeathEvent>(OnPlayerDeath);
            EventBus.Unsubscribe<SceneTransitionEvent>(OnSceneTransition);
        }

        private void OnRoomFinishedEntering(RoomFinishedEnteringEvent evt)
        {
            RoomSceneSettings settings = FindAnyObjectByType<RoomSceneSettings>();
            if (settings == null || settings.sceneType != RoomSceneSettings.RoomSceneType.Gameplay) return;

            MapZone zone = settings.mapZone;
            if (zone == MapZone.None || settings.manualMapTrigger) return;

            if (SceneData.Instance == null) return;
            if (SceneData.Instance.CurrentMapZone == zone) return;

            if (!introCompleted &&
                !SceneData.Instance.HasVisitedMapZone(zone) &&
                FindAnyObjectByType<RoomIntroSequence>() != null)
            {
                pendingIntroZone = zone;
                hasPendingIntroArea = true;
                return;
            }

            TriggerZoneTitleFromSceneData(zone);
        }

        private void OnIntroCompleted(IntroCompletedEvent _)
        {
            introCompleted = true;
            if (!hasPendingIntroArea) return;

            hasPendingIntroArea = false;
            TriggerZoneTitleFromSceneData(pendingIntroZone);
        }

        private void TriggerZoneTitleFromSceneData(MapZone zone)
        {
            if (SceneData.Instance == null) return;
            if (catalog == null || !catalog.TryGetArea(zone, out AreaTitleEntry entry)) return;

            bool firstVisit = !SceneData.Instance.HasVisitedMapZone(zone);
            SceneData.Instance.CurrentMapZone = zone;
            if (firstVisit)
            {
                SceneData.Instance.MarkMapZoneVisited(zone);
            }

            StopActiveRoutine();
            activeBossEncounterId = null;
            bossDismissRequested = false;

            activeRoutine = StartCoroutine(firstVisit ? TitleLargeRoutine(entry) : TitleSmallAreaRoutine(entry));
        }

        private void OnBossEncounterStarted(BossEncounterStartedEvent evt)
        {
            if (!evt.IsBoss || catalog == null) return;

            if (!catalog.TryGetBoss(evt.EncounterId, out BossTitleEntry entry)) return;
            if (!entry.showTitle) return;

            if (string.IsNullOrEmpty(entry.mainTitle))
            {
                entry.mainTitle = evt.DisplayName;
            }

            StopActiveRoutine();
            activeBossEncounterId = evt.EncounterId;
            bossDismissRequested = false;
            activeRoutine = StartCoroutine(TitleSmallBossRoutine(entry, evt.DisplayRight));
        }

        private void OnBossTitleDismissRequested(BossTitleDismissRequestedEvent evt)
        {
            if (string.IsNullOrEmpty(activeBossEncounterId)) return;
            if (string.Equals(activeBossEncounterId, evt.EncounterId, System.StringComparison.Ordinal))
            {
                bossDismissRequested = true;
            }
        }

        private void OnBossDefeated(BossDefeatedEvent evt)
        {
            if (string.IsNullOrEmpty(activeBossEncounterId)) return;
            if (string.Equals(activeBossEncounterId, evt.EncounterId, System.StringComparison.Ordinal))
            {
                bossDismissRequested = true;
            }
        }

        private void OnPlayerDeath(PlayerDeathEvent _)
        {
            if (!string.IsNullOrEmpty(activeBossEncounterId))
            {
                bossDismissRequested = true;
            }
        }

        private void OnSceneTransition(SceneTransitionEvent _)
        {
            hasPendingIntroArea = false;
            activeBossEncounterId = null;
            bossDismissRequested = false;
            StopActiveRoutine();
            HideAllImmediate();
        }

        private IEnumerator TitleLargeRoutine(AreaTitleEntry entry)
        {
            HideAllImmediate();
            ApplyAreaTexts(largeUpperText, largeMainText, largeSubText, entry.upperTitle, entry.mainTitle, entry.subTitle);
            CurrentTitleText = entry.mainTitle ?? string.Empty;
            IsShowingLargeTitle = true;

            yield return WaitScaled(UnvisitedPauseSeconds);

            SetFleursState(0f, 0.7f);
            if (titleLargeGroup != null) titleLargeGroup.gameObject.SetActive(true);

            fadeRoutine = StartCoroutine(FadeCanvasGroup(titleLargeGroup, 0f, 1f, LargeFadeInSeconds));
            yield return WaitScaled(LargeTitlesUpDelaySeconds);

            FleursVisible = true;
            yield return AnimateFleursIn(LargeFleurAnimSeconds);

            float remainingHold = Mathf.Max(0f, LargeFleursUpHoldSeconds - LargeFleurAnimSeconds);
            yield return WaitScaled(remainingHold);

            fadeRoutine = StartCoroutine(FadeCanvasGroup(
                titleLargeGroup,
                titleLargeGroup != null ? titleLargeGroup.alpha : 1f,
                0f,
                LargeFadeOutSeconds));
            yield return WaitScaled(LargeTitlesDownSeconds);

            HideAllImmediate();
            activeRoutine = null;
        }

        private IEnumerator TitleSmallAreaRoutine(AreaTitleEntry entry)
        {
            HideAllImmediate();
            ConfigureSmallCorner(false);
            ApplyAreaTexts(smallUpperText, smallMainText, smallSubText, entry.upperTitle, entry.mainTitle, entry.subTitle);
            CurrentTitleText = entry.mainTitle ?? string.Empty;
            IsShowingSmallTitle = true;

            yield return WaitScaled(VisitedPauseSeconds);

            if (titleSmallGroup != null) titleSmallGroup.gameObject.SetActive(true);
            yield return FadeCanvasGroup(titleSmallGroup, 0f, 1f, SmallFadeInSeconds);
            yield return WaitScaled(SmallRevisitHoldSeconds);
            yield return FadeCanvasGroup(titleSmallGroup, 1f, 0f, SmallFadeOutSeconds);

            HideAllImmediate();
            activeRoutine = null;
        }

        private IEnumerator TitleSmallBossRoutine(BossTitleEntry entry, bool displayRight)
        {
            HideAllImmediate();
            ConfigureSmallCorner(displayRight);
            ApplyAreaTexts(smallUpperText, smallMainText, smallSubText, entry.upperTitle, entry.mainTitle, entry.subTitle);
            CurrentTitleText = entry.mainTitle ?? string.Empty;
            IsShowingSmallTitle = true;

            if (titleSmallGroup != null) titleSmallGroup.gameObject.SetActive(true);
            yield return FadeCanvasGroup(titleSmallGroup, 0f, 1f, SmallFadeInSeconds);

            float maxHold = BossNpcFallbackMaxHoldSeconds * timingMultiplier;
            float held = 0f;
            while (!bossDismissRequested && held < maxHold)
            {
                held += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return FadeCanvasGroup(titleSmallGroup, titleSmallGroup != null ? titleSmallGroup.alpha : 1f, 0f, BossQuickDisappearSeconds);

            activeBossEncounterId = null;
            bossDismissRequested = false;
            HideAllImmediate();
            activeRoutine = null;
        }

        private void ConfigureSmallCorner(bool displayRight)
        {
            IsBossTitleRightAligned = displayRight;
            if (titleSmallRect == null) return;

            Vector2 anchor = displayRight ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
            titleSmallRect.anchorMin = anchor;
            titleSmallRect.anchorMax = anchor;
            titleSmallRect.pivot = anchor;
            titleSmallRect.anchoredPosition = displayRight ? bottomRightAnchoredPos : bottomLeftAnchoredPos;

            TextAlignmentOptions align = displayRight ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.BottomLeft;
            if (smallUpperText != null) smallUpperText.alignment = align;
            if (smallMainText != null) smallMainText.alignment = align;
            if (smallSubText != null) smallSubText.alignment = align;
        }

        private static void ApplyAreaTexts(
            TextMeshProUGUI upper,
            TextMeshProUGUI main,
            TextMeshProUGUI sub,
            string upperValue,
            string mainValue,
            string subValue)
        {
            SetTextOrHide(upper, upperValue);
            SetTextOrHide(main, mainValue);
            SetTextOrHide(sub, subValue);
        }

        private static void SetTextOrHide(TextMeshProUGUI target, string value)
        {
            if (target == null) return;
            bool hasText = !string.IsNullOrEmpty(value);
            target.gameObject.SetActive(hasText);
            target.text = hasText ? value : string.Empty;
        }

        private IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null) yield break;
            float scaledDuration = duration * timingMultiplier;
            if (scaledDuration <= 0f)
            {
                group.alpha = to;
                yield break;
            }

            float elapsed = 0f;
            group.alpha = from;
            while (elapsed < scaledDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / scaledDuration);
                group.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }

            group.alpha = to;
        }

        private IEnumerator AnimateFleursIn(float duration)
        {
            float scaledDuration = duration * timingMultiplier;
            if (scaledDuration <= 0f)
            {
                SetFleursState(1f, 1f);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < scaledDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / scaledDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                SetFleursState(eased, Mathf.Lerp(0.7f, 1f, eased));
                yield return null;
            }

            SetFleursState(1f, 1f);
        }

        private void SetFleursState(float alpha, float scaleX)
        {
            if (fleurLeftImage != null)
            {
                Color c = fleurLeftImage.color;
                c.a = alpha;
                fleurLeftImage.color = c;
            }
            if (fleurRightImage != null)
            {
                Color c = fleurRightImage.color;
                c.a = alpha;
                fleurRightImage.color = c;
            }
            if (fleurLeftRect != null) fleurLeftRect.localScale = new Vector3(scaleX, 1f, 1f);
            if (fleurRightRect != null) fleurRightRect.localScale = new Vector3(-scaleX, 1f, 1f);
        }

        private IEnumerator WaitScaled(float seconds)
        {
            float scaled = seconds * timingMultiplier;
            if (scaled <= 0f) yield break;

            float elapsed = 0f;
            while (elapsed < scaled)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private void StopActiveRoutine()
        {
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
                fadeRoutine = null;
            }
            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                activeRoutine = null;
            }
        }

        private void HideAllImmediate()
        {
            IsShowingLargeTitle = false;
            IsShowingSmallTitle = false;
            FleursVisible = false;
            CurrentTitleText = string.Empty;

            if (titleLargeGroup != null)
            {
                titleLargeGroup.alpha = 0f;
                titleLargeGroup.gameObject.SetActive(false);
            }
            if (titleSmallGroup != null)
            {
                titleSmallGroup.alpha = 0f;
                titleSmallGroup.gameObject.SetActive(false);
            }
            SetFleursState(0f, 0.7f);
        }
    }
}
