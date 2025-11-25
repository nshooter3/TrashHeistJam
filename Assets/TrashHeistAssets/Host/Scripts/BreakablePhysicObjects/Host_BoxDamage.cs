using Photon.Deterministic;
using UnityEngine;

public class Host_BoxDamage : MonoBehaviour
{
    private int totalBlendshapes;
    private float maxBlendshapeValue = 100;

    public SkinnedMeshRenderer myRenderer;
    public float minimumVelocityToCreateDamage = 1.5f;
    public float maximumVelocityToCreateDamage = 20f;
    public float minimumDamagePerCollision = 10f;
    public float maximumDamagePerCollision = 100f;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        totalBlendshapes = myRenderer.sharedMesh.blendShapeCount;
    }

    private void OnCollisionEnter(Collision collision)
    {
        DamageBox(collision.relativeVelocity.magnitude);
    }

    void DamageBox(float impactVelocity)
    {
        if (impactVelocity < minimumVelocityToCreateDamage)
            return;

        int randomBlendshape = Random.Range(0, totalBlendshapes);
        float currentBlendshapeDamage = myRenderer.GetBlendShapeWeight(randomBlendshape);
        int blendShapeToDamage = FindABlendshapeToDamage();

        if (blendShapeToDamage == -1)
            return;

        // Normalize velocity to 0–1 and clamp
        float velocityClamped = Mathf.InverseLerp(minimumVelocityToCreateDamage, maximumVelocityToCreateDamage, impactVelocity);

        // Scale damage based on velocity
        float velocityBasedDamage = Mathf.Lerp(minimumDamagePerCollision, maximumDamagePerCollision, velocityClamped);

        //apply damage to box
        myRenderer.SetBlendShapeWeight(randomBlendshape, Mathf.Min(currentBlendshapeDamage + velocityBasedDamage, maxBlendshapeValue));
    }

    private int FindABlendshapeToDamage()
    {
        // First, try a random one
        int randomIndex = Random.Range(0, totalBlendshapes);
        if (myRenderer.GetBlendShapeWeight(randomIndex) < maxBlendshapeValue)
            return randomIndex;

        // Otherwise, search for any non-maxed blendshape
        for (int i = 0; i < totalBlendshapes; i++)
        {
            if (myRenderer.GetBlendShapeWeight(i) < 1)
                return i;
        }

        // All blendshapes fully damaged
        return -1;
    }
}
