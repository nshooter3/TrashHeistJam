using System;
using System.Collections;
using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.Profiles.Color;
using DG.Tweening;
using Quantum;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using ReadOnlyAttribute = Sirenix.OdinInspector.ReadOnlyAttribute;
using UnityEngine.UI;

public class Host_WorldStar : MonoBehaviour
{
    #region Variables
    [SerializeField]
    public Transform starVisual;

    [SerializeField, FoldoutGroup("Bob")] 
    private bool bobOnStart;
    
    [SerializeField, FoldoutGroup("Bob")] 
    private float bobDistance = 1;
    
    [SerializeField, FoldoutGroup("Bob")] 
    private float bobDuration = 1;
    
    [SerializeField, FoldoutGroup("Bob")] 
    private Ease bobEase = Ease.InOutQuad;
    
    [SerializeField, FoldoutGroup("Spin")] 
    private bool spinOnStart;
    
    [SerializeField, FoldoutGroup("Spin")]
    private float stationaryRotationSpeed = 100;
    
    [SerializeField, FoldoutGroup("Spin")]
    private float movingRotationSpeed = 500;
    
    [SerializeField, FoldoutGroup("Spin")] 
    private Ease spinEase = Ease.Linear;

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
    private Tween bobTween;
    
    [ReadOnly] 
    private Tween spinTween;
    
    [ReadOnly] 
    private Tween scaleTween;

    [ReadOnly] 
    private Vector3 startPos;
    
    [ReadOnly] 
    private Quaternion startRot;
    
    [ReadOnly] 
    private Vector3 startScale;

    public float ParabolaTime => parabolaMoveDuration;

    public bool isAnimationFinished;

    public event Action OnLanded;
    public void SetArcHeight(float h) => arcHeight = h;

    #endregion

    #region Unity Methods

    private void Start()
    {
        startPos = transform.position;
        startRot = transform.rotation;
        startScale = transform.localScale;
        
        if(bobOnStart)
            StartBob();
        
        if(spinOnStart)
            StartSpin(stationaryRotationSpeed);
    }

    #endregion

    #region Core Methods
    
    [Button("Reset"), FoldoutGroup("Debug Functions")]
    public void ResetStar()
    {
        transform.position = startPos;
        transform.rotation = startRot;
        transform.localScale = startScale;

        if (bobOnStart)
            StartBob();
        
        if(spinOnStart)
            StartSpin(stationaryRotationSpeed);
    }

    [Button("Move To Location"), FoldoutGroup("Debug Functions")]
    public void MoveToLocation(Vector3 location)
    {
        MoveInParabolicArc(location);
    }
    
    [Button("Move To Object"), FoldoutGroup("Debug Functions")]
    public void MoveToObject(GameObject obj, float? customScaleMultiplier = null)
    {
        float multiplier = customScaleMultiplier ?? 1f;
        MoveInParabolicArc(obj.transform.position, multiplier);
    }

    public void MoveInParabolicArc(Vector3 end, float scaleMultiplier = 1f, bool keepVisibleAtEnd = false)
    {
        StartBob();
        StopSpin();
        StartSpin(movingRotationSpeed);
        StopParabolicMove();

        isAnimationFinished = false;

        Vector3 startPos = starVisual.transform.position;
        Vector3 startScale = starVisual.localScale;
        Vector3 peakScale = startScale * 2.5f * scaleMultiplier;

        float duration = parabolaMoveDuration;

        parabolaTween = DOTween.To(() => 0f, t =>
        {
            Vector3 flatPos = Vector3.Lerp(startPos, end, t);
            float arc = 4f * arcHeight * t * (1f - t);
            flatPos.y = Mathf.Lerp(startPos.y, end.y, t) + arc;
            starVisual.transform.position = flatPos;

            if (t <= 0.5f)
            {
                float scaleT = t / 0.5f;
                starVisual.localScale = Vector3.Lerp(startScale, peakScale, scaleT);
            }
            else
            {
                float scaleT = (t - 0.5f) / 0.5f;
                var targetEndScale = keepVisibleAtEnd ? startScale : Vector3.zero;
                starVisual.localScale = Vector3.Lerp(peakScale, targetEndScale, scaleT);
            }

        }, 1f, duration)
        .SetEase(parabolaEase)
        .OnComplete(() =>
        {
            StopParabolicMove();
            StopSpin();
            StopBob();

            // If we keep it visible, revert to idle motions so it feels alive.
            if (keepVisibleAtEnd)
            {
                if (spinOnStart) StartSpin(stationaryRotationSpeed);
                //if (bobOnStart) StartBob();
            }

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

    private void ParabolaEnd()
    {
        StopParabolicMove();
        StopSpin();
    }

    #endregion

    #region Helpers

    [Button("Start Bob"), FoldoutGroup("Debug Functions")]
    private void StartBob()
    {
        StopBob();

        Vector3 upPos = transform.localPosition + Vector3.up * bobDistance;

        bobTween = transform.DOLocalMoveY(upPos.y, bobDuration)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(bobEase);
    }

    [Button("Stop Bob"), FoldoutGroup("Debug Functions")]
    private void StopBob()
    {
        if (bobTween != null && bobTween.IsActive())
            bobTween.Kill();
    }

    [Button("Start Spin"), FoldoutGroup("Debug Functions")]
    private void StartSpin(float rotationSpeed)
    {
        StopSpin();

        spinTween = transform.DORotate(
                new Vector3(0, 360, 0),
                360f / rotationSpeed,
                RotateMode.FastBeyond360
            )
            .SetEase(spinEase)
            .SetLoops(-1);
    }

    [Button("Stop Spin"), FoldoutGroup("Debug Functions")]
    private void StopSpin()
    {
        if (spinTween != null && spinTween.IsActive())
            spinTween.Kill();
    }

    #endregion
}
