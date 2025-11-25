//Created by: Cayden Chancey

using UnityEngine;

namespace Devhouse.DeepEllumAR
{
    public class BillboardToMainCamera : MonoBehaviour
    {
        [SerializeField]
        private Transform transformToBillboard;

        [SerializeField]
        private Vector3 rotationOffset;

        [SerializeField]
        private bool lookAtSameLevel;

        void Update()
        {
            Vector3 positionToLookAt = Camera.main.transform.position;

            if (lookAtSameLevel) 
            {
                positionToLookAt.y = transformToBillboard.position.y;
            }

            transformToBillboard.LookAt(positionToLookAt);

            transformToBillboard.Rotate(rotationOffset);
        }
    }
}
