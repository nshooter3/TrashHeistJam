using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;
using System.Collections.Generic;
using Photon.Deterministic;
using System;

public class Host_InteractableTrashItems : Host_BaseInteractableObject
{
    [Title("Settings")]

    [SerializeField]
    private Rigidbody rb;

    [SerializeField] 
    private float maxVelocity; // max speed boxes can reach

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        ClampVelocity();
    }

    private void OnCollisionEnter(Collision collision)
    {
        //if (!collision.gameObject.TryGetComponent(out Host_SpawnedAnimal animal))
        //    return;

        //// get collision direction and force
        //Vector3 forceDirection = collision.relativeVelocity.normalized;
        //float forceMagnitude = collision.relativeVelocity.magnitude * rb.mass;

        //// apply force
        //rb.AddForce(forceDirection * forceMagnitude, ForceMode.Impulse);

        //// apply torque for spin
        //Vector3 torque = Vector3.Cross(Vector3.up, forceDirection) * forceMagnitude * 0.5f;
        //rb.AddTorque(torque, ForceMode.Impulse);

        // clamp velocity
        //ClampVelocity();
    }

    private void ClampVelocity()
    {
        if (rb.linearVelocity.magnitude > maxVelocity)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxVelocity;
        }

    }
}
