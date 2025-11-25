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

public class Host_VanInteraction : MonoBehaviour
{
    #region Variables

    [Title("Settings")]
    [SerializeField] 
    private GameObject vanHeadlights;
    [SerializeField] 
    private GameObject van;
    [SerializeField] 
    private Animator vanAnimator;

    [Title("Cooldowns")]
    [SerializeField, Min(0f)] 
    private float honkCooldown;
    [SerializeField, Min(0f)] 
    private float lightsCooldown;
    [SerializeField, Min(0f)] 
    private float jumpCooldown;

    [Title("Preview")]
    [SerializeField, ReadOnly] 
    private bool isHeadlightsOn;

    // --- cooldown state (authoritative) ---
    private readonly Dictionary<VanInteractionType, float> nextAllowedTime =
        new Dictionary<VanInteractionType, float>
        {
            { VanInteractionType.Honk, 0f },
            { VanInteractionType.FlashLights, 0f },
            { VanInteractionType.Jump, 0f },
        };

    #endregion

    #region Unity Methods

    private void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnPlayerInteracted>(this, Quantum_OnPlayerInteracted);
    }

    private void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    #endregion

    #region Quantum Callback

    private void Quantum_OnPlayerInteracted(EventOnPlayerInteracted callback)
    {
        var type = callback.interactionType;

        // Authoritative throttle: ignore if still on cooldown
        if (!TryConsumeCooldown(type))
            return;

        switch (type)
        {
            case VanInteractionType.None:
                break;

            case VanInteractionType.Honk:
                TrashHeistAudioController.Instance.PlayAudio("VANHONK", 0, 1f);
                break;

            case VanInteractionType.FlashLights:
                ActivateHeadlightsAndDisable();
                break;

            case VanInteractionType.Jump:
                ActivateVanJump();
                break;
        }
    }

    #endregion

    #region Core Methods
    private void ActivateHeadlightsAndDisable()
    {
        isHeadlightsOn = !isHeadlightsOn;
        vanHeadlights.SetActive(isHeadlightsOn);
    }

    [Button]
    private void ActivateVanJump()
    {
        vanAnimator.enabled = false;
        StartCoroutine(PlayVanJumpAnimation());
    }

    private IEnumerator PlayVanJumpAnimation()
    {
        Vector3 originalPos = van.transform.localPosition;
        Quaternion originalRot = van.transform.localRotation;

        float jumpHeight = 3f;
        float jumpDuration = 0.3f;

        float wobbleDuration = 0.5f;
        float wobbleSpeed = 20f;
        float wobbleAngle = 5f;

        float elapsed = 0f;
        while (elapsed < jumpDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / jumpDuration;
            float height = Mathf.Sin(progress * Mathf.PI) * jumpHeight;
            van.transform.localPosition = originalPos + Vector3.up * height;
            yield return null;
        }

        van.transform.localPosition = originalPos;

        elapsed = 0f;
        while (elapsed < wobbleDuration)
        {
            elapsed += Time.deltaTime;
            float angle = Mathf.Sin(elapsed * wobbleSpeed) * wobbleAngle;
            van.transform.localRotation = originalRot * Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }

        van.transform.localPosition = originalPos;
        van.transform.localRotation = originalRot;
        vanAnimator.enabled = true;
    }

    private float GetCooldown(VanInteractionType t)
    => t switch
    {
        VanInteractionType.Honk => honkCooldown,
        VanInteractionType.FlashLights => lightsCooldown,
        VanInteractionType.Jump => jumpCooldown,
        _ => 0f
    };

    private bool TryConsumeCooldown(VanInteractionType t)
    {
        float now = Time.unscaledTime;
        float next = nextAllowedTime.TryGetValue(t, out var n) ? n : 0f;
        if (now < next)
        {
            return false;
        }
        nextAllowedTime[t] = now + GetCooldown(t);
        return true;
    }
    #endregion
}
