using System;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled 3-beat layered VFX triggered when inspecting a floating Boss Death Mask:
/// 1) Counter-rotating dual hollow aura rings + star glint contract and fracture the centered mask,
/// 2) Mask shatters into dual nested shockwave rings, 26 crystal shard motes, 20 homing star motes,
///    and 10 spiral 3-tone Bezier light ribbons chasing the moving <see cref="Player"/>,
/// 3) Absorption shockwave pulse expands on the <see cref="Player"/> when ribbons arrive.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class DeathMaskDissolveVFX : MonoBehaviour, IPoolable
{
    private static readonly Color DefaultCoreColor = new Color(1f, 0.99f, 0.94f, 1f);
    private static readonly Color DefaultPrimaryColor = new Color(0.58f, 0.95f, 1f, 1f);
    private static readonly Color DefaultAccentColor = new Color(0.26f, 0.58f, 0.92f, 1f);

    [Header("Child Visuals")]
    [SerializeField] private SpriteRenderer maskRenderer;
    [SerializeField] private SpriteRenderer innerAuraRingRenderer;
    [SerializeField] private SpriteRenderer outerAuraRingRenderer;
    [SerializeField] private SpriteRenderer glintRenderer;
    [SerializeField] private SpriteRenderer innerWaveRingRenderer;
    [SerializeField] private SpriteRenderer outerWaveRingRenderer;
    [SerializeField] private SpriteRenderer absorbRingRenderer;
    [SerializeField] private ParticleSystem shatterShardsPs;

    [Header("Spawned Homing Motes & Ribbons")]
    [SerializeField] private GameObject lumenOrbPrefab;
    [SerializeField] private GameObject lightStreamPrefab;
    [SerializeField] private GameObject burstPrefab;

    [Header("Timings")]
    [SerializeField] private float anticDuration = 0.28f;
    [SerializeField] private float streamDuration = 0.65f;
    [SerializeField] private float innerWaveDuration = 0.34f;
    [SerializeField] private float outerWaveDuration = 0.48f;
    [SerializeField] private float absorbRingDuration = 0.32f;
    [SerializeField] private int moteCount = 20;
    [SerializeField] private int streamCount = 10;

    private PooledObject pooledObject;
    private Player targetPlayer;
    private Action onStreamsAbsorbed;
    private float elapsed;
    private float absorbElapsed;
    private bool playing;
    private bool shattered;
    private bool absorbedNotified;
    private bool absorbRingActive;
    private bool orbShatterMode;
    private bool spawnOrbMotes;
    private float activeAnticDuration;
    private Vector3 originPos;
    private Vector2 maskOffset;
    private Color coreColor = DefaultCoreColor;
    private Color primaryColor = DefaultPrimaryColor;
    private Color accentColor = DefaultAccentColor;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
    }

    public void Play(Sprite maskSprite, Player player, Action onAbsorbed = null)
    {
        Play(maskSprite, player, DefaultCoreColor, DefaultPrimaryColor, DefaultAccentColor, Vector2.zero, onAbsorbed);
    }

    /// <summary>
    /// Starts the 3-beat dissolve sequence with a boss-matched 3-tone color palette and visual center offset.
    /// </summary>
    public void Play(
        Sprite maskSprite,
        Player player,
        Color core,
        Color primary,
        Color accent,
        Vector2 visualOffset = default,
        Action onAbsorbed = null)
    {
        orbShatterMode = false;
        spawnOrbMotes = true;
        activeAnticDuration = Mathf.Max(0.05f, anticDuration);
        BeginInternal(maskSprite, player, core, primary, accent, visualOffset, onAbsorbed);
    }

    /// <summary>
    /// Shatters a regular Ability/Spell pickup orb at its world center into dual shockwaves,
    /// crystal shards, and (for NormalItem) homing star motes.
    /// </summary>
    public void PlayOrbShatter(Player player, Color core, Color primary, Color accent, bool spawnHomingMotes = false)
    {
        orbShatterMode = true;
        spawnOrbMotes = spawnHomingMotes;
        activeAnticDuration = 0.06f;
        BeginInternal(null, player, core, primary, accent, Vector2.zero, null);
    }

    private void BeginInternal(
        Sprite maskSprite,
        Player player,
        Color core,
        Color primary,
        Color accent,
        Vector2 visualOffset,
        Action onAbsorbed)
    {
        targetPlayer = player;
        onStreamsAbsorbed = onAbsorbed;
        originPos = transform.position;
        maskOffset = visualOffset;
        coreColor = core;
        primaryColor = primary;
        accentColor = accent;
        elapsed = 0f;
        absorbElapsed = 0f;
        playing = true;
        shattered = false;
        absorbedNotified = false;
        absorbRingActive = false;

        if (maskRenderer != null)
        {
            maskRenderer.sprite = maskSprite;
            maskRenderer.enabled = maskSprite != null;
            maskRenderer.color = Color.white;
            maskRenderer.transform.localPosition = new Vector3(maskOffset.x, maskOffset.y, -0.002f);
            maskRenderer.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
        }

        if (innerAuraRingRenderer != null)
        {
            innerAuraRingRenderer.enabled = true;
            innerAuraRingRenderer.color = new Color(primaryColor.r, primaryColor.g, primaryColor.b, 0.55f);
            innerAuraRingRenderer.transform.localPosition = new Vector3(0f, 0f, 0.002f);
            innerAuraRingRenderer.transform.localScale = Vector3.one * 1.05f;
            innerAuraRingRenderer.transform.localRotation = Quaternion.identity;
        }

        if (outerAuraRingRenderer != null)
        {
            outerAuraRingRenderer.enabled = true;
            outerAuraRingRenderer.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.40f);
            outerAuraRingRenderer.transform.localPosition = new Vector3(0f, 0f, 0.003f);
            outerAuraRingRenderer.transform.localScale = Vector3.one * 1.45f;
            outerAuraRingRenderer.transform.localRotation = Quaternion.identity;
        }

        if (glintRenderer != null)
        {
            glintRenderer.enabled = true;
            glintRenderer.color = new Color(coreColor.r, coreColor.g, coreColor.b, 0.2f);
            glintRenderer.transform.localPosition = new Vector3(0f, 0f, -0.004f);
            glintRenderer.transform.localScale = Vector3.one * 0.35f;
            glintRenderer.transform.localRotation = Quaternion.identity;
        }

        if (innerWaveRingRenderer != null) innerWaveRingRenderer.enabled = false;
        if (outerWaveRingRenderer != null) outerWaveRingRenderer.enabled = false;
        if (absorbRingRenderer != null) absorbRingRenderer.enabled = false;
        if (shatterShardsPs != null) shatterShardsPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void Update()
    {
        if (!playing) return;

        float dt = Time.deltaTime;
        elapsed += dt;

        if (!shattered)
        {
            float durAntic = Mathf.Max(0.04f, activeAnticDuration);
            float u = Mathf.Clamp01(elapsed / durAntic);
            if (maskRenderer != null && maskRenderer.enabled)
            {
                float jitter = 0.03f * u;
                maskRenderer.transform.localPosition = new Vector3(
                    maskOffset.x + UnityEngine.Random.Range(-jitter, jitter),
                    maskOffset.y + UnityEngine.Random.Range(-jitter, jitter),
                    -0.002f);
                float s = Mathf.Lerp(0.85f, 1.06f, u);
                maskRenderer.transform.localScale = new Vector3(s, s, 1f);
                maskRenderer.color = Color.Lerp(Color.white, coreColor, u);
            }

            if (innerAuraRingRenderer != null)
            {
                float iscale = Mathf.Lerp(1.05f, 0.52f, u);
                innerAuraRingRenderer.transform.localScale = new Vector3(iscale, iscale, 1f);
                innerAuraRingRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, elapsed * 140f);
                innerAuraRingRenderer.color = new Color(primaryColor.r, primaryColor.g, primaryColor.b, Mathf.Lerp(0.55f, 1f, u));
            }

            if (outerAuraRingRenderer != null)
            {
                float oscale = Mathf.Lerp(1.45f, 0.72f, u);
                outerAuraRingRenderer.transform.localScale = new Vector3(oscale, oscale, 1f);
                outerAuraRingRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, -elapsed * 95f);
                outerAuraRingRenderer.color = new Color(accentColor.r, accentColor.g, accentColor.b, Mathf.Lerp(0.40f, 0.90f, u));
            }

            if (glintRenderer != null)
            {
                float gs = Mathf.Lerp(0.35f, 1.70f, u);
                glintRenderer.transform.localScale = new Vector3(gs, gs, 1f);
                glintRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, u * 70f);
                glintRenderer.color = new Color(coreColor.r, coreColor.g, coreColor.b, Mathf.Sin(u * Mathf.PI));
            }

            if (elapsed >= durAntic)
            {
                TriggerShatterIntoLight();
            }
            return;
        }

        float postTime = elapsed - activeAnticDuration;
        UpdateWaveRing(innerWaveRingRenderer, postTime, innerWaveDuration, 0.35f, 2.6f, coreColor, primaryColor);
        UpdateWaveRing(outerWaveRingRenderer, postTime, outerWaveDuration, 0.45f, 4.2f, primaryColor, accentColor);

        if (!orbShatterMode && !absorbedNotified && postTime >= streamDuration)
        {
            NotifyAbsorbed();
        }

        if (absorbRingActive && absorbRingRenderer != null)
        {
            absorbElapsed += dt;
            if (targetPlayer != null)
            {
                Vector3 p = targetPlayer.transform.position;
                absorbRingRenderer.transform.position = new Vector3(p.x, p.y + 0.2f, p.z - 0.03f);
            }
            float au = Mathf.Clamp01(absorbElapsed / Mathf.Max(0.05f, absorbRingDuration));
            float ease = 1f - (1f - au) * (1f - au);
            float asc = Mathf.Lerp(0.35f, 2.4f, ease);
            absorbRingRenderer.transform.localScale = new Vector3(asc, asc, 1f);
            Color c = Color.Lerp(primaryColor, accentColor, au);
            c.a = (1f - au) * 0.90f;
            absorbRingRenderer.color = c;
            if (au >= 1f)
            {
                absorbRingRenderer.enabled = false;
                absorbRingActive = false;
            }
        }

        float finishWait = orbShatterMode ? (outerWaveDuration + 0.35f) : (streamDuration + absorbRingDuration + 0.35f);
        if (postTime >= finishWait)
        {
            playing = false;
            ReturnToPoolNow();
        }
    }

    private static void UpdateWaveRing(SpriteRenderer sr, float postTime, float duration, float startScale, float endScale, Color fromColor, Color toColor)
    {
        if (sr == null || !sr.enabled) return;
        float u = Mathf.Clamp01(postTime / Mathf.Max(0.05f, duration));
        float ease = 1f - (1f - u) * (1f - u);
        float s = Mathf.Lerp(startScale, endScale, ease);
        sr.transform.localScale = new Vector3(s, s, 1f);
        Color c = Color.Lerp(fromColor, toColor, u);
        c.a = (1f - u) * 0.90f;
        sr.color = c;
        if (u >= 1f) sr.enabled = false;
    }

    private void TriggerShatterIntoLight()
    {
        shattered = true;
        if (maskRenderer != null) maskRenderer.enabled = false;
        if (innerAuraRingRenderer != null) innerAuraRingRenderer.enabled = false;
        if (outerAuraRingRenderer != null) outerAuraRingRenderer.enabled = false;
        if (glintRenderer != null) glintRenderer.enabled = false;

        if (innerWaveRingRenderer != null)
        {
            innerWaveRingRenderer.enabled = true;
            innerWaveRingRenderer.transform.localPosition = new Vector3(0f, 0f, -0.003f);
            innerWaveRingRenderer.transform.localScale = Vector3.one * 0.35f;
            innerWaveRingRenderer.color = new Color(coreColor.r, coreColor.g, coreColor.b, 0.95f);
        }

        if (outerWaveRingRenderer != null)
        {
            outerWaveRingRenderer.enabled = true;
            outerWaveRingRenderer.transform.localPosition = new Vector3(0f, 0f, -0.0025f);
            outerWaveRingRenderer.transform.localScale = Vector3.one * 0.45f;
            outerWaveRingRenderer.color = new Color(primaryColor.r, primaryColor.g, primaryColor.b, 0.85f);
        }

        if (shatterShardsPs != null)
        {
            var col = shatterShardsPs.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(coreColor, 0f),
                    new GradientColorKey(primaryColor, 0.38f),
                    new GradientColorKey(accentColor, 0.78f),
                    new GradientColorKey(accentColor, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.95f, 0.38f),
                    new GradientAlphaKey(0.6f, 0.78f),
                    new GradientAlphaKey(0f, 1f),
                });
            col.color = new ParticleSystem.MinMaxGradient(g);
            shatterShardsPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            shatterShardsPs.Play(true);
        }

        if (burstPrefab != null)
        {
            Vector3 burstPos = new Vector3(originPos.x, originPos.y, originPos.z - 0.02f);
            if (PoolManager.HasInstance) PoolManager.Instance.Spawn(burstPrefab, burstPos, Quaternion.identity);
            else Instantiate(burstPrefab, burstPos, Quaternion.identity);
        }

        if (lumenOrbPrefab != null && (!orbShatterMode || spawnOrbMotes))
        {
            int count = orbShatterMode ? Mathf.Min(16, moteCount) : moteCount;
            Vector3 spawnPos = new Vector3(originPos.x, originPos.y, originPos.z - 0.01f);
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.2f, 0.2f);
                float speed = UnityEngine.Random.Range(11f, 19f);
                Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                GameObject orbGo = PoolManager.HasInstance
                    ? PoolManager.Instance.Spawn(lumenOrbPrefab, spawnPos, Quaternion.identity)
                    : Instantiate(lumenOrbPrefab, spawnPos, Quaternion.identity);
                if (orbGo != null && orbGo.TryGetComponent(out LumenOrb_Pickup orb))
                {
                    Color moteTint = (i % 3) switch
                    {
                        0 => coreColor,
                        1 => primaryColor,
                        _ => accentColor,
                    };
                    orb.Launch(vel, 0, targetPlayer);
                    orb.SetVisualTint(moteTint);
                }
            }
        }

        if (!orbShatterMode && lightStreamPrefab != null && targetPlayer != null)
        {
            Vector3 spawnPos = new Vector3(originPos.x, originPos.y, originPos.z - 0.02f);
            for (int i = 0; i < streamCount; i++)
            {
                float spiralSign = (i % 2 == 0) ? 1f : -1f;
                float angle = (i / (float)Mathf.Max(1, streamCount)) * Mathf.PI * 2f + spiralSign * 0.45f;
                float radius = UnityEngine.Random.Range(2.4f, 4.0f);
                Vector3 ctrl = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius + 0.65f, 0f);
                GameObject streamGo = PoolManager.HasInstance
                    ? PoolManager.Instance.Spawn(lightStreamPrefab, spawnPos, Quaternion.identity)
                    : Instantiate(lightStreamPrefab, spawnPos, Quaternion.identity);
                if (streamGo != null && streamGo.TryGetComponent(out BossRewardLightStreamVFX stream))
                {
                    Action arriveCb = i == 0 ? NotifyAbsorbed : null;
                    stream.LaunchToTransformWithPalette(
                        spawnPos,
                        ctrl,
                        targetPlayer.transform,
                        new Vector3(0f, 0.2f, 0f),
                        streamDuration,
                        coreColor,
                        primaryColor,
                        accentColor,
                        arriveCb);
                }
            }
        }
    }

    private void NotifyAbsorbed()
    {
        if (absorbedNotified) return;
        absorbedNotified = true;

        if (absorbRingRenderer != null && targetPlayer != null)
        {
            Vector3 p = targetPlayer.transform.position;
            absorbRingRenderer.transform.position = new Vector3(p.x, p.y + 0.2f, p.z - 0.03f);
            absorbRingRenderer.transform.localScale = Vector3.one * 0.35f;
            absorbRingRenderer.color = primaryColor;
            absorbRingRenderer.enabled = true;
            absorbElapsed = 0f;
            absorbRingActive = true;
        }

        Action cb = onStreamsAbsorbed;
        onStreamsAbsorbed = null;
        cb?.Invoke();
    }

    private void ReturnToPoolNow()
    {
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
        playing = false;
        shattered = false;
        absorbedNotified = false;
        absorbRingActive = false;
        orbShatterMode = false;
        spawnOrbMotes = false;
        elapsed = 0f;
        absorbElapsed = 0f;
        targetPlayer = null;
        onStreamsAbsorbed = null;
        maskOffset = Vector2.zero;
        if (maskRenderer != null) maskRenderer.enabled = false;
        if (innerAuraRingRenderer != null) innerAuraRingRenderer.enabled = false;
        if (outerAuraRingRenderer != null) outerAuraRingRenderer.enabled = false;
        if (glintRenderer != null) glintRenderer.enabled = false;
        if (innerWaveRingRenderer != null) innerWaveRingRenderer.enabled = false;
        if (outerWaveRingRenderer != null) outerWaveRingRenderer.enabled = false;
        if (absorbRingRenderer != null) absorbRingRenderer.enabled = false;
        if (shatterShardsPs != null) shatterShardsPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void OnReturnToPool()
    {
        playing = false;
        shattered = false;
        absorbedNotified = false;
        absorbRingActive = false;
        orbShatterMode = false;
        spawnOrbMotes = false;
        targetPlayer = null;
        onStreamsAbsorbed = null;
        if (maskRenderer != null) maskRenderer.enabled = false;
        if (innerAuraRingRenderer != null) innerAuraRingRenderer.enabled = false;
        if (outerAuraRingRenderer != null) outerAuraRingRenderer.enabled = false;
        if (glintRenderer != null) glintRenderer.enabled = false;
        if (innerWaveRingRenderer != null) innerWaveRingRenderer.enabled = false;
        if (outerWaveRingRenderer != null) outerWaveRingRenderer.enabled = false;
        if (absorbRingRenderer != null) absorbRingRenderer.enabled = false;
        if (shatterShardsPs != null) shatterShardsPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
