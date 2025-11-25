using UnityEngine;
using Quantum;

public class SprinklerMover : MonoBehaviour
{
    public enum RotationMode 
    { 
        RealTimeSweep, 
        PerRoundStep 
    }

    [Header("Mode")]
    [SerializeField] 
    private RotationMode rotationMode = RotationMode.PerRoundStep;

    [Header("Rotation Settings (Offset in degrees)")]
    [Tooltip("Minimum rotation offset relative to the starting rotation.")]
    public float minAngle = -30f;
    [Tooltip("Maximum rotation offset relative to the starting rotation.")]
    public float maxAngle = 30f;

    [Header("Per-Round Step Settings")]
    [Min(1f)] public float stepDegrees = 15f;
    public int startStepIndex = 0;
    public bool clockwise = true;
    public bool includeEndpoints = true;

    [Header("Speed Settings")]
    [Tooltip("Speed (degrees/second) for moving from minAngle to maxAngle.")]
    public float forwardSpeed = 30f;
    [Tooltip("Speed (degrees/second) for moving from maxAngle back to minAngle.")]
    public float returnSpeed = 60f;

    [Header("Rotation Axis")]
    [Tooltip("Local axis to rotate about (e.g. Vector3.forward means the rotation is applied around the object's local forward axis).")]
    public Vector3 localRotationAxis = Vector3.forward;

    private float currentAngle;
    private bool movingForward = true;
    private Quaternion initialRotation;
    private int stepIndex;
    private int stepCount;

    void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnHeistRoundReset>(this, OnHeistRoundReset);
    }

    void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    private void OnHeistRoundReset(EventOnHeistRoundReset _)
    {
        if (rotationMode != RotationMode.PerRoundStep) return;

        ComputeStepCount();
        stepIndex = Wrap(stepIndex + (clockwise ? 1 : -1), stepCount);
        currentAngle = AngleForStep(stepIndex);
        ApplyRelativeRotation(currentAngle);
    }

    void Start()
    {
        initialRotation = transform.rotation;

        if (rotationMode == RotationMode.PerRoundStep)
        {
            ComputeStepCount();
            stepIndex = Wrap(startStepIndex, stepCount);
            currentAngle = AngleForStep(stepIndex);
            ApplyRelativeRotation(currentAngle);
        }
        else
        {
            // legacy sweep init
            currentAngle = minAngle;
            ApplyRelativeRotation(currentAngle);
        }
    }

    void Update()
    {
        if (rotationMode != RotationMode.RealTimeSweep) return;

        float deltaAngle = 0f;
        if (movingForward)
        {
            deltaAngle = forwardSpeed * Time.deltaTime;
            currentAngle += deltaAngle;
            if (currentAngle >= maxAngle)
            {
                currentAngle = maxAngle;
                movingForward = false;
            }
        }
        else
        {
            deltaAngle = returnSpeed * Time.deltaTime;
            currentAngle -= deltaAngle;
            if (currentAngle <= minAngle)
            {
                currentAngle = minAngle;
                movingForward = true;
            }
        }

        ApplyRelativeRotation(currentAngle);
    }

    /// <summary>
    /// Applies a rotation offset relative to the initial rotation.
    /// The offset is applied about the object's local axis (defined in localRotationAxis).
    /// </summary>
    /// <param name="angleOffset">Rotation offset in degrees.</param>
    private void ApplyRelativeRotation(float angleOffset)
    {
        // Compute the effective rotation axis in world space relative to the initial rotation.
        Vector3 worldAxis = initialRotation * localRotationAxis;
        // Create a rotation offset around that axis.
        Quaternion offsetRotation = Quaternion.AngleAxis(angleOffset, worldAxis);
        // Apply the offset relative to the initial rotation.
        transform.rotation = initialRotation * offsetRotation;
    }

    private void ComputeStepCount()
    {
        float range = Mathf.Max(0f, maxAngle - minAngle);
        float step = Mathf.Max(0.0001f, stepDegrees);

        int baseCount = Mathf.FloorToInt(range / step);
        stepCount = includeEndpoints ? (baseCount + 1) : Mathf.Max(1, baseCount);
        stepCount = Mathf.Max(1, stepCount);
    }

    private float AngleForStep(int idx)
    {
        if (stepCount <= 1) return minAngle;

        float step = Mathf.Max(0.0001f, stepDegrees);
        float angle = minAngle + (idx * step);
        return Mathf.Clamp(angle, minAngle, maxAngle);
    }

    private static int Wrap(int value, int mod)
    {
        if (mod <= 0) return 0;
        int m = value % mod;
        return m < 0 ? m + mod : m;
    }
}
