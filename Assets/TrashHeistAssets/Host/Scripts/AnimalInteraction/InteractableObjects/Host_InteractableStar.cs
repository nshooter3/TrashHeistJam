using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.Logging;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Host_InteractableStar : Host_BaseInteractableObject
{
    #region Variables

    [Title("Star Reward")]

    [SerializeField]
    private GameObject debugVisualizer;

    [SerializeField]
    private int starValue = 5;

    [SerializeField]
    private List<Host_WorldStar> starPool;

    private HashSet<Host_WorldStar> usedStars = new();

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


    [Title("Preview")]
    [SerializeField, ReadOnly]
    private Host_SpawnedAnimal playerWhoClaimedStar;

    [SerializeField, ReadOnly]
    private Host_SpawnedAnimal heldPlayer;

    [SerializeField, ReadOnly]
    private Vector3 heldVelocity;

    [SerializeField]
    private GameObject starTrigger;

    #endregion

    private void Start()
    {
        debugVisualizer.SetActive(false);
    }

    public void ClaimStarForPlayer(Host_SpawnedAnimal player)
    {
        playerWhoClaimedStar = player;
    }

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        //There is a chance you could drag stars into other players but remove this for now to avoid weird non collect bug
        //if(playerWhoClaimedStar != null && playerWhoClaimedStar != interactingAnimal)
        //return false;

        Magnetism magnet = GetComponent<Magnetism>();
        if(magnet != null)
            magnet.StopMagnet();

        starTrigger.SetActive(false);

        //spawn explosive particle effect
        TryInstantiateVFX(starsVFX);

        //sfx
        float nextPitch = interactingAnimal ? interactingAnimal.GetNextStarCollectPitch() : 1f;
        TrashHeistAudioController.Instance.PlayAudioWithPitch(starCollectSound, 0f, 1f, nextPitch);

        //SlowTime(() =>
        //{
        //delay this if we want animal to hit the objective collider and bounce
        GiveStar(interactingAnimal);
        //});

        interactingAnimal.OnStarsCollected(starValue);

        TrashHeistCommandDispatcher.SendUpdatePlayerObjectivesCommand(interactingAnimal.Player, starValue, false, true, true);
        Host_MissionResultsTracker.Instance?.Add(interactingAnimal.Player, ScoreType.MinorStar, starValue);
        return true;
    }
    public void StopPlayerPlayback(Host_SpawnedAnimal interactingAnimal)
    {
        interactingAnimal.SetInObjective(true);

        heldPlayer = interactingAnimal;
        heldVelocity = interactingAnimal.Rigidbody.linearVelocity;
        interactingAnimal.Rigidbody.linearVelocity = Vector3.zero;
        heldPlayer.Rigidbody.isKinematic = true;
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

    void TryInstantiateVFX(GameObject vfx)
    {
        if (vfx != null)
            Instantiate(vfx, transform.position, Quaternion.identity);
    }

    private void GiveStar(Host_SpawnedAnimal interactingAnimal)
    {
        //if (animatorToUse)
        //{
        //    starModel.SetActive(false);
        //}

        if (TryGetNextAvailableStar(out Host_WorldStar star))
        {
            interactingAnimal.SetInStarAnimation(true);
            StartCoroutine(StarAnimation(interactingAnimal, star));

            //animate star into player character
            //StartCoroutine(WaitThenStartStarAnim(interactingAnimal, star));
        }
    }

    private IEnumerator WaitThenStartStarAnim(Host_SpawnedAnimal interactingAnimal, Host_WorldStar star)
    {
        yield return new WaitForSeconds(0.5f);

        StartCoroutine(StarAnimation(interactingAnimal, star));
    }

    private IEnumerator StarAnimation(Host_SpawnedAnimal interactingAnimal, Host_WorldStar star)
    {
        //while (!interactingAnimal.isStopped)
        //yield return null;

        //star.MoveToObject(interactingAnimal.gameObject);
        star.gameObject.SetActive(false);
        //yield return new WaitForSeconds(star.ParabolaTime);
        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(interactingAnimal.Player, EmotionType.Happy);

        interactingAnimal.SetInStarAnimation(false);

        ContinuePlayerPlayback();
        yield return null;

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
}
