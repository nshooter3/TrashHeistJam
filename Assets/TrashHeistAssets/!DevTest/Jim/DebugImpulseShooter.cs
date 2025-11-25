using Sirenix.OdinInspector;
using UnityEngine;

public class DebugImpulseShooter : MonoBehaviour
{
    public float impulseForce = 10f;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    [Button("Launch")]
    public void ShootForward()
    {
        print("A");
        rb.linearVelocity = Vector3.zero; // Optional: reset prior velocity
        rb.AddForce(transform.forward * impulseForce, ForceMode.Impulse);
        print("B");

    }
}
