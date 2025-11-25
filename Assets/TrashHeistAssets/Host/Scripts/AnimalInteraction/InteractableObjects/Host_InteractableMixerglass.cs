using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;

public class Host_InteractableMixerglass : Host_BaseInteractableObject
{
    [SerializeField]
    private Rigidbody rb;

    [SerializeField]
    private float maxVelocity;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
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
