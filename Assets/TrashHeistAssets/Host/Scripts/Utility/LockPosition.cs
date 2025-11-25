using UnityEngine;

public class LockPosition : MonoBehaviour
{
    public Vector3 localPositionToLockTo;

    // Update is called once per frame
    void Update()
    {
            transform.localPosition = localPositionToLockTo;        
    }
}
