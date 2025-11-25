using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;

using Devhouse.Tools.Coroutines.TaskRoutines;
using DG.Tweening;
using UnityEngine.AI;

public enum VFXEmotions
{
    None = 0,
    Interested = 1,
    Excited = 2,
    Irritated = 3,
    Confused = 4,
    Upset = 5,
    Love = 6,
}

public enum KidAnimations
{
    None = 0,
    Idle = 1,
    Walking = 2,
    Kneeling = 3,
    StandUp = 4,
    Hug = 5,
    HugIdle = 6,
    SadWalk = 7,
    SadIdle = 8,
    SitIdle = 9,
}

public enum KidWaypointLists
{
    None = 0,
    ToRoom = 1,
    ToBoombox = 2,
    ToMovingTruck = 3,
}

[Serializable]
public class EmotionSettings
{
    public GameObject vfxPrefab;
    
    public float timeToShow;
}

[Serializable]
public class KidAnimationSettings
{
    public string stateName;
    public float timeToTransition;
}

[Serializable]
public class KidWaypointSettings
{
    public List<GameObject> waypoints;
    public float speed;
    public float stoppingDistance;
}

public abstract class StoryBeatDirector : ITHCommandRunner
{
    protected abstract override void BuildCommandList();

    public abstract void TriggerStoryBeat(Host_SpawnedAnimal animalTriggering);
}

public class SetDoorsCommand : ITHCommand
{
    public bool Complete { get; set; }

    private List<Host_InteractableDoor> _doors;
    private bool _open;
    
    public SetDoorsCommand(List<Host_InteractableDoor> doors, bool open)
    {
        _doors = doors;
        _open = open;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(SetDoors);
    }

    private IEnumerator SetDoors()
    {
        foreach (Host_InteractableDoor door in _doors)
        {
            if(_open)
                door.OpenDoorFully();
            else
                door.CloseDoorFully();
        }
        
        yield return null;
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Complete = true;
    }
}

public class SetPulseAnimatorsCommand : ITHCommand
{
    public bool Complete { get; set; }

    private List<PulseAnimator> _animators;
    private bool _start;
    
    public SetPulseAnimatorsCommand(List<PulseAnimator> animators, bool start)
    {
        _animators = animators;
        _start = start;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(SetAnimators);
    }

    private IEnumerator SetAnimators()
    {
        foreach (PulseAnimator anim in _animators)
        {
            if(_start)
                anim.StartPulse();
            else
                anim.StopPulse();
        }
        
        yield return null;
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Complete = true;
    }
}

public class SetBoomboxAnimatorsCommand : ITHCommand
{
    public bool Complete { get; set; }

    private List<PulseAnimator> _animators;
    private bool _start;
    
    public SetBoomboxAnimatorsCommand(List<PulseAnimator> animators, bool start)
    {
        _animators = animators;
        _start = start;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(SetAnimators);
    }

    private IEnumerator SetAnimators()
    {
        foreach (PulseAnimator anim in _animators)
        {
            if(_start)
                anim.enabled = true;
            else
            {
                anim.pulseScale = false;
            }
        }
        
        yield return null;
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Complete = true;
    }
}

public class PlaySFXCommand : ITHCommand
{
    public bool Complete { get; set; }

    private THAudioSO _sfx;
    private float _fadeDuration;
    private float _volume;
    
    public PlaySFXCommand(THAudioSO sfx, float fadeDuration, float volume)
    {
        _sfx = sfx;
        _fadeDuration = fadeDuration;
        _volume = volume;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(PlaySFX);
    }

    private IEnumerator PlaySFX()
    {
        TrashHeistAudioController.Instance.PlayAudio(_sfx, _fadeDuration, _volume);
        
        yield return null;
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Complete = true;
    }
}

public class KidWalkToTruckCommand : ITHCommand
{
    public bool Complete { get; set; }

    private NavMeshAgent _navAgent;
    private List<GameObject> _waypoints;
    private float _speed;
    private float _stoppingDistance;

    private float _scaleDownDuration;
    
    private Animator _truckAnimator;
    private string _truckAnimName;
    
    public KidWalkToTruckCommand(NavMeshAgent navAgent, List<GameObject> waypoints, float speed, float stoppingDistance, float boyScaleDownDuration, Animator truckAnimator, string truckAnimName)
    {
        _navAgent = navAgent;
        _waypoints = waypoints;
        _speed = speed;
        _stoppingDistance = stoppingDistance;
        
        _scaleDownDuration = boyScaleDownDuration;
        
        _truckAnimator = truckAnimator;
        _truckAnimName = truckAnimName;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(WalkToTruck);
        
        OnComplete();
    }

    private IEnumerator WalkToTruck()
    {
        NavMoveObjectCommand boyWalk = new NavMoveObjectCommand(_navAgent, _waypoints, _speed, _stoppingDistance, true, new List<ITHCommand>());
        boyWalk.Execute();
        
        while(!boyWalk.Complete)
            yield return null;
        
        _navAgent.gameObject.transform.DOScale(Vector3.zero, _scaleDownDuration);
        
        yield return new WaitForSeconds(_scaleDownDuration);
        
        _navAgent.gameObject.SetActive(false);
        
        PlayAnimationCommand truckDrive = new PlayAnimationCommand(_truckAnimator, _truckAnimName, 0f, false);
        truckDrive.Execute();
        
        while(!truckDrive.Complete)
            yield return null;
        
        //OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Complete = true;
    }
}





