using System;
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

public class FootStepVFXHandler : MonoBehaviour
{
    [Title("Foot Settings")]
    
    [SerializeField] private Rigidbody rb;
    [SerializeField] private Transform rightHand;
    [SerializeField] private Transform leftHand;
    [SerializeField] private Transform rightLeg;
    [SerializeField] private Transform leftLeg;
    [SerializeField] private Transform[] Feet;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float raycastDistance;
    [SerializeField] private float raycastYOffset;
    [SerializeField] private float footprintCooldown;
    [SerializeField] private GameObject footprintPrefab;
    
    private HashSet<Transform> downFeet = new ();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponentInParent<Rigidbody>();
        Feet = new [] { rightHand, leftHand, rightLeg, leftLeg};
    }

    // Update is called once per frame
    void Update()
    {
        if (rb.linearVelocity.magnitude > 1.0f) ProcessFootprints();
    }
    
    private void ProcessFootprints()
    {
        foreach (Transform foot in Feet)
        {
            Vector3 raycastOrigin = foot.position;
            if (Physics.Raycast(raycastOrigin, Vector3.down, out RaycastHit hit, raycastDistance, groundLayer))
            {
                if (downFeet.Contains(foot))
                {
                    continue;
                }
                downFeet.Add(foot);
                Vector3 targetPosition = hit.point + new Vector3(0, raycastYOffset, 0);
                StartCoroutine(SpawnFootprint(targetPosition));
            }
            else
            {
                if (downFeet.Contains(foot))
                {
                    downFeet.Remove(foot);
                }
            }
        }
    }

    private IEnumerator SpawnFootprint(Vector3 targetPosition)
    {
        GameObject obj = Instantiate(footprintPrefab);
        obj.transform.position = targetPosition;
        obj.transform.rotation = Quaternion.Euler(obj.transform.rotation.x, obj.transform.rotation.y, obj.transform.rotation.z);
        
        yield return new WaitForSeconds(footprintCooldown);
        Destroy(obj);
    }
}
