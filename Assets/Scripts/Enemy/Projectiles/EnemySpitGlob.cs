using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled Orange Glob projectile for <see cref="Boss_BriarBeast"/> (export_alt <c>Orange Glob</c>):
/// Fall (7f @ 20fps, g=0.9) -> Land on floor (8f @ 18fps) -> Wobble (7f @ 14fps) -> Break (4f @ 20fps) -> ReturnToPool.
/// </summary>
[RequireComponent(typeof(PooledObject), typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class EnemySpitGlob : MonoBehaviour, IPoolable
{
    private enum GlobPhase
    {
        Fall,
        Land,
        Wobble,
        Break
    }

    [SerializeField] private LayerMask whatIsGround;
    [SerializeField] private LayerMask whatIsPlayer;
    [SerializeField] private float landDuration = 0.44f;
    [SerializeField] private float wobbleDuration = 0.50f;
    [SerializeField] private float breakDuration = 0.20f;
    [SerializeField] private float maxFallDuration = 3.5f;
    [SerializeField] private SoundCue splatCue;

    private Rigidbody2D rb;
    private BoxCollider2D bodyCol;
    private Animator anim;
    private PooledObject pooledObject;
    private ContactFilter2D playerFilter;
    private readonly Collider2D[] overlapBuf = new Collider2D[4];

    private GlobPhase phase;
    private float phaseTimer;
    private float damage = 1f;
    private float activeGravity = 0.9f;
    private bool isReleased;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCol = GetComponent<BoxCollider2D>();
        anim = GetComponentInChildren<Animator>();
        pooledObject = GetComponent<PooledObject>();

        if (whatIsGround == 0)
        {
            int g = LayerMask.NameToLayer("Ground");
            if (g >= 0) whatIsGround = 1 << g;
        }
        if (whatIsPlayer == 0)
        {
            int p = LayerMask.NameToLayer("Player");
            if (p >= 0) whatIsPlayer = 1 << p;
        }

        playerFilter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = whatIsPlayer,
            useTriggers = true
        };
    }

    public void Initialize(Vector2 velocity, float globDamage = 1f, float gravityScale = 0.9f)
    {
        damage = globDamage;
        activeGravity = gravityScale;
        isReleased = false;
        phase = GlobPhase.Fall;
        phaseTimer = maxFallDuration;
        transform.rotation = Quaternion.identity;

        if (bodyCol != null) bodyCol.enabled = true;
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = activeGravity;
            rb.linearVelocity = velocity;
        }

        SetAnimPhase(fall: true, land: false, wobble: false, brk: false);
    }

    private void Update()
    {
        if (isReleased) return;

        phaseTimer -= Time.deltaTime;
        if (phase == GlobPhase.Fall && phaseTimer <= 0f)
        {
            EnterBreak();
        }
        else if (phase == GlobPhase.Land && phaseTimer <= 0f)
        {
            phase = GlobPhase.Wobble;
            phaseTimer = wobbleDuration;
            SetAnimPhase(fall: false, land: false, wobble: true, brk: false);
        }
        else if (phase == GlobPhase.Wobble && phaseTimer <= 0f)
        {
            EnterBreak();
        }
        else if (phase == GlobPhase.Break && phaseTimer <= 0f)
        {
            Release();
        }
    }

    private void FixedUpdate()
    {
        if (isReleased) return;

        if (phase != GlobPhase.Break && bodyCol != null && bodyCol.enabled)
        {
            int count = Physics2D.OverlapCollider(bodyCol, playerFilter, overlapBuf);
            for (int i = 0; i < count; i++)
            {
                Collider2D c = overlapBuf[i];
                if (c == null) continue;
                IDamageable dmg = c.GetComponent<IDamageable>() ?? c.GetComponentInParent<IDamageable>();
                if (dmg != null && !(dmg is Entity_Health h && h.IsDead))
                {
                    dmg.TakeDamage(damage, transform);
                    EnterBreak();
                    return;
                }
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isReleased || phase != GlobPhase.Fall) return;
        if (((1 << collision.gameObject.layer) & whatIsGround) != 0)
        {
            EnterLand();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isReleased || phase != GlobPhase.Fall) return;
        if (((1 << collision.gameObject.layer) & whatIsGround) != 0)
        {
            EnterLand();
        }
    }

    private void EnterLand()
    {
        phase = GlobPhase.Land;
        phaseTimer = landDuration;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
        SetAnimPhase(fall: false, land: true, wobble: false, brk: false);
        if (splatCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(splatCue, transform.position);
        }
    }

    private void EnterBreak()
    {
        if (phase == GlobPhase.Break) return;
        phase = GlobPhase.Break;
        phaseTimer = breakDuration;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = 0f;
        }
        if (bodyCol != null) bodyCol.enabled = false;
        SetAnimPhase(fall: false, land: false, wobble: false, brk: true);
    }

    private void SetAnimPhase(bool fall, bool land, bool wobble, bool brk)
    {
        if (anim == null) return;
        anim.SetBool("fall", fall);
        anim.SetBool("land", land);
        anim.SetBool("wobble", wobble);
        anim.SetBool("break", brk);
    }

    private void Release()
    {
        if (isReleased) return;
        isReleased = true;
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
        isReleased = false;
    }

    public void OnReturnToPool()
    {
        isReleased = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }
}
