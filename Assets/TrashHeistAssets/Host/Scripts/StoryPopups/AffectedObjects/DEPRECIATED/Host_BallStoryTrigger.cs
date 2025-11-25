using System.Collections;

using UnityEngine;
using Unity.Cinemachine;

using Sirenix.OdinInspector;

using Devhouse.Tools.Coroutines.TaskRoutines;
using SomethingSpecial.TrashHeist;

public class Host_BallStoryTrigger : Host_StoryPopupTrigger
{
    #region Variables

    [Title("Ball Trigger Settings")] 
    
    [SerializeField]
    private float triggerCamDelay;

    [SerializeField] 
    private Collider groupCollider;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float ballKnockOverDelay;

    [SerializeField, FoldoutGroup("Timings")]
    private float postTipDelay;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float boyInterestedDelay;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float boyTimeToShowAlert;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float boyWalkToBallDuration;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float boyTimeToKneel;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float preBoyWalkToDogDelay;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float boyWalkToDogDuration;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float endHoldDuration;
    
    [SerializeField, FoldoutGroup("Timings")] 
    private float resumeMoveDelay;
    
    [SerializeField, FoldoutGroup("Box")] 
    private Collider boxCollider;
    
    [SerializeField, FoldoutGroup("Box")]
    private TipOver boxTip;
    
    [SerializeField, FoldoutGroup("Ball")]
    private Animator ballAnimator;
    
    [SerializeField, FoldoutGroup("Ball")]
    private string ballFallStateName;

    [SerializeField, FoldoutGroup("Ball")] 
    private GameObject ballVisual;

    [SerializeField, FoldoutGroup("Boy")] 
    private CinemachineCamera boyBallCamera;
    
    [SerializeField, FoldoutGroup("Boy")] 
    private Host_StoryKid boy;
    
    [SerializeField, FoldoutGroup("Dog")] 
    private CinemachineCamera dogBallCamera;
    
    [SerializeField, FoldoutGroup("Dog")] 
    private Host_StoryDog dog;
    
    [Title("Ball Trigger Preview")]
    
    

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

        boyBallCamera.Lens.NearClipPlane = -100;
        Host_CameraController.Instance.SwitchCameraPriority(boyBallCamera);
        
        TaskRoutine.Start(HandleEffect);
    }

    public IEnumerator HandleEffect()
    {
        boy.HandleWarpToBallStart(dog.gameObject);
        
        yield return new WaitForSeconds(ballKnockOverDelay);
        
        //tip stuff over
        TipBoxAndBallOver(Vector3.zero);
        
        //delay
        yield return new WaitForSeconds(postTipDelay);
        
        dog.StopBarking();

        groupCollider.enabled = false;
        boxCollider.enabled = true;
        
        //boy notice ball
        //boy.ShowExclamationMark(boyTimeToShowAlert);
        
        //delay
        yield return new WaitForSeconds(boyInterestedDelay);
        
        //boy walk to ball
        boy.WalkToBall();
        
        //delay
        yield return new WaitForSeconds(boyWalkToBallDuration);
        
        //boy kneel
        boy.KneelDown();
        
        //delay
        yield return new WaitForSeconds(boyTimeToKneel);
        
        //turn ball off
        //ballVisual.SetActive(false);
        
        //boy stand up
        //boy.StandUp();
        
        //delay
        //yield return new WaitForSeconds(boyTimeToKneel);

        //TaskRoutine.Start(PostPopupActions);
        
        yield return new WaitForSeconds(endHoldDuration);
        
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
    
    [Button("Tip Over")]
    public void TipBoxAndBallOver(Vector3 pushDirection)
    {
        boxTip.TipOverObject(false, pushDirection);
        ballAnimator.Play(ballFallStateName);
    }

    public IEnumerator PostPopupActions()
    {
        //delay
        yield return new WaitForSeconds(preBoyWalkToDogDelay);
        
        //walk to dog
        boy.WalkToDog();
        
        //delay
        yield return new WaitForSeconds(boyWalkToDogDuration);
        
        //kneel
        boy.KneelDown();
    }

    #endregion

    #region Helpers



    #endregion
}
