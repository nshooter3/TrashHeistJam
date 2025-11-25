using UnityEngine;

/// <summary>
/// Keeps this object's Z-forward aligned to a target world-space direction,
/// with an extra yaw offset (in degrees) applied after the alignment.
/// </summary>
public class ForwardAligner : MonoBehaviour
{
    [Header("Alignment")]
    [Tooltip("World-space direction the object should face (will be normalized).")]
    public Vector3 worldDirection = Vector3.forward;

    [Tooltip("Extra rotation (degrees) around world Y after alignment.")]
    public float yawOffset = 0f;

    [Tooltip("Apply the alignment every frame (true) or only once on Start/Validate (false).")]
    public bool continuous = true;

    void Start() => ApplyAlignment();

#if UNITY_EDITOR
    // Makes changes visible immediately in the Inspector.
    void OnValidate() => ApplyAlignment();
#endif

    void Update()
    {
        if (continuous) ApplyAlignment();
    }

    /// <summary>
    /// Aligns forward → worldDirection, then spins around Y by yawOffset.
    /// </summary>
    void ApplyAlignment()
    {
        if (worldDirection == Vector3.zero) return; // Ignore invalid direction

        Quaternion look = Quaternion.LookRotation(worldDirection.normalized, Vector3.up);
        Quaternion offset = Quaternion.Euler(0f, yawOffset, 0f);
        transform.rotation = look * offset;
    }
}