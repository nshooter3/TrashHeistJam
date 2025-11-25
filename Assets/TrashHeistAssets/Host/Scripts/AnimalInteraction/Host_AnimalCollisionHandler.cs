using System;
using System.Collections.Generic;

using Photon.Deterministic;
using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.Logging;
using LayerMask = UnityEngine.LayerMask;
using UnityEngine.UI;
using System.Collections;
using SomethingSpecial.TrashHeist;
using UnityEngine.AI;
using NavMesh = UnityEngine.AI.NavMesh;
using static Unity.Burst.Intrinsics.X86.Avx;
using Unity.VisualScripting;
using Quantum.Physics2D;
using static UnityEngine.Rendering.DebugUI.Table;

public class Host_AnimalCollisionHandler : DevhouseMonoBehaviour
{
    #region Variables

    [Title("Settings")]

    [SerializeField, FoldoutGroup("References")]
    private Host_SpawnedAnimal spawnedAnimal;

    [SerializeField, FoldoutGroup("References")]
    public SphereCollider playerPushTrigger;

    [SerializeField, FoldoutGroup("References")]
    public SphereCollider birdGustTrigger;

    [SerializeField, FoldoutGroup("References")]
    private SphereCollider playerBirdTrigger;

    [SerializeField, FoldoutGroup("Hit Another Player")]
    [Range(0.01f, 1f)] private float minTimeScale = 0.1f;

    [SerializeField, FoldoutGroup("Hit Another Player")]
    private float slowDuration = 3f;

    [SerializeField, FoldoutGroup("Hit Another Player")]
    private float transitionTime = 0.05f;

    [SerializeField, FoldoutGroup("Hit Another Player")]
    private string animationClipToPlay;

    [SerializeField, FoldoutGroup("Hit Another Player")]
    private string reverseAnimationClipToPlay;

    [SerializeField, FoldoutGroup("VFX")]
    private GameObject impactVFX;

    [SerializeField, FoldoutGroup("VFX")]
    private LayerMask excludeLayers;

    [SerializeField, FoldoutGroup("VFX")]
    private float impactVFXAutoOff = 2.0f;

    [SerializeField, FoldoutGroup("SFX")]
    private THAudioSO[] impactSFX;

    [SerializeField, FoldoutGroup("SFX"), InfoBox("Velocity at which volume will equal 1")]
    private float velocityVolumeRatio;

    [Title("Bird Ability Settings")]

    [SerializeField, FoldoutGroup("Flying")]
    private float flyHeight = 3.0f;

    [SerializeField, FoldoutGroup("Flying")]
    private LayerMask birdFlyDetectionLayers;

    [SerializeField, FoldoutGroup("Flying")]
    private LayerMask wallLayerMask;

    [SerializeField, FoldoutGroup("Flying")]
    private LayerMask birdGustLayerMask;

    [SerializeField, FoldoutGroup("Flying")]
    private float detectionDistance = 5f;

    [SerializeField, FoldoutGroup("Flying")]
    private float flyLerpDuration = 0.2f; // how long to lerp to full height

    [SerializeField, FoldoutGroup("Flying")]
    private float flyForwardDistance = 5f;

    [SerializeField, FoldoutGroup("Flying")]
    private float velocityThreshold = 0.1f;

    [SerializeField, FoldoutGroup("Flying")]
    private GameObject featherVFX;

    [SerializeField, FoldoutGroup("Flying")]
    private float birdGustRadiusMultiplier;

    [SerializeField, FoldoutGroup("Flying")]
    private float birdGustDuration = 0.75f;

    [SerializeField, FoldoutGroup("Flying")]
    private float birdGustForceMultiplier = 1200f; //TODO: move this to a scriptable Object

    [SerializeField, FoldoutGroup("Flying")]
    private float birdGustEndSpeedMultiplier = 1.35f;

    [SerializeField, FoldoutGroup("Flying"), Range(0f, 1f)]

    private float birdGustAnimStartNormalized = 0.35f;
    [SerializeField, FoldoutGroup("Flying")]
    private GameObject birdGustAnimatedAttackRing;

    [Title("Opposum Defense Settings")]
    [SerializeField, FoldoutGroup("Opposum Defense")]
    public GameObject opossumExclamationMarkVFX;
    [SerializeField, FoldoutGroup("Opposum Defense")]
    private bool opposumDefenseActive = false;
    [SerializeField, FoldoutGroup("Opposum Defense")]
    public SphereCollider defenseTrigger;
    [SerializeField, FoldoutGroup("Opposum Defense")]
    private GameObject oppossumAnimatedDefenseRing;

    [Title("Raccoon Paws Steal Settings")]
    [SerializeField, FoldoutGroup("Raccoon Steal")]
    public SphereCollider raccoonStealTrigger;
    [SerializeField, FoldoutGroup("Raccoon Steal")]
    private LayerMask stealInteractionLayers;
    [SerializeField, FoldoutGroup("Raccoon Steal")]
    public float raccoonStealRadius;
    [SerializeField, FoldoutGroup("Raccoon Steal")]
    private float stealCooldownPerVictim = 0.25f;
    [SerializeField, FoldoutGroup("Raccoon Steal"), Min(1)]
    private int raccoonStealStarsPerHit = 3;
    //[SerializeField, FoldoutGroup("Raccoon Steal")]
    //private float raccoonStealCooldown = 0.25f;
    private bool raccoonStealActive = false;
    private readonly Collider[] _pawHitsBuffer = new Collider[8];
    //// cooldown per target
    //private readonly Dictionary<Host_SpawnedAnimal, float> raccoonLastRepelTime = new();

    private bool isFlying = false;
    private bool isHit = false;

    private Vector3 originalPosition;

    private int playerLayer;

    private bool isPreparingToFly = false;

    private float flightTimer = 0f;

    private Vector3 flightStartPos;

    private Vector3 flightTargetPos;

    [SerializeField]
    private LayerMask escapeVanLayer;

    [SerializeField]
    private LayerMask obstructionLayers;

    // === Star Drop Mode ===
    [SerializeField, FoldoutGroup("Star Drop Mode")]
    private bool useDropStarsMode = true;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    private int starsToDropOnHit = 1;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    public Host_InteractableDroppedStar droppedStarPrefab;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    private LayerMask groundLayers;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    private float dropScatterRadius = 1.75f;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    public float dropArcHeight = 2.25f;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    private float dropCooldownPerVictim = 0.75f;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    private LayerMask starWallMask;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    private float starRadius = 0.25f;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    private int dropPointTries = 10;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    private float losHeight = 0.8f;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    private float navmeshSample = 2.0f;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    private float victimFlashOnDropSeconds = 1.25f;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    private float starFlashOnDropSeconds = 1.25f;

    [SerializeField, FoldoutGroup("Star Drop Mode")]
    private float dropFlashHz = 8f;

    private readonly Dictionary<Host_SpawnedAnimal, float> lastDropTimeByVictim = new();

    [Title("Preview")]

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private List<GameObject> collidingObjects;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private List<GameObject> collidingTriggers;

    private Dictionary<AnimalClasses, string> hitAnimationsByClass = new Dictionary<AnimalClasses, string>
    {
        { AnimalClasses.Hacker, "Hit_Rat" },
        { AnimalClasses.Muscle, "Hit_Possum" },
        { AnimalClasses.Wildcard, "Hit_Roach" },
        { AnimalClasses.Lockpick, "Hit_Raccoon" },
        { AnimalClasses.Scout, "Hit_Bird" },
    };

    private Dictionary<AnimalClasses, string> getUpAnimationsByClass = new Dictionary<AnimalClasses, string>
    {
        { AnimalClasses.Hacker, "GetUp_Rat" },
        { AnimalClasses.Muscle, "GetUp_Opossum" },
        { AnimalClasses.Wildcard, "GetUp_Roach" },
        { AnimalClasses.Lockpick, "GetUp_Raccoon" },
        { AnimalClasses.Scout, "GetUp_Bird" },
    };

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private Coroutine hitStateCoroutine;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private int hitStateToken = 0;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool OpossumIsRotatedToDefend;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    Quaternion originalOpossumRotation;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private HashSet<Host_SpawnedAnimal> birdsAlreadyHitThisFlight = new HashSet<Host_SpawnedAnimal>();

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool alreadyStolen;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool birdGustFiredThisTurn = false;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private Coroutine birdGustPulseCo;

    private readonly Dictionary<Host_SpawnedAnimal, float> lastStealTimeByVictim = new();

    private readonly HashSet<Host_SpawnedAnimal> _uniqueVictimsThisSweep = new();

    #endregion

    #region Unity Methods

    private void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnPlayerStoleObjective>(this, Quantum_OnPlayerStoleObjective);
    }

    private void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    private void Awake()
    {
        originalPosition = transform.position;

        playerLayer = LayerMask.NameToLayer("Player");
    }

    private void Start()
    {
        if (spawnedAnimal.myClass != AnimalClasses.Muscle && playerPushTrigger != null)
        {
            playerPushTrigger.enabled = false;
        }

        if (birdGustTrigger != null)
        {
            birdGustTrigger.enabled = false;
        }

        if (spawnedAnimal.myClass != AnimalClasses.Lockpick && raccoonStealTrigger != null)
        {
            raccoonStealTrigger.enabled = false;
        }

        if (spawnedAnimal.myClass == AnimalClasses.Muscle && playerBirdTrigger != null)
        {
            playerBirdTrigger.enabled = false;
        }
    }

    private void FixedUpdate()
    {
        FlightAbility();

        ImmovableAbility();

        RaccoonStealAbility();
    }

    private void OnCollisionEnter(Collision other)
    {
        ConsoleLog.Log($"Collision Enter with {other.gameObject.name} | {gameObject.name}");

        if (spawnedAnimal.IsTeleporting) return;

        if (!collidingObjects.Contains(other.gameObject))
            collidingObjects.Add(other.gameObject);

        if (!spawnedAnimal.realtimePlayback)
            return;

        if (other.gameObject.TryGetComponent(out Host_AnimalCollisionHandler animalCollision)
        && (spawnedAnimal.myClass != AnimalClasses.Lockpick
            || spawnedAnimal.IsRainbowShotActiveThisTurn))
        {
            HitAnotherPlayer(animalCollision.spawnedAnimal);
        }

        if (other.gameObject.TryGetComponent(out Host_StoryPopupTrigger trigger))
        {
            //find a way to remove the THInteractable.None
            trigger.TryTriggerStoryPopup(spawnedAnimal);
        }

        if (other.gameObject.TryGetComponent(out IAnimalInteractable interactable))
        {
            var tmp = other.gameObject.GetComponentInParent<Host_BaseInteractableObject>();

            interactable.TryInteract(spawnedAnimal, tmp.InteractableType);
        }

        if (!IsLayerExcluded(other.gameObject.layer, excludeLayers) && spawnedAnimal.realtimePlayback)
        {
            ApplyVFXAtCollisionPoint(other);

            THAudioSO randomSelectedAudio = impactSFX[UnityEngine.Random.Range(0, impactSFX.Length)];

            // calculate collision's volume based on velocity magnitude
            float velocity = spawnedAnimal.Rigidbody.linearVelocity.magnitude;
            float normalizedVolume = Mathf.Clamp01(velocity / velocityVolumeRatio);

            TrashHeistAudioController.Instance.PlayAudio(randomSelectedAudio, 0f, normalizedVolume);
            ConsoleLog.Log($"Impact velocity: {velocity}, normalized volume: {normalizedVolume}");
        }
    }

    private void OnCollisionExit(Collision other)
    {
        ConsoleLog.Log($"Collision Exit with {other.gameObject.name} | {gameObject.name}");

        if (collidingObjects.Contains(other.gameObject))
            collidingObjects.Remove(other.gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        ConsoleLog.Log($"Trigger Enter with {other.gameObject.name} | {gameObject.name}");

        // special case: drains should "claim" us even when its not our turn
        var drain = other.GetComponentInParent<Host_InteractableDrain>();
        if (drain != null && drain.IsEntryVent)
        {
            // if it's not our turn, remember this drain for later.
            if (!spawnedAnimal.realtimePlayback)
            {
                spawnedAnimal.QueueDrainTeleport(drain);
                return; 
            }
        }


        if (spawnedAnimal.IsTeleporting) return;

        if (!collidingTriggers.Contains(other.gameObject))
            collidingTriggers.Add(other.gameObject);

        if (!spawnedAnimal.realtimePlayback)
            return;

        //if (other.GetComponentInParent<Host_SpawnedAnimal>() is Host_SpawnedAnimal otherAnimal)
        //{
        //    OpossumDefense(otherAnimal);
        //}

        if (other.gameObject.TryGetComponent(out Host_StoryPopupTrigger trigger))
        {
            trigger.TryTriggerStoryPopup(spawnedAnimal);
        }

        if (other.gameObject.TryGetComponent(out IAnimalInteractable interactable))
        {
            var tmp = other.gameObject.GetComponentInParent<Host_BaseInteractableObject>();

            if (tmp != null)
            {
                interactable.TryInteract(spawnedAnimal, tmp.InteractableType);

                if (tmp.InteractableType == THInteractable.DamagingHazard)
                {
                    var hazard = tmp as Host_InteractableDamagingHazard
                                 ?? other.gameObject.GetComponentInParent<Host_InteractableDamagingHazard>();

                    bool damagesOnTouch = hazard == null || hazard.DamagesOnTouch;

                    if (damagesOnTouch) 
                        HitDamagingHazard();
                }
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        //worried this check may not do what we want a non active player is bumped off switches
        if (spawnedAnimal.Rigidbody.isKinematic || spawnedAnimal.isStopped)
            return;

        ConsoleLog.Log($"Trigger Exit with {other.gameObject.name} | {gameObject.name}");

        if (collidingTriggers.Contains(other.gameObject))
            collidingTriggers.Remove(other.gameObject);

        var tmp = other.GetComponentInParent<Host_BaseInteractableObject>();
        if (tmp != null)
        {
            bool isSpeedDrain = tmp is Host_InteractableSpeedDrain || tmp.InteractableType == THInteractable.SpeedDrain;

            if (!isSpeedDrain && (spawnedAnimal.Rigidbody.isKinematic || spawnedAnimal.isStopped))
                return;

            tmp.TryLeaveTrigger(spawnedAnimal, tmp.InteractableType);
        }
    }

    //right before it moves onto the next players turn we first do this
    public void CheckForEndOfTurnInteractions()
    {
        List<GameObject> validTriggeredObjects = new List<GameObject>();

        foreach (var triggeredObject in collidingTriggers)
        {
            if (triggeredObject != null)
            {
                validTriggeredObjects.Add(triggeredObject);
                ConsoleLog.Log($"Tracked Active Trigger: {triggeredObject.gameObject.name}");

                //var col = triggeredObject.GetComponent<Collider>() ?? triggeredObject.GetComponentInChildren<Collider>();
                //if (col && !HasClearLineOfSightTo(col)) continue; // skip occluded

                if (triggeredObject.TryGetComponent(out IAnimalInteractable interactable))
                {
                    var tmp = triggeredObject.gameObject.GetComponent<Host_BaseInteractableObject>();
                    if (tmp != null)
                    {
                        tmp.TryInteractEndOfTurn(spawnedAnimal, tmp.InteractableType);
                    }
                }
            }
        }
        collidingTriggers = validTriggeredObjects;
    }

    public GameObject[] GetCurrentlyTriggeredObject()
    {
        if (collidingTriggers.Count == 0) return null;

        return collidingTriggers.ToArray();
    }

    #endregion

    #region Quantum Callbacks

    private void Quantum_OnPlayerStoleObjective(EventOnPlayerStoleObjective callback)
    {
        Frame f = QuantumHelper.LatestVerifiedFrame;

        //hold both players for a time
        float ogTimeScale = Time.timeScale;
        Host_GameSceneController.Instance.TrySlowTime(minTimeScale, ogTimeScale, transitionTime, slowDuration);

        //star vfx?
    }

    #endregion

    #region Core Methods

    private void FlightAbility()
    {
        if (spawnedAnimal.IsTeleporting) return;
        if (spawnedAnimal.myClass == AnimalClasses.Scout)
        {
            // start flying if raycast hits obstacle trigger ahead
            if (!isFlying && !isPreparingToFly && spawnedAnimal.realtimePlayback)
            {
                Ray ray = new Ray(transform.position + Vector3.up * 0.5f, transform.forward);
                if (Physics.Raycast(ray, out RaycastHit hit, detectionDistance, birdFlyDetectionLayers, QueryTriggerInteraction.Collide))
                {
                    // only start flight if the first thing hit is a trigger AND not blocked by a wall
                    if (hit.collider.isTrigger && ((1 << hit.collider.gameObject.layer) & wallLayerMask) == 0)
                    {
                        // need to check bird velocity first before start flight
                        float velocityMagnitude = spawnedAnimal.Rigidbody.linearVelocity.magnitude;
                        if (velocityMagnitude > velocityThreshold)
                        {
                            StartFlightToAvoidObstacle();
                        }
                    }
                }
            }

            // lerp to flyHeight while moving forward
            if (isPreparingToFly)
            {
                flightTimer += Time.fixedDeltaTime;
                float progress = Mathf.Clamp01(flightTimer / flyLerpDuration);
                Vector3 nextPos = Vector3.Lerp(flightStartPos, flightTargetPos, progress);

                Vector3 movementDir = nextPos - spawnedAnimal.Rigidbody.position;
                float moveDistance = movementDir.magnitude;

                if (moveDistance > 0.0001f)
                {
                    if (spawnedAnimal.Rigidbody.SweepTest(movementDir, out RaycastHit hit, moveDistance))
                    {
                        // check if the hit collider is on a wall layer
                        if (((1 << hit.collider.gameObject.layer) & wallLayerMask) != 0)
                        {
                            // it's a wall   block movement
                            isPreparingToFly = false;
                            isFlying = false;
                            spawnedAnimal.Rigidbody.useGravity = true;
                            IgnoreSelectedLayers(spawnedAnimal.gameObject.layer, birdFlyDetectionLayers, false);
                            return; // exit early to prevent MovePosition
                        }
                    }

                    // no wall in the way   proceed with movement
                    spawnedAnimal.Rigidbody.MovePosition(nextPos);
                }

                if (progress >= 1f)
                {
                    isPreparingToFly = false;
                    isFlying = true;
                }
            }

            // check for landing
            if (isFlying)
            {
                // bird hit another player logic
                float birdDetectionRadius = spawnedAnimal.Collider.radius;
                Collider[] birdHits = Physics.OverlapSphere(transform.position, birdDetectionRadius, LayerMask.GetMask("PlayerOnlyTrigger"), QueryTriggerInteraction.Collide);

                foreach (var hit in birdHits)
                {
                    if (hit.GetComponentInParent<Host_SpawnedAnimal>() is Host_SpawnedAnimal otherAnimal)
                    {
                        // skip self
                        if (otherAnimal == spawnedAnimal)
                            continue;

                        if (birdsAlreadyHitThisFlight.Contains(otherAnimal))
                            continue;

                        // make sure bird is attacker, and only steal if flight started after the other's launch
                        if (spawnedAnimal.LastLaunchFrame > otherAnimal.LastLaunchFrame)
                        {
                            HitAnotherPlayer(otherAnimal);
                            birdsAlreadyHitThisFlight.Add(otherAnimal);
                        }
                    }
                }

                float currentY = transform.position.y;
                float targetY = originalPosition.y;

                float progress = Mathf.Clamp01(flightTimer / flyLerpDuration);
                Vector3 nextPos = Vector3.Lerp(flightStartPos, flightTargetPos, progress);

                Vector3 movementDir = nextPos - spawnedAnimal.Rigidbody.position;
                float moveDistance = movementDir.magnitude;

                if (moveDistance > 0.0001f)
                {
                    if (spawnedAnimal.Rigidbody.SweepTest(movementDir, out RaycastHit hit, moveDistance))
                    {
                        if (((1 << hit.collider.gameObject.layer) & wallLayerMask) != 0)
                        {
                            // wall detected mid-flight   cancel flight early
                            isFlying = false;
                            spawnedAnimal.Rigidbody.useGravity = true;
                            IgnoreSelectedLayers(spawnedAnimal.gameObject.layer, birdFlyDetectionLayers, false);
                            birdsAlreadyHitThisFlight.Clear();
                            return;
                        }
                    }
                }

                spawnedAnimal.Rigidbody.useGravity = true;

                if (currentY <= targetY + 0.1f)
                {
                    IgnoreSelectedLayers(spawnedAnimal.gameObject.layer, birdFlyDetectionLayers, false);
                    isFlying = false;
                    birdsAlreadyHitThisFlight.Clear();

                    //DoBirdGust();
                }
            }
        }
    }

    private void ImmovableAbility()
    {
        if (spawnedAnimal.IsRainbowShotActiveThisTurn)
            return;

        float detectionRadius = spawnedAnimal.Collider.radius;
        Collider[] hits = Physics.OverlapSphere(transform.position, detectionRadius, LayerMask.GetMask("PlayerOnlyTrigger"), QueryTriggerInteraction.Collide);

        foreach (var hit in hits)
        {
            if (hit.GetComponentInParent<Host_SpawnedAnimal>() is Host_SpawnedAnimal immovableAnimal)
            {
                // only check opossum defense if the other animal is the opossum
                if (immovableAnimal.myClass != AnimalClasses.Muscle)
                    continue;

                // YOU are the attacker (transform), opossum is the otherAnimal
                Vector3 attackerPos = transform.position + Vector3.up * 0.5f;
                Vector3 opossumPos = immovableAnimal.transform.position + Vector3.up * 0.5f;
                Vector3 direction = opossumPos - attackerPos;
                float distance = direction.magnitude;

                // check if something (like bridge or ground) is between attacker and opossum
                if (Physics.Raycast(attackerPos, direction.normalized, out RaycastHit hitInfo, distance, obstructionLayers))
                {
                    // something is in the way, don't trigger opossum defense
                    continue;
                }

                // clear line to opossum, trigger defense
                OpossumDefense(immovableAnimal);
            }
        }
    }

    public bool CheckForCurrentCollision()
    {
        bool hasInteracted = false;

        float overlapRadius = spawnedAnimal.Collider.radius + 0.1f;

        // check all colliders around the animal current position that are triggers
        var currentColliders = Physics.OverlapSphere(
            spawnedAnimal.transform.position,
            overlapRadius,
            Physics.AllLayers,
            QueryTriggerInteraction.Collide);

        // loop through each colliders
        foreach (var col in currentColliders)
        {
            // if it's the escape van
            if (((1 << col.gameObject.layer) & escapeVanLayer.value) != 0)
            {
                if (col.gameObject.TryGetComponent(out IAnimalInteractable interactable))
                {
                    bool result = interactable.TryInteract(spawnedAnimal, THInteractable.TestEscape);
                    hasInteracted = hasInteracted || result;
                }
            }

            var drain = col.GetComponentInParent<Host_InteractableDrain>();
            if (drain != null && drain.IsEntryVent)
            {
                drain.TeleportImmediately(spawnedAnimal);
            }
        }

        return hasInteracted;
    }

    private void StartFlightToAvoidObstacle()
    {
        isPreparingToFly = true;

        flightTimer = 0f;

        flightStartPos = transform.position;

        // set flight target position
        Vector3 forwardOffset = transform.forward * flyForwardDistance;
        flightTargetPos = transform.position + forwardOffset + Vector3.up * flyHeight;

        spawnedAnimal.Rigidbody.useGravity = false;

        // ignore collision between bird and obstacle
        IgnoreSelectedLayers(spawnedAnimal.gameObject.layer, birdFlyDetectionLayers, true);

        // spawn vfx
        if (featherVFX)
        {
            var vfx = Instantiate(featherVFX, transform.position, Quaternion.identity);
            Destroy(vfx, 3f);
        }
    }

    private void RaccoonStealAbility()
    {
        if (!raccoonStealActive ||
            !spawnedAnimal.realtimePlayback ||
            spawnedAnimal.myClass != AnimalClasses.Lockpick ||
            spawnedAnimal.IsTeleporting)
            return;

        // Center of the repel sphere (use collider/rigidbody if available)
        var rb = spawnedAnimal.Rigidbody;
        Vector3 center;

        if (spawnedAnimal.Collider)
            center = spawnedAnimal.Collider.transform.TransformPoint(spawnedAnimal.Collider.center);
        else
            center = rb ? rb.position : transform.position;

        //center += Vector3.up * transform.position.y;

        // single sphere query
        int count = Physics.OverlapSphereNonAlloc(
            center,
            raccoonStealRadius,
            _pawHitsBuffer,                     
            stealInteractionLayers,
            QueryTriggerInteraction.Collide
        );

        _uniqueVictimsThisSweep.Clear();
        float now = Time.time;

        for (int i = 0; i < count; i++)
        {
            var c = _pawHitsBuffer[i];
            if (!c) continue;

            // line of sight check so we don't steal through walls
            Vector3 a = spawnedAnimal.transform.position + Vector3.up * 0.5f;
            Vector3 b = c.transform.position + Vector3.up * 0.5f;
            Vector3 ab = b - a;

            if (Physics.Raycast(a, ab.normalized, out _, ab.magnitude, obstructionLayers, QueryTriggerInteraction.Ignore))
                continue;

            var otherPlayer = c.GetComponentInParent<Host_SpawnedAnimal>();
            var star = c.GetComponentInParent<Host_InteractableStar>();
            if (otherPlayer)
            {
                if (otherPlayer == spawnedAnimal) continue;

                // Only current actor can steal
                if (spawnedAnimal.LastLaunchFrame <= otherPlayer.LastLaunchFrame) continue;

                // dedupe multiple colliders on same victim in this sweep
                if (!_uniqueVictimsThisSweep.Add(otherPlayer)) continue;

                // per-victim cooldown so “one hit = one star”
                if (lastStealTimeByVictim.TryGetValue(otherPlayer, out var last) &&
                    (now - last) < stealCooldownPerVictim)
                    continue;

                lastStealTimeByVictim[otherPlayer] = now;

                // Single steal happens inside HitAnotherPlayer() already
                HitAnotherPlayer(otherPlayer);
                continue;
            }
            if (star)
            {
                //Causing a bug rn with it in rare cases not being collected. Commenting out but maybe come back to it later

                //// Try to start homing to this raccoon; pass a unique owner token (e.g., spawnedAnimal)
                //var magnet = star.GetComponent<Magnetism>();
                //if (!magnet)
                //{
                //    magnet = star.gameObject.AddComponent<Magnetism>();
                //}

                ////callback when it reaches the raccoon
                //System.Action onCollected = () =>
                //{
                //    magnet.StopMagnet();
                //};

                ////claim star so others dont get a star you've magnetised
                //star.ClaimStarForPlayer(spawnedAnimal);
                //magnet.StartMagnet(spawnedAnimal.transform);
            }

        }
    }

    //private void SamplePawVolume(Vector3 center, Quaternion rotation, Vector3 half, int layerMask)
    //{
    //    int count = Physics.OverlapBoxNonAlloc(center, half, _pawHitsBuffer, rotation, layerMask, QueryTriggerInteraction.Collide);

    //    for (int i = 0; i < count; i++)
    //    {
    //        var c = _pawHitsBuffer[i];
    //        if (!c) continue;

    //        var other = c.GetComponentInParent<Host_SpawnedAnimal>();
    //        if (!other || other == spawnedAnimal) continue;

    //        // Same precedence rule as elsewhere: only the current turn actor "wins"
    //        if (spawnedAnimal.LastLaunchFrame <= other.LastLaunchFrame)
    //            continue;

    //        // Respect LOS so the paw can't steal through walls
    //        Vector3 a = spawnedAnimal.transform.position + Vector3.up * 0.5f;
    //        Vector3 b = other.transform.position + Vector3.up * 0.5f;
    //        if (Physics.Raycast(a, (b - a).normalized, out RaycastHit _, (b - a).magnitude, obstructionLayers))
    //            continue;

    //        // Per-target cooldown so we don't multi-steal on the same frame burst
    //        float now = Time.time;
    //        if (raccoonLastRepelTime.TryGetValue(other, out float last) &&
    //            (now - last) < raccoonStealCooldown)
    //            continue;

    //        // Run your existing full hit/steal pipeline
    //        HitAnotherPlayer(other);
    //        raccoonLastRepelTime[other] = now;
    //    }
    //}


    public void SetRaccoonStealActive(bool active)
    {
        raccoonStealActive = active;

        if (raccoonStealTrigger)
        {
            raccoonStealTrigger.enabled = active;
            raccoonStealTrigger.isTrigger = true;
        }
    }

    public void SetOppossumDefenseActive(bool active)
    {
        opposumDefenseActive = active;

        //always clear out these as a cleanup measure
        if (opossumExclamationMarkVFX != null)
        {
            opossumExclamationMarkVFX.GetComponent<ParticleSystem>().Stop();
        }

        if(oppossumAnimatedDefenseRing!= null)
            oppossumAnimatedDefenseRing.SetActive(false);

        if (defenseTrigger)
        {
            defenseTrigger.enabled = active;
            defenseTrigger.isTrigger = true;
        }
    }


    private void DoBirdGust()
    {
        if (spawnedAnimal.myClass != AnimalClasses.Scout)
            return;

        float radius = birdGustTrigger
            ? birdGustTrigger.radius
            : spawnedAnimal.Collider.radius * birdGustRadiusMultiplier;

        if (birdGustTrigger)
        {
            if (birdGustPulseCo != null)
                StopCoroutine(birdGustPulseCo);

            birdGustPulseCo = StartCoroutine(PulseBirdGustTrigger(radius, birdGustDuration));
        }

        // show the same zone VFX used by opossum/raccoon
        GameObject ring = birdGustAnimatedAttackRing ? birdGustAnimatedAttackRing : oppossumAnimatedDefenseRing;
        if (ring)
        {
            var t = ring.transform;
            t.SetParent(spawnedAnimal.transform);
            t.localPosition = new Vector3(0f, 0.3f, 0f);
            t.localRotation = Quaternion.Euler(90f, 0f, 0f);

            if (!ring.activeSelf) ring.SetActive(true);

            // jump ahead in the flipbook so it appears already expanded
            PlayAnimatorFromNormalizedTime(
                ring,
                birdGustAnimStartNormalized
            );

            StartCoroutine(DisableVFXAfterDelay(ring, birdGustDuration));
        }

        // spawn vfx
        if (featherVFX)
        {
            var vfx = Instantiate(featherVFX, transform.position, Quaternion.identity);
            Destroy(vfx, 3f);
        }

        // repel anyone inside the ring
        var hits = Physics.OverlapSphere(
            spawnedAnimal.transform.position,
            radius,
            birdGustLayerMask,
            QueryTriggerInteraction.Collide);

        foreach (var c in hits)
        {
            // check gust doesn't go through walls
            Vector3 from = spawnedAnimal.transform.position + Vector3.up * 0.5f;
            Vector3 to = c.transform.position + Vector3.up * 0.5f;
            if (Physics.Raycast(from, (to - from).normalized, out RaycastHit _,
                                (to - from).magnitude, obstructionLayers))
            {
                continue;
            }

            var otherPlayer = c.GetComponentInParent<Host_SpawnedAnimal>();
            Rigidbody rigidbody = c.GetComponentInParent<Rigidbody>();

            if (otherPlayer)
            {
                if(otherPlayer == spawnedAnimal)
                    continue;

                // attacker precedence – don't let older launches shove the current actor
                if (spawnedAnimal.LastLaunchFrame <= otherPlayer.LastLaunchFrame)
                    continue;

                //HitAnotherPlayer(otherPlayer);
                // add extra shove just for the gust
                Vector3 dir = (otherPlayer.transform.position - spawnedAnimal.transform.position).normalized;
                otherPlayer.Rigidbody.AddForce(dir * birdGustForceMultiplier, ForceMode.Impulse);
            }
            else if (rigidbody)
            {
                rigidbody.AddExplosionForce(birdGustForceMultiplier, transform.position, radius);
            }
        }
    }

    #endregion

    #region Helpers

    private void ApplyVFXAtCollisionPoint(Collision collision)
    {
        foreach (var contact in collision.contacts)
        {
            Vector3 pos = contact.point;
            Quaternion rot = Quaternion.LookRotation(contact.normal);

            var go = Instantiate(impactVFX, pos, rot);
            var ps = go.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                var m = ps.main;
                float lifetime = m.duration + m.startLifetime.constantMax;
                Destroy(go, lifetime);
            }
            else
            {
                Destroy(go, 5f);
            }
        }
    }

    private void OpossumDefense(Host_SpawnedAnimal immovableAnimal)
    {
        //return if other animal hit us
        if (spawnedAnimal.LastLaunchFrame <= immovableAnimal.LastLaunchFrame)
            return;

        //rainbow shot ignores Opossum defense (no repel)
        if (spawnedAnimal.IsRainbowShotActiveThisTurn)
            return;

        //we are hitting opossum and bird (scout) can't get knockback
        if (immovableAnimal.myClass == AnimalClasses.Muscle && spawnedAnimal.myClass != AnimalClasses.Scout)
        {
            alreadyStolen = false;

            // 0. store original rotation if we arent already rotated in an attack
            if (!OpossumIsRotatedToDefend)
                originalOpossumRotation = immovableAnimal.transform.rotation;

            OpossumIsRotatedToDefend = true;

            // 1. opoossum faces attacker
            Vector3 dirToAttacker = spawnedAnimal.transform.position - immovableAnimal.transform.position;
            dirToAttacker.y = 0f;
            if (dirToAttacker.sqrMagnitude > 0.01f)
            {
                Quaternion lookRotation = Quaternion.LookRotation(dirToAttacker.normalized);
                immovableAnimal.transform.rotation = lookRotation;
            }

            // 2. push attacker back
            Vector3 pushDir = (spawnedAnimal.transform.position - immovableAnimal.transform.position).normalized;
            float pushForce = 2500f;
            spawnedAnimal.Rigidbody.AddForce(pushDir * pushForce, ForceMode.Impulse);

            // 3. play opossum's hit animation
            var possumAnimator = immovableAnimal.GetComponentInChildren<Animator>();
            if (possumAnimator)
            {
                possumAnimator.Play(animationClipToPlay);
            }

            // 4. activate existing VFX object 
            if (immovableAnimal.animalCollisionHandler.opossumExclamationMarkVFX)
            {
                opossumExclamationMarkVFX.GetComponent<ParticleSystem>().Play();

                // play all particle systems in self + children
                foreach (var ps in immovableAnimal.animalCollisionHandler.oppossumAnimatedDefenseRing.GetComponentsInChildren<ParticleSystem>())
                {
                    ps.Play(true);
                }

                // disable after 3 seconds
                StartCoroutine(DisableVFXAfterDelay(immovableAnimal.animalCollisionHandler.oppossumAnimatedDefenseRing, 3f));
            }

            if (immovableAnimal.animalCollisionHandler.oppossumAnimatedDefenseRing)
            {
                var ring = immovableAnimal.animalCollisionHandler.oppossumAnimatedDefenseRing;
                var t = ring.transform;

                // anchored to the opossum, slightly above ground, laid flat
                t.SetParent(immovableAnimal.transform);
                t.localPosition = new Vector3(0f, 0.3f, 0f);
                t.localRotation = Quaternion.Euler(90f, 0f, 0f);

                if (!ring.activeSelf) ring.SetActive(true);

                // auto-off to match the defense VFX window
                StartCoroutine(DisableVFXAfterDelay(ring, 3f));
            }

            // 5. return opossum to original rotation after delay
            immovableAnimal.StartCoroutine(RotateBackAfterDelay(immovableAnimal.transform, originalOpossumRotation, 0.6f));

            // 6. continue playing idle animation
            immovableAnimal.PlayIdleAnimation();

            if (!alreadyStolen)
            {
                alreadyStolen = true;
                HitAnotherPlayer(immovableAnimal);
            }
        }
    }

    private IEnumerator DisableVFXAfterDelay(GameObject vfxObject, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (vfxObject)
        {
            vfxObject.SetActive(false);
        }
    }

    private void HitAnotherPlayer(Host_SpawnedAnimal otherAnimal)
    {
        if (!spawnedAnimal.realtimePlayback)
            return;

        //return if other animal hit us
        if (spawnedAnimal.LastLaunchFrame <= otherAnimal.LastLaunchFrame)
            return;

        if (!Host_AnimalSpawner.Instance.AnimalDataSO)
        {
            LogError($"AnimalDataSO.Instance is null, cannot process collision with other player");
            return;
        }

        if (isHit)
            return;

        isHit = true;

        //apply animations to avatars
        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(spawnedAnimal.Player, EmotionType.Evil);
        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(otherAnimal.Player, EmotionType.Hurt);

        Animator otherAnimator = otherAnimal.GetComponentInChildren<Animator>();
        if (otherAnimator)
            StartHitAnimation(otherAnimal, otherAnimator, otherAnimal.myClass, otherAnimal.Rigidbody);

        float hittingPlayerStrength = spawnedAnimal.AbilityHandler.currentStrengthStat;
        float hitPlayersDefense = otherAnimal.AbilityHandler.currentDefenseStat;

        Vector3 knockbackDirection = (otherAnimal.transform.position - spawnedAnimal.transform.position).normalized;
        float knockbackForce = Mathf.Max(hittingPlayerStrength - hitPlayersDefense, 1);

        if (spawnedAnimal.myClass != AnimalClasses.Lockpick)
            otherAnimal.Rigidbody.AddForce(knockbackDirection * knockbackForce, ForceMode.Impulse);

        bool attackerHasRainbow = spawnedAnimal.IsRainbowShotActiveThisTurn;
        bool targetIsOpossum = otherAnimal.myClass == AnimalClasses.Muscle;

        if (useDropStarsMode)
        {
            // Raccoon (non-Rainbow): steal N stars (clamped) instead of 1
            if (!attackerHasRainbow && spawnedAnimal.myClass == AnimalClasses.Lockpick)
            {
                if (!targetIsOpossum)
                {
                    int victimStars = GetCurrentStars(otherAnimal.Player);
                    int toSteal = Mathf.Min(raccoonStealStarsPerHit, victimStars);

                    if (toSteal > 0)
                    {
                        // Show one popup with the total
                        spawnedAnimal.ShowGreenStar(toSteal);
                        otherAnimal.ShowRedStar(toSteal);

                        // Score once with the total
                        Host_MissionResultsTracker.Instance?.Add(spawnedAnimal.Player, ScoreType.StolenStar, toSteal);
                        Host_MissionResultsTracker.Instance?.Add(otherAnimal.Player, ScoreType.DroppedStar, -toSteal);

                        // Send the authoritative command per star
                        if (QuantumHelper.CurrentGame != null)
                        {
                            for (int i = 0; i < toSteal; i++)
                                TrashHeistCommandDispatcher.StealObjectiveFromPlayerCommand(spawnedAnimal.Player, otherAnimal.Player);
                        }
                    }
                }
                isHit = false;
                return; // don't also run the drop path
            }

            // Rainbow (any class) or non Raccoon drop path
            int victimStars2 = GetCurrentStars(otherAnimal.Player);
            int drops = attackerHasRainbow ? victimStars2 : (targetIsOpossum ? 0 : starsToDropOnHit);
            if (drops > 0)
                TryDropStarsFromVictim(otherAnimal, drops);
        }
        else
        {
            // Non “drop mode” fallback (steal mode)
            if (attackerHasRainbow)
            {
                int victimStars = GetCurrentStars(otherAnimal.Player);
                for (int i = 0; i < victimStars; i++)
                {
                    if (QuantumHelper.CurrentGame != null)
                        TrashHeistCommandDispatcher.StealObjectiveFromPlayerCommand(spawnedAnimal.Player, otherAnimal.Player);

                    Host_MissionResultsTracker.Instance?.Add(spawnedAnimal.Player, ScoreType.StolenStar, 1);
                    spawnedAnimal.ShowGreenStar();
                    Host_MissionResultsTracker.Instance?.Add(otherAnimal.Player, ScoreType.DroppedStar, -1);
                    otherAnimal.ShowRedStar();
                }
            }
            else if (!targetIsOpossum)
            {
                // Raccoon (non-Rainbow) in non-drop mode: steal N
                int victimStars = GetCurrentStars(otherAnimal.Player);
                int toSteal = (spawnedAnimal.myClass == AnimalClasses.Lockpick)
                              ? Mathf.Min(raccoonStealStarsPerHit, victimStars)
                              : (victimStars > 0 ? 1 : 0);

                if (toSteal > 0)
                {
                    // Show one popup with the total
                    spawnedAnimal.ShowGreenStar(toSteal);
                    otherAnimal.ShowRedStar(toSteal);

                    // Score once with the total
                    Host_MissionResultsTracker.Instance?.Add(spawnedAnimal.Player, ScoreType.StolenStar, toSteal);
                    Host_MissionResultsTracker.Instance?.Add(otherAnimal.Player, ScoreType.DroppedStar, -toSteal);

                    // Authoritative steal per star
                    if (QuantumHelper.CurrentGame != null)
                    {
                        for (int i = 0; i < toSteal; i++)
                            TrashHeistCommandDispatcher.StealObjectiveFromPlayerCommand(spawnedAnimal.Player, otherAnimal.Player);
                    }
                }
            }
        }
        isHit = false;
        //TrashHeistCommandDispatcher.StealObjectiveFromPlayerCommand(spawnedAnimal.Player, otherAnimal.Player);
    }

    public void ApplyDamagingHazardEffects() => HitDamagingHazard();
    private void HitDamagingHazard()
    {
        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(spawnedAnimal.Player, EmotionType.Hurt);

        var animator = spawnedAnimal.GetComponentInChildren<Animator>();

        if (animator)
        {
            StartHitAnimation(spawnedAnimal, animator, spawnedAnimal.myClass, spawnedAnimal.Rigidbody);
        }

        if (useDropStarsMode)
        {
            TryDropStarsFromVictim(spawnedAnimal, starsToDropOnHit);
        }
    }

    private void TryDropStarsFromVictim(Host_SpawnedAnimal victim, int count)
    {
        if (!victim || !droppedStarPrefab) return;

        // read how many stars the victim actually has
        int victimStars = GetCurrentStars(victim.Player);
        if (victimStars <= 0)
            return; // nothing to drop, and don't start cooldown

        // decide how many we can drop (never more than they have)
        int drops = Mathf.Clamp(count, 1, victimStars);
        if (drops <= 0)
            return;

        // per victim cooldown to avoid spam from repeated collisions in a few frames
        float now = Time.time;
        if (lastDropTimeByVictim.TryGetValue(victim, out float last) &&
            (now - last) < dropCooldownPerVictim)
            return;

        lastDropTimeByVictim[victim] = now;

        // decrement immediately so world state matches what popped out
        for (int i = 0; i < drops; i++)
        {
            TrashHeistCommandDispatcher.SendUpdatePlayerObjectivesCommand(victim.Player, -1, false, true, true);
            Host_MissionResultsTracker.Instance?.Add(victim.Player, ScoreType.DroppedStar, -1);
        }

        victim.StartHitFlash(victimFlashOnDropSeconds, dropFlashHz);

        for (int i = 0; i < drops; i++)
        {
            SpawnOneDroppedStar(victim);

            // slow time
            float ogTimeScale = Time.timeScale;
            Host_GameSceneController.Instance.TrySlowTime(minTimeScale, ogTimeScale, transitionTime, slowDuration);
        }
    }

    public bool TryFindSafeDropPoint(Vector3 origin, out Vector3 result)
    {
        for (int i = 0; i < dropPointTries; i++)
        {
            // random horizontal offset within your scatter radius
            Vector2 r = UnityEngine.Random.insideUnitCircle.normalized *
                        UnityEngine.Random.Range(dropScatterRadius * 0.4f, dropScatterRadius);
            Vector3 candidate = origin + new Vector3(r.x, 0f, r.y);

            // snap to NavMesh (if you bake one)
            if (NavMesh.SamplePosition(candidate, out NavMeshHit navHit, navmeshSample, NavMesh.AllAreas))
                candidate = navHit.position;

            // find ground at that horizontal
            Vector3 probeFrom = candidate + Vector3.up * 6f;
            if (!Physics.Raycast(probeFrom, Vector3.down, out RaycastHit hit, 20f, groundLayers, QueryTriggerInteraction.Ignore))
                continue;

            candidate = hit.point + Vector3.up * (starRadius + 0.02f);

            // make sure there isn’t a wall between victim and star landing
            Vector3 a = origin + Vector3.up * losHeight;
            Vector3 b = candidate + Vector3.up * losHeight;
            if (Physics.Linecast(a, b, starWallMask, QueryTriggerInteraction.Ignore))
                continue;

            result = candidate;
            return true;
        }

        // fallback right in front of victim
        result = origin + (transform.forward * 0.5f);
        if (Physics.Raycast(result + Vector3.up * 3f, Vector3.down, out var h2, 8f, groundLayers))
            result = h2.point + Vector3.up * (starRadius + 0.02f);
        return true;
    }


    private void SpawnOneDroppedStar(Host_SpawnedAnimal victim)
    {
        Vector3 start = victim.transform.position + Vector3.up * 1.1f;
        TryFindSafeDropPoint(victim.transform.position, out var end);

        var star = Instantiate(droppedStarPrefab, start, Quaternion.identity);
        star.InitToLand(end, dropArcHeight);

        // Blink the star (centralized)
        star.StartFlashingNow(starFlashOnDropSeconds, dropFlashHz);
    }


    public void StartHitAnimation(Host_SpawnedAnimal animal, Animator animator, AnimalClasses animalClass, Rigidbody rb)
    {
        // cancel previous & cleanup
        ForceExitHitState(animal, animator);
        hitStateCoroutine = StartCoroutine(HitSequence(animal, animator, animalClass, rb, ++hitStateToken));
    }

    private void CleanupHitEffects(Host_SpawnedAnimal animal)
    {
        if (animal.myClass != AnimalClasses.Muscle && animal.angryImpactVFX.activeSelf)
            animal.angryImpactVFX.SetActive(false);
    }

    private IEnumerator HitSequence(Host_SpawnedAnimal animal, Animator animator, AnimalClasses animalClass, Rigidbody rb, int myToken)
    {
        if (!animator || !animal || animal.myClass == AnimalClasses.Muscle)
            yield break;

        // STEP 1 — hit anim
        if (hitAnimationsByClass.TryGetValue(animalClass, out string hitAnim))
            animator.CrossFadeInFixedTime(hitAnim, 0.05f); // small fixed crossfade is safer than Play

        // STEP 2 — show impact VFX with auto-off fallback
        //if (animal.myClass != AnimalClasses.Muscle && animal.angryImpactVFX != null)
        if (animal.angryImpactVFX)
        {
            animal.angryImpactVFX.SetActive(true);
            // auto-off guard (realtime)
            StartCoroutine(DisableVFXAfterDelayRealtime(animal.angryImpactVFX, impactVFXAutoOff));
        }

        // STEP 3 — wait until velocity low OR timeout (realtime so slow-mo won’t stretch)
        const float timeout = 2.5f;
        float t = 0f;
        while (rb && rb.linearVelocity.magnitude >= 3f && t < timeout)
        {
            t += Time.unscaledDeltaTime;
            // if a newer token took over, bail immediately
            if (myToken != hitStateToken) yield break;
            yield return null;
        }

        // STEP 4 — get-up anim
        if (myToken == hitStateToken && getUpAnimationsByClass.TryGetValue(animalClass, out string getUpAnim))
        {
            animator.CrossFadeInFixedTime(getUpAnim, 0.05f);
            yield return new WaitForSecondsRealtime(1.6f);
        }

        // STEP 5 — reverse idle
        if (myToken == hitStateToken && animal)
            animal.PlayReverseIdleAnimation();

        // STEP 6 — ensure VFX off
        if (animal && animal.angryImpactVFX)
            animal.angryImpactVFX.SetActive(false);

        // STEP 7 — go idle if not actively playing back
        yield return new WaitForSecondsRealtime(1f);
        if (myToken == hitStateToken && animal && !animal.realtimePlayback)
            animal.PlayIdleAnimation();

        // done
        hitStateCoroutine = null;
    }

    private IEnumerator DisableVFXAfterDelayRealtime(GameObject vfxObject, float delay)
    {
        float t = 0f;
        while (t < delay)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (vfxObject) vfxObject.SetActive(false);
    }

    public void ForceExitHitState(Host_SpawnedAnimal animal, Animator animator = null)
    {
        if (hitStateCoroutine != null)
        {
            StopCoroutine(hitStateCoroutine);
            hitStateCoroutine = null;
        }

        // hard cleanup
        if (animal && animal.angryImpactVFX)
            animal.angryImpactVFX.SetActive(false);

        // go to idle immediately
        if (animal && animal.myClass != AnimalClasses.Hacker)
            animal.PlayIdleAnimation();

        // invalidate any in-flight sequence
        hitStateToken++;
    }


    private IEnumerator RotateBackAfterDelay(Transform target, Quaternion originalRotation, float delay)
    {
        yield return new WaitForSeconds(delay);

        float duration = 0.3f;
        float elapsed = 0f;

        Quaternion startRot = target.rotation;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            target.rotation = Quaternion.Slerp(startRot, originalRotation, elapsed / duration);
            yield return null;
        }

        target.rotation = originalRotation;
        OpossumIsRotatedToDefend = false;
    }

    private bool IsLayerExcluded(int layer, LayerMask excludeMask)
    {
        return (excludeMask.value & (1 << layer)) != 0;
    }

    private void IgnoreSelectedLayers(int sourceLayer, LayerMask targetMask, bool ignore)
    {
        for (int i = 0; i < 32; i++)
        {
            if ((targetMask.value & (1 << i)) != 0)
            {
                Physics.IgnoreLayerCollision(sourceLayer, i, ignore);
            }
        }
    }

    private int GetCurrentStars(PlayerRef player)
    {
        var f = QuantumHelper.LatestVerifiedFrame;
        if (f != null && f.TryGetSingleton(out ObjectiveManagerSystemData omSysData))
            return omSysData.GetLevelObjectivesForPlayer(player);

        Debug.LogWarning("[StarDrop] Could not read ObjectiveManagerSystemData; assuming 0.");
        return 0;
    }

    // guarantee gust happens at end even if the speed window was missed
    public void TryForceGustAtEnd()
    {
        if (spawnedAnimal.myClass != AnimalClasses.Scout) return;
        if (birdGustFiredThisTurn) return;

        // Register this gust as an EOT interaction so StartEndOfTurnFlow waits for it
        spawnedAnimal.AddEndOfTurnInteraction();

        DoBirdGust();
        birdGustFiredThisTurn = true;

        // Complete after the gust duration (match your pulse/VFX timing)
        TaskRoutine.Delay(birdGustDuration, () =>
        {
            spawnedAnimal.CompleteEndOfTurnInteraction();
        }, realtime: true);
    }

    public void ResetBirdGustTurnFlag() => birdGustFiredThisTurn = false;

    private void SetBirdGustTriggerActive(bool active, float radius = -1f)
    {
        if (!birdGustTrigger) return;
        if (radius > 0f) birdGustTrigger.radius = radius;
        birdGustTrigger.isTrigger = true;
        birdGustTrigger.enabled = active;
    }

    private IEnumerator PulseBirdGustTrigger(float radius, float seconds)
    {
        SetBirdGustTriggerActive(true, radius);
        yield return new WaitForSeconds(seconds);
        SetBirdGustTriggerActive(false);
    }

    public void ForceDisableBirdGustTrigger()
    {
        if (birdGustPulseCo != null)
        {
            StopCoroutine(birdGustPulseCo);
            birdGustPulseCo = null;
        }
        SetBirdGustTriggerActive(false);
    }

    private static void PlayAnimatorFromNormalizedTime(GameObject root, float normalized)
    {
        if (!root) return;

        var animator = root.GetComponentInChildren<Animator>(true);
        if (!animator) return;

        // prevent flashing the first tiny sprite for one frame
        var srs = root.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < srs.Length; i++) srs[i].enabled = false;

        // evaluate the default state from the controller then scrub to time
        animator.Rebind();
        animator.Update(0f);
        var info = animator.GetCurrentAnimatorStateInfo(0); 
        animator.Play(info.fullPathHash, 0, Mathf.Clamp01(normalized));
        animator.Update(0f);

        for (int i = 0; i < srs.Length; i++) srs[i].enabled = true;
    }

    private static void DrawOrientedWireCube(Vector3 center, Quaternion rotation, Vector3 size, Color color)
    {
        var oldCol = Gizmos.color;
        var oldMtx = Gizmos.matrix;
        Gizmos.color = color;
        Gizmos.matrix = Matrix4x4.TRS(center, rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, size);
        Gizmos.matrix = oldMtx;
        Gizmos.color = oldCol;
    }

    private bool HasClearLineOfSightTo(Collider target)
    {
        if (!target) return false;

        Vector3 a = spawnedAnimal.transform.position + Vector3.up * losHeight;
        Vector3 b = target.bounds.center; // good general target; optionally use ClosestPoint(a)

        // Ignore triggers; only real geometry should block
        return !Physics.Linecast(a, b, obstructionLayers, QueryTriggerInteraction.Ignore);
    }

    #endregion

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (!spawnedAnimal || spawnedAnimal.myClass != AnimalClasses.Lockpick) return;

        Vector3 center;
        var rb = spawnedAnimal.Rigidbody;
        if (spawnedAnimal.Collider)
            center = spawnedAnimal.Collider.transform.TransformPoint(spawnedAnimal.Collider.center);
        else
            center = rb ? rb.position : transform.position;

        //center += Vector3.up * transform.position.y;

        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.35f);
        Gizmos.DrawWireSphere(center, raccoonStealRadius);
    }
#endif
}
