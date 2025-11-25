using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Sirenix.OdinInspector;

[RequireComponent(typeof(RectTransform))]
public class PhonePulseAnimator : MonoBehaviour
{
    #region Variables
    [Title("Settings")]
    [SerializeField] private float pulseRotationAmount = 25f;
    [SerializeField] private float pulseRotationDuration = 0.3f;
    [SerializeField] private float pulseInterval = 5f;

    private RectTransform rectTransform;
    private Quaternion originalRotation;
    private Sequence rotationSequence;
    #endregion

    #region Unity Methods
    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        originalRotation = rectTransform.localRotation;
    }

    private void OnEnable()
    {
        StartRotationPulse();
    }

    private void OnDisable()
    {
        StopRotationPulse();
    }

    private void StartRotationPulse()
    {
        rotationSequence = DOTween.Sequence();

        Vector3 rotateRight = originalRotation.eulerAngles + Vector3.forward * pulseRotationAmount;
        Vector3 rotateLeft = originalRotation.eulerAngles - Vector3.forward * pulseRotationAmount;
        Vector3 reset = originalRotation.eulerAngles;

        // simulate a "buzz" — quick left-right-left-right shake
        int buzzCount = 4;

        // divide total time over buzzes
        float singleShakeDuration = pulseRotationDuration / (buzzCount * 2f); 

        for (int i = 0; i < buzzCount; i++)
        {
            rotationSequence
                .Append(rectTransform.DOLocalRotate(rotateRight, singleShakeDuration).SetEase(Ease.InOutSine))
                .Append(rectTransform.DOLocalRotate(rotateLeft, singleShakeDuration).SetEase(Ease.InOutSine));
        }

        rotationSequence
            .Append(rectTransform.DOLocalRotate(reset, singleShakeDuration).SetEase(Ease.InOutSine))
            .AppendInterval(pulseInterval)
            .SetLoops(-1);
    }

    private void StopRotationPulse()
    {
        if (rotationSequence != null && rotationSequence.IsActive())
        {
            rotationSequence.Kill();
        }

        rectTransform.localRotation = originalRotation;
    }
    #endregion
}
