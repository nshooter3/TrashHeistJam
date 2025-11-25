using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.Logging;
using Quantum;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static System.TimeZoneInfo;
using LayerMask = UnityEngine.LayerMask;

public class Host_InteractableDroppedStar : Host_BaseInteractableObject
{
    #region Variables

    [SerializeField] private GameObject debugVisualizer;

    [Header("Refs")]
    [SerializeField] private Host_WorldStar worldStar;   
    [SerializeField] private Collider pickupTrigger;
    [SerializeField] private Transform starVisual;
    [SerializeField] private LayerMask wallMask;     // same as starWallMask
    [SerializeField] private LayerMask groundMask;   // same as groundLayers

    [Header("Motion")]
    [SerializeField] private float defaultArcHeight = 2.0f;

    [Header("Pickup")]
    [SerializeField] private int starValue = 1;
    [SerializeField] private bool useSlowmoOnPickup = false;
    [SerializeField] private float starRadius = 0.25f;


    [SerializeField, FoldoutGroup("Time Scale"), Range(0.01f, 1f)]
    private float minTimeScale = 0.1f;
    [SerializeField, FoldoutGroup("Time Scale")]
    private float slowDuration = 3f;
    [SerializeField, FoldoutGroup("Time Scale")]
    private float transitionTime = 0.05f;


    [Header("VFX/SFX")]
    [SerializeField] private GameObject landVFX;
    [SerializeField] private GameObject collectVFX;
    [SerializeField] private THAudioSO landSFX;
    [SerializeField] private THAudioSO collectSFX;

    [SerializeField, FoldoutGroup("Hit Flash")]
    private bool flashOnSpawn = true;

    [SerializeField, FoldoutGroup("Hit Flash")]
    private float starFlashSeconds = 1.25f;

    [SerializeField, FoldoutGroup("Hit Flash")]
    private float starFlashHz = 8f;

    //[Header("Lifetime")]
    //[SerializeField] private float autoDespawnSeconds = 12f;

    private bool armed;      // becomes true when WorldStar finishes arc
    private bool consumed;   // guard against double interact

    #endregion

    #region Unity Methods

    protected void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
    }


    protected void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }
    private void Awake()
    {
        if (worldStar) worldStar.OnLanded += Arm;
    }

    private void OnDestroy()
    {
        if (worldStar) worldStar.OnLanded -= Arm;
    }

    private void Start()
    {
        if (debugVisualizer) debugVisualizer.SetActive(false);
        if (pickupTrigger) pickupTrigger.enabled = false; // off until landed
    }

    #endregion
    #region Quantum Callbacks

    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        Frame f = callback.Game.Frames.Verified;

        if (callback.newState == TrashHeistGameState.LoadMission)
        {
            Destroy(gameObject);
        }

    }

    #endregion
    #region Core Methods

    //called by spawner after Instantiate. Kicks off the arc on the WorldStar child
    public void InitToLand(Vector3 end, float customArcHeight = -1f)
    {
        armed = false;
        consumed = false;

        if (pickupTrigger) pickupTrigger.enabled = false;

        if (!worldStar)
        {
            Debug.LogWarning("[DroppedStar] WorldStar reference missing.");
            return;
        }

        float arc = (customArcHeight > 0f) ? customArcHeight : defaultArcHeight;
        worldStar.SetArcHeight(arc);
        worldStar.MoveInParabolicArc(end, 1f, keepVisibleAtEnd: true);
    }

    private void Arm()
    {
        if (landVFX) Instantiate(landVFX, transform.position, Quaternion.identity);
        if (landSFX) TrashHeistAudioController.Instance.PlayAudio(landSFX, 0, 1f);

        if (pickupTrigger) pickupTrigger.enabled = true;
        armed = true;

        StartCoroutine(PostLandSafetySweep());
    }


    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        if (!armed || consumed || !interactingAnimal)
            return false;

        consumed = true;
        if (pickupTrigger) pickupTrigger.enabled = false;

        // play pickup VFX/SFX here
        if (collectVFX)
            Instantiate(collectVFX, interactingAnimal.transform.position, Quaternion.identity);

        if (collectSFX)
        {
            float nextPitch = interactingAnimal ? interactingAnimal.GetNextStarCollectPitch() : 1f;
            TrashHeistAudioController.Instance.PlayAudioWithPitch(collectSFX, 0f, 1f, nextPitch);
        }

        // start the pickup sequence we’ll do slowmo first (if enabled),
        // then launch the star animation, then award & destroy.
        if (useSlowmoOnPickup)
        {
            SlowTime(() => StartPickupSequence(interactingAnimal));
        }
        else
        {
            StartPickupSequence(interactingAnimal);
        }

        return true;
    }

    private IEnumerator PostLandSafetySweep()
    {
        yield return null; 

        SnapToGround();
        DepenetrateFromWalls();

        // tiny re snap after nudges
        SnapToGround();
    }

    private void SnapToGround()
    {
        if (Physics.Raycast(transform.position + Vector3.up * 2f, Vector3.down, out var hit, 6f, groundMask, QueryTriggerInteraction.Ignore))
        {
            transform.position = hit.point + Vector3.up * (starRadius + 0.01f);
        }
    }

    // push out of any walls we might be touching
    private void DepenetrateFromWalls()
    {
        var myCol = pickupTrigger ? pickupTrigger : GetComponent<Collider>();
        if (!myCol) return;

        // small sphere around us to find offenders
        var overlaps = Physics.OverlapSphere(transform.position, starRadius * 1.1f, wallMask, QueryTriggerInteraction.Ignore);
        foreach (var other in overlaps)
        {
            if (Physics.ComputePenetration(
                myCol, transform.position, transform.rotation,
                other, other.transform.position, other.transform.rotation,
                out var dir, out float dist))
            {
                transform.position += dir * (dist + 0.01f);
            }
        }
    }

    private void SlowTime(Action onSlowComplete = null)
    {
        float ogTimeScale = Time.timeScale;
        Host_GameSceneController.Instance.TrySlowTime(
            minTimeScale, ogTimeScale, transitionTime, slowDuration,
            () => onSlowComplete?.Invoke()
        );
    }

    public void StartFlashingNow(float seconds, float? hzOverride = null)
    {
        if (!flashOnSpawn) return;

        var root = starVisual ? starVisual.gameObject : gameObject;
        Host_GameSceneController.Instance.StartBlink(
            root,
            seconds,
            hzOverride ?? starFlashHz,
            useUnscaledTime: true,
            forceVisibleAtEnd: true
        );
    }

    private void StartPickupSequence(Host_SpawnedAnimal interactingAnimal)
    {
        // if we have a worldStar, animate it to the player, then award.
        if (worldStar)
        {
            StartCoroutine(AnimateStarToPlayerThenAward(interactingAnimal));
        }
        else
        {
            // fallback: no star component, award immediately 
            AwardAndDestroy(interactingAnimal);
        }
    }

    private IEnumerator AnimateStarToPlayerThenAward(Host_SpawnedAnimal interactingAnimal)
    {
        //yield return new WaitForSeconds(0.5f);

        // kick off the flight to the player
        //worldStar.MoveToObject(interactingAnimal.gameObject);

        // wait for the star's parabola time to elapse
        //float t = Mathf.Max(0.0f, worldStar.ParabolaTime);
        //yield return new WaitForSeconds(t);

        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(interactingAnimal.Player, EmotionType.Happy);

        // finally award and clean up the dropped star object
        AwardAndDestroy(interactingAnimal);

        yield return null;
    }

    private void AwardAndDestroy(Host_SpawnedAnimal interactingAnimal)
    {
        if (QuantumHelper.CurrentGame != null)
        {
            TrashHeistCommandDispatcher.SendUpdatePlayerObjectivesCommand(interactingAnimal.Player, starValue, false, true, false);
            Host_MissionResultsTracker.Instance?.Add(interactingAnimal.Player, ScoreType.StolenStar, starValue);
            interactingAnimal.OnStarsCollected(starValue);
        }

        Destroy(gameObject);
    }

    #endregion
}
