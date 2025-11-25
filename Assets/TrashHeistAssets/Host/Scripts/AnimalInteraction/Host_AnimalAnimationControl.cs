using System;
using Quantum;
using UnityEngine;
using DG.Tweening;
using Sirenix.OdinInspector;

public class Host_AnimalAnimationControl : MonoBehaviour
{
    public AnimalClasses myclass;
    public Animator myAnimator;
    public float velocityToStartAnimation;
    [HideInInspector]
    public Rigidbody myRigidBody;
    [HideInInspector]
    public SphereCollider myCollider;
    private bool animating;

    [Title("Roach Settings")]
    
    [SerializeField]
    private bool enableWiggle;
    
    [SerializeField]
    private float wiggleSpeed;  // controls how fast the wiggle oscillates

    [SerializeField]
    private float wiggleAmount; // max rotation in degrees

    [SerializeField]
    private Transform wiggleTarget; // assign to the child like RoachModel

    private bool isWiggling;

    private Tween wiggleTween;

    private float wiggleTimer;
    
    private int IsRunningHash = Animator.StringToHash("IsRunning");
    private int MoveSpeedHash = Animator.StringToHash("MoveSpeed");

    [Title("DEBUG")]
    [SerializeField]
    private float movementSpeed;
    
    private void Start()
    {
        if (!myAnimator) myAnimator = GetComponent<Animator>();
        if (!myRigidBody) myRigidBody = GetComponentInParent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        AnimateBasedOnClass();

        if (isWiggling)
        {
            myAnimator.enabled = false;
            UpdateRoachWiggle();
        }
        else
        {
            myAnimator.enabled = true;
        }

    }

    private void FixedUpdate()
    {
        RoachUpdateRotationDirection();
    }

    private void AnimateBasedOnClass()
    {
        switch (myclass)
        {
            case AnimalClasses.None:
                break;
            case AnimalClasses.Lockpick:
                AnimateRunWalk();
                break;
            case AnimalClasses.Muscle:
                AnimateRunWalk();
                break;
            case AnimalClasses.Wildcard:
                if (enableWiggle) RoachRotate();
                AnimateRunWalk();
                break;
            case AnimalClasses.Hacker:
                AnimateRunWalk();
                break;
            case AnimalClasses.Scout:
                if (myAnimator != null && myRigidBody != null)
                    BirdAnimation();
                break;
            case AnimalClasses.DEBUG:
                break;
        }
    }

    private void AnimateRunWalk()
    {
        movementSpeed = myRigidBody.linearVelocity.magnitude;
        bool isRunning = movementSpeed > velocityToStartAnimation;

        if (isRunning != animating)
        {
            myAnimator.SetBool(IsRunningHash, isRunning);
            animating = isRunning;
        }
        
        myAnimator.SetFloat(MoveSpeedHash, movementSpeed);
    }

    private void BirdAnimation()
    {
        float movementSpeed = myRigidBody.linearVelocity.magnitude;
        bool shouldAnimate = movementSpeed > velocityToStartAnimation;

        if(shouldAnimate != animating)
        {
            myAnimator.SetBool("isFlying", shouldAnimate);
            animating = shouldAnimate;
        }
    }

    private void RoachRotate()
    {
        Host_SpawnedAnimal parentScript = GetComponentInParent<Host_SpawnedAnimal>();
        if (parentScript == null) return;

        if (parentScript.realtimePlayback && !isWiggling)
        {
            isWiggling = true;
            wiggleTimer = 0f;
        }
        else if (!parentScript.realtimePlayback && isWiggling)
        {
            //TODO: I noticed this gets called a bunch, probably a better way to call this entire function
            isWiggling = false;
            wiggleTarget.localRotation = Quaternion.identity;
        }
    }

    private void RoachUpdateRotationDirection()
    {
        Host_SpawnedAnimal parentScript = GetComponentInParent<Host_SpawnedAnimal>();

        if (parentScript == null)
            return;

        if (isWiggling)
        {
            Vector3 velocity = parentScript.Rigidbody.linearVelocity;

            if (velocity.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(velocity);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 10f);
            }
        }
    }

    private void UpdateRoachWiggle()
    {
        Vector3 velocity = myRigidBody.linearVelocity;
        float speed = velocity.magnitude;

        // avoid NaN or zero frequency at low speeds
        float frequency = Mathf.Max(speed, 0.1f) * wiggleSpeed; 
        wiggleTimer += Time.deltaTime * frequency;

        float angle = Mathf.Sin(wiggleTimer * Mathf.PI * 2f) * wiggleAmount;
        wiggleTarget.localRotation = Quaternion.Euler(0f, angle, 0f);
    }

    private void StartWiggle()
    {
        isWiggling = true;

        wiggleTween = DOTween.To(
            () => 0f,
            x =>
            {
                float angle = Mathf.Sin(x * Mathf.PI * 2f) * wiggleAmount;
                wiggleTarget.localRotation = Quaternion.Euler(0, angle, 0);
            },
            1f,
            1f / wiggleSpeed
        )
        .SetEase(Ease.Linear)
        .SetLoops(-1, LoopType.Incremental);
    }

    private void StopWiggle()
    {
        isWiggling = false;

        if (wiggleTween != null && wiggleTween.IsActive())
            wiggleTween.Kill();

        // Reset rotation when done wiggling
        transform.DORotate(Vector3.zero, 0.2f).SetEase(Ease.OutSine);
    }
}
