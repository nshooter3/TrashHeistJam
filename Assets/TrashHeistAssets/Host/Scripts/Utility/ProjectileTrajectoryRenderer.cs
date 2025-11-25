//Created by: Cayden Chancey

using System.Collections.Generic;

using UnityEngine;

namespace Devhouse.FishAndShips.Runtime
{
    [ExecuteAlways]
    public class ProjectileTrajectoryRenderer : MonoBehaviour
    {
        #region Variables

        [SerializeField]
        private bool renderTrajectory;

        public float launchAngleX; // Horizontal launch angle (sideways)
        public float launchAngleY; // Vertical launch angle (up/down)
        public float launchSpeed = 10f; // Initial speed
        public float gravity = -9.81f;

        public LayerMask collisionLayer; // Layer to stop drawing

        public float timeStep = 0.1f; // Time between trajectory points
        public int maxSteps = 500; // Max number of trajectory steps

        public Material lineMaterial;
        public LineRenderer lineRenderer;

        private List<Vector3> points = new List<Vector3>();

        #endregion
        #region Unity Methods

        void OnValidate()
        {
            if (launchSpeed < 0) launchSpeed = 0;
            if (timeStep <= 0) timeStep = 0.1f;
            if (maxSteps < 1) maxSteps = 1;
        }

        void Update()
        {
            if(renderTrajectory)
                DrawTrajectory();
        }

        #endregion
        #region Public Methods

        public void SetRendering(bool active) 
        {
            if (renderTrajectory == active) return;

            renderTrajectory = active;
            lineRenderer.enabled = active;
        }

        #endregion
        #region Calculation

        void DrawTrajectory()
        {
            points.Clear();
            Vector3 launchDirection = CalculateLaunchDirection();
            Vector3 currentPosition = transform.position;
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

            RenderDottedLine();
        }

        Vector3 CalculateLaunchDirection()
        {
            // Start with the transform's forward direction
            Vector3 direction = transform.forward;

            // Apply rotation based on the given angles
            direction = Quaternion.AngleAxis(launchAngleX, Vector3.up) * direction; // Sideways rotation (around Y-axis)
            direction = Quaternion.AngleAxis(launchAngleY, Vector3.right) * direction; // Vertical rotation (around X-axis)

            return direction.normalized;
        }

        #endregion
        #region Rendering

        void RenderDottedLine()
        {
            lineRenderer.positionCount = points.Count;
            lineRenderer.SetPositions(points.ToArray());

            lineRenderer.material = lineMaterial;
        }

        #endregion
        #region Gizmos

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.green; // Color for the trajectory

            Vector3 launchDirection = CalculateLaunchDirection();
            Vector3 currentPosition = transform.position;
            Vector3 currentVelocity = launchDirection * launchSpeed;

            // Draw trajectory in Gizmos, using same logic as DrawTrajectory
            for (int i = 0; i < maxSteps; i++)
            {
                Vector3 nextPosition = currentPosition + currentVelocity * timeStep;
                Gizmos.DrawLine(currentPosition, nextPosition);

                // Check for intersection with collision layer (without breaking the loop for full visualization)
                if (Physics.Raycast(currentPosition, currentVelocity.normalized, out RaycastHit hit, currentVelocity.magnitude * timeStep, collisionLayer))
                {
                    Gizmos.DrawLine(currentPosition, hit.point); // Draw up to the collision point
                    break;
                }

                currentPosition = nextPosition;
                currentVelocity += new Vector3(0, gravity * timeStep, 0);
            }
        }

        #endregion
    }
}
