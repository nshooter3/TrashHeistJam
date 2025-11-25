using UnityEngine;
using DG.Tweening;

public class ScaleDownAndDisable : MonoBehaviour
{
    [Header("Timings")]
    [Tooltip("Duration of the final scale-down animation.")]
    [SerializeField] private float scaleDownDuration = 0.5f;

    [Tooltip("Duration of the initial punch scale before shrinking.")]
    [SerializeField] private float punchDuration = 0.2f;

    [Header("Effect Strength")]
    [Tooltip("How much larger the object briefly scales before shrinking.")]
    [SerializeField] private float punchAmount = 0.2f;

    [Tooltip("Ease used for the final scale down.")]
    [SerializeField] private Ease scaleDownEase = Ease.InOutQuad;

    private Vector3 _originalScale;
    private Tween _currentTween;

    void Awake()
    {
        _originalScale = transform.localScale;
    }

    /// <summary>
    /// Plays the punch scale, then scales down and disables the object.
    /// </summary>
    public void PlayScaleDownAndDisable()
    {
        if (_currentTween != null && _currentTween.IsActive())
            _currentTween.Kill();

        transform.localScale = _originalScale;

        Sequence seq = DOTween.Sequence();

        if (punchAmount > 0 && punchDuration > 0)
        {
            Vector3 punchTarget = _originalScale * (1f + punchAmount);
            seq.Append(transform.DOScale(punchTarget, punchDuration).SetEase(Ease.OutQuad));
        }

        seq.Append(transform.DOScale(Vector3.zero, scaleDownDuration).SetEase(scaleDownEase))
           .OnComplete(() =>
           {
               gameObject.SetActive(false);
               transform.localScale = _originalScale; // reset for next use
           });

        _currentTween = seq;
    }
}
