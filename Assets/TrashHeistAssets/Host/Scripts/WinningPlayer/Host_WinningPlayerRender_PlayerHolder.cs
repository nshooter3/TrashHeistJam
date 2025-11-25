using System;
using System.Collections;
using Quantum;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

//purpose: handle moving between random waypoints and starting idle animation for a random range of seconds until being lifted or thrown offscreen (having respective animations for both)
public class Host_WinningPlayerRender_PlayerHolder : DevhouseMonoBehaviour
{
    #region Variables

    [SerializeField, FoldoutGroup("Animal")]
    private Rigidbody rb;

    [SerializeField, FoldoutGroup("Animal")]
    private GameObject playerTotalStarGO;

    [SerializeField, FoldoutGroup("Animal")]
    private TMP_Text playerTotalStarText;

    [SerializeField, FoldoutGroup("Patrol")]
    private float minZ = -3f;
    
    [SerializeField, FoldoutGroup("Patrol")]
    private float maxZ =  3f;
    
    [SerializeField, FoldoutGroup("Patrol")]
    private float speed = 2f;               // units per second
    
    [SerializeField, FoldoutGroup("Patrol")]
    private float arriveThreshold = 0.05f;  // how close is “arrived”

    [SerializeField, FoldoutGroup("Patrol")]
    private float minWait = 1f;
    
    [SerializeField, FoldoutGroup("Patrol")]
    private float maxWait = 3f;
    
    [SerializeField, FoldoutGroup("Patrol")]
    private float reverseIdleDelay = 0.25f;

    [SerializeField, FoldoutGroup("Patrol")] 
    private float turnSpeed = 10f;

    [SerializeField, FoldoutGroup("Patrol")] 
    private bool rotateModelNotRoot = true;


    //--- PREVIEW ---

    [SerializeField, Sirenix.OdinInspector.ReadOnly, FoldoutGroup("Preview")]
    private int myScorePosition;

    [SerializeField, Sirenix.OdinInspector.ReadOnly, FoldoutGroup("Preview")]
    private Host_SpawnedAnimal myAnimal;

    [SerializeField, Sirenix.OdinInspector.ReadOnly, FoldoutGroup("Preview")]
    private Transform parent;
    
    [SerializeField, Sirenix.OdinInspector.ReadOnly, FoldoutGroup("Preview")]
    private float targetZ;     // current destination
    
    [SerializeField, Sirenix.OdinInspector.ReadOnly, FoldoutGroup("Preview")]
    private bool waiting;      // true while in idle coroutine
    
    [SerializeField, Sirenix.OdinInspector.ReadOnly, FoldoutGroup("Preview")]
    private bool patrolling;
    
    
    //--- QUERIES ---

    public PlayerRef MyPlayer => myAnimal == null ? PlayerRef.None : myAnimal.Player;
    
    public int MyScorePosition => myScorePosition;
    
    public Rigidbody MyRigidbody => rb;
    
    public Host_SpawnedAnimal MyAnimal => myAnimal;

    #endregion

    #region Unity Methods

    private void OnValidate()
    {
        if(!rb)
            rb = GetComponent<Rigidbody>();
        
        parent = transform.parent;
    }

    private void Awake()
    {
        targetZ = PickNextTarget();
    }
    
    void FixedUpdate()
    {
        // sitting still during idle pause
        if (!patrolling || waiting) return;   

        // Where am I now in **local** space?
        Vector3 localPos = parent
            ? parent.InverseTransformPoint(rb.position)
            : rb.position;

        // Compute next step in local coords.
        float step = speed * Time.fixedDeltaTime *
                     Mathf.Sign(targetZ - localPos.z);
        float newLocalZ = Mathf.MoveTowards(localPos.z, targetZ, Mathf.Abs(step));

        // Convert that to **world** space for MovePosition.
        Vector3 newWorldPos = parent
            ? parent.TransformPoint(new Vector3(localPos.x, localPos.y, newLocalZ))
            : new Vector3(localPos.x, localPos.y, newLocalZ);

        Vector3 moveDir = (newWorldPos - rb.position);
        moveDir.y = 0f;

        if (moveDir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir.normalized, Vector3.up);

            if (rotateModelNotRoot && myAnimal && myAnimal.ModelRoot)
            {
                // rotate the visuals only
                myAnimal.ModelRoot.rotation = Quaternion.Slerp(
                    myAnimal.ModelRoot.rotation, targetRot, turnSpeed * Time.fixedDeltaTime);
            }
            else
            {
                // or rotate the holder/root 
                rb.MoveRotation(Quaternion.Slerp(
                    rb.rotation, targetRot, turnSpeed * Time.fixedDeltaTime));
            }
        }

        rb.MovePosition(newWorldPos);

        // Arrived?
        if (Mathf.Abs(newLocalZ - targetZ) <= arriveThreshold)
        {
            StartCoroutine(IdleAndRetarget());
        }
    }

    #endregion

    #region Core Methods

    public void AssignAnimal(Host_SpawnedAnimal animal, int section)
    {
        myAnimal = animal;
        myScorePosition = section;
    }

    /// <summary>Resume the patrol after a StopPatrol().</summary>
    [Button("Start Patrol")]
    public IEnumerator StartPatrol()
    {
        // if(myAnimal.Player != PlayerRef.None)
        //     Log($"Trying to start patrol for player {myAnimal.Player}"); //  ({QuantumHelper.GetPlayerNickname(myAnimal.Player)})");
        
        parent = transform.parent;
        
        if (patrolling) yield break;            // already running
        
        if (myAnimal.AnimalClass != AnimalClasses.Wildcard)
        {
            myAnimal.PlayReverseIdleAnimation();

            yield return new WaitForSeconds(reverseIdleDelay);
        }
        else
        {
            myAnimal.PlayNewRoachWalk();
        }
        
        patrolling = true;
        
        Log($"Starting patrol");

        // pick a new destination beginning from current position
        targetZ = PickNextTarget();
    }

    /// <summary>Stop immediately and stay put.</summary>
    [Button("Stop Patrol")]
    public void StopPatrol()
    {
        // if(myAnimal.Player != PlayerRef.None)
        //     Log($"Trying to stop patrol for player {myAnimal.Player}"); //  ({QuantumHelper.GetPlayerNickname(myAnimal.Player)})");
        
        if (!patrolling) return;           // already stopped
        patrolling = false;
        
        Log($"Stopping patrol");

        // Halt any motion and coroutines in progress.
        rb.linearVelocity = Vector3.zero;
        StopAllCoroutines();
        waiting = false;
        
        myAnimal.PlayIdleAnimation();

        //pick up animation?
        //************************************
    }

    private IEnumerator IdleAndRetarget()
    {
        // if(myAnimal.Player != PlayerRef.None)
        //     Log($"Trying to idle patrol for player {myAnimal.Player}"); // ({QuantumHelper.GetPlayerNickname(myAnimal.Player)})");

        waiting = true;
        rb.linearVelocity = Vector3.zero;

        // switch to idle anim
        //************************************
        myAnimal.PlayIdleAnimation();

        yield return new WaitForSeconds(UnityEngine.Random.Range(minWait, maxWait));

        targetZ = PickNextTarget();

        if (myAnimal.AnimalClass != AnimalClasses.Wildcard)
        {
            myAnimal.PlayReverseIdleAnimation();

            yield return new WaitForSeconds(reverseIdleDelay);
        }
        else
        {
            myAnimal.PlayNewRoachWalk();
        }

        waiting = false;
    }

    #endregion

    #region Helpers

    private float PickNextTarget()
    {
        // if(myAnimal.Player != PlayerRef.None)
        //     Log($"Picking next patrol target for player {myAnimal.Player}"); // ({QuantumHelper.GetPlayerNickname(myAnimal.Player)})");
        
        // Make sure the new target isn’t too close to where we are now
        float currentLocalZ = parent
            ? parent.InverseTransformPoint(rb.position).z
            : rb.position.z;

        float newZ;
        int safety = 0; // avoids an infinite loop if range is tiny
        do
        {
            newZ = UnityEngine.Random.Range(minZ, maxZ);
            safety++;
        }
        while (Mathf.Abs(newZ - currentLocalZ) < arriveThreshold * 2f && safety < 10);
        
        Log($"Next patrol target: {newZ}");

        return newZ;
    }

    public void SetNewParent(Transform parent)
    {
        transform.SetParent(parent, true);
        this.parent = parent;
    }

    public void SetTotalStars(int stars)
    {
        if (playerTotalStarText != null)
            playerTotalStarText.text = stars.ToString();

        if (playerTotalStarGO != null && !playerTotalStarGO.activeSelf)
            playerTotalStarGO.SetActive(true);
    }

    #endregion
}
