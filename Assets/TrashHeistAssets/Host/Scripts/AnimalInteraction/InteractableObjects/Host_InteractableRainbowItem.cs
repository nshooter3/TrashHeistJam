using System;
using Devhouse.Tools.Extensions;
using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using Devhouse.Tools.Logging;
using System.Collections;
using UnityEngine.Rendering.Universal;
using Unity.VisualScripting;
using System.Collections.Generic;
using System.Linq;
using Devhouse.Tools.Coroutines.TaskRoutines;
using UnityEngine.UIElements;
using SomethingSpecial.TrashHeist;
using LayerMask = UnityEngine.LayerMask;

public class Host_InteractableRainbowItem : Host_BaseInteractableObject
{
    #region Variables
    
    [Title("Objective Specific")]
    
    [SerializeField]
    private GameObject objectiveModel;

    [SerializeField]
    private GameObject debugVisualizer;

    [SerializeField]
    private int starValue = 10;

    [SerializeField]
    private GameObject objectiveCollider;

    [SerializeField]
    private GameObject objectiveTrigger;

    [SerializeField, FoldoutGroup("VFX")]
    private GameObject starsVFX;

    [SerializeField, FoldoutGroup("SFX")]
    private THAudioSO starCollectSound;

    [SerializeField, FoldoutGroup("Time Scale")]
    [Range(0.01f, 1f)] private float minTimeScale = 0.1f; 

    [SerializeField, FoldoutGroup("Time Scale")]
    private float slowDuration = 3f;

    [SerializeField, FoldoutGroup("Time Scale")]
    private float transitionTime = 0.05f; 

    [SerializeField, FoldoutGroup("Animation")]
    private GameObject animatorToUse;

    [SerializeField, FoldoutGroup("Animation")]
    private string animationClipToPlay;

    [SerializeField, FoldoutGroup("Material Change")]
    private Material hitMaterial;

    [SerializeField, FoldoutGroup("Material Change")]
    private GameObject diningTable;

    [SerializeField, FoldoutGroup("Material Change")]
    private DecalProjector decalProjector;

    [SerializeField, FoldoutGroup("Interaction Gate")]
    private LayerMask interactionBlockers;

    [SerializeField, FoldoutGroup("Interaction Gate")]
    private float losHeight = 0.8f;

    [Title("Preview")] 
    
    [SerializeField, ReadOnly]
    private Host_SpawnedAnimal heldPlayer;
    
    [SerializeField, ReadOnly]
    private Vector3 heldVelocity;
    
    [SerializeField, ReadOnly]
    private bool waiting = false;

    public static Host_InteractableRainbowItem Instance;

    #endregion
    #region Unity Methods
    private void Awake()
    {
        Instance = this;
    }

    #endregion
    #region Quantum Callbacks

    #endregion
    #region Core Methods

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if(!base.TryInteract(interactingAnimal, interactType))
            return false;

        if (!HasClearLOS(interactingAnimal))
            return false;

        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableRainbowItem)}");

        if (animatorToUse)
        {
            animatorToUse.GetComponent<Animator>().Play(animationClipToPlay);
        }

        StopPlayerPlayback(interactingAnimal);

        TryInstantiateVFX(starsVFX);

        StartCoroutine(PlaySFXThenFanfare());
        TrashHeistAudioController.Instance.PlayAudio(starCollectSound, 0, 1f);

        // change material of objective model if valid
        if (hitMaterial != null)
        {
            if (diningTable != null)
            {
                var renderer = diningTable.GetComponent<Renderer>();
                var materials = renderer.materials;
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = hitMaterial;
                }
                renderer.materials = materials;
            }

            if (decalProjector != null)
            {
                decalProjector.enabled = false;
            }
        }
        StartCoroutine(SlowTimeSafe(() => ObjectiveCompleted(interactingAnimal)));

        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(interactingAnimal.Player, EmotionType.Happy);

        //TrashHeistCommandDispatcher.SendUpdatePlayerObjectivesCommand(interactingAnimal.Player, starValue, false, true, true);

        //Host_MissionResultsTracker.Instance?.MarkHeistFirstCollector(interactingAnimal.Player);

        return true;
    }

    private bool HasClearLOS(Host_SpawnedAnimal animal)
    {
        Vector3 a = animal.transform.position + Vector3.up * losHeight;
        var targetCol = (objectiveCollider ? objectiveCollider.GetComponentInChildren<Collider>() : null)
                        ?? (objectiveTrigger ? objectiveTrigger.GetComponentInChildren<Collider>() : null)
                        ?? GetComponentInChildren<Collider>();
        Vector3 b = targetCol ? targetCol.bounds.center : (transform.position + Vector3.up * losHeight);

        return !Physics.Linecast(a, b, interactionBlockers, QueryTriggerInteraction.Ignore);
    }

    private IEnumerator PlaySFXThenFanfare()
    {
        TrashHeistAudioController.Instance.PlayAudio(starCollectSound, 0, 1f);
        yield return new WaitForSecondsRealtime(1f);
        yield return TrashHeistBackgroundAudio.Instance.PauseBackgroundAndPlayOneShot("COLLECTSTAR2", 6f);
    }

    private void ObjectiveCompleted(Host_SpawnedAnimal interactingAnimal)
    {
        //objectiveModel.SetActive(false);
        //objectiveCollider.SetActive(false);

        interactingAnimal.SetInStarAnimation(true);

        interactingAnimal.GrantRainbowShotForNextTurn();

        StartCoroutine(StarObjectiveAnimation(interactingAnimal));

        objectiveTrigger.SetActive(false);
    }

    private IEnumerator StarObjectiveAnimation(Host_SpawnedAnimal interactingAnimal)
    {
        while (!interactingAnimal.isStopped)
            yield return null;

        //star.MoveToObject(interactingAnimal.gameObject);

        //yield return new WaitForSeconds(star.ParabolaTime);

        //Host_PlayerListController.Instance?.ApplyEmotionToPlayer(interactingAnimal.Player, EmotionType.Happy);

        StartCoroutine(DelayedShowItemUI(interactingAnimal.Player));

        yield return new WaitForSeconds(Host_PlaybackController.Instance.timeToShowItemUI + 1.5f);

        interactingAnimal.SetInStarAnimation(false);

        ContinuePlayerPlayback();
    }

    private IEnumerator DelayedShowItemUI(PlayerRef player)
    {
        yield return new WaitForSecondsRealtime(1f);

        if (Host_PlaybackController.Instance != null)
        {
            Host_PlaybackController.Instance.HandleRainbowItemActivation(player);
        }
    }

    private void SlowTime(Action onSlowComplete = null)
    {
        float ogTimeScale = Time.timeScale;

        Host_GameSceneController.Instance.TrySlowTime(
            minTimeScale,
            ogTimeScale,
            transitionTime,
            slowDuration,
            () =>
            {
                onSlowComplete?.Invoke(); // callback when slow motion ends
            }
        );
    }

    void TryInstantiateVFX(GameObject vfx)
    {
        if (vfx != null)
            Instantiate(vfx, transform.position, Quaternion.identity);
    }

    #endregion
    #region Helpers

    public void StopPlayerPlayback(Host_SpawnedAnimal interactingAnimal)
    {
        interactingAnimal.SetInObjective(true);
        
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

        TaskRoutine.Start(ResumeMovement());
    }

    private IEnumerator ResumeMovement()
    {
        yield return new WaitForEndOfFrame();

        heldPlayer.Rigidbody.linearVelocity = heldVelocity;

        heldPlayer.SetInObjective(false);

        heldPlayer = null;
        heldVelocity = Vector3.zero;
    }

    private IEnumerator SlowTimeSafe(Action onSlowComplete)
    {
        if (Time.timeScale < 0.99f)
        {
            yield return new WaitUntil(() => Time.timeScale >= 0.99f);
            onSlowComplete?.Invoke();
            yield break;
        }

        SlowTime(onSlowComplete);
    }

    #endregion
}