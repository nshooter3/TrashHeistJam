using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;
using System.Collections.Generic;
using Photon.Realtime;
using System;
using System.Collections;
using System.Linq;
using Devhouse.Tools.Coroutines.TaskRoutines;
using Random = UnityEngine.Random;
using ReadOnlyAttribute = Sirenix.OdinInspector.ReadOnlyAttribute;
using Unity.VisualScripting;
using LayerMask = UnityEngine.LayerMask;

public class Host_InteractableTrash : Host_BaseInteractableObject
{
    #region Variables

    [Title("Trash Specific")]

    [SerializeField]
    private MinigameTriggerBase minigameTrigger;

    [SerializeField]
    private GameObject trashModel;

    [SerializeField]
    private GameObject rippedTrashModel;

    [SerializeField]
    private GameObject trashCollider;

    [SerializeField]
    private Rigidbody trashLidRigidbody;

    [SerializeField]
    private GameObject playerClonePrefab;

    [SerializeField]
    private int numberOfClones = 3;

    private List<GameObject> clonesGenerated = new List<GameObject>();

    [Title("Trash Ejection")]

    [SerializeField]
    private int percentageToSpawnGoldenTrash = 40;

    [SerializeField]
    private List<GameObject> trashPropPrefabs;

    [SerializeField]
    private List<GameObject> goldenPropPrefabs;

    [SerializeField]
    private GameObject bombPrefab;

    [SerializeField]
    private int minStarsToSpawn = 2;

    [SerializeField]
    private int maxStarsToSpawn = 5;

    [SerializeField]
    private int minBombsToSpawn = 0;

    [SerializeField]
    private int maxBombsToSpawn = 1;

    [SerializeField]
    private int numberOfTrashToSpawn = 5;

    [SerializeField]
    private float ejectForce = 5f;

    [SerializeField]
    private float ejectUpwardForce = 10f;

    [SerializeField]
    private bool shouldTipOver;

    [SerializeField]
    private float tipThresholdAngle = 60f;

    private bool hasEjectedTrash = false;

    private bool hasTippedOver = false;

    private List<GameObject> spawnedTrashInstances = new List<GameObject>();

    [SerializeField, FoldoutGroup("Sounds")]
    private List<THAudioSO> hiddenStarSounds;

    [Title("Star Reward")]

    [SerializeField]
    private List<Host_WorldStar> starPool;

    private HashSet<Host_WorldStar> usedStars = new();

    [SerializeField]
    [Range(0f, 1f)]
    private float chanceToGiveStar = 0.5f;

    [SerializeField]
    private GameObject starsVFX;

    //[Title("Camera")]

    //[SerializeField]
    //private float cameraPauseSeconds = 1f;

    //[SerializeField] 
    //private bool pauseUsesUnscaledTime = true;

    [SerializeField, FoldoutGroup("Time Scale")]
    [Range(0.01f, 1f)] private float minTimeScale = 0.1f;

    [SerializeField, FoldoutGroup("Time Scale")]
    private float slowDuration = 1.5f;

    [SerializeField, FoldoutGroup("Time Scale")]
    private float transitionTime = 0.05f;

    [SerializeField, FoldoutGroup("Interaction Gate")]
    private LayerMask interactionBlockers;

    [SerializeField, FoldoutGroup("Interaction Gate")]
    private float losHeight = 0.8f;

    [Title("Preview")]

    [SerializeField, ReadOnly]
    private Host_SpawnedAnimal heldPlayer;

    [SerializeField, ReadOnly]
    private Vector3 heldVelocity;

    #endregion

    #region Unity Methods

    private void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
    }

    private void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    #endregion
    
    #region Quantum Callbacks

    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        if (callback.newState == TrashHeistGameState.MissionResults)
        {
            foreach (GameObject trash in spawnedTrashInstances)
            {
                if (trash != null)
                {
                    Destroy(trash);
                }
            }
            spawnedTrashInstances.Clear();
        }
    }
    
    #endregion
    
    #region Core Methods

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        if (!HasClearLOS(interactingAnimal))
            return false;

        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableTrash)}");

        if (interactingAnimal == null || playerClonePrefab == null)
            return false;

        if (interactingAnimal.myClass == AnimalClasses.Wildcard)
        {
            CloneUtility.SpawnPlayerClones(interactingAnimal, playerClonePrefab, numberOfClones, clonesGenerated);
        }

        if (trashLidRigidbody != null)
        {
            trashLidRigidbody.isKinematic = false;
        }

        if (minigameTrigger)
        {
            minigameTrigger.TryTriggerMinigame(interactingAnimal);
            return true;
        }
        else if (!hasEjectedTrash)
        {
            //Host_CameraController.Instance?.PauseCameraFor(cameraPauseSeconds, pauseUsesUnscaledTime);
            //StopPlayerPlayback(interactingAnimal);
            //interactingAnimal.AddEndOfTurnInteraction();
            //interactingAnimal.SetInObjective(true);

            //ApplyLocalSlowMo(interactingAnimal);
            CreateTrashObjects(interactingAnimal);

            SlowTime();

            //float releaseAfter = (transitionTime * 2f) + slowDuration + 0.1f;
            //TaskRoutine.Delay(releaseAfter, () =>
            //{
            //    if (interactingAnimal)
            //    {
            //        interactingAnimal.SetInObjective(false);
            //        interactingAnimal.CompleteEndOfTurnInteraction();
            //    }
            //}, realtime: true);

            if (UnityEngine.Random.value < chanceToGiveStar)
            {
                TryGiveStarToPlayer(interactingAnimal);
            }
        }

        return true;
    }

    //used for scooter fall over story beat
    public void TipTrashOver(Vector3 pushDirection)
    {
        pushDirection.y = 0;
        pushDirection.Normalize();

        Quaternion tipRotation = Quaternion.LookRotation(pushDirection) * Quaternion.Euler(90f, 0f, 0f);

        float heightOffset = 1.5f; 
        Vector3 originalPos = transform.position;
        Vector3 liftedPos = originalPos + Vector3.up * heightOffset;

        StartCoroutine(SmoothTipOver(tipRotation, liftedPos));
    }
    
    #endregion
    
    #region Helpers
    
    private void CreateTrashObjects(Host_SpawnedAnimal interactingAnimal)
    {
        if (trashPropPrefabs == null || trashPropPrefabs.Count == 0)
            return;

        hasEjectedTrash = true;

        // tipping trash can over
        if (shouldTipOver)
        {
            Vector3 pushDirection = (transform.position - interactingAnimal.transform.position).normalized;
            //TipTrashOver(pushDirection);
            EnablePhysicsFall(pushDirection);
            TrashcanFallOverSFX();
        }
        else if (rippedTrashModel != null) 
        {
            trashModel.SetActive(false);
            rippedTrashModel.SetActive(true);
        }

        SpawnTrashItems(interactingAnimal);

        //TaskRoutine.Start(WaitForTrashToSpawn(interactingAnimal));
    }

    private IEnumerator WaitForTrashToSpawn(Host_SpawnedAnimal interactingAnimal)
    {
        yield return new WaitForSeconds(1.5f);

        ContinuePlayerPlayback();
    }

    private void SpawnTrashItems(Host_SpawnedAnimal interactingAnimal)
    {
        bool isTrashBag = rippedTrashModel != null;

        // clamp just in case
        int goldenChance = Mathf.Clamp(percentageToSpawnGoldenTrash, 0, 100);

        for (int i = 0; i < numberOfTrashToSpawn; i++)
        {
            // decide if this spawn should be golden
            bool tryGolden = UnityEngine.Random.Range(0, 100) < goldenChance;

            // pick which list to use, with safe fallbacks
            List<GameObject> sourceList = null;
            if (tryGolden && goldenPropPrefabs != null && goldenPropPrefabs.Count > 0)
            {
                sourceList = goldenPropPrefabs;
            }
            else if (trashPropPrefabs != null && trashPropPrefabs.Count > 0)
            {
                sourceList = trashPropPrefabs;
            }
            else if (goldenPropPrefabs != null && goldenPropPrefabs.Count > 0)
            {
                // fallback to golden if trash list is empty
                sourceList = goldenPropPrefabs;
            }
            else
            {
                // nothing to spawn
                continue;
            }

            // choose a random prefab
            GameObject prefab = sourceList[UnityEngine.Random.Range(0, sourceList.Count)];
            if (prefab == null) continue;

            InstantiateTrash(prefab, isTrashBag);
        }

        int numberOfStarsToSpawn = Random.Range(minStarsToSpawn, maxStarsToSpawn + 1);
        Host_AnimalCollisionHandler collisionHandler = interactingAnimal.GetComponent<Host_AnimalCollisionHandler>();
        if(collisionHandler != null)
        {
            for (int i = 0; i < numberOfStarsToSpawn; i++)
            {
                collisionHandler.TryFindSafeDropPoint(transform.position, out var end);

                Vector3 start = transform.position + Vector3.up * 1.1f;
                var star = Instantiate(collisionHandler.droppedStarPrefab, start, Quaternion.identity);
                star.InitToLand(end, collisionHandler.dropArcHeight);
            }
        }

        int numberOfBombsToSpawn = Random.Range(minBombsToSpawn, maxBombsToSpawn + 1);
        for (int i = 0; i < numberOfBombsToSpawn; i++)
        {
            InstantiateTrash(bombPrefab, isTrashBag);
        }
    }

    private void InstantiateTrash(GameObject prefab, bool isTrashBag)
    {
        // instantiate near the trash can
        Vector3 spawnPosition = transform.position + Vector3.up * 2f;
        GameObject newTrash = Instantiate(prefab, spawnPosition, UnityEngine.Random.rotation);
        spawnedTrashInstances.Add(newTrash);

        // add force
        if (newTrash.TryGetComponent(out Rigidbody rb))
        {
            Vector3 ejectDir = (UnityEngine.Random.insideUnitSphere + Vector3.up).normalized;
            rb.AddForce(ejectDir * ejectForce + Vector3.up * ejectUpwardForce, ForceMode.Impulse);
        }

        // ignore collision with tall trash bag collider (only for trash bags)
        if (isTrashBag && trashCollider != null)
        {
            Collider trashBagCollider = trashCollider.GetComponentInChildren<Collider>();
            Collider[] trashItemColliders = newTrash.GetComponentsInChildren<Collider>();

            StartCoroutine(DelayIgnoreCollision(trashBagCollider, trashItemColliders, newTrash.name, 2f));
        }
    }

    private IEnumerator DelayIgnoreCollision(Collider trashBagCollider, Collider[] trashItemColliders, string trashName, float delay)
    {
        yield return new WaitForSeconds(delay);

        foreach (var trashItemCollider in trashItemColliders)
        {
            Physics.IgnoreCollision(trashBagCollider, trashItemCollider);
        }
    }

    private IEnumerator SmoothTipOver(Quaternion targetRotation, Vector3 liftedPosition)
    {
        float duration = 0.5f;
        float elapsed = 0f;

        Quaternion initialRotation = transform.rotation;
        Vector3 initialPosition = transform.position;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            transform.rotation = Quaternion.Slerp(initialRotation, targetRotation, t);
            transform.position = Vector3.Lerp(initialPosition, liftedPosition, t);

            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.rotation = targetRotation;
        transform.position = liftedPosition;
    }

    private void EnablePhysicsFall(Vector3 pushDirection)
    {
        if (trashModel.TryGetComponent(out Rigidbody rb))
        {
            rb.isKinematic = false;
            rb.useGravity = true;

            Vector3 torqueAxis = Vector3.Cross(Vector3.up, pushDirection).normalized;
            float torqueStrength = 100f;

            rb.AddTorque(torqueAxis * torqueStrength, ForceMode.Impulse);
        }
        else
        {
            Debug.LogWarning("Trash model does not have Rigidbody.");
        }
    }

    private void TrashcanFallOverSFX()
    {
        string[] trashcanFallOver = { "TRASHCAN1", "TRASHCAN2", "TRASHCAN3", "TRASHCAN4" };
        string randomTrashcanSFX = trashcanFallOver[Random.Range(0, trashcanFallOver.Length)];
        TrashHeistAudioController.Instance.PlayAudio(randomTrashcanSFX, 0, 1f);
    }

    private void TryGiveStarToPlayer(Host_SpawnedAnimal animal)
    {
        if (TryGetNextAvailableStar(out Host_WorldStar star))
        {
            animal.SetInStarAnimation(true);

            star.gameObject.SetActive(true);

            TryInstantiateVFX(starsVFX);

            // Detach from any parent
            star.transform.SetParent(null);

            // Start spawn position just above trash can
            Vector3 spawnPos = transform.position + Vector3.up;
            star.transform.position = spawnPos;

            // Give it a little pop-up and fall animation
            StartCoroutine(SpawnAndAnimateStar(animal, star, spawnPos));
        }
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

    private IEnumerator SpawnAndAnimateStar(Host_SpawnedAnimal animal, Host_WorldStar star, Vector3 spawnPos)
    {
        THAudioSO randomSelectedAudio = hiddenStarSounds[Random.Range(0, hiddenStarSounds.Count)];
        TrashHeistAudioController.Instance.PlayAudio(randomSelectedAudio, 0f, 1f);
        
        Vector3 peakPos = spawnPos + Vector3.up * 10f;

        float riseDuration = 0.25f;
        //float fallDuration = 0.3f;
        float elapsed = 0f;

        // rise
        while (elapsed < riseDuration)
        {
            float t = elapsed / riseDuration;
            star.transform.position = Vector3.Lerp(spawnPos, peakPos, t);
            elapsed += Time.deltaTime;
            yield return null;
        }

        //// fall
        //elapsed = 0f;
        //Vector3 groundPos = spawnPos; 
        //while (elapsed < fallDuration)
        //{
        //    float t = elapsed / fallDuration;
        //    star.transform.position = Vector3.Lerp(peakPos, groundPos, t);
        //    elapsed += Time.deltaTime;
        //    yield return null;
        //}

        // wait until player stops moving
        TaskRoutine.Start(WaitForAnimalToStopAndMoveStar(animal, star));
    }
    private IEnumerator DelayedShowItemUI(PlayerRef player)
    {
        yield return new WaitForSecondsRealtime(1f);

        if (Host_PlaybackController.Instance != null)
        {
            Host_PlaybackController.Instance.HandleItemActivation(player);
        }
    }

    private IEnumerator WaitForAnimalToStopAndMoveStar(Host_SpawnedAnimal animal, Host_WorldStar star)
    {
        // wait until animal slows down enough
        while (!animal.isStopped)
            yield return null;

        // move star to the player
        star.MoveToObject(animal.gameObject);

        yield return new WaitForSecondsRealtime(star.ParabolaTime);

        TrashHeistCommandDispatcher.SendUpdatePlayerObjectivesCommand(animal.Player, 1, false, true, false);

        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(animal.Player, EmotionType.Happy);

        StartCoroutine(DelayedShowItemUI(animal.Player));

        yield return new WaitForSecondsRealtime(Host_PlaybackController.Instance.timeToShowItemUI + 1.5f);

        //player.setwaitingforstar(false)
        animal.SetInStarAnimation(false);

        ContinuePlayerPlayback();
    }

    private void TryInstantiateVFX(GameObject vfx)
    {
        if (vfx != null)
            Instantiate(vfx, transform.position, Quaternion.identity);
    }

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

    private void ApplyLocalSlowMo(Host_SpawnedAnimal animal)
    {
        var dilate = animal.GetComponent<LocalTimeDilation>();
        if (!dilate) dilate = animal.gameObject.AddComponent<LocalTimeDilation>();
        dilate.Begin(minTimeScale, transitionTime, slowDuration);
    }

    private bool HasClearLOS(Host_SpawnedAnimal animal)
    {
        Vector3 a = animal.transform.position + Vector3.up * losHeight;
        // prefer a real collider if available
        var targetCol = (trashCollider ? trashCollider.GetComponentInChildren<Collider>() : null)
                        ?? GetComponentInChildren<Collider>();
        Vector3 b = targetCol ? targetCol.bounds.center : (transform.position + Vector3.up * losHeight);

        return !Physics.Linecast(a, b, interactionBlockers, QueryTriggerInteraction.Ignore);
    }

    #endregion
}
