using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Sirenix.OdinInspector;

[RequireComponent(typeof(RectTransform))]
public class PulseRectAnimator : MonoBehaviour
{
    #region Variables
    [Title("Settings")]    
    [SerializeField] private bool pulseAlpha;
    [SerializeField, ShowIf(nameof(pulseAlpha))] private float pulseAlphaAmount = 0.1f;
    [SerializeField, ShowIf(nameof(pulseAlpha))] private float pulseAlphaDuration = 3f;
    [SerializeField, ShowIf(nameof(pulseAlpha))] private float pulseAlphadelay = 0f;


    [SerializeField] private bool pulseScale;
    [SerializeField, ShowIf(nameof(pulseScale))] private float pulseScaleAmount = 0.25f;
    [SerializeField, ShowIf(nameof(pulseScale))] private float pulseScaleDuration = 3f;
    [SerializeField, ShowIf(nameof(pulseScale))] private float pulseScaleDelay = 0f;

    [SerializeField] private bool pulsePosition;
    [SerializeField, ShowIf(nameof(pulsePosition))] private Vector2 pulsePositionAmount = new Vector2(0, -10);
    [SerializeField, ShowIf(nameof(pulsePosition))] private float pulsePositionDuration = 3f;
    [SerializeField, ShowIf(nameof(pulsePosition))] private float pulsePositionDelay = 0f;


    [SerializeField] private bool pulseRotation;
    [SerializeField, ShowIf(nameof(pulseRotation))] private float pulseRotationAmount = 45f;
    [SerializeField, ShowIf(nameof(pulseRotation))] private float pulseRotationDuration = 3f;
    [SerializeField, ShowIf(nameof(pulseRotation))] private float pulseRotationDelay = 0f;

    [Title("Previews")]
    [SerializeField, ReadOnly] private Vector3 originalScale;
    [SerializeField, ReadOnly] private Vector2 originalAnchoredPosition;
    [SerializeField, ReadOnly] private Quaternion originalRotation;
    [SerializeField, ReadOnly] private float originalAlpha;

    private RectTransform rectTransform;
    private Graphic graphic;
    private CanvasGroup canvasGroup;
    #endregion

    #region Unity Methods
    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        graphic = GetComponent<Graphic>();
        canvasGroup = GetComponent<CanvasGroup>();
        originalScale = rectTransform.localScale;
        originalAnchoredPosition = rectTransform.anchoredPosition;
        originalRotation = rectTransform.localRotation;
    }

    private void Start()
    {
        if (canvasGroup != null)
            originalAlpha = canvasGroup.alpha;
        else if (graphic != null)
            originalAlpha = graphic.color.a;
    }

    private void OnEnable()
    {
        StartPulses();
    }

    private void OnDisable()
    {
        StopPulses();
    }
    #endregion

    #region Control Methods
    [Button("Start Pulse")]
    public void StartPulses()
    {
        if (pulseAlpha)    DoAlphaPulse();
        if (pulseScale)    DoScalePulse();
        if (pulsePosition) DoPositionPulse();
        if (pulseRotation) DoRotationPulse();
    }

    [Button("Stop Pulse")]
    public void StopPulses()
    {
        // Kill any ongoing tweens
        rectTransform.DOKill();
        graphic?.DOKill();
        canvasGroup?.DOKill();

        // Reset to original values
        rectTransform.localScale = originalScale;
        rectTransform.anchoredPosition = originalAnchoredPosition;
        rectTransform.localRotation = originalRotation;

        if (canvasGroup != null)
            canvasGroup.alpha = originalAlpha;
        else if (graphic != null)
        {
            var clr = graphic.color;
            clr.a = originalAlpha;
            graphic.color = clr;
        }
    }
    #endregion

    #region Pulse Methods
    private void DoAlphaPulse()
    {
        if (canvasGroup != null)
        {
            canvasGroup
                .DOFade(pulseAlphaAmount, pulseAlphaDuration)
                .SetEase(Ease.InOutQuad)
                .SetLoops(-1, LoopType.Yoyo).SetDelay(pulseAlphadelay);
        }
        else if (graphic != null)
        {
            graphic
                .DOFade(pulseAlphaAmount, pulseAlphaDuration)
                .SetEase(Ease.InOutQuad)
                .SetLoops(-1, LoopType.Yoyo).SetDelay(pulseAlphadelay);
        }
    }

    private void DoScalePulse()
    {
        Vector3 targetScale = originalScale * pulseScaleAmount;

        rectTransform
            .DOScale(targetScale, pulseScaleDuration)
            .SetEase(Ease.InOutQuad)
            .SetLoops(-1, LoopType.Yoyo).SetDelay(pulseScaleDelay);
    }

    private void DoPositionPulse()
    {
        Vector2 targetPos = originalAnchoredPosition + pulsePositionAmount;
        rectTransform
            .DOAnchorPos(targetPos, pulsePositionDuration)
            .SetEase(Ease.InOutQuad)
            .SetLoops(-1, LoopType.Yoyo).SetDelay(pulsePositionDelay);
    }

    private void DoRotationPulse()
    {
        Vector3 targetEuler = originalRotation.eulerAngles + Vector3.forward * pulseRotationAmount;
        rectTransform
            .DOLocalRotate(targetEuler, pulseRotationDuration)
            .SetEase(Ease.InOutQuad)
            .SetLoops(-1, LoopType.Yoyo).SetDelay(pulseRotationDelay);
    }
    #endregion
}
