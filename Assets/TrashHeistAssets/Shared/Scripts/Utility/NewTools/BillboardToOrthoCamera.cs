using UnityEngine;

namespace Devhouse.DeepEllumAR
{
    [ExecuteAlways]
    public class BillboardToOrthoCamera : MonoBehaviour
    {
        public enum UpReference { WorldUp, CameraUp }

        [Header("Targets")]
        [SerializeField] private Transform target; // defaults to this.transform
        [SerializeField] private Camera cam;       // defaults to Camera.main

        [Header("Orientation")]
        [SerializeField] private Vector3 localFacingAxis = new Vector3(0, 0, 1);
        [SerializeField] private UpReference upReference = UpReference.WorldUp;
        [SerializeField] private Vector3 rotationOffsetEuler = Vector3.zero;
        [SerializeField] private bool keepUpright = true;

        [Header("Parent Influence")]
        [Tooltip("Ignore parent's rotation visually (lock to world up).")]
        [SerializeField] private bool ignoreParentRotation = true;

        [Tooltip("Stop parent rotation from swinging this object around; follow translation only.")]
        [SerializeField] private bool lockPositionAgainstParentRotation = true;

        [Tooltip("Capture current world offset from parent on enable. If false, uses 'worldOffsetFromParent' live.")]
        [SerializeField] private bool captureInitialWorldOffset = true;

        [SerializeField] private Vector3 worldOffsetFromParent = Vector3.zero;

        // Internal
        private Transform _parent;
        private Vector3 _initialLocalScale;
        private Vector3 _capturedWorldOffset;

        void Reset()
        {
            target = transform;
            if (!cam) cam = Camera.main;
        }

        void OnEnable()
        {
            if (!target) target = transform;
            if (!cam) cam = Camera.main;

            _parent = target.parent;
            _initialLocalScale = target.localScale;

            if (_parent)
            {
                _capturedWorldOffset = captureInitialWorldOffset
                    ? (target.position - _parent.position)
                    : worldOffsetFromParent;
            }
        }

        // Keep captured offset fresh if you toggle the flag or edit in the editor
        void OnValidate()
        {
            if (!target) target = transform;
            if (!cam) cam = Camera.main;

            if (target && target.parent)
            {
                if (captureInitialWorldOffset)
                    _capturedWorldOffset = target.position - target.parent.position;
                else
                    _capturedWorldOffset = worldOffsetFromParent;
            }
        }

        void LateUpdate()
        {
            if (!target) return;
            if (!cam) cam = Camera.main;
            if (!cam) return;

            // --- Position: cancel parent-rotation-induced orbiting (translation-only follow) ---
            if (lockPositionAgainstParentRotation && _parent)
            {
                // Choose which offset to use (captured OR live inspector value)
                Vector3 offset = captureInitialWorldOffset ? _capturedWorldOffset : worldOffsetFromParent;
                target.position = _parent.position + offset;
            }

            // --- Rotation: billboard toward camera ---
            // For ortho: uniform view dir; For perspective: point directly at the camera position
            Vector3 toCameraDir = cam.orthographic
                ? -cam.transform.forward
                : (cam.transform.position - target.position);

            // Choose 'up' without mutating inspector flags
            Vector3 up = (upReference == UpReference.CameraUp) ? cam.transform.up : Vector3.up;
            if (ignoreParentRotation)
                up = Vector3.up; // lock to world up

            if (keepUpright)
                toCameraDir = Vector3.ProjectOnPlane(toCameraDir, up);

            if (toCameraDir.sqrMagnitude < 1e-8f)
                toCameraDir = target.forward;

            toCameraDir.Normalize();

            Quaternion look = Quaternion.LookRotation(toCameraDir, up);

            // Align chosen local axis to forward
            Vector3 axis = (localFacingAxis.sqrMagnitude < 1e-8f) ? Vector3.forward : localFacingAxis.normalized;
            Quaternion axisToForwardLocal = Quaternion.FromToRotation(axis, Vector3.forward);
            Quaternion worldRot = look * Quaternion.Inverse(axisToForwardLocal);

            // Apply world rotation with optional offset (offset acts in local space)
            target.rotation = worldRot * Quaternion.Euler(rotationOffsetEuler);

            // --- Scale: ensure this script has zero impact on scale ---
            //if (target.localScale != _initialLocalScale)
            //    target.localScale = _initialLocalScale;
        }
    }
}
