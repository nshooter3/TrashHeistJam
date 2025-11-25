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
using UnityEngine.Events;

public class Host_InteractableTriggerZone : Host_BaseInteractableObject
{
    
    [SerializeField]
    public List<GameObject> objectsToDisable = new List<GameObject>();

    [SerializeField]
    public List<GameObject> objectsToEnable = new List<GameObject>();

    [SerializeField]
    private UnityEvent eventsToCall;

    [SerializeField]
    private bool isTripWireObject = true;

    protected Host_SpawnedAnimal heldPlayer;

    protected Vector3 heldVelocity;

    private bool isAnimating = false;

    private bool hasBeenTriggered = false;

    [SerializeField]
    private float durationOfTriggerEvent;

    public THAudioSO optionalAudioForEvent;

    [SerializeField]
    private GameObject triggerZoneVisual;

    [SerializeField] private List<Transform> bombSpawnPoints = new List<Transform>();

    public bool isActive;

    private void Start()
    {
        ToggleTriggerActiveState();
    }

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;
        
        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableJailButton)}");

        if (isAnimating || interactingAnimal.GetSwitchAnimationState())
            return false;

        if (interactingAnimal.realtimePlayback && isTripWireObject)
        {
            StartCoroutine(TripWireActivate(interactingAnimal));
        } else
        {
            eventsToCall?.Invoke();
        }

        return true;
    }

    public void TurnOffLaser()
    {
        if (hasBeenTriggered) return;          
        hasBeenTriggered = true;
        StartCoroutine(FlickerBeforeTurningOff());
    }

    [Button("Invoke Event")]
    public void DebugCallEvent()
    {
        StartCoroutine(DebugEvent());
    }

    public void ToggleTriggerActiveState()
    {
        isActive = !isActive;

        if (isActive)
            StartCoroutine(FlickerBeforeTurningOn());
        else
            StartCoroutine(FlickerBeforeTurningOff());
    }

    private IEnumerator DebugEvent()
    {
        eventsToCall?.Invoke();

        // Start flicker before turning off
        yield return StartCoroutine(FlickerBeforeTurningOff());

        ToggleObjectsOnly();
    }

    private IEnumerator TripWireActivate(Host_SpawnedAnimal interactingAnimal)
    {
        if (hasBeenTriggered)
            yield break;

        hasBeenTriggered = true;
        interactingAnimal.SetInSwitchAnimation(true);

        StopPlayerPlayback(interactingAnimal);

        // zoom out
        Host_CameraController.Instance.GoToDefaultCamera();
        yield return new WaitForSecondsRealtime(0.25f);

        eventsToCall?.Invoke();

        // Start flicker before turning off
        yield return StartCoroutine(FlickerBeforeTurningOff());

        ToggleObjectsOnly();

        //play audio
        if (optionalAudioForEvent != null)
            TrashHeistAudioController.Instance.PlayAudio(optionalAudioForEvent, 0, 1f);

        yield return new WaitForSecondsRealtime(durationOfTriggerEvent);

        Host_CameraController.Instance.CameraFollowTarget(interactingAnimal.gameObject);
        yield return new WaitForSecondsRealtime(0.5f);

        ContinuePlayerPlayback();
        interactingAnimal.SetInSwitchAnimation(false);
    }

    private void PerformActions()
    {
        foreach (var item in objectsToDisable)
        {
            if (item.TryGetComponent<Host_InteractableDoor>(out var door))
                door.CloseDoorFully();
            else
                item.SetActive(false);
        }
        foreach (var item in objectsToEnable)
        {
            if (item.TryGetComponent<Host_InteractableDoor>(out var door))
                door.OpenDoorFully();
            else
                item.SetActive(true);
        }
        
        eventsToCall?.Invoke();
    }

    private void ToggleObjectsOnly()
    {
        foreach (var item in objectsToDisable)
        {
            if (item.TryGetComponent<Host_InteractableDoor>(out var door))
                door.CloseDoorFully();
            else
                item.SetActive(false);
        }
        foreach (var item in objectsToEnable)
        {
            if (item.TryGetComponent<Host_InteractableDoor>(out var door))
                door.OpenDoorFully();
            else
                item.SetActive(true);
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
        yield return new WaitForFixedUpdate();
        heldPlayer.Rigidbody.linearVelocity = heldVelocity;
        heldPlayer.Rigidbody.WakeUp();
        heldPlayer = null;
        heldVelocity = Vector3.zero;
    }

    private IEnumerator FlickerBeforeTurningOff()
    {
        if (triggerZoneVisual == null)
            yield break;

        float totalDuration = 1; // total flicker duration
        float elapsed = 0f;

        // Optional: get a renderer or light component if you want brightness flicker instead of visibility
        Renderer renderer = triggerZoneVisual.GetComponent<Renderer>();
        Light light = triggerZoneVisual.GetComponent<Light>();

        while (elapsed < totalDuration)
        {
            // Randomize flicker speed that ramps up over time
            float flickerInterval = Mathf.Lerp(
                UnityEngine.Random.Range(0.15f, 0.25f),  // slower start
                UnityEngine.Random.Range(0.03f, 0.08f),  // faster end
                elapsed / totalDuration
            );

            // Toggle visibility
            bool state = !triggerZoneVisual.activeSelf;
            triggerZoneVisual.SetActive(state);

            // If you want brightness flicker (optional nuance)
            if (renderer)
            {
                var mat = renderer.material;
                float intensity = state ? UnityEngine.Random.Range(0.7f, 1.2f) : 0f;
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", Color.green * intensity);
            }

            if (light)
                light.intensity = state ? UnityEngine.Random.Range(2f, 5f) : 0f;

            yield return new WaitForSecondsRealtime(flickerInterval);
            elapsed += flickerInterval;
        }

        triggerZoneVisual.SetActive(false);
    }

    private IEnumerator FlickerBeforeTurningOn()
    {
        if (triggerZoneVisual == null)
            yield break;

        float totalDuration = 1f;
        float elapsed = 0f;

        Renderer renderer = triggerZoneVisual.GetComponent<Renderer>();
        Light light = triggerZoneVisual.GetComponent<Light>();

        // Ensure it starts from off for a visible flicker ramp
        triggerZoneVisual.SetActive(false);

        while (elapsed < totalDuration)
        {
            float flickerInterval = Mathf.Lerp(
                UnityEngine.Random.Range(0.15f, 0.25f),   // slower start
                UnityEngine.Random.Range(0.03f, 0.08f),   // faster end
                elapsed / totalDuration
            );

            bool state = !triggerZoneVisual.activeSelf;
            triggerZoneVisual.SetActive(state);

            if (renderer)
            {
                var mat = renderer.material;
                float intensity = state ? UnityEngine.Random.Range(0.7f, 1.2f) : 0f;
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", Color.green * intensity);
            }
            if (light)
                light.intensity = state ? UnityEngine.Random.Range(2f, 5f) : 0f;

            yield return new WaitForSecondsRealtime(flickerInterval);
            elapsed += flickerInterval;
        }

        triggerZoneVisual.SetActive(true);
    }

    public void SpawnConfiguredBombs()
    {
        if (bombSpawnPoints != null && bombSpawnPoints.Count > 0)
            Host_BombSpawner.Instance?.SpawnAtTransforms(bombSpawnPoints);
    }
}
