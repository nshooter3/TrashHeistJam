using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;
using System.Collections.Generic;
using Photon.Deterministic;
using System;

public class Host_InteractableCardboardBox : Host_BaseInteractableObject
{
    [Title("Settings")]

    [SerializeField]
    private GameObject playerClonePrefab;

    [SerializeField]
    private int numberOfClones = 3;

    [SerializeField]
    private Rigidbody rb;

    [SerializeField] 
    private float maxVelocity; // max speed boxes can reach

    private List<GameObject> clonesGenerated = new List<GameObject>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        ClampVelocity();
    }

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableTrash)}");

        if (interactingAnimal == null || playerClonePrefab == null)
            return false;

        if (interactingAnimal.myClass == AnimalClasses.Wildcard)
        {
            CloneUtility.SpawnPlayerClones(interactingAnimal, playerClonePrefab, numberOfClones, clonesGenerated);
        }

        return true;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.TryGetComponent(out Host_SpawnedAnimal animal))
            return;

        // get collision direction and force
        Vector3 forceDirection = collision.relativeVelocity.normalized;
        float forceMagnitude = collision.relativeVelocity.magnitude * rb.mass;

        // apply force
        rb.AddForce(forceDirection * forceMagnitude, ForceMode.Impulse);

        // apply torque for spin
        Vector3 torque = Vector3.Cross(Vector3.up, forceDirection) * forceMagnitude * 0.5f;
        rb.AddTorque(torque, ForceMode.Impulse);

        Debug.Log("fooble box velocity: " + rb.linearVelocity.normalized);
        // clamp velocity
        ClampVelocity();
    }

    private void ClampVelocity()
    {
        if (rb.linearVelocity.magnitude > maxVelocity)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxVelocity;
        }

    }
}
