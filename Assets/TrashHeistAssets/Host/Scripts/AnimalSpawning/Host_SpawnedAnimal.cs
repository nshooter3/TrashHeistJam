using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.Logging;
using Devhouse.Tools.Profiles.Color;
using DG.Tweening;
using Quantum;
using Sirenix.OdinInspector;
using SomethingSpecial.TrashHeist;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using LayerMask = UnityEngine.LayerMask;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

public class Host_SpawnedAnimal : DevhouseQuantumCallbacks
{
    #region Variables

    [Title("Settings")]

    [SerializeField]
    private Host_AnimalAbilityHandler abilityHandler;

    [SerializeField]
    private bool doDebugDraw;

    [SerializeField]
    private bool canBeObscured;

    [SerializeField, FoldoutGroup("Physics")]
    private Rigidbody rb;

    [SerializeField, FoldoutGroup("References")]
    private GameObject animalModelParent;

    [SerializeField, FoldoutGroup("References")]
    private GameObject animalColliderParent;

    [SerializeField, FoldoutGroup("Trajectory")]
    private Host_BounceTrajectoryRenderer trajectory;

    [SerializeField, FoldoutGroup("Trajectory")]
    private LayerMask defaultTrajectoryHitLayers;

    [SerializeField, FoldoutGroup("Trajectory")]
    private LayerMask birdTrajectoryHitLayers;

    [SerializeField, FoldoutGroup("Trajectory")]
    private float minLaunchForce = 0.1f;

    [SerializeField, FoldoutGroup("Physics")]
    private float maxLaunchForce = 1.0f;

    [SerializeField]
    private float launchDelay;

    [SerializeField, FoldoutGroup("VFX")]
    private GameObject launchVFX;

    [SerializeField, FoldoutGroup("Physics")]
    private float rotationSpeed = 1f;

    [SerializeField, FoldoutGroup("Physics")]
    private float endOfTurnGraceSeconds = .2f;
    private float eotGraceUntil = -1f;

    [SerializeField, FoldoutGroup("References")]
    private TextMeshPro playerNameText;

    [SerializeField]
    private float timeToFadeName;

    [SerializeField, FoldoutGroup("Physics")]
    private float velocityDecayRate;

    [SerializeField, FoldoutGroup("Physics")]
    private float movingDrag;

    [SerializeField, FoldoutGroup("Physics")]
    private float waitingDrag;

    [SerializeField, FoldoutGroup("Physics")]
    private float waitingMass;

    [SerializeField, FoldoutGroup("Physics")]
    private float movingMass;

    [SerializeField, FoldoutGroup("Physics")]
    private float slowedMass;

    [SerializeField, FoldoutGroup("Physics")]
    private float angularDrag = 100f;

    [SerializeField, FoldoutGroup("Physics")]
    private float hardStopThreshhold = 0.2f;

    [SerializeField, FoldoutGroup("Physics")]
    private float starPosition = 10f;

    public bool isSlowed;

    private Coroutine runInPlaceRoutine;


    [SerializeField, FoldoutGroup("References")]
    public Host_AnimalCollisionHandler animalCollisionHandler;

    private int pendingEndOfTurnInteractions;
    private bool endOfTurnScanStarted;
    private float endOfTurnTimeoutSeconds = 8f; // safety watchdog
    private TaskRoutine eotWaitTask;
    private TaskRoutine eotTimeoutTask;

    public Dictionary<AnimalClasses, string> idleAnimationsByClass = new Dictionary<AnimalClasses, string>
    {
        {AnimalClasses.Lockpick, "Idle_Raccoon" },
        {AnimalClasses.Muscle, "Idle_Opossum" },
        {AnimalClasses.Wildcard, "Idle_Roach" },
        {AnimalClasses.Hacker, "Idle_Rat" },
        {AnimalClasses.Scout, "Idle_Bird" },
    };

    private Dictionary<AnimalClasses, string> reverseIdleAnimationsByClass = new Dictionary<AnimalClasses, string>
    {
        { AnimalClasses.Hacker, "ReverseIdle_Rat" },
        { AnimalClasses.Muscle, "ReverseIdle_Opossum" },
        { AnimalClasses.Wildcard, "ReverseIdle_Roach" },
        { AnimalClasses.Lockpick, "ReverseIdle_Raccoon" },
        { AnimalClasses.Scout, "ReverseIdle_Bird" },
    };

    private Dictionary<AnimalClasses, string> pickUpAnimationsByClass = new Dictionary<AnimalClasses, string>
    {
        { AnimalClasses.Hacker, "PickUp_Rat" },
        { AnimalClasses.Muscle, "PickUp_Opossum" },
        { AnimalClasses.Wildcard, "PickUp_Roach" },
        { AnimalClasses.Lockpick, "PickUp_Raccoon" },
        { AnimalClasses.Scout, "PickUp_Bird" },
    };

    private Dictionary<AnimalClasses, string> movementBlendTreeAnimationsByClass = new Dictionary<AnimalClasses, string>
    {
        { AnimalClasses.Hacker, "MovementBlendTree_Rat" },
        { AnimalClasses.Muscle, "MovementBlendTree_Opossum" },
        { AnimalClasses.Wildcard, "MovementBlendTree_Roach" },
        { AnimalClasses.Lockpick, "MovementBlendTree_Raccoon" },
        { AnimalClasses.Scout, "MovementBlendTree_Bird" },
    };

    [SerializeField, FoldoutGroup("References")]
    private LayerMask layersThatObscure;

    [SerializeField, FoldoutGroup("References")]
    private GameObject redStarParent;

    [SerializeField, FoldoutGroup("References")]
    private Host_WorldStar redStar;

    [SerializeField, FoldoutGroup("References")]
    private TMP_Text redStarText;

    [SerializeField, FoldoutGroup("References")]
    private GameObject greenStarParent;

    [SerializeField, FoldoutGroup("References")]
    private Host_WorldStar greenStar;

    [SerializeField, FoldoutGroup("References")]
    private TMP_Text greenStarText;

    [SerializeField, FoldoutGroup("VFX")]
    private GameObject brokenHeartVFX;

    [SerializeField, FoldoutGroup("VFX")]
    public GameObject angryImpactVFX;

    [SerializeField, FoldoutGroup("VFX")]
    public GameObject oppossumRangeVFX;

    [SerializeField, FoldoutGroup("VFX")]
    public GameObject birdGustPreviewZoneVFX;

    [SerializeField, FoldoutGroup("VFX")]
    public GameObject raccoonPushRangeVFX;

    [SerializeField, FoldoutGroup("VFX")]
    private Material rainbowBodyMaterial;

    [SerializeField]
    private float postLaunchNameFadeDelay;

    [SerializeField]
    private bool keepUpright = true;

    [SerializeField, FoldoutGroup("TEMP FOR JACKBOX BUILD")]
    private GameObject temp_wpRoach;

    [SerializeField, FoldoutGroup("TEMP FOR JACKBOX BUILD")]
    private QuadrupedIK temp_ikRef;

    [Title("Clone Debug Test")]

    [SerializeField, FoldoutGroup("Clone Debug")]
    private GameObject clonePrefab;

    [SerializeField, FoldoutGroup("Clone Debug")]
    private int numberOfClones = 3;

    private List<GameObject> spawnedClones = new();

    [Title("Size Ability")]
    [SerializeField] private float minSizeMultiplier;  // clamps for safety 
    [SerializeField] private float maxSizeMultiplier;

    private Vector3 baseModelScale = Vector3.one;
    private float baseColliderRadius = 0.5f;

    [SerializeField, FoldoutGroup("Hit Flash")]
    private bool flashVictimOnDrop = true;

    [SerializeField, FoldoutGroup("Hit Flash")]
    private float victimFlashSeconds = 1.25f;

    [SerializeField, FoldoutGroup("Hit Flash")]
    private float victimFlashHz = 8f;

    [SerializeField, FoldoutGroup("Star Combo")]
    private GameObject starComboParent;

    [SerializeField, FoldoutGroup("Star Combo")]
    private TMP_Text starComboCountText;

    [SerializeField, FoldoutGroup("Star Combo")] 
    private int starComboMinToShow = 3;

    [SerializeField, FoldoutGroup("Star Combo")] 
    private float starComboShowSeconds = 1.15f;

    [SerializeField, FoldoutGroup("Star Combo")] 
    private float starComboPopSeconds = 0.18f;

    [SerializeField, ReadOnly, FoldoutGroup("Star Combo")] 
    private int starsCollectedThisTurn;

    [SerializeField, FoldoutGroup("Star Combo")] 
    private float starSfxBasePitch = 1.00f;

    [SerializeField, FoldoutGroup("Star Combo")] 
    private float starSfxPitchStep = 0.08f;

    [SerializeField, FoldoutGroup("Star Combo")] 
    private float starSfxMaxPitch = 1.80f;

    [Title("Preview")]

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private PlayerRef myPlayer = PlayerRef.None;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    public AnimalClasses myClass = AnimalClasses.None;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool inPlayback;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool isEscaping;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool isTeleporting;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool isInObjective;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool isInMinigame;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool isDisconnected;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool isRevealingTraitor;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool inStoryPopup;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool isInStarAnimation;

    [SerializeField, ReadOnly]
    private bool isInSwitchAnimation;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool isInJailSwitchAnimation;

    [ReadOnly, FoldoutGroup("Preview")]
    public int LastLaunchFrame;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private GameObject myModel;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private List<Material> myMats;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private SphereCollider myCollider;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    public bool realtimePlayback;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private Vector3 savedStoryVelocity;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private Vector3 savedStoryAngularVelocity;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    public bool lastTurnBoost;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private Animator animalAnimator;

    private bool firstLaunch = true;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool isObscured;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool turnOffAfterPlayback;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private int totalLevelObjective;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool isActiveTurnActor;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool yawLocked;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool turnCompleteSignaled;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private Renderer[] cachedRenderers;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool rainbowShotBoostNextTurn;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool rainbowShotBoostActiveThisTurn;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private Tween _starComboHideTween;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private Tween _starComboPopTween;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool rainbowShotLockedUntilAfterTurnEnd;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private bool rainbowVisualsActive;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private HeistTurn queuedTurn;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private Coroutine queuedTurnRunner;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private Host_InteractableDrain pendingDrain;

    //QUERIES

    public PlayerRef Player => myPlayer;

    public AnimalClasses AnimalClass => myClass;

    public GameObject CurrentModel => myModel;

    public Transform ModelRoot => animalModelParent != null ? animalModelParent.transform : null;

    public Host_AnimalAbilityHandler AbilityHandler => abilityHandler;

    public Rigidbody Rigidbody => rb;

    public SphereCollider Collider => myCollider;

    public bool IsTeleporting => isTeleporting;

    public bool isStopped => Rigidbody.linearVelocity.magnitude <= Host_AnimalSpawner.Instance.AnimalDataSO.velocityToEndTurnPlayback;

    public bool IsInStarAnimation => isInStarAnimation;

    public bool IsActiveTurnActor => isActiveTurnActor;

    public float VelocityDecayRate => velocityDecayRate;

    public float MinLaunchForce => minLaunchForce;

    public float MaxLaunchForce => maxLaunchForce;

    public float LaunchMass => movingMass;

    public float SlowedMass => slowedMass;

    public bool InPlayback => inPlayback;

    public float LaunchLinearDamping => movingDrag;

    public bool IsRainbowShotActiveThisTurn => rainbowShotBoostActiveThisTurn;

    public bool HasRainbowShotQueued => rainbowShotBoostNextTurn;

    public float HardStopSpeed => Mathf.Sqrt(Mathf.Max(0f, hardStopThreshhold));
    private bool EOTGraceActive => Time.unscaledTime < eotGraceUntil;


    private float ScaleForce01(float norm01) => Mathf.Lerp(minLaunchForce, maxLaunchForce, Mathf.Clamp01(norm01));

    private float UnscaleForce(float scaled) => Mathf.InverseLerp(minLaunchForce, maxLaunchForce, scaled);

    public float EndPlaybackSpeedThreshold => Host_AnimalSpawner.Instance?.AnimalDataSO ?
        Host_AnimalSpawner.Instance.AnimalDataSO.velocityToEndTurnPlayback : 0.1f;

    public float BaseLaunchSpeed => Host_AnimalSpawner.Instance?.AnimalDataSO
            ? Host_AnimalSpawner.Instance.AnimalDataSO.baselineSpeed : 1f;

    public float LastTurnSpeedMultiplier => Host_AnimalSpawner.Instance?.AnimalDataSO
            ? Host_AnimalSpawner.Instance.AnimalDataSO.rainbowShotSpeedMultiplier : 1f;

    public float CurrentLaunchSpeedMultiplier =>
        abilityHandler ? abilityHandler.GetTotalLaunchSpeedMultiplier() : 1f;

    private bool CanEndTurn => inPlayback && !isTeleporting && !isEscaping && !isInMinigame && !isRevealingTraitor
                  && !inStoryPopup && !isInStarAnimation && !isInObjective && !isInSwitchAnimation;

    private readonly Dictionary<Renderer, Material[]> originalMatsByRenderer = new();

    #endregion
    #region Unity Methods

    private void Awake()
    {
        HookAttributeCallbacks();
    }

    private void Update()
    {
        SetRainbowVisuals(ShouldShowRainbowVisuals());

        //perform this if were running outside of the simulation
        if (QuantumHelper.CurrentGame == null)
        {
            if (!CanEndTurn || EOTGraceActive)
                return;

            if (rb.linearVelocity.magnitude <= Host_AnimalSpawner.Instance.AnimalDataSO.velocityToEndTurnPlayback)
            {
                StartEndOfTurnFlow();
            }
        }
    }

    public override void OnUpdateView(QuantumGame game)
    {
        Frame f = game.Frames.Verified;

        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
            return;

        if (!f.TryGetSingleton(out ObjectiveManagerSystemData omSysData))
            return;

        lastTurnBoost = tmSysData.useLastTurnBoost;

        totalLevelObjective = omSysData.GetLevelObjectivesForPlayer(myPlayer);

        trajectory.SetRenderTrajectory(tmSysData.shouldDrawTrajectories);

        if (!CanEndTurn || EOTGraceActive)
            return;

        if (!Host_AnimalSpawner.Instance.AnimalDataSO)
        {
            LogError($"AnimalDataSO.Instance is null, cannot check for playback end velocity");
            return;
        }

        if (rb.linearVelocity.magnitude <= Host_AnimalSpawner.Instance.AnimalDataSO.velocityToEndTurnPlayback)
        {
            StartEndOfTurnFlow();
        }
    }

    private void FixedUpdate()
    {
        //We no longer want to lock opossom in instead we set his defense really high
        //MaintainImmovablePhysics();

        if (canBeObscured)
            ObscuredCheck();

        // only rotate to velocity while actively playing back your turn and yaw is free
        if (rb.linearVelocity.sqrMagnitude > 0.01f && inPlayback && isActiveTurnActor && !yawLocked)
        {
            Quaternion targetRot = Quaternion.LookRotation(rb.linearVelocity);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, Time.fixedDeltaTime * rotationSpeed));
        }

        if (inStoryPopup)
        {
            //stay kinematic while in story, but DON'T zero velocity here
            if (!rb.isKinematic) 
                rb.isKinematic = true;

            return; // skip normal movement/decay while frozen
        }

        if (!inPlayback || isTeleporting || isEscaping || isInMinigame || isInObjective)
            return;

        ApplySmoothDamping();
    }

    private void OnDrawGizmos()
    {
        if (!doDebugDraw)
            return;

        bool blocked = Physics.Linecast(
            animalModelParent.transform.position,
            Host_CameraController.Instance.MainCamera.transform.position,
            out RaycastHit hitInfo,
            layersThatObscure,
            QueryTriggerInteraction.Ignore);

        // Choose the color based on whether we hit
        Gizmos.color = blocked ? Color.red : Color.green;
        Gizmos.DrawLine(animalModelParent.transform.position, Host_CameraController.Instance.MainCamera.transform.position);

        // Optional: mark the exact hit point
        if (blocked)
            Gizmos.DrawSphere(hitInfo.point, 1f);
    }

    #endregion
    #region Core Methods

    private void ApplySmoothDamping()
    {
        float decayMultiplier = 1f - (Time.fixedDeltaTime * velocityDecayRate);
        rb.linearVelocity *= decayMultiplier;
        rb.angularVelocity *= decayMultiplier;

        //Log($"pos: {rb.position} | rot: {rb.rotation} | vel: {rb.linearVelocity} mag: {rb.linearVelocity.sqrMagnitude} | a-vel: {rb.angularVelocity} mag: {rb.angularVelocity.sqrMagnitude}");

        if (rb.linearVelocity.sqrMagnitude <= hardStopThreshhold)
            rb.linearVelocity = Vector3.zero;

        if (rb.angularVelocity.sqrMagnitude <= hardStopThreshhold)
            rb.angularVelocity = Vector3.zero;
    }
    public void SetTeleporting(bool value)
    {
        isTeleporting = value;
    }

    public void SetEscaping(bool value)
    {
        isEscaping = value;
    }

    public void SetInObjective(bool value)
    {
        isInObjective = value;
    }

    public void SetInMinigame(bool value)
    {
        isInMinigame = value;
    }

    public void SetIsRevealingTraitor(bool value)
    {
        isRevealingTraitor = value;
    }

    public void SetInStoryPopup(bool value, bool pauseMovement)
    {
        inStoryPopup = value;

        if (value)
        {
            //latch the freeze exactly once
            if (pauseMovement)
            {
                savedStoryVelocity = rb.linearVelocity;
                savedStoryAngularVelocity = rb.angularVelocity;
            }
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.Sleep(); // fully stop integration
        }
        else
        {
            //restore on the next FixedUpdate to avoid any same-tick zeroing
            rb.isKinematic = false;
            StartCoroutine(RestoreStoryVelNextFixed());
        }
    }

    private IEnumerator RestoreStoryVelNextFixed()
    {
        //wait for the next physics step so we don't race against other scripts
        yield return new WaitForFixedUpdate();

        //restore once
        if (savedStoryVelocity != Vector3.zero) 
            rb.linearVelocity = savedStoryVelocity;

        if (savedStoryAngularVelocity != Vector3.zero) 
            rb.angularVelocity = savedStoryAngularVelocity;

        savedStoryVelocity = Vector3.zero;
        savedStoryAngularVelocity = Vector3.zero;

        rb.WakeUp();
        BumpEndOfTurnGrace(0.25f);
    }

    public void SetInStarAnimation(bool value)
    {
        isInStarAnimation = value;
    }

    public void SetInSwitchAnimation(bool value)
    {
        isInSwitchAnimation = value;
    }

    public bool GetSwitchAnimationState()
    {
        return isInSwitchAnimation;
    }

    public void TurnOffIfDisconnected()
    {
        if (isDisconnected || turnOffAfterPlayback)
            SetVisuals(false);
    }

    public void SetToDisconnected(Frame f)
    {
        isDisconnected = true;

        // if (!f.TryGetCurrentGameState(out TimedStateSettings state))
        //     return;

        if (!realtimePlayback)
            SetVisuals(false);
        else
            turnOffAfterPlayback = true;
    }

    public void SetReconnected()
    {
        isDisconnected = false;
        turnOffAfterPlayback = false;
        SetVisuals(true);
    }

    public void HandleAim(AimData aim)
    {
        Quaternion temp = transform.localRotation;

        temp.eulerAngles = new Vector3(0, aim.aimAngle.AsFloat, 0);

        transform.localRotation = temp;

        // map UI power to the same force scale use for turn.launchForce

        float norm = Mathf.Clamp01(aim.power.AsFloat);
        float scaled = ScaleForce01(norm);

        trajectory?.SetPowerFromForce(scaled, minLaunchForce, maxLaunchForce);
    }

    public void AssignPlayer(Frame f, PlayerRef player, bool wpScreen = false)
    {
        myPlayer = player;
        AnimalClasses aClass = AnimalClasses.None;

        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
        {
            LogError($"Unable to get turn manager system data, cannot assign player class | spawning default.");
            //return;
        }
        else
        {
            aClass = tmSysData.GetPlayerClass(f, player);
        }

        ChangeClass(aClass == AnimalClasses.None ? AnimalClasses.Lockpick : aClass, wpScreen);

        if (playerNameText)
        {
            playerNameText.text = player == PlayerRef.None ? "Test Player" : QuantumHelper.GetPlayerNickname(player);
        }

        SetUpPlayerInitialPhysics();
    }

    public void SetUpPlayerInitialPhysics()
    {
        // setting up player physics
        rb.isKinematic = false;
        rb.linearDamping = waitingDrag;
        rb.angularDamping = angularDrag;
        rb.mass = waitingMass;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        SetYawLocked(false);
    }

    public void ChangeClass(AnimalClasses newClass, bool wpScreen = false)
    {
        myClass = newClass;
        MatchVisualsToClass(wpScreen);

        AssignReferencesToAnimalModels();
        UpdateStatsBasedOnClass(newClass);
    }

    //sets baseline stats for your chosen class based on default values
    private void UpdateStatsBasedOnClass(AnimalClasses newClass)
    {
        if (!Host_AnimalSpawner.Instance.AnimalStatsSO.TryGetAnimalDataFromClass(newClass, out Shared_AnimalData statData))
            return;

        abilityHandler.UpdateStats(statData.speed, statData.strength, statData.defense);
    }

    public void PlaybackTurn(HeistTurn turn)
    {
        if (QuantumHelper.CurrentGame != null)
        {
            Frame f = QuantumHelper.LatestVerifiedFrame;

            if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
                return;

            if (!f.TryGetCurrentMission(out MissionDefinitionAsset missionDef))
                return;

            if (tmSysData.NumberOfPlayersEscaped(f) >= tmSysData.totalVanSeats)
                return;
        }

        if (QuantumHelper.CurrentGame != null && isDisconnected)
        {
            EndPlayback();
            return;
        }

        if (!Host_AnimalSpawner.Instance.AnimalDataSO)
        {
            LogError($"AnimalDataSO.Instance is null, cannot playback turn for animal {gameObject.name}");
            EndPlayback();
            return;
        }

        if (inStoryPopup)
        {
            // avoid stacking multiple waiters
            if (queuedTurnRunner == null)
            {
                queuedTurn = turn;
                queuedTurnRunner = StartCoroutine(WaitUntilStoryEndsThenPlayback(queuedTurn));
            }
            return;
        }

        ConsumePendingDrainTeleportIfAny();

        // Mark this animal as the active actor for this playback
        isActiveTurnActor = true;
        SetYawLocked(false);
        turnCompleteSignaled = false;

        ResetStarComboForNewTurn();

        ConsumeRainbowShotIfPending();

        SetRainbowVisuals(ShouldShowRainbowVisuals());

        PlayReverseIdleAnimation();

        if (isSlowed)
            rb.mass = slowedMass;
        else
            rb.mass = movingMass;
        rb.linearDamping = movingDrag;
        rb.angularDamping = movingDrag;
        rb.angularVelocity = Vector3.zero;

        rb.isKinematic = false;

        angryImpactVFX.SetActive(false);

        PlayMovementBlendTreeAnimation();
        StartCoroutine(WaitAndThenPlayCrowWingFlap());

        if (Host_AnimalSpawner.Instance.AnimalDataSO.matchAngleImmediatelyBeforeLaunching)
            transform.rotation = Quaternion.Euler(new Vector3(0, turn.launchAngle.AsFloat, 0));

        Host_CameraController.Instance.CameraFollowTarget(gameObject);

        Debug.Log($"[ARROW] player mass is {movingMass}");

        if (!Host_AnimalSpawner.Instance.AnimalDataSO)
        {
            LogError($"AnimalDataSO.Instance is null, cannot playback turn for animal {gameObject.name}");
            EndPlayback();
            return;
        }

        if (!animalCollisionHandler.CheckForCurrentCollision())
            TaskRoutine.Delay(launchDelay, () => DetermineLaunchBehavior(turn));
    }

    private void MarkLaunched()
    {
        eotGraceUntil = Time.unscaledTime + endOfTurnGraceSeconds;
    }

    private void DetermineLaunchBehavior(HeistTurn turn)
    {
        float normFromTurn = Mathf.Clamp01(turn.launchForce.AsFloat);
        float scaled = ScaleForce01(normFromTurn);

        if (normFromTurn < Host_AnimalSpawner.Instance.AnimalDataSO.minLaunchForceToWatchPlayback)
        {
            StartEndOfTurnFlow();
            //EndPlayback(); //if there arent any bugs after testing this can be removed
            return;
        }

        LaunchAnimal(scaled);

        // Only set inPlayback early for non-Hacker (immediate impulse)
        if (myClass != AnimalClasses.Hacker)
        {
            TaskRoutine.Delay(0.1f, () => inPlayback = true);
        }
    }

    public void AddEndOfTurnInteraction()
    {
        pendingEndOfTurnInteractions++;
    }

    public void CompleteEndOfTurnInteraction()
    {
        pendingEndOfTurnInteractions = Mathf.Max(0, pendingEndOfTurnInteractions - 1);
    }

    private void StartEndOfTurnFlow()
    {
        if (endOfTurnScanStarted) return;
        endOfTurnScanStarted = true;

        // If we're the bird, fire the gust and register it as an EOT interaction
        if (myClass == AnimalClasses.Scout && animalCollisionHandler)
        {
            animalCollisionHandler.TryForceGustAtEnd();  // this will AddEndOfTurnInteraction() internally
        }

        // One-shot scan of all interactables
        animalCollisionHandler.CheckForEndOfTurnInteractions();
        // Wait until all registered async interactions finish
        eotWaitTask = TaskRoutine.WaitUntil(
            () => pendingEndOfTurnInteractions == 0,
            () =>
            {
                // finish
                EndPlayback();
                endOfTurnScanStarted = false;
                eotWaitTask = null;

                // cancel watchdog if still running
                TaskRoutine.TryCancel(eotTimeoutTask);
                eotTimeoutTask = null;
            });

        // Watchdog: force-complete if someone forgot to call CompleteEndOfTurnInteraction()
        eotTimeoutTask = TaskRoutine.Delay(
            endOfTurnTimeoutSeconds,
            () =>
            {
                Debug.LogWarning("[EOT] Timeout waiting for end-of-turn interactions. Forcing EndPlayback.");
                pendingEndOfTurnInteractions = 0;
                if (endOfTurnScanStarted)
                {
                    EndPlayback();
                    endOfTurnScanStarted = false;
                }
                // cancel waiter if still alive
                TaskRoutine.TryCancel(eotWaitTask, "[EOT] cancelling waiter due to timeout.");
                eotWaitTask = null;
            },
            realtime: true);
    }

    public void EndPlayback()
    {
        // cleanup any lingering EOT flow
        if (eotWaitTask != null) TaskRoutine.TryCancel(eotWaitTask, "[EOT] EndPlayback() cleanup");
        if (eotTimeoutTask != null) TaskRoutine.TryCancel(eotTimeoutTask, "[EOT] EndPlayback() cleanup");
        eotWaitTask = null;
        eotTimeoutTask = null;
        endOfTurnScanStarted = false;
        pendingEndOfTurnInteractions = 0;

        trajectory.SetRenderTrajectory(true);

        //tell quantum the turn is over so it can find the next players turn
        if (QuantumHelper.CurrentGame != null)
            TrySignalTurnComplete();

        // HARD RESET transient animation & VFX
        if (animalCollisionHandler)
            animalCollisionHandler.ForceExitHitState(this, animalAnimator);
        if (angryImpactVFX)
            angryImpactVFX.SetActive(false);

        isActiveTurnActor = false;
        SetYawLocked(true);
        realtimePlayback = false;
        inPlayback = false;
        rainbowShotBoostActiveThisTurn = false;
        rainbowShotLockedUntilAfterTurnEnd = false;
        HideStarComboImmediate();
        starsCollectedThisTurn = 0;
        SetRainbowVisuals(ShouldShowRainbowVisuals());

        Host_PlayerListController.Instance?.ApplyBottomPosition(Player, false);

        rb.linearDamping = waitingDrag;
        rb.angularDamping = angularDrag;
        rb.mass = waitingMass;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        SetRaccoonStealAbility(false);
        SetOppossumDefenseAbility(true);

        PlayIdleAnimation();

        Host_CameraController.Instance.GoToDefaultCamera();

        //TrashHeistCommandDispatcher.SendTurnPlaybackCompleteCommand();

        if (isDisconnected || turnOffAfterPlayback)
        {
            SetVisuals(false);
        }
    }

    public void PlayIdleAnimation()
    {
        if (myClass != AnimalClasses.Scout)
        {
            PlayMovementBlendTreeAnimation();
            angryImpactVFX.SetActive(false);
            return;
        }
        if (animalAnimator && !IsTeleporting && !isEscaping && !inPlayback
                  && !isInMinigame && !isRevealingTraitor && !inStoryPopup)
        {
            if (idleAnimationsByClass.TryGetValue(myClass, out string idleAnimationName))
            {
                animalAnimator.Play(idleAnimationName);
                angryImpactVFX.SetActive(false);
            }
        }
    }

    public void PlayPickUpAnimation()
    {
        if (animalAnimator && pickUpAnimationsByClass.TryGetValue(myClass, out string pickUpAnimationName))
        {
            // if(temp_ikRef)
            //     temp_ikRef.enabled = false;

            animalAnimator.Play(pickUpAnimationName);
        }
    }

    public void PlayNewRoachWalk()
    {
        if (animalAnimator && myClass == AnimalClasses.Wildcard)
        {
            animalAnimator.Play("Walk_Roach");
        }
    }

    public void PlayReverseIdleAnimation()
    {
        if (myClass != AnimalClasses.Scout)
        {
            PlayMovementBlendTreeAnimation();
            return;
        }

        if (animalAnimator && reverseIdleAnimationsByClass.TryGetValue(myClass, out string reverseIdleAnimationName))
        {
            animalAnimator.Play(reverseIdleAnimationName);
        }
    }

    public void PlayMovementBlendTreeAnimation()
    {
        if (myClass == AnimalClasses.Scout) return;
        if (!animalAnimator) animalAnimator = GetComponentInChildren<Animator>();
        if (animalAnimator &&
            movementBlendTreeAnimationsByClass.TryGetValue(myClass, out string movementBlendTreeAnimationName))
        {
            if (myClass != AnimalClasses.Wildcard)
            {
                animalAnimator.Play(movementBlendTreeAnimationName);
            }
            else
            {
                Animator[] animators = GetComponentsInChildren<Animator>();
                foreach (Animator animator in animators)
                {
                    if (animator) animator.Play(movementBlendTreeAnimationName);
                }
            }
        }
    }
    public void FadeName(bool active)
    {
        playerNameText.DOFade(active ? 1 : 0, timeToFadeName).SetUpdate(true);
    }

    public void ShowLoseAllLevelStars()
    {
        if (redStar)
        {
            redStarParent.SetActive(true);
            SpawnFloatingText($"-{totalLevelObjective}", transform.position + Vector3.up * 2f);
            StartCoroutine(SpawnRedStarAndAnimate(redStar));
        }
    }

    //public void ShowRedStar()
    //{
    //    StartCoroutine(ShowStarsThenDestroy(redStarParent, redStar, redStarText, "-1"));

    //}

    //public void ShowGreenStar()
    //{
    //    StartCoroutine(ShowStarsThenDestroy(greenStarParent, greenStar, greenStarText, "+1"));
    //}

    public void ShowRedStar() => ShowRedStar(1);
    public void ShowGreenStar() => ShowGreenStar(1);

    public void ShowRedStar(int amount)
    {
        StartCoroutine(ShowStarsThenDestroy(redStarParent, redStar, redStarText, $"-{amount}"));
    }

    public void ShowGreenStar(int amount)
    {
        StartCoroutine(ShowStarsThenDestroy(greenStarParent, greenStar, greenStarText, $"+{amount}"));
    }

    private IEnumerator ShowStarsThenDestroy(GameObject starParent, Host_WorldStar star, TMP_Text starText, string numStar)
    {
        if (star)
        {
            starParent.SetActive(true);
            starText.text = numStar;
            starParent.transform.position = transform.position + Vector3.up * starPosition;
        }

        yield return new WaitForSecondsRealtime(2f);

        starParent.SetActive(false);
    }

    private void SpawnFloatingText(string text, Vector3 worldPosition)
    {
        if (redStarText)
        {
            redStarText.text = text;
        }
        else
        {
            Debug.LogError("Floating text prefab is missing a TMP_Text component.");
        }
    }

    private IEnumerator SpawnRedStarAndAnimate(Host_WorldStar star)
    {
        Vector3 spawnPos = transform.position + Vector3.up;
        Vector3 peakPos = spawnPos + Vector3.up * 15f;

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

        yield return new WaitForSecondsRealtime(3f);
        redStarParent.SetActive(false);
        // spawn vfx
        if (brokenHeartVFX)
        {
            var vfx = Instantiate(brokenHeartVFX, star.transform.position, Quaternion.identity);
            Destroy(vfx, 2f);
        }
        yield return new WaitForSecondsRealtime(2f);
    }


    #endregion
    #region Helpers

    private void AssignReferencesToAnimalModels(bool wpScreen = false)
    {
        var programmaticAnimationControllers = GetComponentsInChildren<Host_AnimalAnimationControl>();

        foreach (var c in programmaticAnimationControllers)
        {
            c.myCollider = Collider;
            c.myRigidBody = Rigidbody;
        }

        animalAnimator = animalModelParent.GetComponentInChildren<Animator>();

        if (!animalAnimator)
            LogError("No Animator found under animalModelParent");

        PlayIdleAnimation();

        // update size from ability
        RefreshSizeCache();
        ApplySizeFromAttributes();
    }

    private void SetVisuals(bool active)
    {
        ConsoleLog.Log($"Setting Visuals {active}");

        if (!active)
            Rigidbody.isKinematic = true;

        animalModelParent.SetActive(active);
        animalColliderParent.SetActive(active);

        if (myClass == AnimalClasses.Muscle) 
            animalCollisionHandler.defenseTrigger.enabled = active;

        playerNameText.gameObject.SetActive(active);

        if (active)
        {
            if (!QuantumHelper.LatestVerifiedFrame.TryGetSingleton(out TurnManagerSystemData tmSysData))
                return;

            trajectory.SetCanRenderTrajectory(true);
            trajectory.SetRenderTrajectory(tmSysData.shouldDrawTrajectories);
        }
        else
        {
            trajectory.SetCanRenderTrajectory(false);
            trajectory.SetRenderTrajectory(false);
        }
    }

    private void MatchVisualsToClass(bool wpScreen = false)
    {
        if (!Host_AnimalSpawner.Instance.AnimalDataSO)
        {
            LogError($"AnimalDataSO.Instance is null, cannot change class visuals for animal {gameObject.name}");
            return;
        }

        if (!Host_AnimalSpawner.Instance.AnimalDataSO.TryGetAnimalArtFromClass(myClass, out Host_AnimalArt art))
            return;

        if (!Host_AnimalSpawner.Instance.AnimalDataSO.TryGetAnimalTrajectoryFromClass(myClass, out Host_AnimalTrajectory trajectoryData))
            return;

        if (trajectory)
        {
            //raccoon class gets to see all bounces, other classes get one bounce visual
            //trajectory.showFullBounceChain = myClass == AnimalClasses.Lockpick;

            // UPDATE: Instead of raccoon class gets to see all bounces, all classes gets to see all bounces (we're reworking raccoon ability)
            trajectory.showFullBounceChain = true;

            trajectory.SetLayerMask(myClass == AnimalClasses.Scout ? birdTrajectoryHitLayers : defaultTrajectoryHitLayers);
        }

        if (art.modelPrefab)
        {
            DestroyChildren(animalModelParent);
            GameObject classArt = art.modelPrefab;

            if (wpScreen && myClass == AnimalClasses.Wildcard)
                classArt = temp_wpRoach;

            myModel = Instantiate(classArt, animalModelParent.transform);

            cachedRenderers = myModel.GetComponentsInChildren<Renderer>(true);

            originalMatsByRenderer.Clear();
            rainbowVisualsActive = false;

            if (myModel.TryGetComponent(out QuadrupedIK ikScript))
                temp_ikRef = ikScript;

            UpdateColors(trajectoryData, myPlayer);
        }
        else
        {
            LogError($"Model prefab for class {myClass} is null, cannot change art for animal {gameObject.name}");
        }

        if (art.colliderPrefab)
        {
            DestroyChildren(animalColliderParent);
            GameObject newCollider = Instantiate(art.colliderPrefab, animalColliderParent.transform);

            if (!newCollider.TryGetComponent(out myCollider))
                return;
        }
        else
        {
            LogError($"Collider prefab for class {myClass} is null, cannot change collider for animal {gameObject.name}");
        }
    }

    public void UpdateColors(Host_AnimalTrajectory trajectoryData, PlayerRef playerReference)
    {
        if (THColorPalette.TryGetDefaultTheme(out THColorPalette palette) &&
                palette.TryGetPlayerColor(playerReference == PlayerRef.None ? 1 : playerReference, out SmartColor color))
        {
            ColorPlayer(color.Color);

            if (trajectory)
            {
                trajectory.SetLineMaterialColor(color.Color);
                trajectory.SetLineLengths(trajectoryData.trajectoryDistance, trajectoryData.bounceDistance);
            }

            if (playerNameText)
                playerNameText.color = color.Color;

            if(raccoonPushRangeVFX)
            {
                DrawCircleWithLineRenderer circleLogic = raccoonPushRangeVFX.GetComponent<DrawCircleWithLineRenderer>();
                if(circleLogic != null)
                {
                    circleLogic.SetLineMaterialColor(color.Color);
                    circleLogic.SetFillMaterialColor(color.Color);
                }
            }

            if (oppossumRangeVFX)
            {
                DrawCircleWithLineRenderer circleLogic = oppossumRangeVFX.GetComponent<DrawCircleWithLineRenderer>();
                if (circleLogic != null)
                {
                    circleLogic.SetLineMaterialColor(color.Color);
                    circleLogic.SetFillMaterialColor(color.Color);
                }
            }

            if (birdGustPreviewZoneVFX)
            {
                DrawCircleWithLineRenderer circleLogic = birdGustPreviewZoneVFX.GetComponent<DrawCircleWithLineRenderer>();
                if (circleLogic != null)
                {
                    circleLogic.SetLineMaterialColor(color.Color);
                    circleLogic.SetFillMaterialColor(color.Color);
                }
            }
        }
        else
        {
            LogError($"Could not find color for player {myPlayer} when setting model color.");
        }
    }

    [Button("Launch Animal")]
    public void LaunchAnimal(float force)
    {
        if (!animalAnimator)
            if (!Host_AnimalSpawner.Instance.AnimalDataSO)
            {
                LogError($"AnimalDataSO.Instance is null, cannot launch animal");
                return;
            }

        realtimePlayback = true;

        //hide trajectory and landing marker
        trajectory?.OnLaunchStarted();

        if (animalCollisionHandler)
            animalCollisionHandler.ResetBirdGustTurnFlag();

        SetRaccoonStealAbility(true);
        SetOppossumDefenseAbility(false);

        Host_PlayerListController.Instance?.ApplyTopPosition(Player, false);

        //leverage players stats to determine launch power
        float baseLaunchSpeed = Host_AnimalSpawner.Instance.AnimalDataSO.baselineSpeed;
        float speedMultiplier = abilityHandler.GetTotalLaunchSpeedMultiplier();
        float launchForce = baseLaunchSpeed * speedMultiplier;
        Debug.Log($"[ABILITY] base launch spd is {baseLaunchSpeed}, speed mult is {speedMultiplier}, launch force is {launchForce}");

        if (lastTurnBoost || rainbowShotBoostActiveThisTurn)
            launchForce *= Host_AnimalSpawner.Instance.AnimalDataSO.rainbowShotSpeedMultiplier;

        float predictedVelocity = force * launchForce / rb.mass;

        //TODO we PROBABLY should put a clamp so players cant fly through walls
        if (myClass == AnimalClasses.Hacker)// && predictedVelocity > 10
            StartCoroutine(JointWindupThenLaunch(force * launchForce, .5f, predictedVelocity));
        else
        {
            rb.AddForce(transform.forward * force * launchForce, ForceMode.Impulse);
            MarkLaunched();//used to add grace buffer for launch
            InstantiateLaunchVFX();
            LastLaunchFrame = Time.frameCount;
            PlayMovementBlendTreeAnimation();
            TaskRoutine.Delay(postLaunchNameFadeDelay, () => FadeName(false));
        }
        

    }

    private IEnumerator JointWindupThenLaunch(float impulse, float windupSeconds, float animationSpeed)
    {
        isTeleporting = true;
        animalAnimator.Play("RatRunInPlace");
        float prevSpeed = animalAnimator.speed;
        animalAnimator.speed = animationSpeed;

        TaskRoutine.Delay(postLaunchNameFadeDelay, () => FadeName(false));

        Host_CameraController.Instance.ShakeWithZoom_Ramp(
            duration: windupSeconds + .1f,
            maxOffset: new Vector3(animationSpeed / 1000f, animationSpeed / 1000f, 0f),
            lensDelta: -2.5f,
            rampCurve: AnimationCurve.EaseInOut(0, 0, 1, 1)
        );

        yield return new WaitForSeconds(windupSeconds);

        // >>> The impulse actually happens here <<<
        rb.AddForce(transform.forward * impulse, ForceMode.Impulse);
        MarkLaunched();//used to add grace buffer for launch
        LastLaunchFrame = Time.frameCount;

        // Flip playback ON only *after* the force has been applied
        inPlayback = true;

        animalAnimator.speed = prevSpeed;
        PlayMovementBlendTreeAnimation();
        InstantiateLaunchVFX();

        // drop the windup guard
        isTeleporting = false;

        yield return new WaitForSeconds(.25f);
        Host_CameraController.Instance.PopZoomBackNow(0);
    }

    private IEnumerator WaitUntilStoryEndsThenPlayback(HeistTurn turn)
    {
        yield return new WaitUntil(() => !inStoryPopup);
        queuedTurnRunner = null;
        PlaybackTurn(turn);
    }

    private IEnumerator WaitAndThenPlayCrowWingFlap()
    {
        if (myClass == AnimalClasses.Scout)
        {
            yield return new WaitForSeconds(0.05f);
            if (animalAnimator)
                animalAnimator.Play("CrowWingFlap");
        }
    }

    private void InstantiateLaunchVFX()
    {
        var launchVisual = Instantiate(launchVFX, transform.position, transform.rotation);
        var particleSystem = launchVisual.GetComponent<ParticleSystem>();

        if (particleSystem)
        {
            var m = particleSystem.main;
            float lifetime = m.duration + m.startLifetime.constantMax;
            Destroy(launchVisual, lifetime);
        }
        else
        {
            Destroy(launchVisual, 5f);
        }
    }

    private void DestroyChildren(GameObject go)
    {
        foreach (Transform child in go.transform)
        {
            Destroy(child.gameObject);
        }
    }

    [Button("Change Class")]
    private void Debug_ChangeClass(AnimalClasses aClass)
    {
        ChangeClass(aClass);
    }

    [Button("Spawn Clone Debug Test")]
    private void Debug_SpawnClones()
    {
        if (!clonePrefab)
        {
            Debug.LogWarning("[CLONE TEST] Clone prefab not assigned.");
            return;
        }

        CloneUtility.SpawnPlayerClones(this, clonePrefab, numberOfClones, spawnedClones);
        Debug.Log($"[CLONE TEST] Spawned {numberOfClones} clones for {gameObject.name}");
    }

    private void ColorPlayer(Color color)
    {
        if (rainbowVisualsActive) return;

        Renderer[] renderers = myModel.GetComponentsInChildren<Renderer>();

        foreach (Renderer renderer in renderers)
        {
            foreach (Material mat in renderer.materials)
            {
                if (mat.HasProperty("_Main_Body_Color"))
                {
                    mat.SetColor("_Main_Body_Color", color);
                }
                else if (mat.HasProperty("_Color"))
                {
                    mat.SetColor("_Color", color);
                }
            }
        }
    }

    private void ObscuredCheck()
    {
        bool linebool = Physics.Linecast(animalModelParent.transform.position, Host_CameraController.Instance.MainCamera.transform.position, out RaycastHit hit,
            layersThatObscure, QueryTriggerInteraction.Ignore);

        if (isInMinigame)
            linebool = false;

        if (isObscured != linebool)
        {
            isObscured = linebool;

            SwitchMaterialProperties(isObscured);

            //trajectory.SetLineDepthCheck(isObscured);
        }
    }

    [Button("Change Material Properties")]
    public void SwitchMaterialProperties(bool obscured)
    {
        Renderer[] renderers = myModel.GetComponentsInChildren<Renderer>();

        foreach (Renderer renderer in renderers)
        {
            foreach (Material mat in renderer.materials)
            {
                if (mat.HasProperty("_IsDarkened"))
                {
                    mat.SetFloat("_IsDarkened", obscured ? 1 : 0);
                }

                if (mat.HasProperty("_Main_Body_Color_Edge_Shift"))
                {
                    mat.SetFloat("_Main_Body_Color_Edge_Shift", obscured ? -0.99f : 0);
                }

                if (mat.HasProperty("_ZTest"))
                {
                    mat.SetInt("_ZTest", obscured ? (int)CompareFunction.Always : (int)CompareFunction.LessEqual);
                }

                mat.renderQueue = obscured ? 5000 : 2000;
            }
        }
    }

    // ---------- ABILITY HELPER FUNCTIONS ---------- 
    private void HookAttributeCallbacks()
    {
        if (abilityHandler && abilityHandler.Attributes)
        {
            // ensure we don't double subscribe
            abilityHandler.Attributes.OnAttributeValueChanged.RemoveListener(OnAttributeChanged);
            abilityHandler.Attributes.OnAttributeValueChanged.AddListener(OnAttributeChanged);
        }
    }

    private void OnAttributeChanged(EAttributeName attr, float value)
    {
        if (attr == EAttributeName.Size)
        {
            ApplySize(value);
        }
    }

    // Call this whenever the art/collider are replaced (e.g., after class change)
    private void RefreshSizeCache()
    {
        baseModelScale = animalModelParent != null ? animalModelParent.transform.localScale : Vector3.one;
        baseColliderRadius = myCollider != null ? myCollider.radius : 0.5f;
    }

    // Read current Size from attributes and apply it
    private void ApplySizeFromAttributes()
    {
        float sizeMul = 1f;
        if (abilityHandler && abilityHandler.TryGetAttributeValue(EAttributeName.Size, out float v))
            sizeMul = v;
        ApplySize(sizeMul);
    }

    private void ApplySize(float sizeMul)
    {
        sizeMul = Mathf.Clamp(sizeMul, minSizeMultiplier, maxSizeMultiplier);

        // Scale model visuals
        if (animalModelParent)
        {
            animalModelParent.transform.localScale = baseModelScale * sizeMul;
        }

        // Scale physics by changing the main sphere collider's radius
        if (myCollider)
        {
            myCollider.radius = baseColliderRadius * sizeMul;
        }

        #endregion
    }

    // Send-once helper for turn completion
    public bool TrySignalTurnComplete()
    {
        if (turnCompleteSignaled) return false;
        turnCompleteSignaled = true;
        TrashHeistCommandDispatcher.SendTurnPlaybackCompleteCommand();
        return true;
    }

    private void MaintainImmovablePhysics()
    {
        if (myClass == AnimalClasses.Muscle)
        {
            // If it's not your turn, you're a rock.
            bool shouldBeKinematic = !isActiveTurnActor;
            if (rb.isKinematic != shouldBeKinematic)
            {
                rb.isKinematic = shouldBeKinematic;
                if (shouldBeKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }
        }
    }

    public Host_BounceTrajectoryRenderer GetTrajectory()
    {
        return trajectory;
    }

    private void SetRaccoonStealAbility(bool isActive)
    {
        if (myClass == AnimalClasses.Lockpick && animalCollisionHandler)
        {
            animalCollisionHandler.SetRaccoonStealActive(isActive);
            if (raccoonPushRangeVFX)
            {
                DrawCircleWithLineRenderer drawCircleWithLineRenderer = raccoonPushRangeVFX.GetComponent<DrawCircleWithLineRenderer>();
                if (drawCircleWithLineRenderer != null)
                    drawCircleWithLineRenderer.ToggleCircleVisiblity(isActive);
            }
        }
    }

    private void SetOppossumDefenseAbility(bool isActive)
    {
        print("XXX possom ability is " + isActive);
        if (myClass == AnimalClasses.Muscle && animalCollisionHandler)
        {
            animalCollisionHandler.SetOppossumDefenseActive(isActive);

            if (oppossumRangeVFX)
            {
                DrawCircleWithLineRenderer drawCircleWithLineRenderer = oppossumRangeVFX.GetComponent<DrawCircleWithLineRenderer>();
                if (drawCircleWithLineRenderer != null)
                    drawCircleWithLineRenderer.ToggleCircleVisiblity(isActive);
            }
        }
    }

    public void SetYawLocked(bool locked)
    {
        yawLocked = locked;

        // build constraints so we keep upright, and lock yaw (Y rotation)
        var c = RigidbodyConstraints.None;
        if (keepUpright) c |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        if (locked) c |= RigidbodyConstraints.FreezeRotationY;

        rb.constraints = c;
        rb.angularVelocity = Vector3.zero;
    }

    public void StartHitFlash(float seconds, float hz)
    {
        if (!flashVictimOnDrop) return;

        if (cachedRenderers != null && cachedRenderers.Length > 0)
        {
            Host_GameSceneController.Instance.StartBlinkOnRenderers(
                cachedRenderers, seconds, hz, useUnscaledTime: true, forceVisibleAtEnd: true);
            return;
        }

        // fallback: blink the model root (covers all classes)
        var root = CurrentModel ? CurrentModel : animalModelParent;
        if (root)
        {
            Host_GameSceneController.Instance.StartBlink(
                root, seconds, hz, useUnscaledTime: true, forceVisibleAtEnd: true);
        }
    }

    //call when the player collects a Rainbow item
    public void GrantRainbowShotForNextTurn()
    {
        rainbowShotBoostNextTurn = true;

        bool midTurnForMe = inPlayback || isActiveTurnActor;
        rainbowShotLockedUntilAfterTurnEnd = midTurnForMe;

        SetRainbowVisuals(ShouldShowRainbowVisuals());
    }

    //consume any pending boost so it only applies to this playback turn
    private void ConsumeRainbowShotIfPending()
    {
        //only consume once we've completed one full turn after the grant
        if (rainbowShotBoostNextTurn && !rainbowShotLockedUntilAfterTurnEnd)
        {
            rainbowShotBoostActiveThisTurn = true;
            rainbowShotBoostNextTurn = false;
        }
    }

    //--- Star Combo---

    private void ResetStarComboForNewTurn()
    {
        starsCollectedThisTurn = 0;
        HideStarComboImmediate();
    }

    public void OnStarsCollected(int amount)
    {
        if (!isActiveTurnActor || amount <= 0) return; // only track during my turn
        starsCollectedThisTurn += amount;

        if (starsCollectedThisTurn >= starComboMinToShow)
            ShowStarCombo(starsCollectedThisTurn);
    }

    private void ShowStarCombo(int combo)
    {
        if (!starComboParent) return;

        if (starComboCountText)
            starComboCountText.text = $"{combo}";

        starComboParent.SetActive(true);

        _starComboPopTween?.Kill();
        starComboParent.transform.localScale = Vector3.one * 0.6f;
        _starComboPopTween = starComboParent.transform
            .DOScale(1f, starComboPopSeconds)
            .SetEase(Ease.OutBack)
            .SetUpdate(true); // unscaled (so it pops during slow-mo)

        _starComboHideTween?.Kill();
        _starComboHideTween = DOVirtual.DelayedCall(
            starComboShowSeconds,
            () => { if (starComboParent) starComboParent.SetActive(false); },
            true // unscaled
        );
    }

    private void HideStarComboImmediate()
    {
        _starComboHideTween?.Kill();
        _starComboPopTween?.Kill();
        if (starComboParent) starComboParent.SetActive(false);
    }

    public float GetNextStarCollectPitch()
    {
        // we use +1 because PlayAudio happens before OnStarsCollected() increments
        float pitch = starSfxBasePitch + (starsCollectedThisTurn + 1) * starSfxPitchStep;
        return Mathf.Clamp(pitch, 0.05f, starSfxMaxPitch);
    }

    // End Star Combo 

    private static bool IsColorable(Material m)
    {
        // treat materials that we recolor today as colorable
        return m && (m.HasProperty("_Main_Body_Color") || m.HasProperty("_Color"));
    }

    public void SetRainbowVisuals(bool on)
    {
        if (on == rainbowVisualsActive) return;
        if (on) ApplyRainbowMaterials();
        else RestoreOriginalMaterials();
    }

    private void ApplyRainbowMaterials()
    {
        if (!myModel || !rainbowBodyMaterial) return;

        if (cachedRenderers == null || cachedRenderers.Length == 0)
            cachedRenderers = myModel.GetComponentsInChildren<Renderer>(true);

        foreach (var r in cachedRenderers)
        {
            if (!r) continue;

            // cache once per renderer
            if (!originalMatsByRenderer.ContainsKey(r))
            {
                originalMatsByRenderer[r] = r.materials;
            }

            var src = r.materials;
            var dst = (Material[])src.Clone();

            bool changed = false;
            for (int i = 0; i < dst.Length; i++)
            {
                if (IsColorable(src[i]))
                {
                    dst[i] = rainbowBodyMaterial;
                    changed = true;
                }
            }

            if (changed) r.materials = dst;
        }

        rainbowVisualsActive = true;
    }

    private void RestoreOriginalMaterials()
    {
        if (originalMatsByRenderer.Count == 0) { rainbowVisualsActive = false; return; }

        foreach (var kv in originalMatsByRenderer)
        {
            var r = kv.Key;
            if (!r) continue;
            r.materials = kv.Value; // put back exactly what we cached
        }

        originalMatsByRenderer.Clear();
        rainbowVisualsActive = false;
    }

    private bool ShouldShowRainbowVisuals()
    {
        // show rainbow if it's active this turn during launch/playback,
        // its queued for the next turn and we've unlocked it i.e., after our previous turn ended
        return rainbowShotBoostActiveThisTurn
               || (rainbowShotBoostNextTurn && !rainbowShotLockedUntilAfterTurnEnd);
    }

    public void BumpEndOfTurnGrace(float seconds)
    {
        eotGraceUntil = Time.unscaledTime + Mathf.Max(0f, seconds);
    }

    public void QueueDrainTeleport(Host_InteractableDrain drain)
    {
        pendingDrain = drain;
    }

    public void ConsumePendingDrainTeleportIfAny()
    {
        if (pendingDrain == null)
            return;

        pendingDrain.TeleportImmediately(this);
        pendingDrain = null;
    }

}
