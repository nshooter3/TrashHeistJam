using Quantum;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;
using LayerMask = UnityEngine.LayerMask;

public class Host_InteractableShelf : Host_BaseInteractableObject
{
    [Header("References")]
    [SerializeField] private BoxCollider itemsOnShelfTriggerZone;
    [SerializeField] private GameObject backPositionOfShelf;

    [Header("Filtering")]
    [SerializeField] private LayerMask allowableShelfObjects;

    [Header("Jostle Settings")]
    [SerializeField] private float jostleImpulse = 6f;     // how hard we push items
    [SerializeField] private float upwardBias = 0.25f;     // extra upward lift added to the push dir
    [SerializeField] private float randomTorqueImpulse = 0.5f; // optional spin for flair

    [Header("Clone Specific")]

    [SerializeField]
    private GameObject playerClonePrefab;

    [SerializeField]
    private int numberOfClones = 3;

    private List<GameObject> clonesGenerated;

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType)) return false;
        if (!interactingAnimal) return false;
        if (!itemsOnShelfTriggerZone) return false;
        if (!backPositionOfShelf) return false;

        var objectsToJostle = GetAllObjectsOnShelf();

        AddForceToItemsOnShelf(objectsToJostle);

        if (interactingAnimal.myClass == AnimalClasses.Wildcard)
        {
            CloneUtility.SpawnPlayerClones(interactingAnimal, playerClonePrefab, numberOfClones, clonesGenerated);
        }

        return true;
    }

    private List<Rigidbody> GetAllObjectsOnShelf()
    {
        var rigidbodies = new List<Rigidbody>();

        // Build an oriented OverlapBox from the BoxCollider in world space
        Transform t = itemsOnShelfTriggerZone.transform;
        Vector3 worldCenter = t.TransformPoint(itemsOnShelfTriggerZone.center);
        Vector3 halfExtents = Vector3.Scale(itemsOnShelfTriggerZone.size, t.lossyScale) * 0.5f;
        Quaternion rotation = t.rotation;

        // Grab all colliders in the box that match the allowed layers
        var hits = Physics.OverlapBox(
            worldCenter,
            halfExtents,
            rotation,
            allowableShelfObjects,
            QueryTriggerInteraction.Collide
        );

        // Collect unique rigidbodies
        if (hits != null)
        {
            foreach (var col in hits)
            {
                if (!col) continue;
                // only accept if on an allowed layer (extra safety)
                if ((allowableShelfObjects.value & (1 << col.gameObject.layer)) == 0)
                    continue;

                var rb = col.attachedRigidbody;
                if (rb != null && !rigidbodies.Contains(rb))
                    rigidbodies.Add(rb);
            }
        }

        return rigidbodies;
    }


    private void AddForceToItemsOnShelf(List<Rigidbody> objectsOnShelf)
    {
        if (objectsOnShelf == null || objectsOnShelf.Count == 0) return;
        Vector3 source = backPositionOfShelf.transform.position;

        foreach (var rb in objectsOnShelf)
        {
            if (!rb) continue;

            // Direction from the shelf back to the item, with a bit of upward lift
            Vector3 toItem = (rb.worldCenterOfMass - source).normalized;
            Vector3 forceDir = (toItem + Vector3.up * Mathf.Max(0f, upwardBias)).normalized;

            // Impulse push
            rb.AddForce(forceDir * jostleImpulse, ForceMode.Impulse);

            // Optional random spin to make it feel lively
            if (randomTorqueImpulse > 0f)
            {
                Vector3 rand = Random.insideUnitSphere * randomTorqueImpulse;
                rb.AddTorque(rand, ForceMode.Impulse);
            }
        }
    }

}
