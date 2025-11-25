using UnityEngine;

public class Host_CircleSync : MonoBehaviour
{
    public static int PosID = Shader.PropertyToID("_Position");
    public static int SizeID = Shader.PropertyToID("_Size");

    [SerializeField]
    private Material wallMaterial;

    [SerializeField]
    private LayerMask seeThroughMask;

    private void Update()
    {
        var dir = Host_CameraController.Instance.MainCamera.transform.position - transform.position;

        var ray = new Ray (transform.position, dir.normalized);

        if (Physics.Raycast(ray, 3000, seeThroughMask))
            wallMaterial.SetFloat(SizeID, 1);
        else
            wallMaterial.SetFloat(SizeID, 0);

        var view = Host_CameraController.Instance.MainCamera.WorldToViewportPoint(transform.position);
        wallMaterial.SetVector(PosID, view);
    }
}
