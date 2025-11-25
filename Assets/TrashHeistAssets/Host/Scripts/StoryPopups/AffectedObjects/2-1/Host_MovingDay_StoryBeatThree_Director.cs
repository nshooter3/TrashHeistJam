using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.AI;
using Unity.Cinemachine;

using Sirenix.OdinInspector;

using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.DataStructures;

public class Host_MovingDay_StoryBeatThree_Director : StoryBeatDirector
{
    #region Variables
    
    [Title("General")] 
    public Host_LevelStoryBeatTracker levelBeatTracker;
    public THStoryPopups thisStoryPopup;

    [Title("Cameras")] 
    public CinemachineCamera beatThreeTruckCamera;
    public CinemachineCamera beatThreeBoyCamera;
    
    [Title("Story Kid")]
    public NavMeshAgent storyKid;
    public Transform storyKidEmotePosition;
    public Animator storyKidAnimator;
    public SerializedDictionary<KidAnimations, KidAnimationSettings> kidAnimationStates;
    public SerializedDictionary<KidWaypointLists, KidWaypointSettings> kidWaypoints;
    public float timeToShowWalk;
    public float timeToScaleDownAtTruck;
    
    [Title("VFX")]
    public SerializedDictionary<VFXEmotions, EmotionSettings> emotionVFX;
    
    [Title("Truck")]
    public Animator truckAnimator;
    public string truckDriveAwayStateName;
    public THAudioSO truckHonkAudio;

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
        
        //switch to truck camera
        CommandList.Add(new ChangeCameraCommand(beatThreeTruckCamera));
        
        //delay
        CommandList.Add(new DelayCommand(1.5f));
        
        //truck honk
        if(truckHonkAudio)
            CommandList.Add(new PlaySFXCommand(truckHonkAudio, 0f, 1f));
        
        //delay
        CommandList.Add(new DelayCommand(1f));
        
        //switch to kid camera
        CommandList.Add(new ChangeCameraCommand(beatThreeBoyCamera));
        
        //delay
        CommandList.Add(new DelayCommand(2.5f));
        
        //kid irritated emote
        if(emotionVFX.TryGetValue(VFXEmotions.Irritated, out EmotionSettings irritatedSettings))
            CommandList.Add(new DisplayVFXCommand(irritatedSettings.vfxPrefab, storyKidEmotePosition, storyKidEmotePosition, irritatedSettings.timeToShow, false));
        
        //get up from sit
        if(kidAnimationStates.TryGetValue(KidAnimations.Idle, out KidAnimationSettings idleSettings))
            CommandList.Add(new PlayAnimationCommand(storyKidAnimator, idleSettings.stateName, idleSettings.timeToTransition, true));
        
        //walk
        if(kidAnimationStates.TryGetValue(KidAnimations.Walking, out KidAnimationSettings walkSettings))
            CommandList.Add(new PlayAnimationCommand(storyKidAnimator, walkSettings.stateName, walkSettings.timeToTransition, false));
        
        //kid walks to truck (passenger seat)
        if(kidWaypoints.TryGetValue(KidWaypointLists.ToMovingTruck, out KidWaypointSettings toTruckSettings))
            CommandList.Add(new KidWalkToTruckCommand(storyKid, toTruckSettings.waypoints, toTruckSettings.speed, toTruckSettings.stoppingDistance, timeToScaleDownAtTruck, truckAnimator, truckDriveAwayStateName));
                //kid gets into truck (scale to 0)
                //truck drives away
            
        //delay (show the walk for a little before going back to main camera)
        CommandList.Add(new DelayCommand(timeToShowWalk));
            
        //GO BACK TO DEFAULT CAMERA HERE - WALK/GET IN/DRIVE AWAY DURING PLAY
    }

    //triggered by hitting moving truck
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
