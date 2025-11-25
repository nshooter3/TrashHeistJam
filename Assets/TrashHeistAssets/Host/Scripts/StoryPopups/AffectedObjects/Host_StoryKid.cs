using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using Unity.Cinemachine;

using Sirenix.OdinInspector;

using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.DataStructures;
using DG.Tweening;
using UnityEngine.AI;

public class Host_StoryKid : MonoBehaviour
{
    public enum KidPath
    {
        None = 0,
        Sidewalk = 1,
        ScooterDog = 2,
        ToBall = 3,
        ToDog = 4,
        ToyToBedroom = 5,
        BedroomToTV = 6,
        TVToMovingTruck = 7
    }

    public enum EndBehaviour
    {
        None = 0,
        Idle = 1,
        Kneel = 2,
    }

    public enum KidAnimBehaviours
    {
        None = 0,
        Idle = 1,
        Kneel = 2,
        Stand = 3,
        Walk = 4,
        Hug = 5,
        Sit = 6,
        Standup = 7,
        PickupObject = 8,
        DropObject = 9
    }

    #region Variables

    [Title("Settings")] 
    
    [SerializeField]
    private Animator animator;

    [SerializeField]
    private GameObject objectToHold;

    [SerializeField]
    private Transform handSocket;

    [SerializeField]
    private string standStateName;
    
    [SerializeField]
    private string kneelStateName;
    
    [SerializeField]
    private string standUpStateName;
    
    [SerializeField]
    private string walkStateName;

    [SerializeField]
    private string hugStateName;

    [SerializeField]
    private string sitStateName;

    private KidAnimBehaviours currentAnimation;

    [SerializeField] 
    private NavMeshAgent thisAgent;
    
    [SerializeField] 
    private SerializedDictionary<KidPath, List<Host_StoryKidWaypoint>> waypoints;
    
    [SerializeField] 
    private GameObject exclamationMark;
    
    [SerializeField] 
    private GameObject questionMark;

    [SerializeField]
    private GameObject heartVFX;

    [Title("Preview")] 
    private TaskRoutine waypointRoutine;

    #endregion

    #region Unity Methods

    #endregion

    #region Core Methods

    [Button("Walk Across Sidewalk")]
    public void WalkAcrossSidewalk()
    {
        if (waypointRoutine != null)
        {
            waypointRoutine.Cancel();
            waypointRoutine = null;
        }
        
        waypointRoutine = TaskRoutine.Start(FollowWaypoints(KidPath.Sidewalk));
    }

    [Button("Walk To Scooter and Dog")]
    public void WalkToScooterAndDog()
    {
        if (waypointRoutine != null)
        {
            waypointRoutine.Cancel();
            waypointRoutine = null;
        }
        
        waypointRoutine = TaskRoutine.Start(FollowWaypoints(KidPath.ScooterDog));
    }

    public void HandleWarpToBallStart(GameObject whereToLook)
    {
        if (!waypoints.TryGetValue(KidPath.ToBall, out List<Host_StoryKidWaypoint> waypointList))
            return;
        
        if(waypointList.Count <= 0)
            return;
        
        if (waypointRoutine != null)
        {
            StopWalking();
            waypointRoutine.Cancel();
            waypointRoutine = null;
        }
        
        exclamationMark.SetActive(false);
        questionMark.SetActive(false);
        
        thisAgent.Warp(waypointList[0].transform.position);
        
        LookAtObject(whereToLook);
    }

    [Button("Walk To Ball")]
    public void WalkToBall()
    {
        if (waypointRoutine != null)
        {
            waypointRoutine.Cancel();
            waypointRoutine = null;
        }
        
        waypointRoutine = TaskRoutine.Start(FollowWaypoints(KidPath.ToBall, EndBehaviour.Kneel));
    }

    [Button("Run Toy To Bedroom Path")]
    public void ToyToBedroom()
    {
        if (waypointRoutine != null)
        {
            waypointRoutine.Cancel();
            waypointRoutine = null;
        }

        waypointRoutine = TaskRoutine.Start(FollowWaypoints(KidPath.ToyToBedroom, EndBehaviour.None));
    }

    [Button("Run Bedroom To TV")]
    public void BedroomToTV()
    {
        if (waypointRoutine != null)
        {
            waypointRoutine.Cancel();
            waypointRoutine = null;
        }

        waypointRoutine = TaskRoutine.Start(FollowWaypoints(KidPath.BedroomToTV, EndBehaviour.None));
    }

    [Button("Run TV To Moving Tuck")]
    public void TVToMovingTruck()
    {
        if (waypointRoutine != null)
        {
            waypointRoutine.Cancel();
            waypointRoutine = null;
        }

        waypointRoutine = TaskRoutine.Start(FollowWaypoints(KidPath.TVToMovingTruck, EndBehaviour.None));
    }

    [Button("Walk To Dog")]
    public void WalkToDog()
    {
        if (waypointRoutine != null)
        {
            waypointRoutine.Cancel();
            waypointRoutine = null;
        }
        
        waypointRoutine = TaskRoutine.Start(FollowWaypoints(KidPath.ToDog));
    }

    [Button("Walk to Object")]
    public void WalkToObject(GameObject obj)
    {
        thisAgent.destination = obj.transform.position;
    }
    
    [Button("Warp to Object")]
    public void WarpToObject(GameObject obj)
    {
        thisAgent.Warp(obj.transform.position);
    }
    
    [Button("Look at Object")]
    public void LookAtObject(GameObject obj)
    {
        Vector3 pos = obj.transform.position;
        pos.y = transform.position.y;
        transform.LookAt(pos);
    }

    [Button("Start Walking")]
    public void StartWalking()
    {
        animator.Play(walkStateName);
    }

    [Button("Stop Walking")]
    public void StopWalking()
    {
        animator.Play(standStateName);
    }
    
    [Button("Kneel Down")]
    public void KneelDown()
    {
        animator.Play(kneelStateName);
    }
    
    [Button("Stand Up")]
    public void StandUp()
    {
        animator.Play(standUpStateName);
    }

    [Button("Show Exclamation Mark")]
    public void ShowExclamationMark(float duration)
    {
        TaskRoutine.Start(TurnOnObjectForTime(exclamationMark, duration));
    }
    
    [Button("Show Question Mark")]
    public void ShowQuestionMark(float duration)
    {
        TaskRoutine.Start(TurnOnObjectForTime(questionMark, duration));
    }

    public void ShowHeartVFX(float duration)
    {
        TaskRoutine.Start(TurnOnObjectForTime(heartVFX, duration));
    }

    #endregion
    #region Helpers

    private IEnumerator FollowWaypoints(KidPath pathToFollow, EndBehaviour endBehaviour = EndBehaviour.Idle)
    {
        if (!waypoints.TryGetValue(pathToFollow, out List<Host_StoryKidWaypoint> waypointList))
            yield break;
        
        if(waypointList.Count <= 0)
            yield break;

        StartWalking();
        
        int currentPoint = 0;
        
        thisAgent.destination = waypointList[currentPoint].transform.position;
        
        while(thisAgent.pathPending)
            yield return null;
        
        if(thisAgent.remainingDistance >= thisAgent.stoppingDistance)
            thisAgent.Warp(thisAgent.destination);
        
        bool shouldKeepWalking = true;
        
        while (true)
        {
            if (!thisAgent.pathPending && thisAgent.remainingDistance <= thisAgent.stoppingDistance)
            {
                //change animation if waypoint calls for that
                if(waypointList[currentPoint].animationToPlay != KidAnimBehaviours.None && waypointList[currentPoint].animationToPlay != currentAnimation)
                    PlayAnimationOneShot(waypointList[currentPoint].animationToPlay);

                //check for a wait or animation event
                yield return new WaitForSeconds(waypointList[currentPoint].waitTimeOnThisNode);

                currentPoint++;

                if (waypointList.Count > currentPoint)
                    thisAgent.destination = waypointList[currentPoint].transform.position;
                else
                    break;
            }

            yield return null;
        }

        switch (endBehaviour)
        {
            case EndBehaviour.Idle:
                StopWalking();
                break;
            case EndBehaviour.Kneel:
                KneelDown();
                break;
            default:
                break;
        }
    }

    private void PlayAnimationOneShot(KidAnimBehaviours animationToPlay)
    {
        currentAnimation = animationToPlay;
        switch (animationToPlay)
        {
            case KidAnimBehaviours.Idle:
                animator.Play(standStateName);
                break;
            case KidAnimBehaviours.Kneel:
                animator.Play(kneelStateName);
                break;
            case KidAnimBehaviours.Stand:
                animator.Play(standStateName);
                break;
            case KidAnimBehaviours.Walk:
                animator.Play(walkStateName);
                break;
            case KidAnimBehaviours.Hug:
                animator.Play(hugStateName);
                break;
            case KidAnimBehaviours.Sit:
                animator.Play(sitStateName);
                break;
            case KidAnimBehaviours.Standup:
                animator.Play(standUpStateName);
                break;
            case KidAnimBehaviours.PickupObject:
                objectToHold.transform.SetParent(handSocket);
                objectToHold.transform.localPosition = new Vector3(0, -0.2f, 0.03f);
                objectToHold.transform.DOLocalRotate(Vector3.zero, .5f);
                break;
            case KidAnimBehaviours.DropObject:
                objectToHold.transform.SetParent(gameObject.transform.parent);
                break;
        }
    }

    private IEnumerator TurnOnObjectForTime(GameObject obj, float duration)
    {
        obj.SetActive(true);

        yield return new WaitForSecondsRealtime(duration);
        
        obj.SetActive(false);
    }

    #endregion
}
