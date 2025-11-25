using Quantum.Physics2D;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;

public class ExplodeChildren : MonoBehaviour
{
    [SerializeField]
    List<Rigidbody> childrenToExplode = new List<Rigidbody>();

    [SerializeField]
    bool canExplode;

    [SerializeField, FoldoutGroup("Explosion Settings")]
    float forceOfExplosion;

    [SerializeField, FoldoutGroup("Explosion Settings")]
    float radiusOfExplosion;

    [SerializeField, FoldoutGroup("Explosion Settings")]
    float upwardExplosionModifier;

    [SerializeField, FoldoutGroup("Explosion Settings")]
    private LayerMask validCollisionLayers;

    private bool hasExploded;
    private PassCollisionEventToParent[] collisionListeners;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    private void OnEnable()
    {
        PopulateChildren();
        InitializeCollisionListeners();
    }

    private void OnDisable()
    {
        if (collisionListeners == null) return;
        foreach (var listener in collisionListeners)
            listener.CollisionEntered -= OnChildCollisionEnter;
    }

    private void PopulateChildren()
    {
        if (childrenToExplode.Count == 0)
        {
            Rigidbody[] rigidbodies = GetComponentsInChildren<Rigidbody>();

            foreach (Rigidbody rb in rigidbodies)
            {
                if (rb.transform != transform)
                {
                    childrenToExplode.Add(rb);
                    rb.gameObject.AddComponent<PassCollisionEventToParent>();
                    rb.mass = .1f;
                }
            }

            collisionListeners = GetComponentsInChildren<PassCollisionEventToParent>();
        }
    }

    private void InitializeCollisionListeners()
    {
        if (collisionListeners == null) return;
        foreach (var listener in collisionListeners)
        {
            listener.validLayers = validCollisionLayers;
            listener.CollisionEntered += OnChildCollisionEnter;

        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnChildCollisionEnter(Collision collision)
    {
        if(canExplode && !hasExploded)
        {
            hasExploded = true;

            // check if the hit collider is on a wall layer
            if (((1 << collision.gameObject.layer) & validCollisionLayers) != 0)
            {
                print("exploding " + gameObject.name);
                Explode(collision.GetContact(0).point);
            }
        }
    }

    public void Explode(Vector3 positionOfHit)
    {
        foreach (Rigidbody child in childrenToExplode)
        {
            child.isKinematic= false;
            child.AddExplosionForce(forceOfExplosion, positionOfHit, radiusOfExplosion, upwardExplosionModifier);
        }
    }
}
