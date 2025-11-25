using UnityEngine;

public class Host_AnimalReferencesAssigner : MonoBehaviour
{
    public SphereCollider colliderReference;
    public Rigidbody rigidbodyReference;

    void Start()
    {
        //AssignReferencesToAnimalModels();
    }

    public void AssignReferencesToAnimalModels()
    {
        var programmaticAnimationControllers = GetComponentsInChildren<Host_AnimalAnimationControl>();

        foreach (var c in programmaticAnimationControllers)
        {
            c.myCollider = colliderReference;
            c.myRigidBody = rigidbodyReference;
        }
    }
}
