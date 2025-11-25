using System;
using System.Collections;
using Devhouse.Tools.Coroutines.TaskRoutines;
using Sirenix.OdinInspector;
using UnityEngine;

public class TipOver : MonoBehaviour
{
    #region Variables

    [SerializeField]
    private float heightOffset = 1.5f; 
    
    [SerializeField]
    private float tipDuration = 0.5f;
    
    [SerializeField]
    private Vector3 tipDirectionOffset;
    
    [SerializeField, ReadOnly]
    private Vector3 originalPos;
    
    [SerializeField, ReadOnly]
    private Quaternion originalRot;

    #endregion
    #region Unity Methods

    private void Start()
    {
        originalPos = transform.position;
        originalRot = transform.rotation;
    }

    #endregion
    #region Core Methods

    [Button("Tip Over")]
    public void TipOverObject(bool usePushDirection, Vector3 pushDirection)
    {
        pushDirection.y = 0;
        pushDirection.Normalize();

        Quaternion tipRotation;
        
        if(usePushDirection)
            tipRotation = Quaternion.LookRotation(pushDirection) * Quaternion.Euler(tipDirectionOffset);
        else
            tipRotation = Quaternion.Euler(tipDirectionOffset);
        
        Vector3 ogPos = transform.position;
        Vector3 liftedPos = ogPos + Vector3.up * heightOffset;

        TaskRoutine.Start(SmoothTipOver(tipRotation, liftedPos));
    }

    private IEnumerator SmoothTipOver(Quaternion targetRotation, Vector3 liftedPosition)
    {
        float elapsed = 0f;

        Quaternion initialRotation = transform.rotation;
        Vector3 initialPosition = transform.position;

        while (elapsed < tipDuration)
        {
            float t = elapsed / tipDuration;
            transform.rotation = Quaternion.Slerp(initialRotation, targetRotation, t);
            transform.position = Vector3.Lerp(initialPosition, liftedPosition, t);

            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.rotation = targetRotation;
        transform.position = liftedPosition;
    }

    [Button("Reset Object")]
    public void ResetObject()
    {
        transform.position = originalPos;
        transform.rotation = originalRot;
    }

    #endregion
    #region Helpers

    

    #endregion
}
