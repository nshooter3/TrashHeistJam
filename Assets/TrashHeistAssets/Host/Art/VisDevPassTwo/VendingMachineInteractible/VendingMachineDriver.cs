// File: Assets/Scripts/VendingMachineDriver.cs
//
// Usage:
// 1) Add to your vending machine GameObject (must have a Collider).
// 2) In Inspector, assign:
//    - vendingMachineRoot: transform to tip.
//    - doorTransform: door pivot (rotates around local Z).
//    - spawnPoint: where cans spawn/eject.
//    - canPrefabs: 5 prefabs; each has a Rigidbody (root or child).
// 3) Tune timings and forces. Set "Max Spawn Count" (0 = unlimited).
//
// Notes:
// - At least one colliding body must have a non-kinematic Rigidbody for OnCollisionEnter to fire.
// - Spawned cans are forced dynamic (isKinematic=false, useGravity=true) to avoid floating.

using Quantum;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Gameplay/Vending Machine Driver")]
[RequireComponent(typeof(Collider))]
public sealed class VendingMachineDriver : MonoBehaviour
{
    /// <summary>The machine body to tip slightly on impact.</summary>
    [SerializeField] private Transform vendingMachineRoot;

    /// <summary>The door mesh pivot to swing about its local Z axis.</summary>
    [SerializeField] private Transform doorTransform;

    /// <summary>Spawn/ejection point for cans.</summary>
    [SerializeField] private Transform spawnPoint;

    /// <summary>Exactly five can prefabs; each should include a Rigidbody (root or child).</summary>
    [SerializeField] private GameObject[] canPrefabs = new GameObject[5];

    /// <summary>Impulse magnitude applied along the machine's local +X (world space).</summary>
    [SerializeField] private float ejectForce = 5f;

    /// <summary>Minimum collision intensity to trigger (max of impulse or relative velocity magnitude).</summary>
    [SerializeField] private float impactThreshold = 5f;

    /// <summary>Minimum seconds between completed triggers.</summary>
    [SerializeField] private float cooldownSeconds = 0.5f;

    /// <summary>Tip angle in degrees around local X.</summary>
    [SerializeField] private float tipAngleDegrees = 8f;

    /// <summary>Seconds to tip out.</summary>
    [SerializeField] private float tipOutSeconds = 0.15f;

    /// <summary>Seconds to return from tip.</summary>
    [SerializeField] private float tipReturnSeconds = 0.35f;

    /// <summary>Door open angle in degrees about local Z.</summary>
    [SerializeField] private float doorOpenAngle = 90f;

    /// <summary>Seconds to reach open angle.</summary>
    [SerializeField] private float doorOpenSeconds = 0.1f;

    /// <summary>Seconds to settle back to rest with damping.</summary>
    [SerializeField] private float doorSettleSeconds = 0.4f;

    /// <summary>Damping per half-cycle (0..1). Higher = bouncier.</summary>
    [SerializeField, Range(0.01f, 0.99f)] private float doorDamping = 0.75f;

    /// <summary>Maximum number of cans this machine will spawn during play. 0 = unlimited.</summary>
    [SerializeField] private int maxSpawnCount = 0;

    [SerializeField] private int spawnPerHit = 1;


    private Quaternion _machineStartLocalRot;
    private Quaternion _doorStartLocalRot;

    private bool _busy;
    private float _nextAllowedTime;
    private bool _tipRunning;
    private bool _doorRunning;

    private int _spawnedCount;
    private bool _loggedLimitReached;
    private readonly System.Collections.Generic.List<GameObject> _spawnedCans = new();

    #region Unity Methods

    private void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
    }

    private void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
        for (int i = _spawnedCans.Count - 1; i >= 0; --i)
        {
            var go = _spawnedCans[i];
            if (go) Destroy(go);
        }
        _spawnedCans.Clear();
    }

    #endregion

    #region Quantum Callbacks

    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        if (callback.newState == TrashHeistGameState.MissionResults)
        {
            for (int i = _spawnedCans.Count - 1; i >= 0; --i)
            {
                var go = _spawnedCans[i];
                if (go) Destroy(go);
            }
            _spawnedCans.Clear();
        }
    }

    #endregion

    private static float Smooth01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    private void OnValidate()
    {
        ejectForce = Mathf.Max(0f, ejectForce);
        impactThreshold = Mathf.Max(0f, impactThreshold);
        cooldownSeconds = Mathf.Max(0f, cooldownSeconds);

        tipOutSeconds = Mathf.Max(0f, tipOutSeconds);
        tipReturnSeconds = Mathf.Max(0f, tipReturnSeconds);

        doorOpenSeconds = Mathf.Max(0f, doorOpenSeconds);
        doorSettleSeconds = Mathf.Max(0f, doorSettleSeconds);

        doorOpenAngle = Mathf.Clamp(doorOpenAngle, 0f, 180f);
        tipAngleDegrees = Mathf.Clamp(tipAngleDegrees, 0f, 25f);

        maxSpawnCount = Mathf.Max(0, maxSpawnCount);

        if (canPrefabs != null && canPrefabs.Length != 5)
        {
            Debug.LogWarning("[VendingMachineDriver] Expected exactly 5 can prefabs; using available entries.", this);
        }

        if (!vendingMachineRoot || !doorTransform || !spawnPoint)
        {
            Debug.LogWarning("[VendingMachineDriver] Assign vendingMachineRoot, doorTransform, spawnPoint.", this);
        }
    }

    private void Awake()
    {
        string error;
        if (!ValidateRuntime(out error))
        {
            Debug.LogError("[VendingMachineDriver] Disabled: " + error, this);
            enabled = false;
            return;
        }

        _machineStartLocalRot = vendingMachineRoot.localRotation;
        _doorStartLocalRot = doorTransform.localRotation;
        _nextAllowedTime = 0f;
        _spawnedCount = 0;
        _loggedLimitReached = false;
    }

    private bool ValidateRuntime(out string error)
    {
        if (!vendingMachineRoot) { error = "Missing vendingMachineRoot."; return false; }
        if (!doorTransform) { error = "Missing doorTransform."; return false; }
        if (!spawnPoint) { error = "Missing spawnPoint."; return false; }

        if (canPrefabs == null || canPrefabs.Length == 0)
        {
            error = "No canPrefabs assigned.";
            return false;
        }

        bool anyValid = false;
        for (int i = 0; i < canPrefabs.Length; i++)
        {
            GameObject go = canPrefabs[i];
            if (!go)
            {
                Debug.LogWarning("[VendingMachineDriver] canPrefabs[" + i + "] is null.", this);
                continue;
            }

            Rigidbody rbCheck = go.GetComponent<Rigidbody>();
            if (!rbCheck) rbCheck = go.GetComponentInChildren<Rigidbody>(true);
            if (!rbCheck)
            {
                Debug.LogWarning("[VendingMachineDriver] Prefab '" + go.name + "' lacks a Rigidbody on root/children.", go);
                continue;
            }
            if (rbCheck.isKinematic || !rbCheck.useGravity)
            {
                Debug.LogWarning("[VendingMachineDriver] Prefab '" + go.name + "' RB isKinematic=" + rbCheck.isKinematic + ", useGravity=" + rbCheck.useGravity + ". Will be forced dynamic on spawn.", go);
            }
            anyValid = true;
        }

        if (!anyValid)
        {
            error = "No valid can prefabs with a Rigidbody.";
            return false;
        }

        error = null;
        return true;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (_busy) return;
        if (Time.time < _nextAllowedTime) return;

        float impact = Mathf.Max(collision.impulse.magnitude, collision.relativeVelocity.magnitude);
        if (impact < impactThreshold) return;

        StartCoroutine(Sequence());
    }

    private IEnumerator Sequence()
    {
        _busy = true;

        // Respect spawn cap; still animate either way.
        for (int i = 0; i < spawnPerHit; i++)
        {
            TryEjectOneCan();
        }

        _tipRunning = true;
        _doorRunning = true;

        StartCoroutine(TipRoutine());
        StartCoroutine(DoorRoutine());

        while (_tipRunning || _doorRunning)
        {
            yield return null;
        }

        _nextAllowedTime = Time.time + cooldownSeconds;
        _busy = false;
    }

    /// <summary>Attempts to spawn and eject one can. Obeys maxSpawnCount. Returns true if spawned.</summary>
    private bool TryEjectOneCan()
    {
        if (maxSpawnCount > 0 && _spawnedCount >= maxSpawnCount)
        {
            if (!_loggedLimitReached)
            {
                Debug.Log("[VendingMachineDriver] Spawn cap reached (" + maxSpawnCount + "). Skipping can spawn, still animating.", this);
                _loggedLimitReached = true;
            }
            return false;
        }

        if (canPrefabs == null || canPrefabs.Length == 0)
        {
            Debug.LogError("[VendingMachineDriver] canPrefabs is empty.", this);
            return false;
        }

        GameObject prefab = null;
        int attempts = 0;
        while (attempts < 12)
        {
            int idx = Random.Range(0, canPrefabs.Length);
            prefab = canPrefabs[idx];
            if (prefab != null) break;
            attempts++;
        }

        if (prefab == null)
        {
            Debug.LogError("[VendingMachineDriver] No non-null prefab found.", this);
            return false;
        }

        TrashHeistAudioController.Instance.PlayAudio("VENDINGMACHINEHIT", 0, 1f);


        GameObject instance = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation, transform.parent);
        _spawnedCans.Add(instance);

        Rigidbody rb = instance.GetComponent<Rigidbody>();
        if (!rb) rb = instance.GetComponentInChildren<Rigidbody>(true);
        if (!rb)
        {
            Debug.LogError("[VendingMachineDriver] Spawned '" + prefab.name + "' has no Rigidbody. Destroying instance.", instance);
            Destroy(instance);
            return false;
        }

        // Ensure dynamic behavior.
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        if (rb.collisionDetectionMode == CollisionDetectionMode.Discrete)
        {
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
        rb.WakeUp();

        Vector3 dir = vendingMachineRoot ? vendingMachineRoot.right : spawnPoint.right;
        if (dir.sqrMagnitude < 1e-6f) dir = Vector3.right;
        rb.AddForce(dir.normalized * ejectForce, ForceMode.Impulse);

        _spawnedCount++;
        return true;
    }

    private IEnumerator TipRoutine()
    {
        Quaternion start = _machineStartLocalRot;
        Quaternion tipped = start * Quaternion.AngleAxis(tipAngleDegrees, Vector3.right);

        float t = 0f;
        float durOut = Mathf.Max(0.0001f, tipOutSeconds);
        while (t < durOut)
        {
            float u = Smooth01(t / durOut);
            vendingMachineRoot.localRotation = Quaternion.Slerp(start, tipped, u);
            t += Time.deltaTime;
            yield return null;
        }
        vendingMachineRoot.localRotation = tipped;

        t = 0f;
        float durBack = Mathf.Max(0.0001f, tipReturnSeconds);
        while (t < durBack)
        {
            float u = Smooth01(t / durBack);
            vendingMachineRoot.localRotation = Quaternion.Slerp(tipped, start, u);
            t += Time.deltaTime;
            yield return null;
        }
        vendingMachineRoot.localRotation = start;

        _tipRunning = false;
    }

    private IEnumerator DoorRoutine()
    {
        Quaternion start = _doorStartLocalRot;

        float t = 0f;
        float openDur = Mathf.Max(0.0001f, doorOpenSeconds);
        while (t < openDur)
        {
            float u = Smooth01(t / openDur);
            float angleOpen = Mathf.LerpUnclamped(0f, doorOpenAngle, u);
            doorTransform.localRotation = start * Quaternion.AngleAxis(angleOpen, Vector3.forward);
            t += Time.deltaTime;
            yield return null;
        }

        float settleDur = Mathf.Max(0f, doorSettleSeconds);
        if (settleDur <= 0f)
        {
            doorTransform.localRotation = start;
            _doorRunning = false;
            yield break;
        }

        // 3 oscillations across settle duration.
        float f = 3f / settleDur;
        float dampingClamped = Mathf.Clamp(doorDamping, 0.01f, 0.99f);
        float lambda = -2f * f * Mathf.Log(dampingClamped);

        float elapsed = 0f;
        while (elapsed < settleDur)
        {
            float angle = doorOpenAngle * Mathf.Exp(-lambda * elapsed) * Mathf.Cos(Mathf.PI * 2f * f * elapsed);
            doorTransform.localRotation = start * Quaternion.AngleAxis(angle, Vector3.forward);
            elapsed += Time.deltaTime;
            yield return null;
        }

        doorTransform.localRotation = start;
        _doorRunning = false;
    }

    /// <summary>Resets the internal spawn counter to zero.</summary>
    [ContextMenu("Reset Spawn Counter")]
    public void ResetSpawnCounter()
    {
        _spawnedCount = 0;
        _loggedLimitReached = false;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (!spawnPoint) return;
        Vector3 dir = (vendingMachineRoot ? vendingMachineRoot.right : spawnPoint.right).normalized;
        Gizmos.DrawLine(spawnPoint.position, spawnPoint.position + dir * 0.5f);
        Gizmos.DrawWireSphere(spawnPoint.position, 0.02f);
    }
#endif
}
