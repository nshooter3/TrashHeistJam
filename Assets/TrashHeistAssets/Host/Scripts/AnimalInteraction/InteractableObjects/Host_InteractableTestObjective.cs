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

public class Host_InteractableTestObjective : Host_BaseInteractableObject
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

    [SerializeField, FoldoutGroup("VFX"), ReadOnly]
    public GameObject starsVFX;

    [SerializeField, FoldoutGroup("VFX")]
    private GameObject starModel;

    [SerializeField, FoldoutGroup("SFX"), ReadOnly]
    public THAudioSO starCollectSound;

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

    [Title("Star Reward")]

    [SerializeField]
    private List<Host_WorldStar> starPool;

    private HashSet<Host_WorldStar> usedStars = new();

    [Title("Preview")] 
    
    [SerializeField, ReadOnly]
    private bool beingEvaluatedForCompletion;
    
    [SerializeField, ReadOnly]
    private Host_SpawnedAnimal heldPlayer;
    
    [SerializeField, ReadOnly]
    private Vector3 heldVelocity;
    
    [SerializeField, ReadOnly]
    private bool waiting = false;

    public static Host_InteractableTestObjective Instance;

    #endregion
    #region Unity Methods
    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnPlayerCompleteObjective>(this, Quantum_OnPlayerCompleteObjective);
        //QuantumEvent.Subscribe<EventOnObjectiveMinigameFailed>(this, Quantum_OnObjectiveMinigameFailed);
    }

    private void Start()
    {
        if(debugVisualizer != null)
            debugVisualizer.SetActive(false);
    }

    private void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    #endregion
    #region Quantum Callbacks

    private void Quantum_OnPlayerCompleteObjective(EventOnPlayerCompleteObjective callback)
    {
        if (!beingEvaluatedForCompletion)
            return;

        beingEvaluatedForCompletion = false;
    }

    /*private void Quantum_OnObjectiveMinigameFailed(EventOnObjectiveMinigameFailed callback)
    {
        if (!beingEvaluatedForCompletion)
            return;
        
        beingEvaluatedForCompletion = false;

        interactedWith = false;

        ContinuePlayerPlayback();
    }*/
    
    #endregion
    #region Core Methods

    //TODO: PLEASE REFACTOR! This appears to handle a wide variety of interactable types but determines what type of interactable by checking for nulls of random elements from potential types by out of context names is really bad for readability and extensibility. We already have a enum for interactable types, lets use that! - Jim
    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if(!base.TryInteract(interactingAnimal, interactType))
            return false;
        
        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableTestObjective)}");

        beingEvaluatedForCompletion = true;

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
        SlowTime(() =>
        {
            //delay this if we want animal to hit the objective collider and bounce
            ObjectiveCompleted(interactingAnimal);
        });

        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(interactingAnimal.Player, EmotionType.Happy);

        TrashHeistCommandDispatcher.SendUpdatePlayerObjectivesCommand(interactingAnimal.Player, starValue, false, true, true);

        Host_MissionResultsTracker.Instance?.MarkHeistFirstCollector(interactingAnimal.Player);

        return true;
    }

    private IEnumerator PlaySFXThenFanfare()
    {
        TrashHeistAudioController.Instance.PlayAudio(starCollectSound, 0, 1f);
        yield return new WaitForSecondsRealtime(1f);
        yield return TrashHeistBackgroundAudio.Instance.PauseBackgroundAndPlayOneShot("COLLECTSTAR2", 6f);
    }

    private void ObjectiveCompleted(Host_SpawnedAnimal interactingAnimal)
    {
        if (animatorToUse)
        {
            starModel.SetActive(false);
        } 

        //objectiveModel.SetActive(false);
        //objectiveCollider.SetActive(false);
        if (TryGetNextAvailableStar(out Host_WorldStar star))
        {
            interactingAnimal.SetInStarAnimation(true);

            StartCoroutine(WaitThenStartStarAnim(interactingAnimal, star));
        }

        objectiveTrigger.SetActive(false);

    }

    private IEnumerator WaitThenStartStarAnim(Host_SpawnedAnimal interactingAnimal, Host_WorldStar star)
    {
        yield return new WaitForSeconds(0.5f);

        StartCoroutine(StarObjectiveAnimation(interactingAnimal, star));
    }

    private bool TryGetNextAvailableStar(out Host_WorldStar star)
    {
        star = null;

        if (usedStars.Count >= starPool.Count)
            return false;

        List<Host_WorldStar> unused = starPool.Except(usedStars).ToList();
        if (unused.Count == 0)
            return false;

        star = unused[UnityEngine.Random.Range(0, unused.Count)];
        usedStars.Add(star);
        return true;
    }

    private IEnumerator StarObjectiveAnimation(Host_SpawnedAnimal interactingAnimal, Host_WorldStar star)
    {
        while (!interactingAnimal.isStopped)
            yield return null;

        star.MoveToObject(interactingAnimal.gameObject);

        yield return new WaitForSeconds(star.ParabolaTime);

        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(interactingAnimal.Player, EmotionType.Happy);

        StartCoroutine(DelayedShowItemUI(interactingAnimal.Player));

        yield return new WaitForSeconds(Host_PlaybackController.Instance.timeToShowItemUI + 1.5f);

        interactingAnimal.SetInStarAnimation(false);

        ContinuePlayerPlayback();

        gameObject.SetActive(false);
    }

    private IEnumerator DelayedShowItemUI(PlayerRef player)
    {
        yield return new WaitForSeconds(1f);

        if (Host_PlaybackController.Instance != null)
        {
            Host_PlaybackController.Instance.HandleItemActivation(player);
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

    #endregion
}