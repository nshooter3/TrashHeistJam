using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.AI;
using Unity.Cinemachine;

using Sirenix.OdinInspector;

using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.DataStructures;

public class Host_MovingDay_StoryBeatTwo_Director : StoryBeatDirector
{
    #region Variables
    
    [Title("General")] 
    public Host_LevelStoryBeatTracker levelBeatTracker;
    public THStoryPopups thisStoryPopup;

    [Title("Camera")] 
    public CinemachineCamera beatTwoCamera;
    
    [Title("Story Kid")]
    public NavMeshAgent storyKid;
    public Transform storyKidEmotePosition;
    public Animator storyKidAnimator;
    public SerializedDictionary<KidAnimations, KidAnimationSettings> kidAnimationStates;
    public SerializedDictionary<KidWaypointLists, KidWaypointSettings> kidWaypoints;
    
    [Title("VFX")]
    public SerializedDictionary<VFXEmotions, EmotionSettings> emotionVFX;
    
    [Title("Boombox")]
    public List<PulseAnimator> boomboxPulsers;
    public Transform boomboxVFXPosition;
    public GameObject boomboxVFX;
    
    [Title("Toy")]
    public Rigidbody toyRB;
    public float timeForToyToHitFloor;

    [Title("Doors")] 
    public List<Host_InteractableDoor> bedroomDoors;
    public List<Host_InteractableDoor> backDoors;
    public float delayToOpenRoomDoor;
    public float delayToOpenBackDoor;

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
        
        //start boombox music/vfx
        CommandList.Add(new SetBoomboxAnimatorsCommand(boomboxPulsers, true));
        CommandList.Add(new DisplayVFXCommand(boomboxVFX, boomboxVFXPosition, boomboxVFXPosition, -1 ,false, true));
        
        //delay
        CommandList.Add(new DelayCommand(1f));
        
        //change to beat 2 camera
        CommandList.Add(new ChangeCameraCommand(beatTwoCamera));
        
        //delay
        CommandList.Add(new DelayCommand(1.5f));
        
        //boy irritated emote
        if(emotionVFX.TryGetValue(VFXEmotions.Irritated, out EmotionSettings irritatedSettings))
            CommandList.Add(new DisplayVFXCommand(irritatedSettings.vfxPrefab, storyKidEmotePosition, storyKidEmotePosition, irritatedSettings.timeToShow, false));
        
        //idle from hug
        if(kidAnimationStates.TryGetValue(KidAnimations.Idle, out KidAnimationSettings idleSettings))
            CommandList.Add(new PlayAnimationCommand(storyKidAnimator, idleSettings.stateName, idleSettings.timeToTransition, true));
        
        //boy drop toy (unparent from hand, make kinematic)
        CommandList.Add(new ReParentObjectCommand(toyRB.gameObject, transform.parent.gameObject, Vector3.zero, Vector3.zero, false));
        CommandList.Add(new SetKinematicCommand(toyRB, false));
        
        CommandList.Add(new DelayedExecuteCommand(timeForToyToHitFloor, new List<ITHCommand>
        {
            new SetKinematicCommand(toyRB, true)
        }, false));
        
        //open doors after a delay
        CommandList.Add(new DelayedExecuteCommand(delayToOpenRoomDoor, new List<ITHCommand>
        {
            new SetDoorsCommand(bedroomDoors, true)
        }, false));
        
        CommandList.Add(new DelayedExecuteCommand(delayToOpenBackDoor, new List<ITHCommand>
        {
            new SetDoorsCommand(backDoors, true)
        }, false));
        
        //walk from idle
        if(kidAnimationStates.TryGetValue(KidAnimations.Walking, out KidAnimationSettings walkSettings))
            CommandList.Add(new PlayAnimationCommand(storyKidAnimator, walkSettings.stateName, walkSettings.timeToTransition, false));
        
        //boy walk to boombox
        if (kidWaypoints.TryGetValue(KidWaypointLists.ToBoombox, out KidWaypointSettings toBoomboxSettings))
            CommandList.Add(
                new NavMoveObjectCommand(storyKid, toBoomboxSettings.waypoints, toBoomboxSettings.speed, toBoomboxSettings.stoppingDistance, true,
                    new List<ITHCommand>()));
        
        //boy turn off boombox (stop vfx)
        CommandList.Add(new SetBoomboxAnimatorsCommand(boomboxPulsers, false));
        CommandList.Add(new RemoveChildrenCommand(boomboxVFXPosition));
        
        //walk to idle
        if(idleSettings != null)
            CommandList.Add(new PlayAnimationCommand(storyKidAnimator, idleSettings.stateName, idleSettings.timeToTransition, true));
        
        //boy sit on ground (from idle)
        if(kidAnimationStates.TryGetValue(KidAnimations.SitIdle, out KidAnimationSettings sitSettings))
            CommandList.Add(new PlayAnimationCommand(storyKidAnimator, sitSettings.stateName, sitSettings.timeToTransition, true));
        
        CommandList.Add(new DelayCommand(1f));
    }

    //triggered by hitting bench w/ boombox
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
