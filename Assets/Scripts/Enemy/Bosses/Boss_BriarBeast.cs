using System;
using System.Collections;
using UnityEngine;
using Lumenfall.Core;
using Random = UnityEngine.Random;

/// <summary>
/// Glowcap Caverns solo boss (<c>Briar Beast</c>, GC05, export_alt Lobster moveset: HP = 300, Gravity = 2, Box = 2.83 x 2.41).
/// Performs IntroRoar, Scuttle, RollCharge + Wall Bounce, Spread Spit Globs, and implements <see cref="IArenaBossEncounter"/>.
/// </summary>
public class Boss_BriarBeast : Enemy, IArenaBossEncounter
{
    [Header("Scuttle & Arena Bounds")]
    [SerializeField] private float scuttleSpeed = 6f;
    [SerializeField] private float scuttleDurationMin = 0.9f;
    [SerializeField] private float scuttleDurationMax = 1.6f;
    [SerializeField] private bool useArenaBounds = false;
    [SerializeField] private float arenaHalfWidth = 40f;
    [SerializeField] private Transform leftBoundOverride;
    [SerializeField] private Transform rightBoundOverride;
    [SerializeField] private Transform floorBoundOverride;

    [Header("Roll Charge (Antic = 15, Charge = 25)")]
    [SerializeField] private float rollAnticRecoilSpeed = 15f;
    [SerializeField] private float rollAnticDuration = 0.25f;
    [SerializeField] private float rollChargeSpeed = 25f;
    [SerializeField] private float maxRollDuration = 2.5f;
    [SerializeField] private float rollBounceSpeed = 20f;
    [SerializeField] private float minBounceUpVelocity = 12f;
    [SerializeField] private float rollEndDuration = 0.35f;
    [SerializeField] private GameObject rollEffectVisual;

    [Header("Spit Attack")]
    [SerializeField] private GameObject spitGlobPrefab;
    [SerializeField] private Transform spitOrigin;
    [SerializeField] private float spitGlobGravity = 1.5f;
    [SerializeField] private float spitDamage = 1f;
    [SerializeField] private float spitAnticDuration = 0.4f;
    [SerializeField] private float spitRecoverDuration = 0.35f;
    [SerializeField] private EnemyMeleeHitbox spitAnticHitbox;
    [SerializeField] private EnemyMeleeHitbox spitHitbox;
    [SerializeField] private EnemyMeleeHitbox hitBallHitbox;

    [Header("Beast Audio Cues")]
    [SerializeField] private SoundCue wallHitCue;
    [SerializeField] private SoundCue spitCue;

    [Header("Corpse Lobster Death")]
    [SerializeField] private ParticleSystem corpseSteamParticles;
    [SerializeField] private GameObject corpseChunkPrefab;
    [SerializeField] private ParticleSystem steamBloodParticles;
    [SerializeField] private Sprite[] corpseChunkSprites;

    [Header("Intro Roar & Encounter")]
    [SerializeField] private float introRoarDuration = 0.8f;
    [SerializeField] private SoundCue roarCue;

    public event Action OnEncounterDefeated;

    public Transform EncounterOrigin => transform;
    public Beast_IntroRoarState IntroRoarState { get; private set; }
    public Beast_ScuttleState ScuttleState { get; private set; }
    public Beast_RollChargeState RollChargeState { get; private set; }
    public Beast_SpitState SpitState { get; private set; }

    public Transform Target { get; private set; }
    public float ScuttleSpeed => scuttleSpeed;
    public float ScuttleDurationMin => scuttleDurationMin;
    public float ScuttleDurationMax => scuttleDurationMax;
    public float RollAnticRecoilSpeed => rollAnticRecoilSpeed;
    public float RollAnticDuration => rollAnticDuration;
    public float RollChargeSpeed => rollChargeSpeed;
    public float MaxRollDuration => maxRollDuration;
    public float RollBounceSpeed => rollBounceSpeed;
    public float MinBounceUpVelocity => minBounceUpVelocity;
    public float RollEndDuration => rollEndDuration;
    public float SpitAnticDuration => spitAnticDuration;
    public float SpitRecoverDuration => spitRecoverDuration;

    public EnemyArenaBounds ArenaBounds { get; private set; }
    private bool isEncounterPaused;
    private bool encounterFinished;
    private Coroutine introCo;

    private void Reset()
    {
        moveSpeed = 6f;
        detectionRadius = 24f;
        loseAggroRadius = 40f;
        knockbackMultiplier = 0f;
        Enemy_Health hp = GetComponent<Enemy_Health>();
        if (hp != null) hp.InitializeDefaultHp(300f);
    }

    protected override void Awake()
    {
        base.Awake();
        if (rb != null)
        {
            rb.gravityScale = 2f * ExportAltGravityScale;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        IntroRoarState = new Beast_IntroRoarState(this, stateMachine, "");
        ScuttleState = new Beast_ScuttleState(this, stateMachine, "");
        RollChargeState = new Beast_RollChargeState(this, stateMachine, "");
        SpitState = new Beast_SpitState(this, stateMachine, "");
        deadState = new Beast_DeathState(this, stateMachine, "dead");
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        OnDefeated += HandleBeastDefeated;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        OnDefeated -= HandleBeastDefeated;
    }

    protected override void Start()
    {
        base.Start();
        ArenaBounds = EnemyArenaBounds.Resolve(
            SpawnPosition,
            arenaHalfWidth,
            14f,
            whatIsGround,
            horizontalMargin: 1.5f,
            verticalMargin: 0.8f,
            leftBoundOverride,
            rightBoundOverride,
            floorBoundOverride,
            null);
        if (stateMachine.currentState == null)
        {
            stateMachine.Initalize(ScuttleState);
        }
    }

    public void BeginEncounter()
    {
        encounterFinished = false;
        gameObject.SetActive(true);
        TriggerIntroRoar();

        if (introCo != null) StopCoroutine(introCo);
        introCo = StartCoroutine(PlayIntroRoar());
    }

    public void ResetEncounter()
    {
        if (introCo != null) StopCoroutine(introCo);
        encounterFinished = false;
        ResetToOrigin();
    }

    private IEnumerator PlayIntroRoar()
    {
        if (roarCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(roarCue, EncounterOrigin.position);
        }
        EventBus.Publish(new CameraShakeEvent(0.55f));
        yield return new WaitForSeconds(introRoarDuration);
    }

    private void HandleBeastDefeated(Enemy _)
    {
        if (encounterFinished) return;
        encounterFinished = true;
        OnEncounterDefeated?.Invoke();
    }

    public void SetTarget(Transform target) => Target = target;

    public void TriggerIntroRoar()
    {
        if (isEncounterPaused || (Health != null && Health.IsDead)) return;
        stateMachine.ChangeState(IntroRoarState);
    }

    public void PauseForBossDefeat()
    {
        isEncounterPaused = true;
        SetInvulnerable(true);
        if (ContactDamage != null) ContactDamage.enabled = false;
        SetRollEffectActive(false);
        EnemyAudio?.SetMovementLoop(false);
        if (rb != null) rb.linearVelocity = Vector2.zero;
        stateMachine.SwitchOffStateMachine();
    }

    public void ResetToOrigin()
    {
        isEncounterPaused = false;
        transform.position = SpawnPosition;
        if (rb != null)
        {
            rb.position = SpawnPosition;
            rb.linearVelocity = Vector2.zero;
        }
        Health?.ResetFullHealth();
        SetInvulnerable(false);
        SetCorpseSteamActive(false, highRate: false);
        if (BodyCollider != null) BodyCollider.enabled = true;
        if (rb != null) rb.bodyType = RigidbodyType2D.Dynamic;
        if (ContactDamage != null) ContactDamage.enabled = true;
        stateMachine.ResetAndInitialize(ScuttleState);
    }

    public void PickNextAttack()
    {
        if (isEncounterPaused) return;
        float r = Random.value;
        if (r < 0.375f)
            stateMachine.ChangeState(RollChargeState);
        else if (r < 0.75f)
            stateMachine.ChangeState(SpitState);
        else
            stateMachine.ChangeState(ScuttleState);
    }

    public bool HitArenaWallOrEdge(int dir)
    {
        LayerMask mask = TerrainLayerMask;
        if (mask != 0 && BodyCollider != null)
        {
            Bounds b = BodyCollider.bounds;
            Vector2 center = new Vector2(b.center.x, b.center.y + 0.15f);
            Vector2 size = new Vector2(b.size.x * 0.85f, b.size.y * 0.65f);
            if (Physics2D.BoxCast(center, size, 0f, new Vector2(dir, 0f), 0.45f, mask).collider != null)
            {
                return true;
            }
        }
        if (!useArenaBounds) return false;
        float x = transform.position.x;
        if (ArenaBounds.IsResolved)
        {
            return (dir > 0 && x >= ArenaBounds.MaxX) || (dir < 0 && x <= ArenaBounds.MinX);
        }
        return (dir > 0 && x >= SpawnPosition.x + arenaHalfWidth) || (dir < 0 && x <= SpawnPosition.x - arenaHalfWidth);
    }

    public float ClampBounceTargetX(float x)
    {
        if (useArenaBounds)
        {
            if (ArenaBounds.IsResolved) return ArenaBounds.ClampX(x);
            return Mathf.Clamp(x, SpawnPosition.x - arenaHalfWidth, SpawnPosition.x + arenaHalfWidth);
        }

        Vector2 probeOrigin = BodyCollider != null ? (Vector2)BodyCollider.bounds.center : (Vector2)transform.position;
        ProbeRoomHorizontalWalls(probeOrigin, 45f, 1.5f, out float minX, out float maxX);
        return Mathf.Clamp(x, minX, maxX);
    }

    public void ActivateSpitAnticHitbox() => spitAnticHitbox?.Activate(spitDamage);
    public void DeactivateSpitAnticHitbox() => spitAnticHitbox?.Deactivate();
    public void ActivateSpitHitbox() => spitHitbox?.Activate(spitDamage);
    public void DeactivateSpitHitbox() => spitHitbox?.Deactivate();
    public void ActivateHitBallHitbox() => hitBallHitbox?.Activate(1f);
    public void DeactivateHitBallHitbox() => hitBallHitbox?.Deactivate();

    public void SetRollEffectActive(bool active)
    {
        if (rollEffectVisual != null) rollEffectVisual.SetActive(active);
    }

    public void FireSpitGlobs()
    {
        if (spitGlobPrefab == null) return;

        Vector3 baseOrigin = spitOrigin != null ? spitOrigin.position : transform.position + new Vector3(facingDir * 4.24f, -0.82f, 0f);
        float globGrav = spitGlobGravity > 0f ? spitGlobGravity : 0.9f * ExportAltGravityScale;

        // export_alt Fire Globs: 3 volleys x 4 globs (vx = 2, 10, 20; vy = 0..4, 14..19, 14..19)
        SpawnSpitVolley(baseOrigin, 4, 2f, 0f, 4f, globGrav);
        SpawnSpitVolley(baseOrigin, 4, 10f, 14f, 19f, globGrav);
        SpawnSpitVolley(baseOrigin, 4, 20f, 14f, 19f, globGrav);

        EnemyAudio?.PlayOneShotCue(spitCue);
    }

    private void SpawnSpitVolley(Vector3 baseOrigin, int count, float speedX, float minY, float maxY, float gravityScale)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 origin = baseOrigin + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.25f, 0.25f), 0f);
            Vector2 vel = new Vector2(facingDir * speedX, Random.Range(minY, maxY));

            GameObject go = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(spitGlobPrefab, origin, Quaternion.identity)
                : Instantiate(spitGlobPrefab, origin, Quaternion.identity);

            if (go.TryGetComponent(out EnemySpitGlob glob))
            {
                glob.Initialize(vel, spitDamage, gravityScale);
            }
            else if (go.TryGetComponent(out EnemyProjectile proj))
            {
                proj.Initialize(vel, spitDamage, gravityScale, 3.5f);
            }
        }
    }

    public void PlayWallHitSfx() => EnemyAudio?.PlayOneShotCue(wallHitCue);

    public void SetCorpseSteamActive(bool active, bool highRate)
    {
        if (corpseSteamParticles == null) return;
        ParticleSystem.EmissionModule em = corpseSteamParticles.emission;
        em.rateOverTime = highRate ? 45f : 14f;
        if (active)
        {
            if (!corpseSteamParticles.isPlaying)
            {
                corpseSteamParticles.Clear();
                corpseSteamParticles.Play();
            }
        }
        else
        {
            corpseSteamParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    public void SetCorpseSteamEmissionRate(float rate)
    {
        if (corpseSteamParticles == null) return;
        ParticleSystem.EmissionModule em = corpseSteamParticles.emission;
        em.rateOverTime = Mathf.Max(0f, rate);
    }

    public void SetCorpseSteamProgress(float normalizedProgress)
    {
        if (corpseSteamParticles == null) return;
        float t = Mathf.Clamp01(normalizedProgress);
        ParticleSystem.EmissionModule em = corpseSteamParticles.emission;
        em.rateOverTime = Mathf.Lerp(18f, 65f, t);
        ParticleSystem.MainModule main = corpseSteamParticles.main;
        main.startSpeed = Mathf.Lerp(4f, 9f, t);
    }

    public void SetSteamBloodActive(bool active)
    {
        if (steamBloodParticles == null) return;
        if (active)
        {
            if (!steamBloodParticles.isPlaying)
            {
                steamBloodParticles.Clear();
                steamBloodParticles.Play();
            }
        }
        else
        {
            steamBloodParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    public void SpawnCorpseChunks()
    {
        if (corpseChunkPrefab == null || corpseChunkSprites == null || corpseChunkSprites.Length == 0) return;

        Vector3 origin = transform.position + new Vector3(0f, -1.5f, 0f);
        int totalChunks = 8;
        for (int i = 0; i < totalChunks; i++)
        {
            // Spawn 1 Lob_skull (index 3 if available) + 7 shell plates (indices 0..2)
            int spriteIdx = (i == 0 && corpseChunkSprites.Length >= 4)
                ? 3
                : Random.Range(0, Mathf.Min(3, corpseChunkSprites.Length));
            Sprite sp = corpseChunkSprites[spriteIdx];

            float angle = Random.Range(35f, 145f) * Mathf.Deg2Rad;
            float speed = Random.Range(12f, 24f);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
            float spin = Random.Range(-540f, 540f);

            GameObject go = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(corpseChunkPrefab, origin, Quaternion.identity)
                : Instantiate(corpseChunkPrefab, origin, Quaternion.identity);

            if (go != null && go.TryGetComponent(out EnemyCorpseChunk chunk))
            {
                chunk.Launch(sp, vel, spin);
            }
        }
    }
}
