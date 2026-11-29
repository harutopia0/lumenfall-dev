using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.VFX;

public class Mask : MonoBehaviour
{
    public Image idleMask;
    [SerializeField] public VisualEffect maskIncrease;
    [SerializeField] public VisualEffect maskShakePrt;

    [Header("Sprite Animations")]
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private float idleFps = 30f;
    [SerializeField] public Image breakMask;
    [SerializeField] private Sprite[] breakFrames;
    [SerializeField] private float breakFps = 30f;
    [SerializeField] public Image refillMask;
    [SerializeField] private Sprite[] refillFrames;
    [SerializeField] private float refillFps = 15f;

    public bool IsFilled { get; private set; }

    private Tween maskShake;
    private bool isShaking = false;
    private Tween maskTween;
    private Coroutine breakCoroutine;
    private Coroutine refillCoroutine;

    private void Awake()
    {
        IsFilled = idleMask != null && idleMask.enabled;
    }

    private void Update()
    {
        if (idleMask != null && idleMask.enabled && idleFrames != null && idleFrames.Length > 0)
        {
            int frameIndex = (int)(Time.time * idleFps) % idleFrames.Length;
            idleMask.sprite = idleFrames[frameIndex];
        }
    }

    public void ChangeMask(bool _enable, int _health)
    {
        StopActiveCoroutines();
        maskTween?.Kill();
        maskTween = null;

        if (_enable)
        {
            IsFilled = true;

            if (maskIncrease != null)
            {
                maskIncrease.Play();
            }

            if (refillMask != null && refillFrames != null && refillFrames.Length > 0)
            {
                if (idleMask != null)
                {
                    idleMask.enabled = false;
                }
                refillCoroutine = StartCoroutine(PlayRefillAnimation());
            }
            else if (idleMask != null)
            {
                idleMask.enabled = true;
                idleMask.transform.localScale = new Vector3(0f, 0.6f, 1f);
                maskTween = idleMask.transform.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutBounce);
            }
        }
        else
        {
            IsFilled = false;

            if (idleMask != null)
            {
                idleMask.enabled = false;
            }

            if (breakMask != null && breakFrames != null && breakFrames.Length > 0)
            {
                breakCoroutine = StartCoroutine(PlayBreakAnimation());
            }
        }
    }

    private void StopActiveCoroutines()
    {
        if (breakCoroutine != null)
        {
            StopCoroutine(breakCoroutine);
            breakCoroutine = null;
        }
        if (refillCoroutine != null)
        {
            StopCoroutine(refillCoroutine);
            refillCoroutine = null;
        }
        if (breakMask != null) breakMask.enabled = false;
        if (refillMask != null) refillMask.enabled = false;
    }

    private IEnumerator PlayBreakAnimation()
    {
        yield return PlaySpriteSequence(breakMask, breakFrames, breakFps, false);
        breakCoroutine = null;
    }

    private IEnumerator PlayRefillAnimation()
    {
        yield return PlaySpriteSequence(refillMask, refillFrames, refillFps, true);
        refillCoroutine = null;
    }

    private IEnumerator PlaySpriteSequence(Image targetImage, Sprite[] frames, float fps, bool enableIdleOnComplete)
    {
        targetImage.enabled = true;
        float frameDuration = 1f / Mathf.Max(1f, fps);
        WaitForSeconds wait = new WaitForSeconds(frameDuration);

        for (int i = 0; i < frames.Length; i++)
        {
            targetImage.sprite = frames[i];
            yield return wait;
        }

        targetImage.enabled = false;
        if (enableIdleOnComplete && idleMask != null)
        {
            idleMask.transform.localScale = Vector3.one;
            idleMask.enabled = true;
        }
    }

    private void OnDisable()
    {
        StopActiveCoroutines();
        maskTween?.Kill();
        maskTween = null;
        maskShake?.Kill();
        maskShake = null;
        isShaking = false;
    }

    private void ResetPosition()
    {
        if (idleMask != null)
        {
            idleMask.rectTransform.localPosition = Vector3.zero;
        }
    }

    public void ShakeMask()
    {
        if (idleMask == null || isShaking) return;
        isShaking = true;

        if (maskShakePrt != null)
        {
            maskShakePrt.Play();
        }

        maskShake?.Kill();
        idleMask.rectTransform.localPosition = Vector3.zero;
        maskShake = idleMask.rectTransform.DOShakePosition(3f, 5f, 10, 150f, true, false).SetLoops(-1, LoopType.Incremental);
    }

    public void StopShaking()
    {
        if (isShaking)
        {
            if (maskShakePrt != null)
            {
                maskShakePrt.Stop();
            }
            isShaking = false;
            maskShake?.Kill();
            ResetPosition();
        }
    }
}
