using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using Sirenix.OdinInspector;

using Devhouse.Tools.Coroutines.TaskRoutines;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;
using Quantum;
using Devhouse.Tools.DataStructures;
using UnityEngine.UI;
using TMPro;
using Photon.Deterministic;
using Devhouse.Tools.Logging;

public class Host_InteractableCar : Host_BaseInteractableObject
{
    private enum CarInteractionType 
    { 
        Honk, 
        FlashLights, 
        Jump 
    }

    [Title("Car References")]
    [SerializeField] 
    private GameObject carRoot;    

    [SerializeField] 
    private GameObject headlightsRoot;

    [SerializeField]
    private string interactSound = "VANHONK";

    [Title("Cooldowns (seconds)")]
    [SerializeField, Min(0f)]
    private float honkCooldown = 1.0f;

    [SerializeField, Min(0f)] 
    private float lightsCooldown = 0.4f;

    [SerializeField, Min(0f)] 
    private float jumpCooldown = 0.75f;

    [Title("Jump Tuning")]
    [SerializeField, Min(0f)]
    private float jumpHeight = 3f;

    [SerializeField, Min(0f)] 
    private float jumpDuration = 0.3f;

    [SerializeField, Min(0f)] 
    private float wobbleDuration = 0.5f;

    [SerializeField, Min(0f)] 
    private float wobbleSpeed = 20f;

    [SerializeField, Min(0f)] 
    private float wobbleAngle = 5f;

    [Title("Lights Tuning")]
    [SerializeField, Min(0f)]
    private float flashDuration = 0.25f;

    [Title("Clone Specific")]

    [SerializeField]
    private GameObject playerClonePrefab;

    [SerializeField]
    private int numberOfClones = 3;

    private List<GameObject> clonesGenerated;

    [Title("Preview")]
    [ReadOnly, SerializeField]
    private bool headlightsOn;

    private Coroutine flashCo;

    private Coroutine jumpCo;

    // Per-action throttle
    private readonly Dictionary<CarInteractionType, float> _nextAllowedTime = new()
    {
        { CarInteractionType.Honk, 0f },
        { CarInteractionType.FlashLights, 0f },
        { CarInteractionType.Jump, 0f },
    };

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableCar)}");

        if (interactingAnimal.myClass == AnimalClasses.Wildcard)
        {
            CloneUtility.SpawnPlayerClones(interactingAnimal, playerClonePrefab, numberOfClones, clonesGenerated);
        }

        // Fire all three, each with its own cooldown
        TryTriggerHonk();
        TryTriggerFlash();
        TryTriggerJump();

        return true;
    }

    #region Triggers
    private void TryTriggerHonk()
    {
        if (!TryConsumeCooldown(CarInteractionType.Honk, honkCooldown)) return;

        // Play honk audio (guard for null singleton as needed)
        if (TrashHeistAudioController.Instance != null)
        {
            TrashHeistAudioController.Instance.PlayAudio(interactSound, 0, 1f);
        }
    }

    private void TryTriggerFlash()
    {
        if (!TryConsumeCooldown(CarInteractionType.FlashLights, lightsCooldown)) return;

        if (headlightsRoot == null) return;
        StopCoroutineSafe(flashCo);
        flashCo = StartCoroutine(FlashHeadlights());
    }

    private void TryTriggerJump()
    {
        if (!TryConsumeCooldown(CarInteractionType.Jump, jumpCooldown)) return;

        if (carRoot == null) return;

        StopCoroutineSafe(jumpCo);
        jumpCo = StartCoroutine(PlayCarJump());
    }
    #endregion

    #region Coroutines

    private IEnumerator FlashHeadlights()
    {
        // Momentary flash regardless of current toggle state
        bool wasActive = headlightsRoot.activeSelf;
        headlightsRoot.SetActive(true);
        headlightsOn = true;

        float elapsed = 0f;
        while (elapsed < flashDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        // Return to previous state
        headlightsRoot.SetActive(wasActive);
        headlightsOn = wasActive;
        flashCo = null;
    }

    private IEnumerator PlayCarJump()
    {
        Vector3 originalPos = carRoot.transform.localPosition;
        Quaternion originalRot = carRoot.transform.localRotation;

        // Up–down hop
        float elapsed = 0f;
        while (elapsed < jumpDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / jumpDuration);
            float height = Mathf.Sin(progress * Mathf.PI) * jumpHeight;
            carRoot.transform.localPosition = originalPos + Vector3.up * height;
            yield return null;
        }
        carRoot.transform.localPosition = originalPos;

        // Settling wobble
        elapsed = 0f;
        while (elapsed < wobbleDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float angle = Mathf.Sin(elapsed * wobbleSpeed) * wobbleAngle;
            carRoot.transform.localRotation = originalRot * Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }

        carRoot.transform.localPosition = originalPos;
        carRoot.transform.localRotation = originalRot;

        jumpCo = null;
    }

    private void StopCoroutineSafe(Coroutine c)
    {
        if (c != null) StopCoroutine(c);
    }
    #endregion

    #region Cooldowns
    private bool TryConsumeCooldown(CarInteractionType type, float cooldown)
    {
        float now = Time.unscaledTime;
        float next = _nextAllowedTime.TryGetValue(type, out var n) ? n : 0f;
        if (now < next) return false;

        _nextAllowedTime[type] = now + Mathf.Max(0f, cooldown);
        return true;
    }
    #endregion

    #region Inspector Helpers
    [Button("Test Honk")] private void TestHonk() => TryTriggerHonk();
    [Button("Test Flash")] private void TestFlash() => TryTriggerFlash();
    [Button("Test Jump")] private void TestJump() => TryTriggerJump();
    #endregion
}
