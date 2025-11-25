using UnityEngine;

public class NewMonoBehaviourScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Vector3 localVelocity = transform.InverseTransformDirection(GetComponent<Rigidbody>().linearVelocity);
        localVelocity.x = 0;
        localVelocity.z = 0;
        localVelocity.y = 1;

        GetComponent<Rigidbody>().linearVelocity = transform.TransformDirection(localVelocity);
    }

    // Update is called once per frame
    void Update()
    {
        Vector3 localVelocity = transform.InverseTransformDirection(GetComponent<Rigidbody>().linearVelocity);
        localVelocity.x = 0;
        localVelocity.z = 0;
        localVelocity.y = 1;

        GetComponent<Rigidbody>().linearVelocity = transform.TransformDirection(localVelocity);
    }
}
