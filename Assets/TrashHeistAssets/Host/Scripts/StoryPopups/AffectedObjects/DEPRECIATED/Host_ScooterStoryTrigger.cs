using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using Unity.Cinemachine;

using Sirenix.OdinInspector;

using Devhouse.Tools.Coroutines.TaskRoutines;
using SomethingSpecial.TrashHeist;

public class Host_ScooterStoryTrigger : Host_StoryPopupTrigger
{
    #region Variables

    [Title("Scooter Trigger Settings")] 
    
    [SerializeField] 
    private Collider groupCollider;

    [SerializeField] 
    private float resumeMoveDelay;
    
    [SerializeField, FoldoutGroup("Trash")]
    private List<Host_InteractableTrash> trashCans;

    [SerializeField, FoldoutGroup("Scooter")] 
    private Transform tipFromPoint;

    [SerializeField, FoldoutGroup("Scooter")]
    private CinemachineCamera scooterTipCamera;
    
    [SerializeField, FoldoutGroup("Scooter")]
    private Vector3 tippedOverRotation;
    
    [SerializeField, FoldoutGroup("Scooter")] 
    private Collider scooterCollider;
    
    [SerializeField, FoldoutGroup("Scooter")]
    private float triggerCamDelay;
    
    [SerializeField, FoldoutGroup("Scooter")]
    private float tipOverDelay;
    
    [SerializeField, FoldoutGroup("Scooter")]
    private float postTipDelay;
    
    [SerializeField, FoldoutGroup("Dog")]
    private Host_StoryDog dog;
    
    [SerializeField, FoldoutGroup("Dog")]
    private CinemachineCamera dogBarkCamera;
    
    [SerializeField, FoldoutGroup("Dog")]
    private float postBarkDelay;
    
    [SerializeField, FoldoutGroup("Boy")]
    private float startWalkDelay;
    
    [SerializeField, FoldoutGroup("Boy")]
    private float timeToShowQuestionMark;
    
    [SerializeField, FoldoutGroup("Boy")] 
    private Host_StoryKid boy;
    
    [Title("Scooter Trigger Preview")]
    
    

    #endregion
    #region Unity Methods

    

    #endregion
    #region Core Methods

    [Button("Trigger Story")]
    public override bool TryTriggerStoryPopup(Host_SpawnedAnimal animalTriggering)
    {
        if (!base.TryTriggerStoryPopup(animalTriggering))
            return false;
        
        if (animalTriggering)
        {
            triggeringAnimal = animalTriggering;
            animalTriggering.SetInStoryPopup(true, stopAnimalMovementOnTrigger);
        }

        TaskRoutine.Start(WaitToStartEffect);

        return true;
    }
    
    private IEnumerator WaitToStartEffect()
    {
        yield return new WaitForSecondsRealtime(triggerCamDelay);

        scooterTipCamera.Lens.NearClipPlane = -100;
        Host_CameraController.Instance.SwitchCameraPriority(scooterTipCamera);
        
        yield return new WaitForSecondsRealtime(tipOverDelay);
        
        TaskRoutine.Start(HandleEffect);
    }

    public IEnumerator HandleEffect()
    {
        groupCollider.enabled = false;
        scooterCollider.enabled = true;
        
        foreach (Host_InteractableTrash trash in trashCans)
        {
            trash.TipTrashOver(trash.transform.position - transform.position);
        }
        
        TipScooterOver(transform.position - tipFromPoint.position);
        
        yield return new WaitForSecondsRealtime(postTipDelay);
        
        dogBarkCamera.Lens.NearClipPlane = -100;
        Host_CameraController.Instance.SwitchCameraPriority(dogBarkCamera);
        
        dog.StartBarking();
        
        yield return new WaitForSecondsRealtime(postBarkDelay);
        
        dog.StopBarkEffect();
        
        TaskRoutine.Start(HandleBoyWalk);
        
        Host_AnimalSpawner.Instance.FadePlayerNames(true);

        if (triggeringAnimal)
        {
            Host_CameraController.Instance.CameraFollowTarget(triggeringAnimal.gameObject);
            yield return new WaitForSecondsRealtime(resumeMoveDelay);
            triggeringAnimal.SetInStoryPopup(false, true);
        }
        else
            Host_CameraController.Instance.GoToDefaultCamera();
    }
    
    public void TipScooterOver(Vector3 pushDirection)
    {
        pushDirection.y = 0;
        pushDirection.Normalize();

        Quaternion tipRotation = Quaternion.Euler(tippedOverRotation);

        float heightOffset = 1.5f; 
        Vector3 originalPos = transform.position;
        Vector3 liftedPos = originalPos;

        TaskRoutine.Start(SmoothTipOver(tipRotation, liftedPos));
    }

    private IEnumerator SmoothTipOver(Quaternion targetRotation, Vector3 liftedPosition)
    {
        float duration = 0.5f;
        float elapsed = 0f;

        Quaternion initialRotation = transform.rotation;
        Vector3 initialPosition = transform.position;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            transform.rotation = Quaternion.Slerp(initialRotation, targetRotation, t);
            transform.position = Vector3.Lerp(initialPosition, liftedPosition, t);

            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.rotation = targetRotation;
        transform.position = liftedPosition;
    }

    private IEnumerator HandleBoyWalk()
    {
        yield return new WaitForSecondsRealtime(startWalkDelay);
        
        boy.ShowQuestionMark(timeToShowQuestionMark);
        boy.WalkToScooterAndDog();
    }

    #endregion
    #region Helpers

    

    #endregion
}
