using System.Collections;
using UnityEngine;

/// <summary>
/// Coordinates the delayed Umbral Veil cooldown recharge animation, audio cues, and completion flash
/// matching <c>export_alt</c> <c>Shadow Recharge</c> (<c>wait = cooldown - 0.85s</c>, burst at Frame 17).
/// </summary>
public class UmbralVeilRechargeVFX : MonoBehaviour
{
    private const float BurstLeadTimeSeconds = 0.85f;

    private SpriteRenderer sr;
    private Animator anim;
    private Player_Audio playerAudio;
    private Entity_VFX entityVfx;
    private Coroutine rechargeRoutine;
    private bool isPlayingRecharge;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        playerAudio = GetComponentInParent<Player_Audio>();
        entityVfx = GetComponentInParent<Entity_VFX>();
        HideRenderer();
    }

    private void OnDisable()
    {
        StopRecharge();
    }

    /// <summary>
    /// Starts the recharge wait-and-play sequence for <paramref name="totalCooldown"/> seconds.
    /// </summary>
    public void BeginRecharge(float totalCooldown)
    {
        StopRecharge();
        if (!gameObject.activeInHierarchy) return;
        rechargeRoutine = StartCoroutine(RechargeRoutine(totalCooldown));
    }

    /// <summary>
    /// Cancels any active recharge sequence and hides the renderer.
    /// </summary>
    public void StopRecharge()
    {
        if (rechargeRoutine != null)
        {
            StopCoroutine(rechargeRoutine);
            rechargeRoutine = null;
        }

        HideRenderer();
    }

    /// <summary>
    /// Animation event fired at Frame 17 (0.85s @ 20 FPS) when Umbral Veil finishes recharging.
    /// </summary>
    public void OnUmbralVeilRechargeBurst()
    {
        if (!isPlayingRecharge) return;
        playerAudio?.PlayUmbralVeilRechargeComplete();
        entityVfx?.PlayUmbralVeilRechargeFlash();
    }

    /// <summary>
    /// Animation event fired at the end of the recharge clip to hide the overlay renderer.
    /// </summary>
    public void OnUmbralVeilRechargeFinished()
    {
        if (!isPlayingRecharge) return;
        HideRenderer();
        rechargeRoutine = null;
    }

    private IEnumerator RechargeRoutine(float totalCooldown)
    {
        float waitDuration = Mathf.Max(0f, totalCooldown - BurstLeadTimeSeconds);
        if (waitDuration > 0f)
        {
            yield return new WaitForSeconds(waitDuration);
        }

        isPlayingRecharge = true;
        if (sr != null)
        {
            sr.enabled = true;
        }

        playerAudio?.PlayUmbralVeilRechargeStart();
        if (anim != null)
        {
            anim.enabled = true;
            anim.Play("umbralVeilRecharge", 0, 0f);
        }

        rechargeRoutine = null;
    }

    private void HideRenderer()
    {
        isPlayingRecharge = false;
        if (sr != null)
        {
            sr.enabled = false;
        }
        if (anim != null)
        {
            anim.enabled = false;
        }
    }
}
