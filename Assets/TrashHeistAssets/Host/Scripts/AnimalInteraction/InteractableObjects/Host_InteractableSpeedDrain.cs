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

public class Host_InteractableSpeedDrain : Host_BaseInteractableObject
{
    [SerializeField]
    private float slowDownRate;

    [SerializeField] 
    private bool triggerFromCollider;

    [SerializeField] 
    private THInteractable interactTypeForCollider;

    private Dictionary<Host_SpawnedAnimal, Coroutine> slowDownRoutines = new Dictionary<Host_SpawnedAnimal, Coroutine>();

    private void OnTriggerEnter(Collider other)
    {
        if (!triggerFromCollider) return;
        var animal = other.GetComponentInParent<Host_SpawnedAnimal>();
        if (animal) TryInteract(animal, interactTypeForCollider);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!triggerFromCollider) return;
        var animal = other.GetComponentInParent<Host_SpawnedAnimal>();
        if (animal) TryLeaveTrigger(animal, interactTypeForCollider);
    }

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!Host_AnimalSpawner.Instance.AnimalDataSO.CanClassInteract(interactingAnimal.AnimalClass, interactType))
        {
            LogError($"Animal is not allowed to interact with this object, interaction will not be processed");
            return false;
        }

        interactingAnimal.isSlowed= true;
        
        //cancel the coroutine if we are already running it on this animal
        if(slowDownRoutines.TryGetValue(interactingAnimal, out Coroutine routineToStop))
        {
            if(routineToStop != null)
                StopCoroutine(routineToStop);

            slowDownRoutines.Remove(interactingAnimal);
        }

        //slows animal down over time
        Coroutine routine = StartCoroutine(SlowDownOnEnter(interactingAnimal));
        slowDownRoutines[interactingAnimal] = routine;

        return true;
    }

    IEnumerator SlowDownOnEnter(Host_SpawnedAnimal interactingAnimal)
    {
        if (interactingAnimal.Rigidbody == null)
        {
            slowDownRoutines.Remove(interactingAnimal);
            yield break;
        }

        while (interactingAnimal.isSlowed && interactingAnimal.Rigidbody.linearVelocity.magnitude > interactingAnimal.HardStopSpeed)
        {
            // clamp so we never invert velocity if deltaTime spikes
            float step = Mathf.Clamp01(slowDownRate * Time.deltaTime);
            interactingAnimal.Rigidbody.linearVelocity *= (1f - step);

            yield return new WaitForFixedUpdate();

            if (interactingAnimal.Rigidbody == null) break; // animal got destroyed
        }

        // If the animal is still in the zone, enforce a clean stop.
        // If it left the zone, do not snap to zero.
        if (interactingAnimal.Rigidbody != null && interactingAnimal.isSlowed && interactingAnimal.Rigidbody.linearVelocity.magnitude <= interactingAnimal.HardStopSpeed)
        {
            interactingAnimal.Rigidbody.linearVelocity = Vector3.zero;
        }

        slowDownRoutines.Remove(interactingAnimal);
    }

    public override bool TryLeaveTrigger(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!Host_AnimalSpawner.Instance.AnimalDataSO.CanClassInteract(interactingAnimal.AnimalClass, interactType))
        {
            LogError($"Animal is not allowed to interact with this object, interaction will not be processed");
            return false;
        }

        ConsoleLog.Log($"Inherited Object Left Trigger | {gameObject.name} | {nameof(Host_InteractablePressurePlate)}");

        interactingAnimal.isSlowed = false;
        //cancel the coroutine if we are already running it on this animal
        if (slowDownRoutines.TryGetValue(interactingAnimal, out Coroutine routineToStop))
        {
            if (routineToStop != null)
                StopCoroutine(routineToStop);
            slowDownRoutines.Remove(interactingAnimal);
        }

        return true;
    }
}
