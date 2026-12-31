using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Optional interface for composite boss encounters (such as <see cref="Boss_BriarBeast"/>)
/// managed by <see cref="ArenaEncounterController"/>.
/// </summary>
public interface IArenaBossEncounter
{
    event Action OnEncounterDefeated;
    Transform EncounterOrigin { get; }
    void BeginEncounter();
    void ResetEncounter();
}

[Serializable]
public class ArenaWaveEntry
{
    public GameObject enemyPrefab;
    public int spawnPointIndex;
    public int count = 1;
    [Tooltip("If > 0, waits until active alive count in the arena is <= this threshold before spawning (e.g., Marrow Duelist in RH08).")]
    public int spawnOnlyWhenAliveAtMost;
}

[Serializable]
public class ArenaWave
{
    public string waveName = "Wave";
    public float delayBeforeWave = 0.5f;
    public ArenaWaveEntry[] entries;
}

/// <summary>
/// Shared encounter coordinator for single-boss arenas, door-guarding mini-bosses, and
/// multi-wave ambushes (e.g. Ribhaven_08). Locks <see cref="ArenaGate"/>s, manages <c>RoarLock</c>,
/// <c>End Wait</c> victory pacing, boss BGM crossfades, optional battle <see cref="CameraLockArea"/>,
/// persists clear state via <see cref="PersistentBoolItem"/>, and publishes
/// <see cref="BossEncounterStartedEvent"/> / <see cref="BossRoarEvent"/> / <see cref="BossDefeatedEvent"/>.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ArenaEncounterController : MonoBehaviour
{
    [Header("Identity & Persistence")]
    [SerializeField] private string encounterId = "arena_encounter";
    [SerializeField] private string displayName = "Encounter";
    [SerializeField] private bool isBoss = true;
    [SerializeField] private LayerMask whatIsPlayer;

    [Header("Gates & Rewards")]
    [SerializeField] private ArenaGate[] gates;
    [SerializeField] private GameObject[] onVictoryActivate;
    [SerializeField] private GameObject[] onVictoryDeactivate;

    [Header("Mode A: Pre-Placed Enemies / Composite Boss")]
    [SerializeField] private Enemy[] sceneEnemies;
    [SerializeField] private MonoBehaviour compositeBossBehaviour;

    [Header("Mode B: Wave Ambush (e.g. RH08)")]
    [SerializeField] private ArenaWave[] waves;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private int maxConcurrentAlive = 6;

    [Header("Presentation, Roar & Audio (export_alt Parity)")]
    [SerializeField] private bool startOnTriggerEnter = true;
    [Tooltip("Seconds to hold gates closed after defeat while boss death VFX finishes (< 0 uses ArenaPresentationConfig default).")]
    [SerializeField] private float endWaitDuration = -1f;
    [SerializeField] private bool enableIntroRoarLock = true;
    [SerializeField] private float roarLockDuration = -1f;
    [SerializeField] private GameObject roarWaveVfxPrefab;
    [SerializeField] private AudioClip bossMusicClip;
    [SerializeField] private float musicFadeInSeconds = 0.6f;
    [SerializeField] private float musicFadeOutSeconds = 1.2f;
    [SerializeField] private SoundCue victoryStingCue;
    [SerializeField] private CameraLockArea battleCameraLock;

    private readonly List<Enemy> activeEnemies = new List<Enemy>();
    private readonly Queue<ArenaWaveEntry> pendingSpawns = new Queue<ArenaWaveEntry>();

    private PersistentBoolItem persistentItem;
    private IArenaBossEncounter compositeBoss;
    private Collider2D triggerCollider;

    private bool encounterActive;
    private bool encounterCompleted;
    private bool roarRumbleActive;
    private bool pushedBossMusic;
    private int currentWaveIndex = -1;
    private float waveDelayTimer;

    private Coroutine roarRoutine;
    private Coroutine endWaitRoutine;
    private Coroutine bossTitleDismissRoutine;

    /// <summary>Gets whether the encounter has been permanently cleared.</summary>
    public bool IsCompleted => encounterCompleted;

    /// <summary>Gets whether the encounter is currently in progress.</summary>
    public bool IsActive => encounterActive;

    /// <summary>Returns <c>true</c> if this encounter controller manages <paramref name="boss"/>.</summary>
    public bool ManagesBoss(IArenaBossEncounter boss) =>
        boss != null && (compositeBoss == boss || (compositeBossBehaviour as IArenaBossEncounter) == boss);

    private void Awake()
    {
        triggerCollider = GetComponent<Collider2D>();
        if (triggerCollider != null) triggerCollider.isTrigger = true;

        if (whatIsPlayer == 0)
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) whatIsPlayer = 1 << playerLayer;
        }

        compositeBoss = compositeBossBehaviour as IArenaBossEncounter;

        if (battleCameraLock != null)
        {
            if (!battleCameraLock.OverrideCameraDistanceZ)
            {
                ArenaPresentationConfig cfg = ArenaPresentationService.Current;
                float arenaZ = cfg != null ? cfg.defaultArenaCameraDistanceZ : -12.85f;
                battleCameraLock.SetCameraDistanceZOverride(true, arenaZ);
            }
            battleCameraLock.gameObject.SetActive(false);
        }

        if (TryGetComponent(out persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = encounterCompleted;
            persistentItem.OnSetSaveState += ApplySavedClearedState;
        }
    }

    private void Start()
    {
        if (battleCameraLock != null && !encounterActive)
        {
            battleCameraLock.gameObject.SetActive(false);
        }
    }

    private IArenaBossEncounter ResolveCompositeBoss()
    {
        if (compositeBoss == null && compositeBossBehaviour != null)
        {
            compositeBoss = compositeBossBehaviour as IArenaBossEncounter;
            if (compositeBoss != null && isActiveAndEnabled)
            {
                compositeBoss.OnEncounterDefeated -= HandleCompositeBossDefeated;
                compositeBoss.OnEncounterDefeated += HandleCompositeBossDefeated;
            }
        }
        return compositeBoss;
    }

    private void OnEnable()
    {
        EventBus.Subscribe<PlayerDeathEvent>(OnPlayerDeath);
        IArenaBossEncounter cb = ResolveCompositeBoss();
        if (cb != null)
        {
            cb.OnEncounterDefeated -= HandleCompositeBossDefeated;
            cb.OnEncounterDefeated += HandleCompositeBossDefeated;
        }
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<PlayerDeathEvent>(OnPlayerDeath);
        if (compositeBoss != null)
        {
            compositeBoss.OnEncounterDefeated -= HandleCompositeBossDefeated;
        }
        StopPresentationCoroutines();
        UnsubscribeAllActiveEnemies();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!startOnTriggerEnter || encounterActive || encounterCompleted) return;
        if ((whatIsPlayer & (1 << collision.gameObject.layer)) == 0) return;

        StartEncounter();
    }

    /// <summary>Begins the encounter, locking all gates, engaging camera/BGM/roar lock, and activating enemies or wave 0.</summary>
    public void StartEncounter()
    {
        if (encounterActive || encounterCompleted) return;

        encounterActive = true;
        SetGatesLocked(true);
        Physics2D.SyncTransforms();

        if (battleCameraLock != null)
        {
            battleCameraLock.SetMaxPriority(true);
            battleCameraLock.gameObject.SetActive(true);
            EventBus.Publish(new CameraAreaChangedEvent(battleCameraLock, true));
        }

        if (bossMusicClip != null && AudioManager.HasInstance)
        {
            AudioManager.Instance.PushBossMusic(bossMusicClip, musicFadeInSeconds);
            pushedBossMusic = true;
        }

        Vector3 bossTitleOrigin = transform.position;
        IArenaBossEncounter cb = ResolveCompositeBoss();
        if (cb != null)
        {
            if (cb.EncounterOrigin != null) bossTitleOrigin = cb.EncounterOrigin.position;
            bool displayRight = isBoss && ComputeBossTitleDisplayRight(bossTitleOrigin);
            EventBus.Publish(new BossEncounterStartedEvent(encounterId, displayName, isBoss, displayRight));
            cb.BeginEncounter();
            TriggerIntroRoarIfBoss(bossTitleOrigin);
            return;
        }

        if (sceneEnemies != null && sceneEnemies.Length > 0)
        {
            Vector3 roarOrigin = transform.position;
            bool foundOrigin = false;
            foreach (Enemy e in sceneEnemies)
            {
                if (e == null) continue;
                if (!foundOrigin)
                {
                    roarOrigin = e.transform.position;
                    foundOrigin = true;
                }
                e.gameObject.SetActive(true);
                if (e is Boss_RingfallElder elder) elder.RefreshArenaBounds();
                else if (e is Enemy_MarrowDuelist duelist) duelist.RefreshArenaBounds();
                RegisterActiveEnemy(e);
            }
            bool displayRight = isBoss && ComputeBossTitleDisplayRight(roarOrigin);
            EventBus.Publish(new BossEncounterStartedEvent(encounterId, displayName, isBoss, displayRight));
            TriggerIntroRoarIfBoss(roarOrigin);
            return;
        }

        EventBus.Publish(new BossEncounterStartedEvent(encounterId, displayName, isBoss, false));

        if (waves != null && waves.Length > 0)
        {
            currentWaveIndex = -1;
            AdvanceToNextWave();
        }
    }

    private bool ComputeBossTitleDisplayRight(Vector3 bossOrigin)
    {
        Player player = FindAnyObjectByType<Player>();
        return player != null && bossOrigin.x < player.transform.position.x;
    }

    private void ScheduleBossTitleDismiss(float delay)
    {
        if (!isBoss || !gameObject.activeInHierarchy) return;
        if (bossTitleDismissRoutine != null) StopCoroutine(bossTitleDismissRoutine);
        bossTitleDismissRoutine = StartCoroutine(BossTitleDismissAfterDelayRoutine(delay));
    }

    private IEnumerator BossTitleDismissAfterDelayRoutine(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        bossTitleDismissRoutine = null;
        EventBus.Publish(new BossTitleDismissRequestedEvent(encounterId));
    }

    private void TriggerIntroRoarIfBoss(Vector3 roarOrigin)
    {
        if (!isBoss) return;
        if (!enableIntroRoarLock)
        {
            ScheduleBossTitleDismiss(2.5f);
            return;
        }

        ArenaPresentationConfig cfg = ArenaPresentationService.Current;
        float dur = roarLockDuration > 0f ? roarLockDuration : (cfg != null ? cfg.defaultRoarLockDuration : 1.0f);
        float rumble = cfg != null ? cfg.defaultRoarRumbleIntensity : 0.15f;
        GameObject wavePrefab = roarWaveVfxPrefab != null ? roarWaveVfxPrefab : (cfg != null ? cfg.defaultRoarWaveVfxPrefab : null);

        if (wavePrefab != null)
        {
            GameObject vfx = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(wavePrefab, roarOrigin, Quaternion.identity)
                : Instantiate(wavePrefab, roarOrigin, Quaternion.identity);
            if (vfx != null && vfx.TryGetComponent(out RoarWaveEmitterVFX emitter))
            {
                emitter.Play(dur);
            }
        }

        EventBus.Publish(new BossRoarEvent(roarOrigin, dur, lockPlayer: true));

        if (roarRoutine != null) StopCoroutine(roarRoutine);
        if (gameObject.activeInHierarchy)
        {
            roarRoutine = StartCoroutine(RoarRumbleRoutine(dur, rumble));
            ScheduleBossTitleDismiss(dur + 1.5f);
        }
    }

    private IEnumerator RoarRumbleRoutine(float duration, float intensity)
    {
        roarRumbleActive = true;
        EventBus.Publish(new CameraRumbleEvent(true, intensity));
        yield return new WaitForSeconds(duration);
        roarRumbleActive = false;
        EventBus.Publish(new CameraRumbleEvent(false, 0f));
        roarRoutine = null;
    }

    private void Update()
    {
        if (!encounterActive || waves == null || waves.Length == 0) return;
        if (currentWaveIndex < 0 || currentWaveIndex >= waves.Length) return;

        if (waveDelayTimer > 0f)
        {
            waveDelayTimer -= Time.deltaTime;
            return;
        }

        ProcessPendingSpawns();

        if (pendingSpawns.Count == 0 && activeEnemies.Count == 0)
        {
            AdvanceToNextWave();
        }
    }

    private void AdvanceToNextWave()
    {
        currentWaveIndex++;
        if (currentWaveIndex >= waves.Length)
        {
            CompleteEncounter(transform.position);
            return;
        }

        ArenaWave wave = waves[currentWaveIndex];
        waveDelayTimer = Mathf.Max(0f, wave.delayBeforeWave);
        pendingSpawns.Clear();

        if (wave.entries == null) return;
        foreach (ArenaWaveEntry entry in wave.entries)
        {
            if (entry == null || entry.enemyPrefab == null) continue;
            for (int i = 0; i < Mathf.Max(1, entry.count); i++)
            {
                pendingSpawns.Enqueue(new ArenaWaveEntry
                {
                    enemyPrefab = entry.enemyPrefab,
                    spawnPointIndex = entry.spawnPointIndex,
                    count = 1,
                    spawnOnlyWhenAliveAtMost = entry.spawnOnlyWhenAliveAtMost
                });
            }
        }
    }

    private void ProcessPendingSpawns()
    {
        while (pendingSpawns.Count > 0 && activeEnemies.Count < Mathf.Max(1, maxConcurrentAlive))
        {
            ArenaWaveEntry next = pendingSpawns.Peek();
            if (next.spawnOnlyWhenAliveAtMost > 0 && activeEnemies.Count > next.spawnOnlyWhenAliveAtMost)
            {
                break;
            }

            pendingSpawns.Dequeue();
            Transform sp = ResolveSpawnPoint(next.spawnPointIndex);
            GameObject go = Instantiate(next.enemyPrefab, sp.position, Quaternion.identity);
            if (go.TryGetComponent(out Enemy spawnedEnemy))
            {
                RegisterActiveEnemy(spawnedEnemy);
            }
        }
    }

    private Transform ResolveSpawnPoint(int index)
    {
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            int clamped = Mathf.Clamp(index, 0, spawnPoints.Length - 1);
            if (spawnPoints[clamped] != null) return spawnPoints[clamped];
        }
        return transform;
    }

    private void RegisterActiveEnemy(Enemy enemy)
    {
        if (enemy == null || activeEnemies.Contains(enemy)) return;
        activeEnemies.Add(enemy);
        enemy.OnDefeated += HandleEnemyDefeated;
    }

    private void HandleEnemyDefeated(Enemy enemy)
    {
        if (enemy != null)
        {
            enemy.OnDefeated -= HandleEnemyDefeated;
            activeEnemies.Remove(enemy);
        }

        if (!encounterActive) return;

        if (waves == null || waves.Length == 0)
        {
            if (activeEnemies.Count == 0)
            {
                Vector3 pos = enemy != null ? enemy.transform.position : transform.position;
                CompleteEncounter(pos);
            }
        }
    }

    private void HandleCompositeBossDefeated()
    {
        if (!encounterActive) return;
        Vector3 pos = compositeBoss != null && compositeBoss.EncounterOrigin != null
            ? compositeBoss.EncounterOrigin.position
            : transform.position;
        CompleteEncounter(pos);
    }

    private void CompleteEncounter(Vector3 defeatPos)
    {
        encounterActive = false;
        encounterCompleted = true;
        pendingSpawns.Clear();
        UnsubscribeAllActiveEnemies();
        persistentItem?.SaveState();

        ArenaPresentationConfig cfg = ArenaPresentationService.Current;
        if (isBoss)
        {
            float hitStop = cfg != null ? cfg.defaultVictoryHitStopDuration : 0.12f;
            if (hitStop > 0f)
            {
                EventBus.Publish(new HitStopRequestedEvent(hitStop, 0.05f));
            }
        }

        float victoryShake = cfg != null ? cfg.defaultVictoryShake : 0.55f;
        if (victoryShake > 0f)
        {
            EventBus.Publish(new CameraShakeEvent(victoryShake));
        }

        if (pushedBossMusic && AudioManager.HasInstance)
        {
            AudioManager.Instance.PopBossMusic(musicFadeOutSeconds);
            pushedBossMusic = false;
        }

        float wait = endWaitDuration >= 0f
            ? endWaitDuration
            : (isBoss ? (cfg != null ? cfg.defaultBossEndWaitDuration : 2.3f) : (cfg != null ? cfg.defaultMiniBossEndWaitDuration : 1.3f));

        if (wait > 0f && gameObject.activeInHierarchy)
        {
            if (endWaitRoutine != null) StopCoroutine(endWaitRoutine);
            endWaitRoutine = StartCoroutine(EndWaitAndUnlockRoutine(wait, defeatPos));
        }
        else
        {
            FinishEncounterUnlock(defeatPos);
        }
    }

    private void CollectVictoryAbilityPickups(List<AbilityPickup> results)
    {
        results.Clear();
        if (onVictoryActivate == null) return;
        for (int i = 0; i < onVictoryActivate.Length; i++)
        {
            GameObject go = onVictoryActivate[i];
            if (go == null) continue;
            AbilityPickup pickup = go.GetComponentInChildren<AbilityPickup>(true);
            if (pickup != null && !results.Contains(pickup))
            {
                results.Add(pickup);
            }
        }
    }

    private Boss_LumenDouble ResolveLumenDoubleBoss()
    {
        if (compositeBossBehaviour is Boss_LumenDouble cb) return cb;
        if (sceneEnemies != null)
        {
            for (int i = 0; i < sceneEnemies.Length; i++)
            {
                if (sceneEnemies[i] is Boss_LumenDouble ld) return ld;
            }
        }
        return null;
    }

    private Vector3 ResolveMaxMaskSpawnPosition(Vector3 fallbackPos)
    {
        Transform parent = transform.parent;
        Transform leftBound = parent != null ? parent.Find("Arena_Bound_L") : null;
        Transform rightBound = parent != null ? parent.Find("Arena_Bound_R") : null;

        float x = (leftBound != null && rightBound != null)
            ? (leftBound.position.x + rightBound.position.x) * 0.5f
            : transform.position.x;

        float floorY = leftBound != null ? leftBound.position.y : (rightBound != null ? rightBound.position.y : fallbackPos.y - 0.5f);
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, floorY + 3f), Vector2.down, 12f, 1 << LayerMask.NameToLayer("Ground"));
        if (hit.collider != null)
        {
            floorY = hit.point.y;
        }
        return new Vector3(x, floorY + 1.10f, 0.02f);
    }

    private MaxMaskPickup spawnedMaxMaskPickup;

    private void SpawnOrEnsureMaxMaskPickup(Vector3 spawnPos, Boss_LumenDouble ldBoss)
    {
        if (ldBoss == null || spawnedMaxMaskPickup != null) return;
        if (ldBoss.Profile != null && ldBoss.Profile.isEchoChallenge) return;
        string flagKey = $"maxmask_{encounterId}";
        if (SceneData.Instance.GetGlobalBool(flagKey)) return;

        MaxMaskPickup[] existingPickups = FindObjectsByType<MaxMaskPickup>(FindObjectsInactive.Include);
        for (int i = 0; i < existingPickups.Length; i++)
        {
            if (existingPickups[i] != null && existingPickups[i].SharedGlobalFlagKey == flagKey)
            {
                spawnedMaxMaskPickup = existingPickups[i];
                return;
            }
        }

        ArenaPresentationConfig cfg = ArenaPresentationService.Current;
        if (cfg == null || cfg.defaultMaxMaskPickupPrefab == null) return;

        GameObject go = Instantiate(cfg.defaultMaxMaskPickupPrefab, spawnPos, Quaternion.identity);
        if (go != null && transform.parent != null)
        {
            go.transform.SetParent(transform.parent, worldPositionStays: true);
        }
        if (go != null && go.TryGetComponent(out MaxMaskPickup pickup))
        {
            spawnedMaxMaskPickup = pickup;
            LumenDoubleProfileSO p = ldBoss.Profile;
            if (p != null)
            {
                pickup.Configure(flagKey, ldBoss.DeathMaskSprite, p.deathMaskVisualOffset, p.deathMaskCoreColor, p.deathMaskPrimaryColor, p.deathMaskAccentColor);
            }
            else
            {
                pickup.Configure(flagKey, ldBoss.DeathMaskSprite);
            }
        }
    }

    private void ApplyBossDeathMaskToPickups(List<AbilityPickup> pickups, Boss_LumenDouble ldBoss)
    {
        if (ldBoss == null || ldBoss.DeathMaskSprite == null) return;
        LumenDoubleProfileSO prof = ldBoss.Profile;
        for (int i = 0; i < pickups.Count; i++)
        {
            if (pickups[i] != null)
            {
                if (prof != null)
                {
                    pickups[i].SetBossDeathMaskVisual(
                        ldBoss.DeathMaskSprite,
                        prof.deathMaskVisualOffset,
                        prof.deathMaskCoreColor,
                        prof.deathMaskPrimaryColor,
                        prof.deathMaskAccentColor);
                }
                else
                {
                    pickups[i].SetBossDeathMaskVisual(ldBoss.DeathMaskSprite);
                }
            }
        }
    }

    private void SpawnBossSoulRewardOrbs(Vector3 defeatPos)
    {
        ArenaPresentationConfig cfg = ArenaPresentationService.Current;
        if (cfg == null) return;

        Player player = FindAnyObjectByType<Player>(FindObjectsInactive.Exclude);
        if (cfg.defaultSoulRewardHealOneMask && player != null && player.health != null && player.health.CanHeal())
        {
            player.health.Heal(1);
        }

        if (cfg.defaultSoulRewardOrbPrefab == null) return;
        int orbCount = Mathf.Max(1, cfg.defaultSoulRewardOrbCount);
        int perOrb = Mathf.Max(1, cfg.defaultSoulRewardLumenPerOrb);
        Vector3 origin = new Vector3(defeatPos.x, defeatPos.y + 0.35f, -0.02f);

        for (int i = 0; i < orbCount; i++)
        {
            float angle = (i / (float)orbCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.2f, 0.2f);
            float speed = UnityEngine.Random.Range(9f, 16f);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.7f + 0.35f) * speed;
            GameObject orbGo = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(cfg.defaultSoulRewardOrbPrefab, origin, Quaternion.identity)
                : Instantiate(cfg.defaultSoulRewardOrbPrefab, origin, Quaternion.identity);
            orbGo?.GetComponent<LumenOrb_Pickup>()?.Launch(vel, perOrb, player);
        }
    }

    private IEnumerator EndWaitAndUnlockRoutine(float waitSeconds, Vector3 defeatPos)
    {
        List<AbilityPickup> pickups = new List<AbilityPickup>(2);
        CollectVictoryAbilityPickups(pickups);
        Boss_LumenDouble ldBoss = ResolveLumenDoubleBoss();
        ArenaPresentationConfig cfg = ArenaPresentationService.Current;

        if (pickups.Count > 0 && cfg != null && cfg.defaultRewardLightStreamPrefab != null)
        {
            ApplyBossDeathMaskToPickups(pickups, ldBoss);

            float streamDur = Mathf.Clamp(cfg.defaultRewardStreamDuration, 0.2f, Mathf.Max(0.2f, waitSeconds));
            float preStreamDelay = Mathf.Max(0f, waitSeconds - streamDur);
            if (preStreamDelay > 0f)
            {
                yield return new WaitForSeconds(preStreamDelay);
            }

            int streamCount = Mathf.Max(1, cfg.defaultRewardStreamCount);
            Vector3 origin = defeatPos + new Vector3(0f, -0.2f, -0.02f);

            for (int p = 0; p < pickups.Count; p++)
            {
                AbilityPickup pickup = pickups[p];
                if (pickup == null) continue;
                Vector3 targetPos = pickup.OrbWorldPosition;
                LumenDoubleProfileSO prof = ldBoss != null ? ldBoss.Profile : null;

                for (int i = 0; i < streamCount; i++)
                {
                    float angle = (i / (float)streamCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.22f, 0.22f);
                    float radius = UnityEngine.Random.Range(2.4f, 4.2f);
                    Vector3 ctrlOffset = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius + 0.8f, 0f);
                    GameObject streamGo = PoolManager.HasInstance
                        ? PoolManager.Instance.Spawn(cfg.defaultRewardLightStreamPrefab, origin, Quaternion.identity)
                        : Instantiate(cfg.defaultRewardLightStreamPrefab, origin, Quaternion.identity);

                    if (streamGo != null && streamGo.TryGetComponent(out BossRewardLightStreamVFX stream))
                    {
                        if (prof != null)
                        {
                            stream.LaunchWithPalette(origin, ctrlOffset, targetPos, streamDur, prof.deathMaskCoreColor, prof.deathMaskPrimaryColor, prof.deathMaskAccentColor);
                        }
                        else
                        {
                            Color tint = i % 2 == 0 ? Color.white : new Color(0.72f, 0.94f, 1f, 1f);
                            stream.Launch(origin, ctrlOffset, targetPos, streamDur, tint);
                        }
                    }
                }
            }

            yield return new WaitForSeconds(streamDur);

            for (int p = 0; p < pickups.Count; p++)
            {
                AbilityPickup pickup = pickups[p];
                if (pickup == null || cfg.defaultRewardConvergeBurstPrefab == null) continue;
                Vector3 burstPos = pickup.OrbWorldPosition + new Vector3(0f, 0f, -0.02f);
                if (PoolManager.HasInstance)
                {
                    PoolManager.Instance.Spawn(cfg.defaultRewardConvergeBurstPrefab, burstPos, Quaternion.identity);
                }
                else
                {
                    Instantiate(cfg.defaultRewardConvergeBurstPrefab, burstPos, Quaternion.identity);
                }
            }

            if (cfg.defaultRewardConvergeCue.IsValid && AudioManager.HasInstance)
            {
                AudioManager.Instance.Play2D(cfg.defaultRewardConvergeCue);
            }
        }
        else if (pickups.Count == 0 && ldBoss != null && (ldBoss.Profile == null || !ldBoss.Profile.isEchoChallenge) && cfg != null && cfg.defaultRewardLightStreamPrefab != null)
        {
            Vector3 targetPos = ResolveMaxMaskSpawnPosition(defeatPos);
            Vector3 orbTargetPos = targetPos + new Vector3(0f, 0.55f, 0f);
            LumenDoubleProfileSO prof = ldBoss.Profile;
            float streamDur = Mathf.Clamp(cfg.defaultRewardStreamDuration, 0.2f, Mathf.Max(0.2f, waitSeconds));
            float preStreamDelay = Mathf.Max(0f, waitSeconds - streamDur);
            if (preStreamDelay > 0f)
            {
                yield return new WaitForSeconds(preStreamDelay);
            }

            int streamCount = Mathf.Max(1, cfg.defaultRewardStreamCount);
            Vector3 origin = defeatPos + new Vector3(0f, -0.2f, -0.02f);
            for (int i = 0; i < streamCount; i++)
            {
                float angle = (i / (float)streamCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.22f, 0.22f);
                float radius = UnityEngine.Random.Range(2.4f, 4.2f);
                Vector3 ctrlOffset = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius + 0.8f, 0f);
                GameObject streamGo = PoolManager.HasInstance
                    ? PoolManager.Instance.Spawn(cfg.defaultRewardLightStreamPrefab, origin, Quaternion.identity)
                    : Instantiate(cfg.defaultRewardLightStreamPrefab, origin, Quaternion.identity);
                if (streamGo != null && streamGo.TryGetComponent(out BossRewardLightStreamVFX stream))
                {
                    if (prof != null)
                    {
                        stream.LaunchWithPalette(origin, ctrlOffset, orbTargetPos, streamDur, prof.deathMaskCoreColor, prof.deathMaskPrimaryColor, prof.deathMaskAccentColor);
                    }
                    else
                    {
                        Color tint = i % 2 == 0 ? Color.white : new Color(0.72f, 0.94f, 1f, 1f);
                        stream.Launch(origin, ctrlOffset, orbTargetPos, streamDur, tint);
                    }
                }
            }

            yield return new WaitForSeconds(streamDur);

            if (cfg.defaultRewardConvergeBurstPrefab != null)
            {
                Vector3 burstPos = orbTargetPos + new Vector3(0f, 0f, -0.02f);
                if (PoolManager.HasInstance) PoolManager.Instance.Spawn(cfg.defaultRewardConvergeBurstPrefab, burstPos, Quaternion.identity);
                else Instantiate(cfg.defaultRewardConvergeBurstPrefab, burstPos, Quaternion.identity);
            }
            if (cfg.defaultRewardConvergeCue.IsValid && AudioManager.HasInstance)
            {
                AudioManager.Instance.Play2D(cfg.defaultRewardConvergeCue);
            }

            SpawnOrEnsureMaxMaskPickup(targetPos, ldBoss);
        }
        else
        {
            yield return new WaitForSeconds(waitSeconds);
            if (pickups.Count == 0 && ldBoss == null)
            {
                SpawnBossSoulRewardOrbs(defeatPos);
            }
        }

        endWaitRoutine = null;
        FinishEncounterUnlock(defeatPos);
    }

    private void FinishEncounterUnlock(Vector3 defeatPos)
    {
        SetGatesLocked(false);
        if (battleCameraLock != null)
        {
            battleCameraLock.gameObject.SetActive(false);
        }
        ApplyVictoryObjects();

        Boss_LumenDouble ldBoss = ResolveLumenDoubleBoss();
        if (ldBoss != null)
        {
            List<AbilityPickup> pickups = new List<AbilityPickup>(2);
            CollectVictoryAbilityPickups(pickups);
            if (pickups.Count > 0)
            {
                ApplyBossDeathMaskToPickups(pickups, ldBoss);
            }
            else
            {
                SpawnOrEnsureMaxMaskPickup(ResolveMaxMaskSpawnPosition(transform.position), ldBoss);
            }
        }

        if (victoryStingCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(victoryStingCue);
        }

        if (isBoss)
        {
            EventBus.Publish(new BossTitleDismissRequestedEvent(encounterId));
        }
        EventBus.Publish(new BossDefeatedEvent(encounterId, displayName, defeatPos));
    }

    private void OnPlayerDeath(PlayerDeathEvent _)
    {
        if (!encounterActive || encounterCompleted) return;

        StopPresentationCoroutines();

        if (isBoss)
        {
            EventBus.Publish(new BossTitleDismissRequestedEvent(encounterId));
        }

        if (pushedBossMusic && AudioManager.HasInstance)
        {
            AudioManager.Instance.PopBossMusic(musicFadeOutSeconds);
            pushedBossMusic = false;
        }
    }

    private void ApplySavedClearedState(bool cleared)
    {
        if (!cleared) return;
        encounterCompleted = true;
        encounterActive = false;
        StopPresentationCoroutines();

        if (battleCameraLock != null)
        {
            battleCameraLock.gameObject.SetActive(false);
        }

        if (gates != null)
        {
            foreach (ArenaGate gate in gates)
            {
                if (gate != null) gate.SetLockedImmediate(false);
            }
        }
        ApplyVictoryObjects();

        Boss_LumenDouble ldBoss = ResolveLumenDoubleBoss();
        if (ldBoss != null)
        {
            List<AbilityPickup> pickups = new List<AbilityPickup>(2);
            CollectVictoryAbilityPickups(pickups);
            if (pickups.Count > 0)
            {
                ApplyBossDeathMaskToPickups(pickups, ldBoss);
            }
            else
            {
                SpawnOrEnsureMaxMaskPickup(ResolveMaxMaskSpawnPosition(transform.position), ldBoss);
            }
        }

        if (sceneEnemies != null)
        {
            foreach (Enemy e in sceneEnemies)
            {
                if (e != null) e.gameObject.SetActive(false);
            }
        }
        if (compositeBossBehaviour != null)
        {
            compositeBossBehaviour.gameObject.SetActive(false);
        }
    }

    private void StopPresentationCoroutines()
    {
        if (roarRoutine != null)
        {
            StopCoroutine(roarRoutine);
            roarRoutine = null;
        }
        if (roarRumbleActive)
        {
            roarRumbleActive = false;
            EventBus.Publish(new CameraRumbleEvent(false, 0f));
        }
        if (endWaitRoutine != null)
        {
            StopCoroutine(endWaitRoutine);
            endWaitRoutine = null;
        }
        if (bossTitleDismissRoutine != null)
        {
            StopCoroutine(bossTitleDismissRoutine);
            bossTitleDismissRoutine = null;
        }
    }

    private void SetGatesLocked(bool locked)
    {
        if (gates == null) return;
        foreach (ArenaGate gate in gates)
        {
            if (gate != null) gate.SetLocked(locked);
        }
    }

    private void ApplyVictoryObjects()
    {
        if (onVictoryActivate != null)
        {
            foreach (GameObject go in onVictoryActivate)
            {
                if (go != null) go.SetActive(true);
            }
        }
        if (onVictoryDeactivate != null)
        {
            foreach (GameObject go in onVictoryDeactivate)
            {
                if (go != null) go.SetActive(false);
            }
        }
    }

    private void UnsubscribeAllActiveEnemies()
    {
        for (int i = 0; i < activeEnemies.Count; i++)
        {
            if (activeEnemies[i] != null)
            {
                activeEnemies[i].OnDefeated -= HandleEnemyDefeated;
            }
        }
        activeEnemies.Clear();
    }
}
