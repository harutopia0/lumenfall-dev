using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Multi-hit or spell-gated breakable wall/ceiling matching export_alt breakable_wall_v2:
/// directional hit filtering, visual-only recoil jitter, hit sparks/chips, spell one-shot, and persistence.
/// </summary>
public class BreakableWall : BreakableSurfaceBase
{
    [Header("Wall Durability")]
    [SerializeField] private int hitsToBreak = 4;
    [SerializeField] private bool oneShotBySpells = true;
    [SerializeField] private bool allowAnyNailOrSpellForSpellGatedOverrides = true;
    [SerializeField] private BreakAllowedDirection allowedHitDirections = BreakAllowedDirection.Any;

    [Header("Hit Feedback")]
    [SerializeField] private Transform recoilVisualTarget;
    [SerializeField] private float recoilOffset = 0.08f;
    [SerializeField] private float recoilOutDuration = 0.04f;
    [SerializeField] private float recoilReturnDuration = 0.06f;
    [SerializeField] private SoundCue hitSoundCue;
    [SerializeField] private GameObject hitVfxPrefab;
    [SerializeField] private int hitDebrisCount = 2;
    [SerializeField] private ParticleSystem hitParticles;

    [Header("Optional Secret Chime")]
    [SerializeField] private bool playSecretChimeOnBreak = false;
    [SerializeField] private SoundCue secretChimeCue;

    private int remainingHits;
    private Vector3 recoilStartLocalPos;
    private Vector3 recoilTargetLocalPos;
    private float recoilTimer;
    private bool isRecoilingOut;
    private bool isReturning;

    public int RemainingHits => remainingHits;
    public int HitsToBreak => hitsToBreak;

    protected override void Awake()
    {
        base.Awake();
        remainingHits = Mathf.Max(1, hitsToBreak);

        if (recoilVisualTarget == null && activeVisualRoot != null)
        {
            recoilVisualTarget = activeVisualRoot.transform;
        }

        if (recoilVisualTarget != null)
        {
            recoilStartLocalPos = recoilVisualTarget.localPosition;
        }
    }

    private void Update()
    {
        if (recoilVisualTarget == null || (!isRecoilingOut && !isReturning)) return;

        recoilTimer += Time.deltaTime;
        if (isRecoilingOut)
        {
            float t = recoilOutDuration > 0.001f ? Mathf.Clamp01(recoilTimer / recoilOutDuration) : 1f;
            recoilVisualTarget.localPosition = Vector3.Lerp(recoilStartLocalPos, recoilTargetLocalPos, t);
            if (t >= 1f)
            {
                isRecoilingOut = false;
                isReturning = true;
                recoilTimer = 0f;
            }
        }
        else if (isReturning)
        {
            float t = recoilReturnDuration > 0.001f ? Mathf.Clamp01(recoilTimer / recoilReturnDuration) : 1f;
            recoilVisualTarget.localPosition = Vector3.Lerp(recoilTargetLocalPos, recoilStartLocalPos, t);
            if (t >= 1f)
            {
                isReturning = false;
                recoilVisualTarget.localPosition = recoilStartLocalPos;
            }
        }
    }

    public override BreakHitResult TryHit(in BreakHitInfo hit)
    {
        if (IsBroken) return BreakHitResult.Ignored;
        BreakRequirement effectiveRequirement = breakRequirement;
        if (allowAnyNailOrSpellForSpellGatedOverrides &&
            (effectiveRequirement == BreakRequirement.LumenBoltT1OrHigher ||
             effectiveRequirement == BreakRequirement.LumenBoltT2Only ||
             effectiveRequirement == BreakRequirement.AstralWailT1OrHigher ||
             effectiveRequirement == BreakRequirement.AstralWailT2Only ||
             effectiveRequirement == BreakRequirement.NailArtAny ||
             effectiveRequirement == BreakRequirement.NailArtGreat ||
             effectiveRequirement == BreakRequirement.NailArtDash ||
             effectiveRequirement == BreakRequirement.NailArtCyclone))
        {
            effectiveRequirement = BreakRequirement.AnyNailOrSpell;
        }
        if (!BreakRequirementUtility.Matches(effectiveRequirement, hit.Source, hit.SpellTier))
        {
            return BreakHitResult.Rejected;
        }
        if (!BreakRequirementUtility.MatchesDirection(allowedHitDirections, hit.HitDirection))
        {
            return BreakHitResult.Rejected;
        }

        bool isNailArt = hit.Source == BreakAttackSource.NailArtGreat
            || hit.Source == BreakAttackSource.NailArtDash
            || hit.Source == BreakAttackSource.NailArtCyclone;

        if ((oneShotBySpells && BreakRequirementUtility.IsSpellSource(hit.Source)) || isNailArt)
        {
            remainingHits = 0;
        }
        else
        {
            remainingHits = Mathf.Max(0, remainingHits - 1);
        }

        if (remainingHits <= 0)
        {
            ExecuteBreak(hit.HitPoint, hit.HitDirection, hit.Source);
            if (playSecretChimeOnBreak && secretChimeCue.IsValid && AudioManager.HasInstance)
            {
                AudioManager.Instance.Play2D(secretChimeCue);
            }
            return BreakHitResult.Broken;
        }

        PlayNonFatalHitFeedback(hit);
        return BreakHitResult.Damaged;
    }

    protected override void OnBrokenStateApplied(bool immediate)
    {
        isRecoilingOut = false;
        isReturning = false;
        if (recoilVisualTarget != null)
        {
            recoilVisualTarget.localPosition = recoilStartLocalPos;
        }
    }

    private void PlayNonFatalHitFeedback(in BreakHitInfo hit)
    {
        Vector3 origin = hit.HitPoint != Vector2.zero ? (Vector3)hit.HitPoint : transform.position;

        if (hitSoundCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(hitSoundCue, origin);
        }

        if (hitVfxPrefab != null)
        {
            SpawnPooled(hitVfxPrefab, origin);
        }

        if (hitDebrisCount > 0)
        {
            Vector2 chipDir = hit.HitDirection.sqrMagnitude > 0.001f ? -hit.HitDirection.normalized : Vector2.up;
            float baseAngle = Mathf.Atan2(chipDir.y, chipDir.x) * Mathf.Rad2Deg;
            SpawnDebrisBurst(origin, hitDebrisCount, new Vector2(4f, 9f), new Vector2(baseAngle - 45f, baseAngle + 45f));
        }

        if (hitParticles != null)
        {
            hitParticles.Play();
        }

        if (recoilVisualTarget != null && recoilOffset > 0.0001f)
        {
            Vector2 dir = hit.HitDirection.sqrMagnitude > 0.001f ? hit.HitDirection.normalized : Vector2.right;
            recoilTargetLocalPos = recoilStartLocalPos + (Vector3)(dir * recoilOffset);
            recoilTimer = 0f;
            isRecoilingOut = true;
            isReturning = false;
        }
    }
}
