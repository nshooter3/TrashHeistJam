using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Quantum;

public class Host_InteractableTable : Host_BaseInteractableObject
{
    [Header("Clone Stuff (existing)")]
    [SerializeField] private GameObject playerClonePrefab;
    [SerializeField] private int numberOfClones = 3;
    private List<GameObject> clonesGenerated = new List<GameObject>();

    [Header("Table Bump Settings")]
    [Tooltip("Reference to the table's Rigidbody. Should be Kinematic.")]
    [SerializeField] private Rigidbody tableRB;
    [Tooltip("How far to bump upward (meters).")]
    [SerializeField] private float bumpHeight = 0.08f;
    [Tooltip("How fast the upward jolt happens (seconds).")]
    [SerializeField] private float bumpUpTime = 0.06f;
    [Tooltip("How fast it settles back down (seconds).")]
    [SerializeField] private float bumpDownTime = 0.10f;

    [Header("Extra Nudge For Items On Top (optional)")]
    [Tooltip("Bounds used to find objects on top. Usually a thin box above the tabletop.")]
    [SerializeField] private Transform topScanCenter;
    [SerializeField] private Vector3 topScanHalfExtents = new Vector3(0.8f, 0.15f, 0.8f);
    [SerializeField] private UnityEngine.LayerMask topItemMask = ~0;
    [Tooltip("Tiny upward impulse to help things tip over.")]
    [SerializeField] private float extraUpImpulse = 0.8f;

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        if (interactingAnimal == null || playerClonePrefab == null)
            return false;

        // Your existing behavior
        if (interactingAnimal.myClass == AnimalClasses.Wildcard)
            CloneUtility.SpawnPlayerClones(interactingAnimal, playerClonePrefab, numberOfClones, clonesGenerated);

        // New: jostle the table when the player interacts (e.g., goes under)
        BumpTableUpward(interactingAnimal.transform);

        return true;
    }

    private bool _isBumping;

    private void BumpTableUpward(Transform thingThatHitMe)
    {
        if (_isBumping) return;

        // Safety: ensure we have a kinematic RB for clean collider motion
        if (!tableRB)
            tableRB = GetComponent<Rigidbody>();

        if (!tableRB)
        {
            Debug.LogWarning("Host_InteractableTable: No Rigidbody found on table. Add one and set isKinematic = true.");
            return;
        }

        tableRB.isKinematic = true; // we want to move it directly
        StartCoroutine(CoBump());
    }

    private IEnumerator CoBump()
    {
        _isBumping = true;

        Vector3 start = tableRB.position;
        Vector3 peak = start + Vector3.up * bumpHeight;

        // Quick up
        float t = 0f;
        while (t < bumpUpTime)
        {
            t += Time.deltaTime;
            float a = Mathf.Clamp01(t / bumpUpTime);
            // ease out on the way up
            float eased = 1f - (1f - a) * (1f - a);
            tableRB.MovePosition(Vector3.Lerp(start, peak, eased));
            yield return null;
        }

        // Optional: tiny impulse to items on top to help them tip
        if (topScanCenter)
        {
            var hits = Physics.OverlapBox(
                topScanCenter.position,
                topScanHalfExtents,
                topScanCenter.rotation,
                topItemMask,
                QueryTriggerInteraction.Ignore);

            foreach (var c in hits)
            {
                if (c.attachedRigidbody && !c.attachedRigidbody.isKinematic)
                {
                    c.attachedRigidbody.AddForce(Vector3.up * extraUpImpulse, ForceMode.Impulse);
                }
            }
        }

        // Settle down
        t = 0f;
        while (t < bumpDownTime)
        {
            t += Time.deltaTime;
            float a = Mathf.Clamp01(t / bumpDownTime);
            // ease in on the way down
            float eased = a * a;
            tableRB.MovePosition(Vector3.Lerp(peak, start, eased));
            yield return null;
        }

        tableRB.MovePosition(start);
        _isBumping = false;
    }

    // If you prefer to auto-trigger when a player goes under:
    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out Host_SpawnedAnimal animal))
        {
            // You can add a height check here to ensure they're "under" if needed.
            BumpTableUpward(animal.transform);
        }
    }
}
