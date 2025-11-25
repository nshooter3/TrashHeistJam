using System;
using UnityEngine;

public class PassCollisionEventToParent : MonoBehaviour
{
    public event Action<Collision> CollisionEntered;
    public event Action<Collision> CollisionStayed;
    public event Action<Collision> CollisionExited;

    public event Action<Collider> TriggerEntered;
    public event Action<Collider> TriggerStayed;
    public event Action<Collider> TriggerExited;

    public LayerMask validLayers = 0; // default = all layers. ~0 is for everything

    // --- Collision ---
    void OnCollisionEnter(Collision c)
    {
        if (IsValid(c.gameObject))CollisionEntered?.Invoke(c);
    }
    void OnCollisionStay(Collision c)
    {
        if (IsValid(c.gameObject)) CollisionStayed?.Invoke(c);
    }
    void OnCollisionExit(Collision c)
    {
        if (IsValid(c.gameObject)) CollisionExited?.Invoke(c);
    }

    // --- Trigger ---
    void OnTriggerEnter(Collider other)
    {
        if (IsValid(other.gameObject)) TriggerEntered?.Invoke(other);
    }
    void OnTriggerStay(Collider other)
    {
        if (IsValid(other.gameObject)) TriggerStayed?.Invoke(other);
    }
    void OnTriggerExit(Collider other)
    {
        if (IsValid(other.gameObject)) TriggerExited?.Invoke(other);
    }

    // --- Helpers ---
    private bool IsValid(GameObject other)
    {
        return (validLayers.value & (1 << other.layer)) != 0;
    }
}
