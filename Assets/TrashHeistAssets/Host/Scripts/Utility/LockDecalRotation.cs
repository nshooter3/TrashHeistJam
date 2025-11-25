using UnityEngine;

public class LockDecalRotation : MonoBehaviour
{
    void Update()
    {
        if (transform.parent == null)
            return;

        float y = transform.parent.eulerAngles.y;

        Quaternion worldRotation = Quaternion.AngleAxis(y, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);

        transform.rotation = worldRotation;
    }
}
