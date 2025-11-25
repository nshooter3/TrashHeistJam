using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;
using Sirenix.OdinInspector;

public class PulseAnimator : MonoBehaviour
{
    #region Variables
    [Title("Settings")]

    [SerializeField]
    private bool pulseAlpha;
    [SerializeField]
    private float pulseAlphaAmount = .1f;
    [SerializeField]
    private float pulseAlphaDuration = 3f;

    public bool pulseScale;
    [SerializeField]
    private float pulseScaleAmount = .25f;
    [SerializeField]
    private float pulseScaleDuration = 3f;
    
    [SerializeField]
    private bool pulsePosition;
    [SerializeField]
    private Vector3 pulsePositionAmount = new Vector3(0, -1, 0);
    [SerializeField]
    private float pulsePositionDuration = 3f;

    [SerializeField]
    private bool pulseRotation;
    [SerializeField]
    private Vector3 pulseRotationAmount = new Vector3(0, 0, 45); // Amount to pulse in degrees
    [SerializeField]
    private float pulseRotationDuration = 3f;

    [Title("Previews")]

    [SerializeField, ReadOnly]
    private bool fading;

    [SerializeField, ReadOnly]
    private Vector3 originalSize;

    [SerializeField, ReadOnly]
    private bool scaling;

    [SerializeField, ReadOnly]
    private Vector3 originalPosition;

    [SerializeField, ReadOnly]
    private bool moving;

    [SerializeField, ReadOnly]
    private Quaternion originalRotation;

    [SerializeField, ReadOnly]
    private bool rotating;

    Material _mat;

    #endregion

    #region Unity Methods

    void Start()
    {
        originalSize = transform.localScale;
        originalPosition = transform.localPosition;
        originalRotation = transform.localRotation;
    }

    private void Awake()
    {
        KillPulse(4);
        fading = false;
        scaling = false;
        moving = false;
        rotating = false;

        transform.localScale = originalSize;
        transform.localPosition = originalPosition;
        transform.localRotation = originalRotation;
    }

    private void OnDisable()
    {
        KillPulse(4);
        fading = false;
        scaling = false;
        moving = false;
        rotating = false;

        transform.localScale = originalSize;
        transform.localPosition = originalPosition;
        transform.localRotation = originalRotation;
    }

    // Update is called once per frame
    void Update()
    {
        if (pulseAlpha && !fading)
            StartCoroutine(Pulse(1));
        if (pulseScale && !scaling)
            StartCoroutine(Pulse(2));
        if (pulsePosition && !moving)
            StartCoroutine(Pulse(3));
        if (pulseRotation && !rotating)
            StartCoroutine(Pulse(4));
    }

    #endregion

    #region Core Methods
    public void StopPulse()
    {
        fading = true;
        scaling = true;
        moving = true;
        rotating = true;

        KillPulse(4);
        KillPulse(3);
        KillPulse(2);
        KillPulse(1);

        transform.localScale = originalSize;
        transform.localPosition = originalPosition;
        transform.localRotation = originalRotation;
    }
    public void StartPulse()
    {
        // fading = false;
        // scaling = false;
        // moving = false;
        // rotating = false;
        
        if (pulseAlpha && !fading)
            StartCoroutine(Pulse(1));
        if (pulseScale && !scaling)
            StartCoroutine(Pulse(2));
        if (pulsePosition && !moving)
            StartCoroutine(Pulse(3));
        if (pulseRotation && !rotating)
            StartCoroutine(Pulse(4));
    }

    public IEnumerator Pulse(int pulseIdentifier)
    {
        if (pulseIdentifier == 1)
        {
            fading = true;

            if (GetComponent<Renderer>())
                _mat = GetComponent<Renderer>().material;
            else if (GetComponent<RawImage>())
                _mat = GetComponent<RawImage>().material;
            else if (GetComponent<Image>())
                _mat = GetComponent<Image>().material;

            float originalAlpha = _mat.color.a;

        AlphaPulse:
            _mat.DOFade(pulseAlphaAmount, pulseAlphaDuration).SetEase(Ease.InOutQuad).SetId("FadeIn");
            yield return new WaitForSeconds(pulseAlphaDuration);
            _mat.DOFade(originalAlpha, pulseAlphaDuration).SetEase(Ease.InOutQuad).SetId("FadeOut");
            yield return new WaitForSeconds(pulseAlphaDuration);

            if (pulseAlpha)
                goto AlphaPulse;
            else
                fading = false;
        }

        if (pulseIdentifier == 2)
        {
            scaling = true;

        ScalePulse:
            transform.DOScale(pulseScaleAmount, pulseScaleDuration).SetEase(Ease.InOutQuad).SetId("NewScale");
            yield return new WaitForSeconds(pulseScaleDuration);
            transform.DOScale(originalSize, pulseScaleDuration).SetEase(Ease.InOutQuad).SetId("OriginalScale");
            yield return new WaitForSeconds(pulseScaleDuration);

            if (pulseScale)
                goto ScalePulse;
            else
                scaling = false;
        }

        if (pulseIdentifier == 3)
        {
            moving = true;

        PositionPulse:
            transform.DOLocalMove(transform.localPosition + pulsePositionAmount, pulsePositionDuration).SetEase(Ease.InOutQuad).SetId("NewPosition");
            yield return new WaitForSeconds(pulsePositionDuration);
            transform.DOLocalMove(originalPosition, pulsePositionDuration).SetEase(Ease.InOutQuad).SetId("OriginalPosition");
            yield return new WaitForSeconds(pulsePositionDuration);

            if (pulsePosition)
                goto PositionPulse;
            else
                moving = false;
        }

        if (pulseIdentifier == 4)
        {
            rotating = true;

        RotationPulse:
            transform.DOLocalRotate(originalRotation.eulerAngles + pulseRotationAmount, pulseRotationDuration).SetEase(Ease.InOutQuad).SetId("NewRotation");
            yield return new WaitForSeconds(pulseRotationDuration);
            transform.DOLocalRotate(originalRotation.eulerAngles, pulseRotationDuration).SetEase(Ease.InOutQuad).SetId("OriginalRotation");
            yield return new WaitForSeconds(pulseRotationDuration);

            if (pulseRotation)
                goto RotationPulse;
            else
                rotating = false;
        }
    }

    public void KillPulse(int pulseIdentifier)
    {
        StopCoroutine(Pulse(pulseIdentifier));
        switch (pulseIdentifier)
        {
            case 1:
                DOTween.Kill("FadeIn");
                DOTween.Kill("FadeOut");
                break;
            case 2:
                DOTween.Kill("NewScale");
                DOTween.Kill("OriginalScale");
                break;
            case 3:
                DOTween.Kill("NewPosition");
                DOTween.Kill("OriginalPosition");
                break;
            case 4:
                DOTween.Kill("NewRotation");
                DOTween.Kill("OriginalRotation");
                break;
        }
    }

    #endregion
}
