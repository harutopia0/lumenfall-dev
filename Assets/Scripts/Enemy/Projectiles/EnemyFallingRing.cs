using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled falling ring hazard summoned by <see cref="Boss_RingfallElder"/> (Elder Hu).
/// Runs Anticipation -> Dropping -> Floor Impact -> Pool Return.
/// </summary>
[RequireComponent(typeof(PooledObject), typeof(BoxCollider2D))]
public class EnemyFallingRing : MonoBehaviour, IPoolable
{
    private enum Phase
    {
        Antic1,
        Antic2,
        Dropping,
        Impact1,
        Impact2
    }

    [Header("Timing & Physics")]
    [SerializeField] private float antic1Duration = 0.35f;
    [SerializeField] private float antic2Duration = 0.20f;
    [SerializeField] private float dropSpeed = 60f;
    [SerializeField] private float impact1Duration = 0.05f;
    [SerializeField] private float impact2Duration = 0.10f;
    [SerializeField] private float maxDropDuration = 2.5f;
    [SerializeField] private float damage = 1f;
    [SerializeField] private LayerMask whatIsGround;
    [SerializeField] private LayerMask whatIsPlayer;

    [Header("Audio")]
    [SerializeField] private SoundCue appearCue;
    [SerializeField] private SoundCue impactCue;

    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
    private readonly Collider2D[] overlapBuffer = new Collider2D[4];
    private BoxCollider2D hitbox;
    private Animator anim;
    private PooledObject pooledObject;
    private ContactFilter2D playerFilter;

    private Phase currentPhase;
    private float phaseTimer;
    private float dropElapsed;
    private bool isReleased;

    private void Awake()
    {
        hitbox = GetComponent<BoxCollider2D>();
        hitbox.isTrigger = true;
        anim = GetComponentInChildren<Animator>();
        pooledObject = GetComponent<PooledObject>();

        if (whatIsGround == 0)
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) whatIsGround = 1 << groundLayer;
        }

        if (whatIsPlayer == 0)
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) whatIsPlayer = 1 << playerLayer;
        }

        playerFilter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = whatIsPlayer,
            useTriggers = true
        };
    }

    /// <summary>
    /// Initializes ring damage, anticipation delay, and drop speed right after spawning from <see cref="PoolManager"/>.
    /// </summary>
    public void Initialize(float ringDamage = 1f, float anticTime = -1f, float speed = -1f)
    {
        damage = ringDamage;
        if (anticTime > 0f)
        {
            antic1Duration = anticTime * 0.64f;
            antic2Duration = anticTime * 0.36f;
        }
        if (speed > 0f) dropSpeed = speed;
        BeginAnticipation();
    }

    private void BeginAnticipation()
    {
        isReleased = false;
        currentPhase = Phase.Antic1;
        phaseTimer = antic1Duration;
        dropElapsed = 0f;
        hitTargets.Clear();
        if (hitbox != null) hitbox.enabled = false;

        SetAnimPhase(antic1: true, antic2: false, down: false, impact1: false, impact2: false);
        if (appearCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(appearCue, transform.position);
        }
    }

    private void Update()
    {
        if (isReleased) return;

        if (currentPhase == Phase.Antic1)
        {
            phaseTimer -= Time.deltaTime;
            if (phaseTimer <= 0f)
            {
                currentPhase = Phase.Antic2;
                phaseTimer = antic2Duration;
                SetAnimPhase(antic1: false, antic2: true, down: false, impact1: false, impact2: false);
            }
        }
        else if (currentPhase == Phase.Antic2)
        {
            phaseTimer -= Time.deltaTime;
            if (phaseTimer <= 0f)
            {
                EnterDropping();
            }
        }
        else if (currentPhase == Phase.Impact1)
        {
            phaseTimer -= Time.deltaTime;
            if (phaseTimer <= 0f)
            {
                currentPhase = Phase.Impact2;
                phaseTimer = impact2Duration;
                SetAnimPhase(antic1: false, antic2: false, down: false, impact1: false, impact2: true);
            }
        }
        else if (currentPhase == Phase.Impact2)
        {
            phaseTimer -= Time.deltaTime;
            if (phaseTimer <= 0f)
            {
                Release();
            }
        }
    }

    private void FixedUpdate()
    {
        if (isReleased) return;

        if (currentPhase == Phase.Dropping)
        {
            dropElapsed += Time.fixedDeltaTime;
            float step = dropSpeed * Time.fixedDeltaTime;
            Vector2 origin = hitbox != null ? (Vector2)hitbox.bounds.center : (Vector2)transform.position;
            float castDist = step + (hitbox != null ? hitbox.bounds.extents.y : 0.75f);

            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, castDist, whatIsGround);
            if (hit.collider != null)
            {
                float bottomFromPivot = hitbox != null ? (hitbox.bounds.extents.y - hitbox.offset.y) : 1.65f;
                transform.position = new Vector3(transform.position.x, hit.point.y + bottomFromPivot, transform.position.z);
                EnterImpact();
            }
            else
            {
                transform.position += Vector3.down * step;
                if (dropElapsed >= maxDropDuration)
                {
                    EnterImpact();
                }
            }
        }

        if ((currentPhase == Phase.Dropping || currentPhase == Phase.Impact1 || currentPhase == Phase.Impact2) && hitbox != null && hitbox.enabled)
        {
            CheckPlayerHits();
        }
    }

    private void EnterDropping()
    {
        currentPhase = Phase.Dropping;
        if (hitbox != null) hitbox.enabled = true;
        SetAnimPhase(antic1: false, antic2: false, down: true, impact1: false, impact2: false);
    }

    private void EnterImpact()
    {
        currentPhase = Phase.Impact1;
        phaseTimer = impact1Duration;
        if (hitbox != null) hitbox.enabled = true;
        SetAnimPhase(antic1: false, antic2: false, down: false, impact1: true, impact2: false);
        if (impactCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(impactCue, transform.position);
        }
    }

    private void CheckPlayerHits()
    {
        int count = Physics2D.OverlapCollider(hitbox, playerFilter, overlapBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D col = overlapBuffer[i];
            if (col == null) continue;
            IDamageable target = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
            if (target == null || hitTargets.Contains(target)) continue;
            if (target is Entity_Health h && h.IsDead) continue;

            hitTargets.Add(target);
            target.TakeDamage(damage, transform);
        }
    }

    private void SetAnimPhase(bool antic1, bool antic2, bool down, bool impact1, bool impact2)
    {
        if (anim == null) return;
        anim.SetBool("antic1", antic1);
        anim.SetBool("antic2", antic2);
        anim.SetBool("down", down);
        anim.SetBool("impact1", impact1);
        anim.SetBool("impact2", impact2);
    }

    private void Release()
    {
        if (isReleased) return;
        isReleased = true;
        if (hitbox != null) hitbox.enabled = false;

        if (pooledObject == null) pooledObject = GetComponent<PooledObject>();
        if (pooledObject != null && PoolManager.HasInstance)
        {
            pooledObject.ReturnToPool();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void OnSpawnFromPool()
    {
        BeginAnticipation();
    }

    public void OnReturnToPool()
    {
        isReleased = true;
        hitTargets.Clear();
        if (hitbox != null) hitbox.enabled = false;
    }
}
