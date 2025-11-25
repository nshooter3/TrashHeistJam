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

public class Host_InteractableAutomaticDoors : Host_BaseInteractableObject
{
    [Header("Non-Player Activation")]
    [Header("Non-Player Activation (TriggerStay)")]
    [SerializeField] private float stationarySpeedThreshold = 0.05f; // units/sec
    [SerializeField] private bool allowNonPlayerActivation = true;
    [SerializeField] private bool useTriggerCallbacksForNonPlayers = true;
    [SerializeField] private UnityEngine.LayerMask nonPlayerActivatorLayers = ~0; // which layers can press the plate
    [SerializeField] private float minActivatorMass = 0f;             // 0 = ignore mass
    [SerializeField] private THAudioSO doorOpenSound;
    [SerializeField] private THAudioSO doorCloseSound;
    private readonly HashSet<GameObject> nonPlayerOccupants = new HashSet<GameObject>();// Non-player occupants we�re counting on the plate
    private readonly HashSet<int> nonPlayerFiredThisStay = new HashSet<int>();
    private int TotalOccupants => playersOnPressurePlate.Count + nonPlayerOccupants.Count;// Helper to compute total occupants

    [SerializeField]
    public List<GameObject> objectsToDisable = new List<GameObject>();

    [SerializeField]
    public List<GameObject> objectsToEnable = new List<GameObject>();

    [SerializeField]
    private UnityEvent eventsToCall;

    private bool isSwitchActivated = false;
    private bool areDoorsOpen = false;

    [SerializeField]
    public bool cameraZoomsOnEventTrigger;

    [Header("Door References")]
    [SerializeField] private Transform leftDoor;
    [SerializeField] private Transform rightDoor;

    [Header("Settings")]
    [Tooltip("Distance each door slides when opening.")]
    [SerializeField] private float amountToOpen = 1.5f;

    [Tooltip("Seconds to fully open or close the doors.")]
    [SerializeField] private float openDuration = 1f;

    [Tooltip("Ease type for door motion.")]
    [SerializeField] private Ease easeType = Ease.InOutQuad;

    [Header("Clone Specific")]

    [SerializeField]
    private GameObject playerClonePrefab;

    [SerializeField]
    private int numberOfClones = 3;

    private List<GameObject> clonesGenerated;

    private bool doorsOpen;
    private Vector3 leftClosedPos;
    private Vector3 rightClosedPos;
    private Tween leftTween, rightTween;


    private List<Host_SpawnedAnimal> playersOnPressurePlate = new List<Host_SpawnedAnimal>();

    Coroutine pressurePlateRoutine;

    private void Start()
    {
        leftClosedPos = leftDoor.localPosition;
        rightClosedPos = rightDoor.localPosition;
    }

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
            if (doorsOpen && !interactedWith)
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

            if (!doorsOpen)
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

        if (interactingAnimal.myClass == AnimalClasses.Wildcard)
        {
            CloneUtility.SpawnPlayerClones(interactingAnimal, playerClonePrefab, numberOfClones, clonesGenerated);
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
            if (doorsOpen)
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

    private void AnimatePressurePlateMovement(bool open, Host_SpawnedAnimal interactingAnimal)
    {
        if (open && !areDoorsOpen)
        {
            areDoorsOpen = true;
            OpenDoors();
            TrashHeistAudioController.Instance.PlayAudio(doorOpenSound, 0, 1f);
        }
        else if(!open && areDoorsOpen)
        {
            if(playersOnPressurePlate.Count == 0)
            {
                areDoorsOpen = false;
                CloseDoors();
                TrashHeistAudioController.Instance.PlayAudio(doorCloseSound, 0, 1f);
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
            }
            if (cameraZoomsOnEventTrigger)
            {
                Host_CameraController.Instance.GoToDefaultCamera();
                yield return new WaitForSecondsRealtime(1f);
                SetPressurePlateState(isSwitchActivated);
                yield return new WaitForSecondsRealtime(0.5f);

                if (returnCamera && animal)
                {
                    Host_CameraController.Instance.CameraFollowTarget(animal.gameObject);
                    yield return new WaitForSecondsRealtime(0.5f);
                }
            }
            else
            {
                SetPressurePlateState(isSwitchActivated);
            }


            if (animal)
            {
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

    private void CancelPlateEffectEarly()
    {
        if (pressurePlateRoutine != null)
        {
            StopCoroutine(pressurePlateRoutine);
            pressurePlateRoutine = null;
        }
    }

    public void OpenDoors()
    {
        // Kill any existing tweens to prevent overlap
        leftTween?.Kill();
        rightTween?.Kill();

        // Move each door away from the center along its local X axis
        leftTween = leftDoor.DOLocalMoveZ(leftClosedPos.z - amountToOpen, openDuration)
            .SetEase(easeType)
            .SetLink(gameObject);

        rightTween = rightDoor.DOLocalMoveZ(rightClosedPos.z + amountToOpen, openDuration)
            .SetEase(easeType)
            .SetLink(gameObject);
    }

    public void CloseDoors()
    {
        leftTween?.Kill();
        rightTween?.Kill();

        // Move each door back to its original closed position
        leftTween = leftDoor.DOLocalMoveZ(leftClosedPos.z, openDuration)
            .SetEase(easeType)
            .SetLink(gameObject);

        rightTween = rightDoor.DOLocalMoveZ(rightClosedPos.z, openDuration)
            .SetEase(easeType)
            .SetLink(gameObject);
    }
}
