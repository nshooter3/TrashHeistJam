using System;
using System.Collections;
using System.Collections.Generic;

using Photon.Deterministic;
using Quantum;

using UnityEngine;
using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.Logging;
using Random = UnityEngine.Random;
using Devhouse.Tools.Profiles.Color;
using LayerMask = UnityEngine.LayerMask;
using SomethingSpecial.TrashHeist;

public class Host_PlayerClone : DevhouseMonoBehaviour
{
    #region Variables

    [Title("Clone Settings")]
    [SerializeField] private float lifetime = 2.5f;

    [SerializeField]
    private Vector3[] randomForces = new Vector3[]
    {
        new Vector3(0.2f, 0, 0.2f),
        new Vector3(-0.2f, 0, -0.2f),
        new Vector3(-0.2f, 0, 0.2f),
        new Vector3(0.2f, 0, -0.2f)
    };

    [SerializeField]
    private float rotationSpeed = 720f;

    [SerializeField] 
    private Collider cloneCollider;

    [SerializeField] 
    private string objectiveTag = "Objective";

    [Header("Visuals")]
    [SerializeField] 
    private Transform modelRoot;           // empty parent for visuals

    [SerializeField] 
    private bool copyOriginalModel = true; // copy model from hitter

    [SerializeField] 
    private GameObject roachCloneModel;

    public Collider CloneCollider => cloneCollider;

    private Rigidbody rb;

    private PlayerRef playerRef;

    [SerializeField, ReadOnly]
    private Animator animator;
    
    [SerializeField, ReadOnly]
    public Host_SpawnedAnimal originalAnimal;

    [SerializeField]
    private LayerMask objectiveLayerMask;
    
    [SerializeField]
    private SphereCollider myCollider;

    [SerializeField] private bool ghostWhenOriginalTurnEnds = true;

    private bool ghosted;

    private bool shouldNotSwitchCamera;
    
    private Dictionary<AnimalClasses, string> movementBlendTreeAnimationsByClass = new Dictionary<AnimalClasses, string>
    {
        { AnimalClasses.Hacker, "MovementBlendTree_Rat" },
        { AnimalClasses.Muscle, "MovementBlendTree_Opossum" },
        { AnimalClasses.Wildcard, "MovementBlendTree_Roach" },
        { AnimalClasses.Lockpick, "MovementBlendTree_Raccoon" },
        { AnimalClasses.Scout, "MovementBlendTree_Bird" },
    };
    
    private bool shouldFlyAway = false;

    private Vector3 birdFlyAwayVector;



    #endregion
    #region Quantum Callbacks

    private void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
    }

    private void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        if (callback.newState == TrashHeistGameState.RoundResults ||
        callback.newState == TrashHeistGameState.MissionResults ||
        callback.newState == TrashHeistGameState.HeistResults)
        {
            PlayBurrowAnimation();
            Destroy(gameObject, 2.3f);
        }
    }

    #endregion
    #region Unity Methods

    public void SetPlayerRef(Host_SpawnedAnimal interactingAnimal)
    {
        playerRef = interactingAnimal.Player;
        originalAnimal = interactingAnimal;

        BuildVisualFromOriginalOrFallback();

        ApplyRandomForce();
        ApplyPlayerColor();

        HandleDestroySelf();
    }
    
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>();
        birdFlyAwayVector = new Vector3(Random.Range(10f,20f), 40f, Random.Range(10f,20f));

        myCollider = GetComponentInChildren<SphereCollider>();
    }

    private void Start()
    {
        if (animator)
        {
            switch (originalAnimal.myClass)
            {
                case AnimalClasses.Lockpick:
                    animator.Play(movementBlendTreeAnimationsByClass[AnimalClasses.Lockpick]);
                    break;
                case AnimalClasses.Muscle:
                    animator.Play(movementBlendTreeAnimationsByClass[AnimalClasses.Muscle]);
                    break;
                case AnimalClasses.Hacker:
                    animator.Play(movementBlendTreeAnimationsByClass[AnimalClasses.Hacker]);
                    break;
                case AnimalClasses.Wildcard:
                    animator.Play(movementBlendTreeAnimationsByClass[AnimalClasses.Wildcard]);
                    break;
                case AnimalClasses.Scout:
                    // no bird animation for this set up yet
                    //animator.Play(movementBlendTreeAnimationsByClass[AnimalClasses.Scout]);
                    break;
            }
        }
    }

    private void Update()
    {
        if (!rb || rb.linearVelocity.sqrMagnitude < 0.01f)
            return;

        var lookAtTarget = rb.linearVelocity.normalized;
        lookAtTarget.y = 0;
        Quaternion targetRotation = Quaternion.LookRotation(lookAtTarget, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);

        if (!originalAnimal.realtimePlayback)
        {
            shouldNotSwitchCamera = true;
        }

        if (ghostWhenOriginalTurnEnds && originalAnimal && !originalAnimal.realtimePlayback && !ghosted)
            GhostCollisions();

    }

    private void FixedUpdate()
    {
        if (shouldFlyAway && rb)
        {
            rb.AddForce(birdFlyAwayVector, ForceMode.Acceleration);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        ConsoleLog.Log($"Trigger Enter with {other.gameObject.name} | {gameObject.name}");
        if (other.CompareTag(objectiveTag))
        {
            if (other.gameObject.TryGetComponent(out IAnimalInteractable interactable))
            {                
                if (!originalAnimal.realtimePlayback)
                {
                    //Host_CameraController.Instance.GoToDefaultCamera();
                    DetermineNextCamera();
                } else
                {
                    interactable.TryInteract(originalAnimal, THInteractable.TestObjective);
                    Host_CameraController.Instance.CameraFollowTarget(gameObject);
                }
            }
        }
    }

    // -------- visuals ----------
    private void BuildVisualFromOriginalOrFallback()
    {
        if (modelRoot == null) return;

        // clear current children
        for (int i = modelRoot.childCount - 1; i >= 0; --i)
            Destroy(modelRoot.GetChild(i).gameObject);

        if (originalAnimal != null && originalAnimal.myClass == AnimalClasses.Wildcard)
        {
            UseRoachCloneVisual();
            return;
        }

        if (copyOriginalModel && originalAnimal != null && originalAnimal.CurrentModel != null)
        {
            // duplicate the hitter's model under our root
            var copied = Instantiate(originalAnimal.CurrentModel, modelRoot, true);
            //StripHeavyBehaviours(copied);
            animator = copied.GetComponentInChildren<Animator>();
            // ensure local reset
            var t = copied.transform;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
        }
    }

    private void UseRoachCloneVisual()
    {
        if (roachCloneModel == null) return;
        var inst = Instantiate(roachCloneModel, modelRoot, false);
        //StripHeavyBehaviours(inst);
        animator = inst.GetComponentInChildren<Animator>();
    }

    //private static void StripHeavyBehaviours(GameObject root)
    //{
    //    // Disable scripts that drive the real player (safety: they don't belong on the clone)
    //    foreach (var c in root.GetComponentsInChildren<MonoBehaviour>())
    //    {
    //        if (c is Host_AnimalAnimationControl) { c.enabled = false; }
    //        if (c is QuadrupedIK) { c.enabled = false; }
    //        if (c is Host_SpawnedAnimal) { c.enabled = false; }
    //        if (c is Host_AnimalCollisionHandler) { c.enabled = false; }
    //    }
    //}


    private void ApplyRandomForce()
    {
        if (randomForces.Length == 0)
            return;

        Vector3 force = randomForces[Random.Range(0, randomForces.Length)] * rb.mass;

        ConstantForce cf = GetComponent<ConstantForce>();
        if (cf == null)
        {
            cf.force = force;
        }
        else
        {
            // fallback to regular force
            myCollider.material.dynamicFriction = 0;
            rb.AddForce(force, ForceMode.Impulse);
        }
    }

    private void ApplyPlayerColor()
    {
        if (!THColorPalette.TryGetDefaultTheme(out THColorPalette palette) ||
            !palette.TryGetPlayerColor(playerRef, out SmartColor color))
        {
            Debug.LogError($"[Clone] Could not find color for player {playerRef}");
            return;
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        foreach (Renderer renderer in renderers)
        {
            foreach (Material mat in renderer.materials)
            {
                if (mat.HasProperty("_Main_Body_Color"))
                    mat.SetColor("_Main_Body_Color", color.Color);
                else if (mat.HasProperty("_Color"))
                    mat.SetColor("_Color", color.Color);
            }
        }
    }

    private void DetermineNextCamera() 
    {
        GameObject currentFollow = Host_CameraController.Instance.CurrentFollowTarget;

        // only change the camera if it's currently following this clone
        if (currentFollow == this.gameObject)
        {
            //get game state from quantum
            Frame f = QuantumHelper.LatestVerifiedFrame;

            if (!f.TryGetCurrentGameState(out TimedStateSettings state))
                return;

            switch (state.state)
            {
                case TrashHeistGameState.HeistPlayback:
                    if (Host_AnimalSpawner.Instance.TryGetLastLaunchedAnimal(out var lastAnimal))
                    {
                        Debug.Log($"[CLONE] Camera following last launched animal: {lastAnimal.name}");
                        Host_CameraController.Instance.CameraFollowTarget(lastAnimal.gameObject);
                    }
                    else
                    {
                        Debug.LogWarning("[CLONE] No valid fallback found � going to default camera.");
                        Host_CameraController.Instance.GoToDefaultCamera();
                    }
                    break;

                case TrashHeistGameState.DecideTurn:
                    //Debug.LogWarning($"[CLONE] Decide turn game state {state.state} � defaulting camera.");
                    Host_CameraController.Instance.GoToDefaultCamera();
                    break;

                default:
                    Debug.LogWarning($"[CLONE] Unexpected game state {state.state} � defaulting camera.");
                    Host_CameraController.Instance.GoToDefaultCamera();
                    break;
            }
        }
        else
        {
            Debug.Log("[CLONE] Camera not following this clone � no camera change needed.");
        }
    }

    private void PlayBurrowAnimation()
    {
        if (originalAnimal.myClass != AnimalClasses.Wildcard) return;

        StopCloneMovement();

        GhostCollisions();

        if (animator) animator.Play("Burrow_Roach");
        else
        {
            animator = GetComponentInChildren<Animator>();
            animator.Play("Burrow_Roach");
        }
    }

    private void HandleBirdFlyAway()
    {
        StopCloneMovement();
        
        rb.isKinematic = false;
        rb.WakeUp();
        cloneCollider.enabled = false;
        
        shouldFlyAway = true;

        if (animator) animator.Play("CrowWingFlap");
        else
        {
            animator = GetComponentInChildren<Animator>();
            animator.Play("CrowWingFlap");
        }
    }
    
    private void SelfDestruct()
    {
        DetermineNextCamera();
        Destroy(gameObject);
    }

    private static bool HasState(Animator anim, string stateName)
    {
        if (anim == null || string.IsNullOrEmpty(stateName)) return false;
        int hash = Animator.StringToHash(stateName);
        for (int i = 0; i < anim.layerCount; i++)
            if (anim.HasState(i, hash)) return true;
        return false;
    }

    private void HandleDestroySelf()
    {
        switch (originalAnimal.myClass)
        {
            case AnimalClasses.Lockpick:
                Invoke(nameof(SelfDestruct), lifetime);
                break;
            case AnimalClasses.Muscle:
                Invoke(nameof(SelfDestruct), lifetime);
                break;
            case AnimalClasses.Wildcard:
                Invoke(nameof(PlayBurrowAnimation), lifetime);
                Invoke(nameof(SelfDestruct), lifetime + 2.3f);
                break;
            case AnimalClasses.Hacker:
                Invoke(nameof(SelfDestruct), lifetime);
                break;
            case AnimalClasses.Scout:
                Invoke(nameof(HandleBirdFlyAway), lifetime);
                Invoke(nameof(SelfDestruct), lifetime + 4f);
                break;
            default:
                Invoke(nameof(SelfDestruct), lifetime);
                break;
        }
    }

    private void StopCloneMovement()
    {
        ConstantForce cf = GetComponent<ConstantForce>();
        if (cf != null) cf.force = Vector3.zero;
        
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
        rb.Sleep();
    }

    private void GhostCollisions()
    {
        if (ghosted) return;
        ghosted = true;

        // Stop physics motion
        StopCloneMovement();

        // Make the clone non-solid
        if (rb) rb.detectCollisions = false;               // fast & reliable
        if (cloneCollider) cloneCollider.enabled = false;  // belt-and-suspenders
        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = false;
    }

    #endregion
}
