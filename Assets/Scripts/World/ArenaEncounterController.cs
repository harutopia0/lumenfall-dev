using System;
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
/// multi-wave ambushes (e.g. Ribhaven_08). Locks <see cref="ArenaGate"/>s, persists clear state
/// via <see cref="PersistentBoolItem"/>, and publishes <see cref="BossEncounterStartedEvent"/> / <see cref="BossDefeatedEvent"/>.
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

    private readonly List<Enemy> activeEnemies = new List<Enemy>();
    private readonly Queue<ArenaWaveEntry> pendingSpawns = new Queue<ArenaWaveEntry>();

    private PersistentBoolItem persistentItem;
    private IArenaBossEncounter compositeBoss;
    private Collider2D triggerCollider;

    private bool encounterActive;
    private bool encounterCompleted;
    private int currentWaveIndex = -1;
    private float waveDelayTimer;

    /// <summary>Gets whether the encounter has been permanently cleared.</summary>
    public bool IsCompleted => encounterCompleted;

    /// <summary>Gets whether the encounter is currently in progress.</summary>
    public bool IsActive => encounterActive;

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

        if (TryGetComponent(out persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = encounterCompleted;
            persistentItem.OnSetSaveState += ApplySavedClearedState;
        }
    }

    private void OnEnable()
    {
        EventBus.Subscribe<PlayerDeathEvent>(OnPlayerDeath);
        if (compositeBoss != null)
        {
            compositeBoss.OnEncounterDefeated += HandleCompositeBossDefeated;
        }
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<PlayerDeathEvent>(OnPlayerDeath);
        if (compositeBoss != null)
        {
            compositeBoss.OnEncounterDefeated -= HandleCompositeBossDefeated;
        }
        UnsubscribeAllActiveEnemies();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (encounterActive || encounterCompleted) return;
        if ((whatIsPlayer & (1 << collision.gameObject.layer)) == 0) return;

        StartEncounter();
    }

    /// <summary>Begins the encounter, locking all gates and activating enemies or wave 0.</summary>
    public void StartEncounter()
    {
        if (encounterActive || encounterCompleted) return;

        encounterActive = true;
        SetGatesLocked(true);
        Physics2D.SyncTransforms();
        EventBus.Publish(new BossEncounterStartedEvent(encounterId, displayName, isBoss));

        if (compositeBoss != null)
        {
            compositeBoss.BeginEncounter();
            return;
        }

        if (sceneEnemies != null && sceneEnemies.Length > 0)
        {
            foreach (Enemy e in sceneEnemies)
            {
                if (e == null) continue;
                e.gameObject.SetActive(true);
                if (e is Boss_RingfallElder elder) elder.RefreshArenaBounds();
                else if (e is Enemy_MarrowDuelist duelist) duelist.RefreshArenaBounds();
                RegisterActiveEnemy(e);
            }
            return;
        }

        if (waves != null && waves.Length > 0)
        {
            currentWaveIndex = -1;
            AdvanceToNextWave();
        }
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

        SetGatesLocked(false);
        ApplyVictoryObjects();
        persistentItem?.SaveState();
        EventBus.Publish(new BossDefeatedEvent(encounterId, displayName, defeatPos));
    }

    private void OnPlayerDeath(PlayerDeathEvent _)
    {
        if (!encounterActive || encounterCompleted) return;

        encounterActive = false;
        currentWaveIndex = -1;
        pendingSpawns.Clear();
        SetGatesLocked(false);

        if (waves != null && waves.Length > 0)
        {
            for (int i = activeEnemies.Count - 1; i >= 0; i--)
            {
                Enemy e = activeEnemies[i];
                if (e != null)
                {
                    e.OnDefeated -= HandleEnemyDefeated;
                    Destroy(e.gameObject);
                }
            }
            activeEnemies.Clear();
        }
        else
        {
            UnsubscribeAllActiveEnemies();
        }

        compositeBoss?.ResetEncounter();
    }

    private void ApplySavedClearedState(bool cleared)
    {
        if (!cleared) return;
        encounterCompleted = true;
        encounterActive = false;
        SetGatesLocked(false);
        ApplyVictoryObjects();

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
