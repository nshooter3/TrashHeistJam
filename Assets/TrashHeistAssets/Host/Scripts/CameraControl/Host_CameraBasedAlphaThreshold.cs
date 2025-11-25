using UnityEngine;
using DG.Tweening;

public class Host_CameraBasedAlphaThreshold : MonoBehaviour
{
    public DecalMaterialCollection decalMaterialsCollection;
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    private void Start()
    {
        if (Host_CameraController.Instance != null)
            Host_CameraController.Instance.OnCameraZoomOut += HandleCameraChange;
    }

    private void OnDisable()
    {
        if (Host_CameraController.Instance != null)
            Host_CameraController.Instance.OnCameraZoomOut -= HandleCameraChange;
    }

    private void HandleCameraChange(bool cameraZoomedOut)
    {
        float thresholdTarget;
        
        if (cameraZoomedOut)
            thresholdTarget = 0;
        else
            thresholdTarget = 0.5f;

        foreach (Material material in decalMaterialsCollection.decalMaterials)
        {
            if (material.HasProperty("_Clip_Threshold"))
            {
                material.DOFloat(thresholdTarget, "_Clip_Threshold", 1);
            }
        }
    }
}
