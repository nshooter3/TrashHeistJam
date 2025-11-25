using System.Collections.Generic;
using UnityEngine;

using Quantum;

using Sirenix.OdinInspector;
using LayerMask = UnityEngine.LayerMask;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

[ExecuteAlways]
public class TrajectoryRenderer : MonoBehaviour
{
    public bool shouldRenderTrajectory;

    public LineRenderer lineRenderer;
    public Transform startTransform;
    public GameObject endCap;
    public float endCapScaleFactor = 1f;
    
    public float launchAngleX; // Horizontal launch angle (sideways)
    public float launchAngleY; // Vertical launch angle (up/down)
    public float launchSpeed = 10f; // Initial speed
    public float gravity = -9.81f;

    public LayerMask collisionLayer; // Layer to stop drawing

    public float timeStep = 0.1f; // Time between trajectory points
    public int maxSteps = 500; // Max number of trajectory steps

    public Material lineMaterial;

    public SpriteRenderer endCapSprite;

    private List<Vector3> points = new List<Vector3>();

    [Header("Debug")]

    public bool debug_RenderLine;

    [ShowIf("debug_RenderLine"), Range(-1, 1)]
    public float debug_Power;

    [ShowIf("debug_RenderLine"), Range(-1, 1)]
    public float debug_Aim;

    private void Update()
    {
        if (!debug_RenderLine)
            return;

        UpdateTrajectory(debug_Power, debug_Aim);
    }

    public void SetRenderTrajectory(bool active) 
    {
        if (shouldRenderTrajectory == active) return;

        shouldRenderTrajectory = active;

        if (!shouldRenderTrajectory)
        {
            lineRenderer.enabled = false;
            endCap.SetActive(false);
        }
        else 
        {
            lineRenderer.enabled = true;
            endCap.SetActive(true);
        }
    }

    public void UpdateTrajectory(float power, float aim)
    {
        if (!shouldRenderTrajectory)
            return;

        points.Clear();
        Vector3 launchDirection = CalculateLaunchDirection();
        Vector3 currentPosition = startTransform.position;
        Vector3 currentVelocity = launchDirection * launchSpeed;

        for (int i = 0; i < maxSteps; i++)
        {
            points.Add(currentPosition);

            // Check for intersection with collision layer
            if (Physics.Raycast(currentPosition, currentVelocity.normalized, out RaycastHit hit, currentVelocity.magnitude * timeStep, collisionLayer))
            {
                points.Add(hit.point);
                break;
            }

            // Update position and velocity based on physics
            currentPosition += currentVelocity * timeStep;
            currentVelocity += new Vector3(0, gravity * timeStep, 0); // Gravity only affects Y axis
        }

        // Place the end object at the end of the line
        if (endCap != null)
        {
            UpdateEndCap();
        }

        RenderDottedLine();
    }
    
    void RenderDottedLine()
    {
        lineRenderer.positionCount = points.Count;
        lineRenderer.SetPositions(points.ToArray());

        lineRenderer.material = lineMaterial;
    }
    
    Vector3 CalculateLaunchDirection()
    {
        // Start with the transform's forward direction
        Vector3 direction = transform.up;

        // Apply rotation based on the given angles
        direction = Quaternion.AngleAxis(launchAngleX, Vector3.up) * direction; // Sideways rotation (around Y-axis)
        direction = Quaternion.AngleAxis(launchAngleY, Vector3.right) * direction; // Vertical rotation (around X-axis)

        return direction.normalized;
    }

    private void UpdateEndCap()
    {
        endCap.transform.position = points[maxSteps - 1];

        // Align the object's forward direction with the direction of the end of the line
        Vector3 arrowDirection = (points[maxSteps - 1] - points[maxSteps - 2]).normalized;

        //if it is exactly 0 (like at start), we get spammed with zero-vector errors
        endCap.transform.forward = arrowDirection.sqrMagnitude > 0f ?
            arrowDirection : startTransform.forward;

        // Scale the object based on the length of the trajectory line
        float lineLength = Vector3.Distance(points[0], points[maxSteps - 1]);

        float scale = lineLength * endCapScaleFactor;

        endCap.transform.localScale = new Vector3(scale, scale, scale);
    }
}
