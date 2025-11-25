using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.AI;
using Unity.Cinemachine;

using Sirenix.OdinInspector;

using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.DataStructures;

public class Host_MovingDay_StoryBeatOne_Director : StoryBeatDirector
{
    #region Variables

    [Title("General")] 
    public Host_LevelStoryBeatTracker levelBeatTracker;
    public THStoryPopups thisStoryPopup;

    [Title("Camera")] 
    public CinemachineCamera beatOneCamera;
    
    [Title("Story Kid")]
    public NavMeshAgent storyKid;
    public Transform storyKidEmotePosition;
    public float speedToToy;
    public float distanceFromToyToStop;
    public Animator storyKidAnimator;
    public SerializedDictionary<KidAnimations, KidAnimationSettings> kidAnimationStates;
    public GameObject kidHandAttachPoint;
    public SerializedDictionary<KidWaypointLists, KidWaypointSettings> kidWaypoints;
    
    [Title("VFX")]
    public SerializedDictionary<VFXEmotions, EmotionSettings> emotionVFX;
    
    [Title("Toy")]
    public Rigidbody toyRB;
    public Vector3 toyLaunchForce;
    public float timeForToyToHitFloor;
    public Vector3 toyHandAttachOffset;

    [Title("Bedroom Doors")] 
    public List<Host_InteractableDoor> bedroomDoors;
    public float delayToCloseRoomDoor;

    [Title("Animal Movement")] 
    public bool stopAnimalMovementOnTrigger;
    public float resumeMoveDelay;
    
    private Host_SpawnedAnimal triggeringAnimal;

    private bool hasTriggered;
    
    #endregion
    #region Unity Methods
    
    private void Start()
    {
        BuildCommandList();
    }
    
    #endregion
    #region Core Methods

    protected override void BuildCommandList()
    {
        CommandList = new();
        
        //change to beat 1 camera
        CommandList.Add(new ChangeCameraCommand(beatOneCamera));
        
        //delay
        CommandList.Add(new DelayCommand(1.5f));
        
        //launch toy
        CommandList.Add(new LaunchObjectCommand(toyRB, toyLaunchForce, timeForToyToHitFloor, false));
        
        //delay
        CommandList.Add(new DelayCommand(timeForToyToHitFloor * 0.5f));
        
        //give boy interested or excited emote
        if(emotionVFX.TryGetValue(VFXEmotions.Excited, out EmotionSettings excitedSettings))
            CommandList.Add(new DisplayVFXCommand(excitedSettings.vfxPrefab, storyKidEmotePosition, storyKidEmotePosition, excitedSettings.timeToShow, false));
        
        //boy walk animation
        if(kidAnimationStates.TryGetValue(KidAnimations.Walking, out KidAnimationSettings walkSettings))
            CommandList.Add(new PlayAnimationCommand(storyKidAnimator, walkSettings.stateName, walkSettings.timeToTransition, false));
        
        //boy walk to toy
        CommandList.Add(new NavMoveToObjectCommand(storyKid, toyRB.gameObject, speedToToy, distanceFromToyToStop, true));
        
        //testing idle between walk and kneel
        if(kidAnimationStates.TryGetValue(KidAnimations.Idle, out KidAnimationSettings idleSettings))
            CommandList.Add(new PlayAnimationCommand(storyKidAnimator, idleSettings.stateName, idleSettings.timeToTransition, true));
        
        //kneel down?
        if(kidAnimationStates.TryGetValue(KidAnimations.Kneeling, out KidAnimationSettings kneelSettings))
            CommandList.Add(new PlayAnimationCommand(storyKidAnimator, kneelSettings.stateName, kneelSettings.timeToTransition, true));
            
        //boy pickup toy
        CommandList.Add(new ReParentObjectCommand(toyRB.gameObject, kidHandAttachPoint, toyHandAttachOffset, Vector3.zero));
        
        //give boy love emote
        if(emotionVFX.TryGetValue(VFXEmotions.Love, out EmotionSettings loveSettings))
            CommandList.Add(new DisplayVFXCommand(loveSettings.vfxPrefab, storyKidEmotePosition, storyKidEmotePosition, loveSettings.timeToShow, false));
        
        //boy stand up
        if(kidAnimationStates.TryGetValue(KidAnimations.StandUp, out KidAnimationSettings standSettings))
            CommandList.Add(new PlayAnimationCommand(storyKidAnimator, standSettings.stateName, standSettings.timeToTransition, true));
        
        //boy walk animation
        if(walkSettings != null)
            CommandList.Add(new PlayAnimationCommand(storyKidAnimator, walkSettings.stateName, walkSettings.timeToTransition, false));
        
        //boy walk to room and idle
        if (kidWaypoints.TryGetValue(KidWaypointLists.ToRoom, out KidWaypointSettings toRoomSettings) &&
            kidAnimationStates.TryGetValue(KidAnimations.Hug, out KidAnimationSettings hugSettings) && 
            loveSettings != null)
            CommandList.Add(
                new NavMoveObjectCommand(storyKid, toRoomSettings.waypoints, toRoomSettings.speed, toRoomSettings.stoppingDistance, false,
                new List<ITHCommand>
                {
                    new PlayAnimationCommand(storyKidAnimator, hugSettings.stateName, hugSettings.timeToTransition, false),
                    //new DisplayVFXCommand(loveSettings.vfxPrefab, storyKidEmotePosition, storyKidEmotePosition, loveSettings.timeToShow, false)
                }));
        
        //dont wait for end walk and delay here?
        CommandList.Add(new DelayCommand(delayToCloseRoomDoor));
            
        //close door once in room
        CommandList.Add(new SetDoorsCommand(bedroomDoors, false));
        
        //wait to end
        CommandList.Add(new DelayCommand(3f));
    }

    //triggered by hitting wall with toy on shelf
    [Button("Trigger Story Beat")]
    public override void TriggerStoryBeat(Host_SpawnedAnimal animalTriggering)
    {
        if (!levelBeatTracker.CanPlayPopup(thisStoryPopup))
            return;
        
        if (hasTriggered)
            return;
        
        hasTriggered = true;
        
        levelBeatTracker.PlayPopup();
        
        //stop animal movement
        if (animalTriggering)
        {
            Debug.Log($"Stopping Animal Movement");
            
            triggeringAnimal = animalTriggering;
            animalTriggering.SetInStoryPopup(true, stopAnimalMovementOnTrigger);
        }
        
        Debug.Log($"Running Command List");
                                            //resume animal movement
        TaskRoutine.Start(RunCommandList()).OnFinish(() => TaskRoutine.Start(ResumeAnimalMovement));
    }

    public IEnumerator ResumeAnimalMovement()
    {
        levelBeatTracker.PlayedPopup(thisStoryPopup);
        
        Debug.Log($"Resuming Animal Movement");
        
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
}