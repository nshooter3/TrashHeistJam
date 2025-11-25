using System;
using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using ReadOnlyAttribute = Sirenix.OdinInspector.ReadOnlyAttribute;

public class Host_InteractableDoor : Host_BaseInteractableObject
{
    [Title("Door Specific")]
    
    [SerializeField]
    private GameObject doorModel;

    [SerializeField]
    private GameObject doorCollider;

    [SerializeField]
    private bool isJailCell;

    [SerializeField]
    private int hitsToOpen = 3;

    [SerializeField]
    private float maxOpenAngle = 90; 

    [SerializeField]
    private bool isJailLeftCell;

    [SerializeField] 
    private bool startOpen;

    [SerializeField, Tooltip("If true, once a player opens this door fully via bumps, the door will ignore further player interactions.")]
    private bool disableInteractAfterFullOpen = false;

    [SerializeField, Tooltip("Tripwire-controlled door. Once opened from inside, it will refuse any later close calls.")]
    private bool isTripwireDoor = false; 

    private int jailBumpCount = 0;
    private Coroutine rotateRoutine;
    private bool doorFullyOpened;
    private bool interactionDisabled = false;

    private readonly Quaternion leftSlightOpen = Quaternion.Euler(0, 30, 0);
    private readonly Quaternion leftFullOpen = Quaternion.Euler(0, 90, 0);

    private readonly Quaternion rightSlightOpen = Quaternion.Euler(0, -30, 0);
    private readonly Quaternion rightFullOpen = Quaternion.Euler(0, -90, 0);

    private Quaternion targetRotation;
    private Quaternion initialLocalRotation;

    [Title("Clone Specific")]

    [SerializeField]
    private GameObject playerClonePrefab;

    [SerializeField]
    private int numberOfClones = 3;

    private List<GameObject> clonesGenerated;

    [SerializeField, ReadOnly, Tooltip("Debug: set true when player fully opens the tripwire door; blocks future closes.")]
    private bool permanentlyOpenedAfterBump = false; // NEW

    private void Awake()
    {
        initialLocalRotation = transform.localRotation;
    }

    private void Start()
    {
        if(startOpen)
            OpenDoorFully(true);
    }

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if(!base.TryInteract(interactingAnimal, interactType))
            return false;

        if (interactionDisabled)
            return false;

        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableDoor)}");

        if (interactingAnimal.myClass == AnimalClasses.Wildcard)
        {
            CloneUtility.SpawnPlayerClones(interactingAnimal, playerClonePrefab, numberOfClones, clonesGenerated);
        }

        if (isJailCell)
        {
            // check approach direction
            Vector3 toPlayer = interactingAnimal.transform.position - transform.position;

            // flip depend on door side
            Vector3 approachCheckForward = isJailLeftCell ? transform.forward : -transform.forward;

            float dot = Vector3.Dot(approachCheckForward, toPlayer.normalized);

            // if dot is <= 0 -> player is inside jail
            if (dot > 0)
            {
                // player is on the front (outside), block interaction
                ConsoleLog.Log("Blocked jail door interaction from outside");
                return false;
            }

            // Advance bump count, clamped
            int requiredHits = Mathf.Max(1, hitsToOpen);
            jailBumpCount = Mathf.Min(jailBumpCount + 1, requiredHits);

            // Fraction of total open based on bumps
            float t = (float)jailBumpCount / requiredHits; // 0..1

            // Map to angle
            float angle = Mathf.Lerp(0f, maxOpenAngle, t);
            float signedAngle = isJailLeftCell ? angle : -angle;

            Quaternion targetRotation = initialLocalRotation * Quaternion.Euler(0f, signedAngle, 0f);

            // Mark fully opened when we hit the requirement
            doorFullyOpened = (jailBumpCount >= requiredHits);

            // Smoothly rotate to the new partial or full target
            if (rotateRoutine != null) StopCoroutine(rotateRoutine);
            rotateRoutine = StartCoroutine(SmoothRotateDoor(targetRotation, 0.5f));

            if (doorFullyOpened && isTripwireDoor)
            {                                      
                permanentlyOpenedAfterBump = true; 
                if (disableInteractAfterFullOpen)  
                    interactionDisabled = true;    
            }
        }

        return true;
    }
    private IEnumerator SmoothRotateDoor(Quaternion targetRot, float duration)
    {
        Quaternion initialRot = transform.localRotation;
        float timeElapsed = 0f;

        while (timeElapsed < duration)
        {
            transform.localRotation = Quaternion.Slerp(initialRot, targetRot, timeElapsed / duration);
            timeElapsed += Time.deltaTime;
            yield return null;
        }

        transform.localRotation = targetRot;
    }

    public void OpenDoorFully(bool instant = false)
    {
        if (doorFullyOpened)
            return;

        // use the variable, not a hardcoded 90
        float signedAngle = isJailLeftCell ? maxOpenAngle : -maxOpenAngle;
        targetRotation = initialLocalRotation * Quaternion.Euler(0f, signedAngle, 0f);
        doorFullyOpened = true;

        if (rotateRoutine != null) StopCoroutine(rotateRoutine);
        rotateRoutine = StartCoroutine(SmoothRotateDoor(targetRotation, instant ? 0.0f : 0.5f));

    }

    public void CloseDoorFully(bool instant = false)
    {
        if (!doorFullyOpened)
            return;

        if (isTripwireDoor && permanentlyOpenedAfterBump)
            return;

        targetRotation = initialLocalRotation;
        doorFullyOpened = false;

        if (rotateRoutine != null) StopCoroutine(rotateRoutine);
        rotateRoutine = StartCoroutine(SmoothRotateDoor(targetRotation, instant ? 0.0f : 0.5f));

        interactionDisabled = false;       
        jailBumpCount = 0;               
        permanentlyOpenedAfterBump = false;

    }
}
