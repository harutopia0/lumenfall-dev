using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Hit-activated bell that toggles a linked <see cref="PrismMirror"/> between its two reflection states.
/// </summary>
public class PrismMirrorBell : MonoBehaviour, IBreakable
{
    [SerializeField] private PrismMirror linkedMirror;
    [SerializeField] private Transform bellVisual;
    [SerializeField] private float hitCooldown = 0.35f;
    [SerializeField] private SoundCue bellHitCue;

    private float cooldownTimer;
    private float swayTimer;

    public bool IsBroken => false;

    private void Awake()
    {
        if (bellVisual == null) bellVisual = transform;
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
        {
            cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
        }

        if (swayTimer > 0f && bellVisual != null)
        {
            swayTimer = Mathf.Max(0f, swayTimer - Time.deltaTime);
            float angle = Mathf.Sin(swayTimer * 36f) * (swayTimer / 0.35f) * 14f;
            Vector3 euler = bellVisual.localEulerAngles;
            euler.z = angle;
            bellVisual.localEulerAngles = euler;
        }
    }

    public void Configure(PrismMirror mirror)
    {
        linkedMirror = mirror;
    }

    public BreakHitResult TryHit(in BreakHitInfo hit)
    {
        if (cooldownTimer > 0f) return BreakHitResult.Ignored;
        if (!BreakRequirementUtility.IsNailSource(hit.Source)) return BreakHitResult.Rejected;

        cooldownTimer = hitCooldown;
        swayTimer = 0.35f;

        if (linkedMirror != null)
        {
            linkedMirror.ToggleState();
        }

        if (bellHitCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(bellHitCue, transform.position);
        }

        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Small));
        return BreakHitResult.Damaged;
    }

    public void Break(Vector2 hitPoint, Vector2 hitDirection)
    {
        TryHit(new BreakHitInfo(BreakAttackSource.Nail, Player_Abilities.SpellTier.Base, 5f, hitPoint, hitDirection));
    }
}
