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


public class Host_InteractableJailButton : Host_BaseInteractableObject
{
    [Title("Jail Button Specific")]
    
    [SerializeField]
    public List<GameObject> objectsToDisable = new List<GameObject>();

    [SerializeField]
    public List<GameObject> objectsToEnable = new List<GameObject>();

    private bool isJailOpen = false;

    protected Host_SpawnedAnimal heldPlayer;

    protected Vector3 heldVelocity;

    private bool isAnimating = false;

    [SerializeField, ReadOnly]
    protected bool hasBeenTriggered;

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
        hasBeenTriggered = false;
    }

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if(!base.TryInteract(interactingAnimal, interactType))
            return false;
        
        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableJailButton)}");

        if (isAnimating || interactingAnimal.GetSwitchAnimationState())
            return false;

        if (interactingAnimal.realtimePlayback)
        {
            StartCoroutine(AnimateJailToggle(interactingAnimal));
        }

        return true;
    }

    private IEnumerator AnimateJailToggle(Host_SpawnedAnimal interactingAnimal)
    {
        //if hasTriggered, leave

        if (hasBeenTriggered)
            yield break;

        hasBeenTriggered = true;

        //isAnimating = true;
        interactingAnimal.SetInSwitchAnimation(true);

        // stop player movement
        StopPlayerPlayback(interactingAnimal);

        // zoom out
        Host_CameraController.Instance.GoToDefaultCamera(); // Replace with your actual zoom out method
        yield return new WaitForSecondsRealtime(1f);

        // toggle jail open/close (with animation)
        ToggleJailState();
        Debug.Log("fooble after the toogle jail state");

        //play audio
        TrashHeistAudioController.Instance.PlayAudio("JAILSWITCH", 0, 1f);

        // show new jail state for a moment
        yield return new WaitForSecondsRealtime(0.5f);

        // zoom back in
        Host_CameraController.Instance.CameraFollowTarget(interactingAnimal.gameObject);
        yield return new WaitForSecondsRealtime(0.5f);

        // resume player movement
        ContinuePlayerPlayback();

        interactingAnimal.SetInSwitchAnimation(false);
    }

    private void ToggleJailState()
    {
        isJailOpen = !isJailOpen;

        if (isJailOpen)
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
}
