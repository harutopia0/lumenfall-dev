using System.Collections;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Arena door/gate barrier that locks solid colliders and disables linked <see cref="TransitionPoint"/>
/// triggers during boss, mini-boss, or wave ambush encounters, with smooth slide-slam animation,
/// dust burst VFX, camera shake, and gate SFX (<c>export_alt</c> <c>Battle Gate :: BG Control</c> parity).
/// </summary>
public class ArenaGate : MonoBehaviour
{
    [SerializeField] private Collider2D barrierCollider;
    [SerializeField] private GameObject gateVisual;
    [SerializeField] private TransitionPoint linkedTransition;
    [SerializeField] private bool startLocked;

    [Header("Presentation Overrides (Optional - Defaults from ArenaPresentationConfig)")]
    [SerializeField] private Vector2 openSlideOffset = Vector2.zero;
    [SerializeField] private float closeDuration = 0f;
    [SerializeField] private float openDuration = 0f;
    [SerializeField] private SoundCue slamCue;
    [SerializeField] private SoundCue openCue;
    [SerializeField] private GameObject dustVfxPrefab;
    [SerializeField] private float slamShakeTrauma = -1f;

    /// <summary>Gets whether this gate is currently locked.</summary>
    public bool IsLocked { get; private set; }

    /// <summary>Gets whether the gate visual is currently playing an open/close slide animation.</summary>
    public bool IsAnimating { get; private set; }

    private Vector3 closedVisualLocalPos;
    private bool cachedClosedPos;
    private Coroutine animRoutine;

    private void Awake()
    {
        if (barrierCollider == null) barrierCollider = GetComponent<Collider2D>();
        CacheClosedVisualPosition();
        SetLockedImmediate(startLocked);
    }

    private void OnDisable()
    {
        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }
        IsAnimating = false;
    }

    /// <summary>
    /// Immediately snaps the gate to locked or unlocked state without animation, SFX, dust, or camera shake
    /// (used for <c>Awake</c> initialization and restoring already-cleared boss rooms).
    /// </summary>
    public void SetLockedImmediate(bool locked)
    {
        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }
        IsAnimating = false;
        IsLocked = locked;
        CacheClosedVisualPosition();

        if (barrierCollider != null) barrierCollider.enabled = locked;
        if (gateVisual != null)
        {
            gateVisual.transform.localPosition = closedVisualLocalPos;
            gateVisual.SetActive(locked);
        }
        if (linkedTransition != null) linkedTransition.enabled = !locked;
    }

    /// <summary>
    /// Locks or unlocks the physical barrier, animated visual, and optional <see cref="TransitionPoint"/>.
    /// </summary>
    public void SetLocked(bool locked)
    {
        if (!Application.isPlaying || !gameObject.activeInHierarchy)
        {
            SetLockedImmediate(locked);
            return;
        }

        CacheClosedVisualPosition();

        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }

        if (locked)
        {
            IsLocked = true;
            if (barrierCollider != null) barrierCollider.enabled = true;
            if (linkedTransition != null) linkedTransition.enabled = false;

            if (gateVisual == null)
            {
                PlayImpactEffects(includeDust: true, includeShake: true);
                return;
            }

            animRoutine = StartCoroutine(AnimateCloseRoutine());
        }
        else
        {
            IsLocked = false;

            if (gateVisual == null || !gateVisual.activeSelf)
            {
                if (barrierCollider != null) barrierCollider.enabled = false;
                if (linkedTransition != null) linkedTransition.enabled = true;
                IsAnimating = false;
                return;
            }

            animRoutine = StartCoroutine(AnimateOpenRoutine());
        }
    }

    private IEnumerator AnimateCloseRoutine()
    {
        IsAnimating = true;
        ArenaPresentationConfig cfg = ArenaPresentationService.Current;
        float duration = closeDuration > 0f ? closeDuration : (cfg != null ? cfg.defaultGateCloseDuration : 0.22f);
        Vector3 slide = ResolveSlideOffset();
        Vector3 openPos = closedVisualLocalPos + slide;

        gateVisual.SetActive(true);
        gateVisual.transform.localPosition = openPos;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            float easeIn = t * t * t;
            gateVisual.transform.localPosition = Vector3.LerpUnclamped(openPos, closedVisualLocalPos, easeIn);
            yield return null;
        }

        gateVisual.transform.localPosition = closedVisualLocalPos;
        PlayImpactEffects(includeDust: true, includeShake: true);
        IsAnimating = false;
        animRoutine = null;
    }

    private IEnumerator AnimateOpenRoutine()
    {
        IsAnimating = true;
        ArenaPresentationConfig cfg = ArenaPresentationService.Current;
        float duration = openDuration > 0f ? openDuration : (cfg != null ? cfg.defaultGateOpenDuration : 0.55f);
        Vector3 slide = ResolveSlideOffset();
        Vector3 openPos = closedVisualLocalPos + slide;

        SoundCue resolvedOpenCue = openCue.IsValid ? openCue : (cfg != null ? cfg.defaultGateOpenCue : default);
        if (resolvedOpenCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(resolvedOpenCue, transform.position);
        }
        SpawnDustVfx(cfg);

        Vector3 startPos = gateVisual.transform.localPosition;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            float easeOut = 1f - (1f - t) * (1f - t);
            gateVisual.transform.localPosition = Vector3.LerpUnclamped(startPos, openPos, easeOut);
            yield return null;
        }

        gateVisual.SetActive(false);
        gateVisual.transform.localPosition = closedVisualLocalPos;
        if (barrierCollider != null) barrierCollider.enabled = false;
        if (linkedTransition != null) linkedTransition.enabled = true;
        IsAnimating = false;
        animRoutine = null;
    }

    private void PlayImpactEffects(bool includeDust, bool includeShake)
    {
        ArenaPresentationConfig cfg = ArenaPresentationService.Current;
        SoundCue resolvedSlamCue = slamCue.IsValid ? slamCue : (cfg != null ? cfg.defaultGateSlamCue : default);
        if (resolvedSlamCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(resolvedSlamCue, transform.position);
        }

        if (includeShake)
        {
            float shake = slamShakeTrauma >= 0f ? slamShakeTrauma : (cfg != null ? cfg.defaultGateSlamShake : 0.35f);
            if (shake > 0f)
            {
                EventBus.Publish(new CameraShakeEvent(shake));
            }
        }

        if (includeDust)
        {
            SpawnDustVfx(cfg);
        }
    }

    private void SpawnDustVfx(ArenaPresentationConfig cfg)
    {
        GameObject vfx = dustVfxPrefab != null ? dustVfxPrefab : (cfg != null ? cfg.defaultGateDustVfxPrefab : null);
        if (vfx == null) return;

        Vector3 spawnPos = transform.position;
        if (barrierCollider != null)
        {
            Bounds b = barrierCollider.bounds;
            if (b.size.sqrMagnitude > 0.001f)
            {
                spawnPos = new Vector3(b.center.x, b.min.y, 0f);
            }
        }

        if (PoolManager.HasInstance)
        {
            PoolManager.Instance.Spawn(vfx, spawnPos, Quaternion.identity);
        }
        else
        {
            Instantiate(vfx, spawnPos, Quaternion.identity);
        }
    }

    private void CacheClosedVisualPosition()
    {
        if (cachedClosedPos || gateVisual == null) return;
        closedVisualLocalPos = gateVisual.transform.localPosition;
        cachedClosedPos = true;
    }

    private Vector3 ResolveSlideOffset()
    {
        if (openSlideOffset.sqrMagnitude > 0.001f)
        {
            return new Vector3(openSlideOffset.x, openSlideOffset.y, 0f);
        }

        float height = 5.5f;
        if (gateVisual != null)
        {
            SpriteRenderer sr = gateVisual.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null && sr.sprite != null)
            {
                height = Mathf.Clamp(sr.bounds.size.y, 2.5f, 8.0f);
            }
        }
        else if (barrierCollider != null && barrierCollider.bounds.size.y > 0.1f)
        {
            height = Mathf.Clamp(barrierCollider.bounds.size.y, 2.5f, 8.0f);
        }

        // Slide along local +Y (handles vertical gates and rotated horizontal gates cleanly)
        return Vector3.up * height;
    }
}
