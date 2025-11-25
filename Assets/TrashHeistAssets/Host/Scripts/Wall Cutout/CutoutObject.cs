using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class CutoutObject : MonoBehaviour
{
    [SerializeField]
    private Transform targetObject;

    [SerializeField]
    private LayerMask WallMask;

    private Camera MainCamera;

    Vector3 cutoutPos = new();

    private void Awake()
    {
        MainCamera = GetComponent<Camera>();
    }

    private void OnDrawGizmos()
    {
        // Optional: draw a world-space gizmo
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(cutoutPos, 5f);
    }

    private void Update()
    {
        //Vector2 
        cutoutPos = MainCamera.WorldToViewportPoint(targetObject.position);
        cutoutPos.y /= (Screen.width / Screen.height);

        Vector3 direction = targetObject.position - transform.position;
        RaycastHit[] hitObjects = Physics.RaycastAll(transform.position, direction, direction.magnitude, WallMask);

        for (int i = 0; i < hitObjects.Length; ++i)
        {
            if (!hitObjects[i].transform.TryGetComponent<Renderer>(out Renderer rend))
                return;

            Material[] materials = rend.materials;

            for(int m = 0; m < materials.Length; ++m)
            {
                materials[m].SetVector("_CutoutPos", cutoutPos);
                materials[m].SetFloat("_CutoutSize", 0.1f);
                materials[m].SetFloat("_FalloffSize", 0.05f);
            }
        }
    }
}
