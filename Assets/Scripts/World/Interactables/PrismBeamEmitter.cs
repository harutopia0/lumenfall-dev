using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Dual-mode optical Prism Beam emitter:
/// <list type="bullet">
///   <item><description><see cref="PrismBeamMode.ContinuousPuzzle"/>: bounces across <see cref="PrismMirror"/>s to charge <see cref="PrismCrystalReceiver"/> (TS10).</description></item>
///   <item><description><see cref="PrismBeamMode.TimedHazard"/>: cycles Charge -> Fire -> Cooldown with configurable phase offset and Umbral Veil bypass (TS14).</description></item>
/// </list>
/// </summary>
public class PrismBeamEmitter : MonoBehaviour
{
    public enum PrismBeamMode
    {
        ContinuousPuzzle = 0,
        TimedHazard = 1
    }

    public enum HazardPhase
    {
        Charge = 0,
        Fire = 1,
        Cooldown = 2
    }

    [Header("Mode & Geometry")]
    [SerializeField] private PrismBeamMode mode = PrismBeamMode.ContinuousPuzzle;
    [SerializeField] private Transform beamOrigin;
    [SerializeField] private Vector2 initialDirection = Vector2.left;
    [SerializeField] private float maxSegmentDistance = 120f;
    [SerializeField] private int maxBounces = 8;
    [SerializeField] private LayerMask blockingLayers;
    [SerializeField] private LayerMask mirrorAndReceiverLayers;

    [Header("Visuals")]
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] private LineRenderer glowLineRenderer;
    [SerializeField] private Transform emitterVisualRoot;
    [SerializeField] private Transform muzzleFlareVisual;
    [SerializeField] private Transform impactFlareVisual;
    [SerializeField] private Transform chargeGlowVisual;
    [SerializeField] private ParticleSystem impactParticles;
    [SerializeField] private float puzzleBeamWidth = 0.22f;
    [SerializeField] private float chargeBeamWidth = 0.08f;
    [SerializeField] private float fireBeamWidth = 0.45f;
    [SerializeField] private float glowWidthMultiplier = 2.6f;
    [SerializeField] private float corePulseAmplitude = 0.14f;
    [SerializeField] private float corePulseFrequency = 42f;
    [SerializeField] private float coreBeamZ = -0.002f;
    [SerializeField] private float glowBeamZ = -0.001f;
    [SerializeField] private float flareZ = -0.003f;
    [SerializeField] private Color puzzleBeamColor = new Color(0.75f, 0.96f, 1f, 0.95f);
    [SerializeField] private Color chargeBeamColor = new Color(1f, 0.85f, 0.45f, 0.55f);
    [SerializeField] private Color fireBeamColor = new Color(1f, 0.95f, 0.75f, 1f);

    [Header("Timed Hazard Timing (TS14)")]
    [SerializeField] private float chargeDuration = 1.0f;
    [SerializeField] private float fireDuration = 1.0f;
    [SerializeField] private float cooldownDuration = 2.0f;
    [SerializeField] private float initialPhaseOffset = 0f;
    [SerializeField] private int hazardDamage = 1;
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private SoundCue fireCue;

    private readonly List<Vector3> beamPoints = new List<Vector3>(12);
    private Vector3[] corePositions = new Vector3[12];
    private Vector3[] glowPositions = new Vector3[12];
    private float cycleTimer;
    private HazardPhase currentHazardPhase = HazardPhase.Cooldown;
    private float hitCooldownTimer;

    public PrismBeamMode Mode => mode;
    public HazardPhase CurrentHazardPhase => currentHazardPhase;

    private void Awake()
    {
        if (beamOrigin == null) beamOrigin = transform;
        if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();

        if (blockingLayers == 0)
        {
            int ground = LayerMask.NameToLayer("Ground");
            if (ground >= 0) blockingLayers = 1 << ground;
        }
        if (playerLayer == 0)
        {
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) playerLayer = 1 << pLayer;
        }
        if (mirrorAndReceiverLayers == 0)
        {
            mirrorAndReceiverLayers = ~0;
        }

        cycleTimer = Mathf.Max(0f, initialPhaseOffset);
        UpdateHazardPhase();
        OrientEmitterVisual();
    }

    private void OrientEmitterVisual()
    {
        if (emitterVisualRoot == null) return;
        Vector2 dir = initialDirection.sqrMagnitude > 0.001f ? initialDirection.normalized : Vector2.right;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        emitterVisualRoot.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>
    /// Configures mode, direction, and timing programmatically (for tests).
    /// </summary>
    public void Configure(
        PrismBeamMode beamMode,
        Vector2 direction,
        LayerMask groundMask,
        LayerMask mirrorMask,
        float chargeSec = 1f,
        float fireSec = 1f,
        float cooldownSec = 2f,
        float phaseOffset = 0f)
    {
        mode = beamMode;
        initialDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        blockingLayers = groundMask;
        mirrorAndReceiverLayers = mirrorMask;
        chargeDuration = chargeSec;
        fireDuration = fireSec;
        cooldownDuration = cooldownSec;
        initialPhaseOffset = phaseOffset;
        cycleTimer = Mathf.Max(0f, phaseOffset);
        UpdateHazardPhase();
        OrientEmitterVisual();
    }

    private void FixedUpdate()
    {
        if (hitCooldownTimer > 0f)
        {
            hitCooldownTimer = Mathf.Max(0f, hitCooldownTimer - Time.fixedDeltaTime);
        }

        if (mode == PrismBeamMode.ContinuousPuzzle)
        {
            TraceAndRenderBeam(applyHazardDamage: false, puzzleBeamWidth, puzzleBeamColor);
            return;
        }

        HazardPhase prev = currentHazardPhase;
        cycleTimer += Time.fixedDeltaTime;
        UpdateHazardPhase();

        if (currentHazardPhase == HazardPhase.Fire && prev != HazardPhase.Fire)
        {
            if (fireCue.IsValid && AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayAtPosition(fireCue, transform.position);
            }
        }

        if (currentHazardPhase == HazardPhase.Cooldown)
        {
            HideBeam();
            if (chargeGlowVisual != null)
            {
                float s = 0.22f + 0.04f * Mathf.Sin(Time.time * 3f);
                chargeGlowVisual.localScale = new Vector3(s, s, 1f);
            }
        }
        else if (currentHazardPhase == HazardPhase.Charge)
        {
            float total = Mathf.Max(0.1f, chargeDuration + fireDuration + cooldownDuration);
            float t = cycleTimer % total;
            float phaseProgress = chargeDuration > 0.001f ? Mathf.Clamp01(t / chargeDuration) : 1f;
            float flicker = 0.75f + 0.45f * phaseProgress + 0.12f * Mathf.Sin(Time.time * 40f);
            TraceAndRenderBeam(applyHazardDamage: false, chargeBeamWidth * flicker, chargeBeamColor, isCharging: true);
            if (chargeGlowVisual != null)
            {
                float tremble = phaseProgress > 0.6f ? 0.08f * Mathf.Sin(Time.time * 55f) : 0f;
                float s = Mathf.Lerp(0.45f, 1.25f, phaseProgress) + tremble;
                chargeGlowVisual.localScale = new Vector3(s, s, 1f);
            }
        }
        else
        {
            float pulse = 1f + corePulseAmplitude * Mathf.Sin(Time.time * corePulseFrequency);
            TraceAndRenderBeam(applyHazardDamage: true, fireBeamWidth * pulse, fireBeamColor, isCharging: false);
            if (chargeGlowVisual != null)
            {
                float s = 1.45f + 0.15f * Mathf.Sin(Time.time * 50f);
                chargeGlowVisual.localScale = new Vector3(s, s, 1f);
            }
        }
    }

    private void HideBeam()
    {
        if (lineRenderer != null) lineRenderer.enabled = false;
        if (glowLineRenderer != null) glowLineRenderer.enabled = false;
        if (muzzleFlareVisual != null) muzzleFlareVisual.gameObject.SetActive(false);
        if (impactFlareVisual != null) impactFlareVisual.gameObject.SetActive(false);
        if (impactParticles != null && impactParticles.isPlaying)
        {
            impactParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void UpdateHazardPhase()
    {
        float total = Mathf.Max(0.1f, chargeDuration + fireDuration + cooldownDuration);
        float t = cycleTimer % total;
        if (t < chargeDuration)
        {
            currentHazardPhase = HazardPhase.Charge;
        }
        else if (t < chargeDuration + fireDuration)
        {
            currentHazardPhase = HazardPhase.Fire;
        }
        else
        {
            currentHazardPhase = HazardPhase.Cooldown;
        }
    }

    private void TraceAndRenderBeam(bool applyHazardDamage, float width, Color color, bool isCharging = false)
    {
        beamPoints.Clear();
        Vector2 origin = beamOrigin != null ? (Vector2)beamOrigin.position : (Vector2)transform.position;
        Vector2 dir = initialDirection.sqrMagnitude > 0.001f ? initialDirection.normalized : Vector2.right;
        beamPoints.Add(origin);

        int combinedMask = blockingLayers | mirrorAndReceiverLayers;
        Collider2D ignoredCollider = null;

        for (int bounce = 0; bounce < Mathf.Max(1, maxBounces); bounce++)
        {
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, maxSegmentDistance, combinedMask);
            RaycastHit2D validHit = default;
            bool found = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col == ignoredCollider) continue;
                if (col.isTrigger && col.GetComponentInParent<PrismMirror>() == null && col.GetComponentInParent<PrismCrystalReceiver>() == null)
                {
                    continue;
                }

                validHit = hits[i];
                found = true;
                break;
            }

            if (!found)
            {
                Vector2 endPos = origin + dir * maxSegmentDistance;
                beamPoints.Add(endPos);
                if (applyHazardDamage) CheckHazardSegment(origin, dir, maxSegmentDistance);
                break;
            }

            Vector2 hitPoint = validHit.point;
            float segLen = Vector2.Distance(origin, hitPoint);
            beamPoints.Add(hitPoint);

            if (applyHazardDamage)
            {
                CheckHazardSegment(origin, dir, segLen);
            }

            PrismCrystalReceiver receiver = validHit.collider.GetComponentInParent<PrismCrystalReceiver>();
            if (receiver != null)
            {
                receiver.NotifyBeamHit();
                break;
            }

            PrismMirror mirror = validHit.collider.GetComponentInParent<PrismMirror>();
            if (mirror != null)
            {
                origin = hitPoint + mirror.ActiveReflectDirection * 0.05f;
                dir = mirror.ActiveReflectDirection;
                ignoredCollider = validHit.collider;
                continue;
            }

            break;
        }

        int count = beamPoints.Count;
        if (corePositions.Length < count)
        {
            corePositions = new Vector3[count];
            glowPositions = new Vector3[count];
        }
        for (int i = 0; i < count; i++)
        {
            Vector3 p = beamPoints[i];
            corePositions[i] = new Vector3(p.x, p.y, coreBeamZ);
            glowPositions[i] = new Vector3(p.x, p.y, glowBeamZ);
        }

        if (lineRenderer != null)
        {
            lineRenderer.enabled = true;
            lineRenderer.positionCount = count;
            lineRenderer.SetPositions(corePositions);
            lineRenderer.startWidth = width;
            lineRenderer.endWidth = width;
            lineRenderer.startColor = color;
            lineRenderer.endColor = color;
        }

        if (glowLineRenderer != null)
        {
            glowLineRenderer.enabled = true;
            glowLineRenderer.positionCount = count;
            glowLineRenderer.SetPositions(glowPositions);
            float glowW = width * glowWidthMultiplier;
            glowLineRenderer.startWidth = glowW;
            glowLineRenderer.endWidth = glowW;
            Color glowColor = new Color(color.r, color.g, color.b, color.a * (isCharging ? 0.35f : 0.6f));
            glowLineRenderer.startColor = glowColor;
            glowLineRenderer.endColor = glowColor;
        }

        if (count >= 2)
        {
            if (muzzleFlareVisual != null)
            {
                muzzleFlareVisual.gameObject.SetActive(true);
                muzzleFlareVisual.position = new Vector3(beamPoints[0].x, beamPoints[0].y, flareZ);
                Vector2 segDir = ((Vector2)beamPoints[1] - (Vector2)beamPoints[0]).normalized;
                if (segDir.sqrMagnitude > 0.001f)
                {
                    muzzleFlareVisual.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(segDir.y, segDir.x) * Mathf.Rad2Deg);
                }
                float flareScale = Mathf.Max(0.35f, width * 2.2f);
                muzzleFlareVisual.localScale = new Vector3(flareScale, flareScale, 1f);
            }

            Vector3 endPt = beamPoints[count - 1];
            if (!isCharging)
            {
                if (impactFlareVisual != null)
                {
                    impactFlareVisual.gameObject.SetActive(true);
                    impactFlareVisual.position = new Vector3(endPt.x, endPt.y, flareZ);
                    float flareScale = Mathf.Max(0.35f, width * 2.4f);
                    impactFlareVisual.localScale = new Vector3(flareScale, flareScale, 1f);
                }
                if (impactParticles != null)
                {
                    impactParticles.transform.position = new Vector3(endPt.x, endPt.y, flareZ);
                    if (!impactParticles.isPlaying) impactParticles.Play();
                }
            }
            else
            {
                if (impactFlareVisual != null) impactFlareVisual.gameObject.SetActive(false);
                if (impactParticles != null && impactParticles.isPlaying)
                {
                    impactParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }
    }

    private void CheckHazardSegment(Vector2 origin, Vector2 dir, float distance)
    {
        if (hitCooldownTimer > 0f || distance <= 0.01f) return;

        RaycastHit2D playerHit = Physics2D.CircleCast(origin, fireBeamWidth * 0.45f, dir, distance, playerLayer);
        if (playerHit.collider == null) return;

        Player p = playerHit.collider.GetComponent<Player>() ?? playerHit.collider.GetComponentInParent<Player>();
        if (p == null || p.IsUmbralVeilDashing || p.health == null || p.health.IsInvincible) return;

        hitCooldownTimer = 0.25f;
        p.health.TakeDamage(hazardDamage, transform);
    }
}
