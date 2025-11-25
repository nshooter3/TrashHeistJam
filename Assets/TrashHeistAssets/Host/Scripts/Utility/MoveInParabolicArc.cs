using DG.Tweening;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using UnityEngine;

public class MoveInParabolicArc : MonoBehaviour
{
    [SerializeField, FoldoutGroup("Parabola")]
    private float parabolaMoveDuration = 1.25f;

    [SerializeField, FoldoutGroup("Parabola")]
    private Ease parabolaEase = Ease.InOutQuad;

    [SerializeField, FoldoutGroup("Parabola")]
    private float arcHeight = 10;

    [SerializeField, FoldoutGroup("Scale")]
    private Ease scaleEase = Ease.InOutQuad;

    [ReadOnly]
    private Tween parabolaTween;

    [ReadOnly]
    private Tween scaleTween;

    public float ParabolaTime => parabolaMoveDuration;

    public bool isAnimationFinished;

    public event Action OnLanded;

    [Header("Override Positions")]
    public Transform objectToScale;
    public Transform objectToMove;
    public bool keepVisibleAtEnd;

    public void SetArcHeight(float h) => arcHeight = h;

    public void AnimateInArc(
    Transform objectToScale,
    Transform objectToMove,
    Vector3 endPos,
    float scaleMultiplier = 1f,
    bool keepVisibleAtEnd = false)
    {
        StopParabolicMove();
        isAnimationFinished = false;

        // Movement setup
        Vector3 startPos = objectToMove.position;
        float duration = parabolaMoveDuration;

        // Scale setup
        Vector3 originalScale = objectToScale.localScale;      // whatever it was before
        Vector3 beginScale = Vector3.zero;                  // start from 0
        Vector3 peakScale = originalScale * 2.5f * scaleMultiplier;
        Vector3 endScale = keepVisibleAtEnd ? originalScale : Vector3.zero;

        // Ensure we actually start at zero scale
        objectToScale.localScale = beginScale;

        parabolaTween = DOTween.To(() => 0f, t =>
        {
            // Position along a parabola
            Vector3 flatPos = Vector3.Lerp(startPos, endPos, t);
            float arc = 4f * arcHeight * t * (1f - t); // parabola with peak at t=0.5
            flatPos.y = Mathf.Lerp(startPos.y, endPos.y, t) + arc;
            objectToMove.position = flatPos;

            // Scale: 0 -> peak (first half), peak -> end (second half)
            if (t <= 0.5f)
            {
                float scaleT = t / 0.5f; // 0..1
                objectToScale.localScale = Vector3.Lerp(beginScale, peakScale, scaleT);
            }
            else
            {
                float scaleT = (t - 0.5f) / 0.5f; // 0..1
                objectToScale.localScale = Vector3.Lerp(peakScale, endScale, scaleT);
            }

        }, 1f, duration)
        .SetEase(parabolaEase)
        .OnComplete(() =>
        {
            StopParabolicMove();
            isAnimationFinished = true;
            OnLanded?.Invoke();
        });
    }
    public void StopParabolicMove()
    {
        if (parabolaTween != null && parabolaTween.IsActive())
            parabolaTween.Kill();

        if (scaleTween != null && scaleTween.IsActive())
            scaleTween.Kill();
    }
}
