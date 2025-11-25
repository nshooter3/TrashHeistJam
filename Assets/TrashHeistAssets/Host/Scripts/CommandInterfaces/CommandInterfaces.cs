using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using Unity.Cinemachine;

using Sirenix.OdinInspector;

using DG.Tweening;

using Devhouse.Tools.Coroutines.TaskRoutines;


// -------------------- BASE CLASSES --------------------

public abstract class ITHCommandRunner : MonoBehaviour
{
    [SerializeField]
    protected List<ITHCommand> CommandList;

    [SerializeField, ReadOnly]
    protected bool complete;

    protected abstract void BuildCommandList();

    protected IEnumerator RunCommandList()
    {
        foreach (ITHCommand c in CommandList)
        {
            c.Execute();

            while (!c.Complete)
                yield return null;
        }
        
        OnCompleteCommandList();
    }

    protected void OnCompleteCommandList()
    {
        complete = true;
    }
}



// -------------------- INTERFACES --------------------

public interface ITHCommand
{
    bool Complete { get; set; }

    public void Execute();

    public void OnStart();

    public void OnComplete();
}



// -------------------- COMMANDS --------------------

public class DefaultCommand : ITHCommand
{
    public bool Complete { get; set; }
    
    public DefaultCommand()
    {
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(DoAction);
    }

    private IEnumerator DoAction()
    {
        yield return null;
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class SetKinematicCommand : ITHCommand
{
    public bool Complete { get; set; }
    
    private Rigidbody _rigidbody;
    private bool _kinematic;
    
    public SetKinematicCommand(Rigidbody rb, bool kinematic)
    {
        _rigidbody = rb;
        _kinematic = kinematic;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(SetKinematic);
    }

    private IEnumerator SetKinematic()
    {
        _rigidbody.isKinematic = _kinematic;
        
        yield return null;
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class SetComponentsCommand : ITHCommand
{
    public bool Complete { get; set; }
    
    private List<MonoBehaviour> _components;
    private bool _active;
    
    public SetComponentsCommand(List<MonoBehaviour> components, bool active)
    {
        _components = components;
        _active = active;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(SetComponent);
    }

    private IEnumerator SetComponent()
    {
        foreach (MonoBehaviour c in _components)
            c.enabled = _active;
        
        yield return null;
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class RemoveChildrenCommand : ITHCommand
{
    public bool Complete { get; set; }
    
    private Transform _parent;
    
    public RemoveChildrenCommand(Transform parent)
    {
        _parent = parent;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(RemoveChildren);
    }

    private IEnumerator RemoveChildren()
    {
        foreach(Transform child in _parent)
        {
            GameObject.Destroy(child.gameObject);
        }
        
        yield return null;
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class ReParentObjectCommand : ITHCommand
{
    public bool Complete { get; set; }
    
    private GameObject _object;
    private GameObject _newParent;
    private Vector3 _parentedPosition;
    private Quaternion _parentedRotation;
    private bool _useOverrides;
    
    public ReParentObjectCommand(GameObject obj, GameObject newParent, Vector3 parentedPosition, Vector3 parentedRotation, bool useOverrides = true)
    {
        _object = obj;
        _newParent = newParent;
        _parentedPosition = parentedPosition;
        _parentedRotation = Quaternion.Euler(parentedRotation);
        _useOverrides = useOverrides;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(ReParentObject);
    }

    private IEnumerator ReParentObject()
    {
        _object.transform.SetParent(_newParent.transform);

        if (_useOverrides)
        {
            _object.transform.localPosition = _parentedPosition;
            _object.transform.localRotation = _parentedRotation;
        }

        yield return null;
        
        OnComplete();
    }
    
    public void OnStart()
    {
        if(_object.TryGetComponent(out Rigidbody rb))
            rb.isKinematic = true;
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class ChangeCameraCommand : ITHCommand
{
    public bool Complete { get; set; }

    private CinemachineCamera _cineCamera;
    
    public ChangeCameraCommand(CinemachineCamera camera)
    {
        _cineCamera = camera;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(ChangeCamera);
    }

    private IEnumerator ChangeCamera()
    {
        _cineCamera.Lens.NearClipPlane = -100;
        Host_CameraController.Instance.SwitchCameraPriority(_cineCamera);
        
        yield return null;
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class CameraFollowCommand : ITHCommand
{
    public bool Complete { get; set; }

    private GameObject _obj;
    
    public CameraFollowCommand(GameObject obj)
    {
        _obj = obj;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(CameraFollow);
    }

    private IEnumerator CameraFollow()
    {
        Host_CameraController.Instance.CameraFollowTarget(_obj);
        
        yield return null;
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class MoveObjectCommand : ITHCommand
{
    public bool Complete { get; set; }
    
    private GameObject _mover;
    private Vector3 _targetPos;
    private float _duration;
    private Ease _ease;
    private bool _instant;
    private bool _waitForFullMove;
    
    public MoveObjectCommand(GameObject mover, Vector3 targetPos, float duration, Ease moveEase, bool instant, bool waitForFullMove)
    {
        _mover = mover;
        _targetPos = targetPos;
        _duration = duration;
        _ease = moveEase;
        _instant = instant;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(MoveObjectToPoint);
    }

    private IEnumerator MoveObjectToPoint()
    {
        //move object
        if(_waitForFullMove)
            yield return _mover.transform.DOLocalMove(_targetPos, _instant ? 0 : _duration).SetEase(_ease);
        else
            _mover.transform.DOLocalMove(_targetPos, _instant ? 0 : _duration).SetEase(_ease);
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class NavMoveObjectCommand : ITHCommand
{
    public bool Complete { get; set; }
    
    private NavMeshAgent _navAgent;
    private List<GameObject> _waypoints;
    private float _speed;
    private float _stoppingDistance;
    private bool _waitForFullMove;
    List<ITHCommand> _endCommands;
    
    public NavMoveObjectCommand(NavMeshAgent navAgent, List<GameObject> waypoints, float speed, float stoppingDistance, bool waitForFullMove, List<ITHCommand> endingCommands)
    {
        _navAgent = navAgent;
        _waypoints = waypoints;
        _speed = speed;
        _stoppingDistance = stoppingDistance;
        _waitForFullMove = waitForFullMove;
        _endCommands = endingCommands;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(NavMoveObject);
        
        if(!_waitForFullMove)
            OnComplete();
    }

    private IEnumerator NavMoveObject()
    {
        _navAgent.speed = _speed;
        _navAgent.stoppingDistance = _stoppingDistance;
        
        //Debug.Log($"NavMove 0");
        
        if(_waypoints.Count <= 0)
            yield break;
        
        //Debug.Log($"NavMove 1");
        
        int currentPoint = 0;
        
        //Debug.Log($"NavMove 2");
        
        _navAgent.destination = _waypoints[currentPoint].transform.position;
        
        //Debug.Log($"NavMove 3");
        
        while(_navAgent.pathPending)
            yield return null;
        
        //Debug.Log($"NavMove 4");
        
        // if(_navAgent.remainingDistance >= _navAgent.stoppingDistance)
        //     _navAgent.Warp(_navAgent.destination);
        
        //Debug.Log($"NavMove 5");
        
        while (true)
        {
            if (!_navAgent.pathPending && _navAgent.remainingDistance <= _navAgent.stoppingDistance)
            {
                //Debug.Log($"NavMove 6.{currentPoint}");
                
                currentPoint++;

                if (_waypoints.Count > currentPoint)
                    _navAgent.destination = _waypoints[currentPoint].transform.position;
                else
                    break;
            }

            yield return null;
        }
        
        //Debug.Log($"NavMove 7");
        
        foreach(var endCommand in _endCommands)
            endCommand.Execute();
        
        //Debug.Log($"NavMove 8");
        
        if(_waitForFullMove)
            OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class NavMoveToObjectCommand : ITHCommand
{
    public bool Complete { get; set; }
    
    private NavMeshAgent _navAgent;
    private GameObject _objectToReach;
    private float _speed;
    private float _stoppingDistance;
    private bool _waitForFullMove;
    
    public NavMoveToObjectCommand(NavMeshAgent navAgent, GameObject objectToReach, float speed, float stoppingDistance, bool waitForFullMove)
    {
        _navAgent = navAgent;
        _objectToReach = objectToReach;
        _speed = speed;
        _stoppingDistance = stoppingDistance;
        _waitForFullMove = waitForFullMove;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(NavMoveObject);
    }

    private IEnumerator NavMoveObject()
    {
        _navAgent.speed = _speed;
        _navAgent.stoppingDistance = _stoppingDistance;
        
        _navAgent.destination = _objectToReach.transform.position;

        if (_waitForFullMove)
        {
            //Debug.Log($"Trying to wait for {_navAgent.name} to reach {_objectToReach.name}");
            
            while (_navAgent.pathPending || _navAgent.remainingDistance > _navAgent.stoppingDistance || _navAgent.velocity.sqrMagnitude > 0f)
            {
                //Debug.Log($"Waiting for {_navAgent.name} to reach {_objectToReach.name} | remaining distance: {_navAgent.remainingDistance}");
                
                yield return null;
            }
        }

        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class PlayAnimationCommand : ITHCommand
{
    public bool Complete { get; set; }
    
    private Animator _animator;
    private string _animName;
    private float _crossFadeTime;
    private bool _waitForSwitch;
    
    public PlayAnimationCommand(Animator animator, string animName, float crossFadeTime, bool waitForSwitch)
    {
        _animator = animator;
        _animName = animName;
        _crossFadeTime = crossFadeTime;
        _waitForSwitch = waitForSwitch;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(PlayAnimation);
    }

    private IEnumerator PlayAnimation()
    {
        _animator.CrossFadeInFixedTime(_animName, _crossFadeTime);
        
        if(_waitForSwitch)
            yield return new WaitForSeconds(_crossFadeTime);
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class LaunchObjectCommand : ITHCommand
{
    public bool Complete { get; set; }
    
    private Rigidbody _rb;
    private Vector3 _launchForce;
    private float _timeBeforeKinematic;
    private bool _waitForKinematic;
    
    public LaunchObjectCommand(Rigidbody rb, Vector3 launchForce, float timeBeforeKinematic, bool waitForKinematic)
    {
        _rb = rb;
        _launchForce = launchForce;
        _timeBeforeKinematic = timeBeforeKinematic;
        _waitForKinematic = waitForKinematic;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(LaunchObject);
    }

    private IEnumerator LaunchObject()
    {
        //launch object
        _rb.AddForce(_launchForce, ForceMode.Impulse);
        
        if(!_waitForKinematic)
            OnComplete();

        if (_timeBeforeKinematic > -1)
        {
            yield return new WaitForSeconds(_timeBeforeKinematic);
            _rb.isKinematic = true;
        }

        if(_waitForKinematic)
            OnComplete();
    }
    
    public void OnStart()
    {
        _rb.isKinematic = false;
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class DelayCommand : ITHCommand
{
    public bool Complete { get; set; }
    
    private float _duration;
    
    public DelayCommand(float duration)
    {
        _duration = duration;
    }

    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(Delay);
    }

    private IEnumerator Delay()
    {
        yield return new WaitForSecondsRealtime(_duration);
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class DelayedExecuteCommand : ITHCommand
{
    public bool Complete { get; set; }
    
    private float _duration;
    private List<ITHCommand> _commands;
    private bool _waitForDelay;
    
    public DelayedExecuteCommand(float duration, List<ITHCommand> commands, bool waitForDelay)
    {
        _duration = duration;
        _commands = commands;
        _waitForDelay = waitForDelay;
    }

    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(Delay);
        
        if(!_waitForDelay)
            OnComplete();
    }

    private IEnumerator Delay()
    {
        yield return new WaitForSecondsRealtime(_duration);
        
        foreach (var command in _commands)
            command.Execute();
        
        if(_waitForDelay)
            OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}

public class DisplayVFXCommand : ITHCommand
{
    public bool Complete { get; set; }

    private GameObject _vfxPrefab;
    private Transform _spawnPos;
    private Transform _parent;
    //-1 = infinite
    private float _timeToShowVFX;
    private bool _waitUntilVFXDestroyed;
    private bool _boomBox;
    
    public DisplayVFXCommand(GameObject vfxPrefab, Transform spawnPos, Transform parent, float timeToShowVFX, bool waitUntilVFXDestroyed, bool zeroOnParent = false)
    {
        _vfxPrefab = vfxPrefab;
        _spawnPos = spawnPos;
        _parent = parent;
        _timeToShowVFX = timeToShowVFX;
        _waitUntilVFXDestroyed = waitUntilVFXDestroyed;
        _boomBox = zeroOnParent;
    }
    
    public void Execute()
    {
        OnStart();
        
        TaskRoutine.Start(DisplayVFX);
    }

    private IEnumerator DisplayVFX()
    {
        GameObject vfx = GameObject.Instantiate(_vfxPrefab, _spawnPos.transform.position, Quaternion.identity, _parent);
        
        if(_boomBox)
            vfx.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(-90, 0, 0));
        
        if(_timeToShowVFX > 0)
            GameObject.Destroy(vfx, _timeToShowVFX);

        if (_waitUntilVFXDestroyed && _timeToShowVFX > 0)
        {
            yield return new WaitForSeconds(_timeToShowVFX);
        }
        
        OnComplete();
    }
    
    public void OnStart()
    {
    }

    public void OnComplete()
    {
        Debug.Log($"{GetType().Name} Complete");
        
        Complete = true;
    }
}