using System;
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

public class QuadrupedIK : MonoBehaviour
{
    [SerializeField,ReadOnly]
    private float currentStepDuration;
    [SerializeField,ReadOnly]
    private float currentStepThreshold;
    [SerializeField,ReadOnly]
    private float currentStepOverlap;

    [Header("Footprint Settings")]
    public GameObject footprintPrefab;
    public THAudioSO[] footStepSFX;
    public int footprintPoolSize = 50;
    public float footstepCooldown = 0.3f; // seconds between footprints per foot
    public float minStepDistance = .1f;
    public float YOffset = .1f;
    private Queue<GameObject> footprintPool = new Queue<GameObject>();
    private GameObject footprintPoolHolder;
    private bool footstepSFXFlip;
    
    [System.Serializable]
    public class Foot
    {
        public Transform target; // Foot target transform
        public Transform raycastOrigin; // Where the raycast originates from

        [ReadOnly]
        public Vector3 lastPosition; // Last stable position of the foot
        [ReadOnly]
        public Quaternion lastRotation; // Last stable rotation of the foot
        [ReadOnly]
        public bool isMoving; // If the foot is currently stepping
        [ReadOnly]
        public Vector3 lastFootPrintPosition;
    }

    public Foot frontLeft;
    public Foot frontRight;
    public Foot backLeft;
    public Foot backRight;

    private Foot[][] footPairs;
    
    public float raycastDistance = 1.0f;
    public float stepHeight = 0.2f;

    // Base values for stepping
    public float baseStepThreshold = 0.5f;
    public float baseStepDuration = 0.15f;
    
    // Speed-based scaling
    public float speedMultiplier = 5.0f;  // Adjusts how strongly speed affects step duration
    public float minStepDuration = 0.05f; // Prevents steps from getting too fast
    public float maxStepThreshold = 1.0f; // Prevents threshold from getting too large

    public float minStepOverlap = 0.0f;  // No overlap at low speeds
    public float maxStepOverlap = 1.0f;  // Full overlap at high speeds
    
    public LayerMask groundLayer;

    private bool isPairStepping = false;
    private int currentPairIndex = 0;

    private Vector3 lastCharacterPosition;
    [SerializeField,ReadOnly]
    private float movementSpeed;

    [HideInInspector]
    public bool allowFootprints = true;

    void Start()
    {
        footPairs = new Foot[][]
        {
            new Foot[] { frontLeft, backRight }, // Pair A
            new Foot[] { frontRight, backLeft }  // Pair B
        };

        foreach (Foot foot in new Foot[] { frontLeft, frontRight, backLeft, backRight })
        {
            foot.lastPosition = foot.target.position;
            foot.lastRotation = foot.target.rotation;
        }

        lastCharacterPosition = transform.position; // Initialize position tracking
        
        initializeFootStepPool();
    }

    private void initializeFootStepPool()
    {
        if(footprintPoolHolder == null)
        {
            footprintPoolHolder = new GameObject();
            footprintPoolHolder.name = "FootStepPool";
        }

        for (int i = 0; i < footprintPoolSize; i++)
        {
            GameObject obj = Instantiate(footprintPrefab, footprintPoolHolder.transform);
            obj.SetActive(false);
            footprintPool.Enqueue(obj);
        }
    }

    void Update()
    {
        UpdateMovementSpeed(); // Calculate speed based on positional change
        LockFeetInPlace(); // Keep non-moving feet locked
    
        if (!isPairStepping)
        {
            FindFeetNeedingStep(); // Check if the next pair should move
        }
    }

    void UpdateMovementSpeed()
    {
        // Calculate movement speed based on the distance moved since last frame
        movementSpeed = (transform.position - lastCharacterPosition).magnitude / Time.deltaTime;
        lastCharacterPosition = transform.position; // Update last position
    }

    void FindFeetNeedingStep()
    {
        Foot[] currentPair = footPairs[currentPairIndex];

        bool pairNeedsStep = false;

        // Dynamically adjust step duration, threshold, and overlap based on speed
        float adjustedStepDuration = Mathf.Max(minStepDuration, baseStepDuration / (1 + movementSpeed * speedMultiplier));
        float adjustedStepThreshold = Mathf.Clamp(baseStepThreshold + movementSpeed * 0.1f, baseStepThreshold, maxStepThreshold);
        
        // **Reverse scale step overlap with speed**
        float adjustedStepOverlap = Mathf.Lerp(maxStepOverlap, minStepOverlap, Mathf.Clamp01(movementSpeed / 5.0f));
        
        currentStepDuration = adjustedStepDuration;
        currentStepThreshold = adjustedStepThreshold;
        currentStepOverlap = adjustedStepOverlap;

        foreach (Foot foot in currentPair)
        {
            if (!foot.isMoving)
            {
                RaycastHit hit;
                Vector3 rayStart = foot.raycastOrigin.position;
                Vector3 rayDirection = Vector3.down;

                if (Physics.Raycast(rayStart, rayDirection, out hit, raycastDistance, groundLayer))
                {
                    Vector3 targetPosition = hit.point;

                    if (Vector3.Distance(foot.lastPosition, targetPosition) > adjustedStepThreshold)
                    {
                        pairNeedsStep = true;
                    }
                }
            }
        }

        if (pairNeedsStep)
        {
            StartCoroutine(ProcessFootSteps(currentPair, adjustedStepDuration, adjustedStepOverlap)); // Move the pair with dynamic timing
            currentPairIndex = (currentPairIndex + 1) % 2; // Switch to next pair
        }
    }

    IEnumerator ProcessFootSteps(Foot[] footPair, float stepDuration, float stepOverlap)
    {
        isPairStepping = true;

        List<Coroutine> footStepCoroutines = new List<Coroutine>();

        foreach (Foot foot in footPair)
        {
            RaycastHit hit;
            Vector3 rayStart = foot.raycastOrigin.position;
            Vector3 rayDirection = Vector3.down;

            if (Physics.Raycast(rayStart, rayDirection, out hit, raycastDistance, groundLayer))
            {
                Vector3 targetPosition = hit.point;
                Quaternion targetRotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
                footStepCoroutines.Add(StartCoroutine(MoveFoot(foot, targetPosition, targetRotation, stepDuration)));
            }
        }

        yield return new WaitForSeconds(stepDuration * stepOverlap);
        isPairStepping = false; // Allow next pair to start moving

        foreach (var coroutine in footStepCoroutines)
        {
            yield return coroutine;
        }
    }

    IEnumerator MoveFoot(Foot foot, Vector3 newPosition, Quaternion newRotation, float stepDuration)
    {
        foot.isMoving = true;
        Vector3 startPos = foot.target.position;
        Quaternion startRot = foot.target.rotation;
        float elapsedTime = 0f;

        while (elapsedTime < stepDuration)
        {
            float t = elapsedTime / stepDuration;
            foot.target.position = Vector3.Lerp(startPos, newPosition, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * stepHeight;
            foot.target.rotation = Quaternion.Slerp(startRot, newRotation, t);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        foot.target.position = newPosition;
        foot.target.rotation = newRotation;
        foot.lastPosition = newPosition;
        foot.lastRotation = newRotation;
        foot.isMoving = false;

        //instantiate Footprint
        if (allowFootprints && Vector3.Distance(foot.lastFootPrintPosition, newPosition) >= minStepDistance)
        {
            //doesnt sound good so for now commenting out until we can iterate later
            //TrashHeistAudioController.Instance.PlayAudio(footStepSFX[footstepSFXFlip ? 0 : 1], 0);
            //footstepSFXFlip = !footstepSFXFlip;

            GameObject footPrint = GetFootprintFromPool();
            footPrint.transform.position = newPosition + new Vector3(0, YOffset, 0);
            StartCoroutine(ReturnAfterDelay(footPrint, 1f));

            foot.lastFootPrintPosition = newPosition;
        }
    }

    void LockFeetInPlace()
    {
        foreach (Foot foot in new Foot[] { frontLeft, frontRight, backLeft, backRight })
        {
            if (!foot.isMoving)
            {
                foot.target.position = foot.lastPosition;
                foot.target.rotation = foot.lastRotation;
            }
        }
    }

    private GameObject GetFootprintFromPool()
    {
        if (footprintPool.Count > 0)
        {
            GameObject obj = footprintPool.Dequeue();
            obj.transform.rotation = transform.rotation;
            obj.SetActive(true);
            return obj;
        }

        // Optional: expand pool if exhausted
        GameObject newObj = Instantiate(footprintPrefab, footprintPoolHolder.transform);
        return newObj;
    }

    private IEnumerator ReturnAfterDelay(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        ReturnFootprintToPool(obj);
    }

    private void ReturnFootprintToPool(GameObject obj)
    {
        obj.SetActive(false);
        footprintPool.Enqueue(obj);
    }
}
