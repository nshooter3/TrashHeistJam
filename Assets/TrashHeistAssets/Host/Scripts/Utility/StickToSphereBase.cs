using UnityEngine;

public class StickToSphereBase : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform ball;                // Ball center transform

    [Header("Sizing")]
    [SerializeField] private bool useSphereCollider = true; // If true, read radius from SphereCollider
    [SerializeField] private float explicitRadius = 0.5f;   // Used if no SphereCollider or useSphereCollider = false
    [SerializeField] private float extraOffset = 0f;        // Optional gap below the ball

    [Header("Orientation")]
    [SerializeField] private bool keepUpright = true;       // Keep this object's up aligned to world/gravity up
    [SerializeField] private bool useGravityDirection = true; // Use Physics.gravity as up reference

    SphereCollider _sphereCol;
    void Awake()
    {
        if (!ball) ball = transform.parent ? transform.parent : transform;
        if (ball) _sphereCol = ball.GetComponent<SphereCollider>();
    }

    void LateUpdate()
    {
        if (!ball) return;

        // Choose "up": opposite of gravity if available, otherwise world up.
        Vector3 up = (useGravityDirection && Physics.gravity.sqrMagnitude > 1e-6f)
            ? -Physics.gravity.normalized
            : Vector3.up;

        // Determine scaled radius
        float radius = explicitRadius;
        if (useSphereCollider && _sphereCol)
        {
            // Account for non-uniform scale by using the largest axis
            Vector3 s = ball.lossyScale;
            float maxAxis = Mathf.Max(s.x, Mathf.Max(s.y, s.z));
            radius = _sphereCol.radius * maxAxis;
        }

        // Place this object at the ball's base (center minus up * radius)
        Vector3 desiredWorldPos = ball.position - up * (radius + extraOffset);
        transform.position = desiredWorldPos;

        if (keepUpright)
        {
            // Align this object's 'up' to the chosen up vector, preserving current yaw around up
            Vector3 forwardOnPlane = Vector3.ProjectOnPlane(transform.forward, up);
            if (forwardOnPlane.sqrMagnitude < 1e-6f) forwardOnPlane = Vector3.ProjectOnPlane(ball.forward, up);
            if (forwardOnPlane.sqrMagnitude < 1e-6f) forwardOnPlane = Vector3.forward;

            transform.rotation = Quaternion.LookRotation(forwardOnPlane.normalized, up);
        }
    }
}