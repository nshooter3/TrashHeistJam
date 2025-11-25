using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;
using System.Collections.Generic;
using Devhouse.Tools.Coroutines.TaskRoutines;
using System.Collections;
using System;
using Unity.VisualScripting;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;
using DG.Tweening;
using SomethingSpecial.TrashHeist;
using UnityEngine.Events;

public class Host_InteractablePressurePlate : Host_BaseInteractableObject
{
    [Header("Non-Player Activation")]
    [Header("Non-Player Activation (TriggerStay)")]
    [SerializeField] private float stationarySpeedThreshold = 0.05f; // units/sec
    [SerializeField] private bool allowNonPlayerActivation = true;
    [SerializeField] private bool useTriggerCallbacksForNonPlayers = true;
    [SerializeField] private UnityEngine.LayerMask nonPlayerActivatorLayers = ~0; // which layers can press the plate
    [SerializeField] private float minActivatorMass = 0f;             // 0 = ignore mass
    private readonly HashSet<GameObject> nonPlayerOccupants = new HashSet<GameObject>();// Non-player occupants we�re counting on the plate
    private readonly HashSet<int> nonPlayerFiredThisStay = new HashSet<int>();
    private int TotalOccupants => playersOnPressurePlate.Count + nonPlayerOccupants.Count;// Helper to compute total occupants

    [SerializeField]
    public List<GameObject> objectsToDisable = new List<GameObject>();

    [SerializeField]
    public List<GameObject> objectsToEnable = new List<GameObject>();

    [SerializeField]
    private UnityEvent eventsToCall;

    [SerializeField]
    private Transform pressurePlateMoveableSwitch;

    [SerializeField]
    private float timeToWaitForEvent = 1;

    private bool isSwitchActivated = false;
    private bool isPlateInDownPosition = false;

    protected Host_SpawnedAnimal heldPlayer;

    private List<Host_SpawnedAnimal> playersOnPressurePlate = new List<Host_SpawnedAnimal>();

    protected Vector3 heldVelocity;

    private float downPositionOfSwitch =  - .3f;

    Coroutine pressurePlateRoutine;

    private void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnPlaybackTurn>(this, Quantum_OnPlaybackTurn);
    }

    private void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    private void Quantum_OnPlaybackTurn(EventOnPlaybackTurn callback)
    {
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!useTriggerCallbacksForNonPlayers) return;
        if (interactedWith && oneTimeInteract) return;

        // only non-players here
        var root = other.attachedRigidbody ? other.attachedRigidbody.gameObject : other.gameObject;
        if (root && root.GetComponent<Host_SpawnedAnimal>() == null)
            NotifyObjectEntered(root);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!useTriggerCallbacksForNonPlayers) return;
        if (interactedWith && oneTimeInteract) return;

        var root = other.attachedRigidbody ? other.attachedRigidbody.gameObject : other.gameObject;

        // clear per-stay de-dupe so re-entry can fire again
        nonPlayerFiredThisStay.Remove(root.GetInstanceID());

        if (root && root.GetComponent<Host_SpawnedAnimal>() == null)
            NotifyObjectExited(root);
    }

    private void OnTriggerStay(Collider other)
    {
        if (interactedWith && oneTimeInteract) return;

        // always resolve to the root RB GO
        var root = other.attachedRigidbody ? other.attachedRigidbody.gameObject : other.gameObject;
        if (!IsValidNonPlayerActivator(root)) return;

        var rb = other.attachedRigidbody;
        if (!rb) return;

        int id = root.GetInstanceID();

        // If we already fired for this object during this stay, ignore until it exits and re-enters
        if (nonPlayerFiredThisStay.Contains(id)) 
            return;
        
        // Stationary enough to count as pressing the switch
        if (rb.linearVelocity.magnitude <= stationarySpeedThreshold)
        {
            // Mirror player semantics: plate is down, arm and fire "open" once
            if (isPlateInDownPosition && !interactedWith)
            {
                interactedWith = true;
                nonPlayerFiredThisStay.Add(id);
                CancelPlateEffectEarly();
                pressurePlateRoutine = StartCoroutine(PerformPressurePlateActivatedEffect(null, false));
            }
        }
    }

    //Validate non-player activators
    private bool IsValidNonPlayerActivator(GameObject go)
    {
        if (!allowNonPlayerActivation || go == null) return false;

        // block players; they already use the player flow
        if (go.GetComponent<Host_SpawnedAnimal>()) return false;

        // layer check
        if (((1 << go.layer) & nonPlayerActivatorLayers) == 0) return false;

        // optional mass threshold
        //if (minActivatorMass > 0f)
        //{
        //    var rb = go.GetComponent<Rigidbody>();
        //    if (!rb || rb.mass < minActivatorMass) return false;
        //}
        return true;
    }

    //Public hook for non-player press (use from any script)
    public void NotifyObjectEntered(GameObject go)
    {
        if (!IsValidNonPlayerActivator(go)) return;

        if (nonPlayerOccupants.Add(go))
        {
            // press down
            AnimatePressurePlateMovement(true, null);
            // mirror player EOT semantics: plate is now "armed"
            isSwitchActivated = true;
        }
    }

    //Public hook for non-player release (use from any script)
    public void NotifyObjectExited(GameObject go)
    {
        if (!allowNonPlayerActivation || go == null) return;
        if (!nonPlayerOccupants.Remove(go)) return;

        // release up only when nobody is on the plate
        AnimatePressurePlateMovement(false, null);
        
        // fire effect when releasing if we were armed and not one-time
        if (isSwitchActivated && TotalOccupants == 0)
        {
            isSwitchActivated = false;
            if(interactedWith == true && !oneTimeInteract)
                interactedWith= false;

            if (!isPlateInDownPosition)
            {
                if(pressurePlateRoutine != null)
                    StopCoroutine(pressurePlateRoutine);

                pressurePlateRoutine = StartCoroutine(PerformPressurePlateActivatedEffect(null, true));
            }
        }
    }

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!Host_AnimalSpawner.Instance.AnimalDataSO.CanClassInteract(interactingAnimal.AnimalClass, interactType))
        {
            LogError($"Animal is not allowed to interact with this object, interaction will not be processed");
            return false;
        }

        UpdateAnimalsOnPressurePlate(false, interactingAnimal);
        AnimatePressurePlateMovement(true, interactingAnimal);
        return false;
    }

    public override bool TryLeaveTrigger(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!Host_AnimalSpawner.Instance.AnimalDataSO.CanClassInteract(interactingAnimal.AnimalClass, interactType))
        {
            LogError($"Animal is not allowed to interact with this object, interaction will not be processed");
            return false;
        }

        ConsoleLog.Log($"Inherited Object Left Trigger | {gameObject.name} | {nameof(Host_InteractablePressurePlate)}");

        if(interactType == THInteractable.PressurePlate)
        {
            UpdateAnimalsOnPressurePlate(true, interactingAnimal);
            if (interactedWith && oneTimeInteract)
                return false;

            AnimatePressurePlateMovement(false, interactingAnimal);

            if (isSwitchActivated && !oneTimeInteract)
            {
                isSwitchActivated = false;
                if (pressurePlateRoutine != null)
                    StopCoroutine(pressurePlateRoutine);

                pressurePlateRoutine = StartCoroutine(PerformPressurePlateActivatedEffect(interactingAnimal, true));
            }
        }

        return true;
    }

    public override bool TryInteractEndOfTurn(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteractEndOfTurn(interactingAnimal, interactType))
            return false;

        ConsoleLog.Log($"Inherited Object Interacted at end of turn | {gameObject.name} | {nameof(Host_InteractablePressurePlate)}");

        if (interactingAnimal.GetSwitchAnimationState())
            return false;

        if (interactingAnimal.realtimePlayback)
        {
            if (isPlateInDownPosition)
                isSwitchActivated = true;

            interactingAnimal.AddEndOfTurnInteraction();
            if (pressurePlateRoutine != null)
                StopCoroutine(pressurePlateRoutine);

            pressurePlateRoutine = StartCoroutine(PerformPressurePlateActivatedEffect(interactingAnimal, false));
        }

        return true;
    }

    private void UpdateAnimalsOnPressurePlate(bool leftPlate, Host_SpawnedAnimal interactingAnimal)
    {
        if (leftPlate && playersOnPressurePlate.Contains(interactingAnimal))
            playersOnPressurePlate.Remove(interactingAnimal);
        else if(!leftPlate && !playersOnPressurePlate.Contains(interactingAnimal))
            playersOnPressurePlate.Add(interactingAnimal);
    }

    private void AnimatePressurePlateMovement(bool goDown, Host_SpawnedAnimal interactingAnimal)
    {
        if (goDown && !isPlateInDownPosition)
        {
            isPlateInDownPosition = true;
            pressurePlateMoveableSwitch.DOMoveY(downPositionOfSwitch, .5f);
            TrashHeistAudioController.Instance.PlayAudio("JAILSWITCH", 0, 1f);
        }
        else if(!goDown && isPlateInDownPosition)
        {
            if(playersOnPressurePlate.Count == 0)
            {
                isPlateInDownPosition = false;
                pressurePlateMoveableSwitch.DOMoveY(0, .5f);
                TrashHeistAudioController.Instance.PlayAudio("JAILSWITCH", 0, 1f);
            }
        }
    }

    private IEnumerator PerformPressurePlateActivatedEffect(Host_SpawnedAnimal animal, bool returnCamera)
    {
        if (animal == null)
        {
            Host_SpawnedAnimal[] allAnimals = FindObjectsByType<Host_SpawnedAnimal>(FindObjectsSortMode.None);
            foreach (var item in allAnimals)
            {
                if (item.InPlayback)
                {
                    animal = item;
                    break;
                }
            }
        }
        try
        {            
            if (animal)
            {
                animal.SetInSwitchAnimation(true);                
                StopPlayerPlayback(animal);
            }

            Host_CameraController.Instance.GoToDefaultCamera();
            yield return new WaitForSecondsRealtime(1f);
            SetPressurePlateState(isSwitchActivated);
            yield return new WaitForSecondsRealtime(timeToWaitForEvent);

            if (returnCamera && animal)
            {
                Host_CameraController.Instance.CameraFollowTarget(animal.gameObject);
                yield return new WaitForSecondsRealtime(0.5f);
            }

            if (animal)
            {
                ContinuePlayerPlayback();
                animal.SetInSwitchAnimation(false);
            }
        }
        finally
        {
            // Only player-started flows participate in EOT completion
            if (animal)
                animal.CompleteEndOfTurnInteraction();
        }
    }

    private void SetPressurePlateState(bool PressurePlateDown)
    {
        if (PressurePlateDown)
        {
            foreach (var item in objectsToDisable)
            {
                if (item.TryGetComponent<Host_InteractableDoor>(out var door))
                    door.OpenDoorFully();
                else
                    item.SetActive(false);
            }
            foreach (var item in objectsToEnable)
                item.SetActive(true);
        }
        else
        {
            foreach (var item in objectsToDisable)
            {
                if (item.TryGetComponent<Host_InteractableDoor>(out var door))
                    door.CloseDoorFully();
                else
                    item.SetActive(true);
            }
            foreach (var item in objectsToEnable)
                item.SetActive(false);
        }

        eventsToCall?.Invoke();
    }

    protected void StopPlayerPlayback(Host_SpawnedAnimal interactingAnimal)
    {
        heldPlayer = interactingAnimal;
        heldVelocity = interactingAnimal.Rigidbody.linearVelocity;
        interactingAnimal.Rigidbody.linearVelocity = Vector3.zero;
        heldPlayer.Rigidbody.isKinematic = true;
    }

    public void ContinuePlayerPlayback()
    {
        if (!heldPlayer)
            return;

        heldPlayer.Rigidbody.isKinematic = false;

        StartCoroutine(ResumeMovement());
    }

    private IEnumerator ResumeMovement()
    {
        yield return new WaitForEndOfFrame();

        heldPlayer.Rigidbody.linearVelocity = heldVelocity;

        heldPlayer = null;
        heldVelocity = Vector3.zero;
    }

    private void CancelPlateEffectEarly()
    {
        if (pressurePlateRoutine != null)
        {
            StopCoroutine(pressurePlateRoutine);
            pressurePlateRoutine = null;
        }
    }

    [Button ("Test Event")]
    public void DebugRunEvent()
    {
        SetPressurePlateState(true);
    }
}
