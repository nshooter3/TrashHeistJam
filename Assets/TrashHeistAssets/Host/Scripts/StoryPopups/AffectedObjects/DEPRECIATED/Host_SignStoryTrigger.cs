using System.Collections;

using UnityEngine;
using Unity.Cinemachine;

using Sirenix.OdinInspector;

using Devhouse.Tools.Coroutines.TaskRoutines;
using SomethingSpecial.TrashHeist;

public class Host_SignStoryTrigger : Host_StoryPopupTrigger
{
    #region Variables

    [Title("Sign Trigger Settings")] 
        
    [SerializeField]
    private float triggerCamDelay;
    
    [SerializeField] 
    private float resumeMoveDelay;
    
    [SerializeField, FoldoutGroup("Boy")]
    private float triggerWalkDelay;
    
    [SerializeField, FoldoutGroup("Boy")]
    private float timeToShowAlert;

    [SerializeField, FoldoutGroup("Boy")] 
    private CinemachineCamera boyWalkCamera;
    
    [SerializeField, FoldoutGroup("Boy")] 
    private Host_StoryKid boy;

    [SerializeField, FoldoutGroup("Boy")] 
    private float boyWalkDuration;
    
    [SerializeField, FoldoutGroup("Boy")] 
    private float postWalkDelay;
    
    [SerializeField, FoldoutGroup("Sign")]
    private float signGreenDelay;
    
    [SerializeField, FoldoutGroup("Sign")]
    private float signRedDelay;
    
    [SerializeField, FoldoutGroup("Sign")] 
    private GameObject redSignLight;
    
    [Title("Sign Trigger Preview")]
    
    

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

        TaskRoutine.Start(WaitToSwitchLight);
        TaskRoutine.Start(WaitToStartEffect);

        return true;
    }
    
    private IEnumerator WaitToStartEffect()
    {
        yield return new WaitForSecondsRealtime(triggerCamDelay);

        boyWalkCamera.Lens.NearClipPlane = -100;
        Host_CameraController.Instance.SwitchCameraPriority(boyWalkCamera);     //CameraFollowTarget(boyObj);
        
        yield return new WaitForSecondsRealtime(triggerWalkDelay);
        
        HandleEffect();
    }

    private IEnumerator WaitToSwitchLight()
    {
        yield return new WaitForSecondsRealtime(signGreenDelay);
        
        redSignLight.SetActive(false);
        
        boy.ShowExclamationMark(timeToShowAlert);
        
        yield return new WaitForSecondsRealtime(signRedDelay);
        
        redSignLight.SetActive(true);
    }

    public void HandleEffect()
    {
        boy.WalkAcrossSidewalk();
        TaskRoutine.Start(WaitToResumeRound);
    }

    private IEnumerator WaitToResumeRound()
    {
        //wait until boy is done
        yield return new WaitForSecondsRealtime(boyWalkDuration);
        
        yield return new WaitForSecondsRealtime(postWalkDelay);
        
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

    #endregion
    #region Helpers

    

    #endregion
}
