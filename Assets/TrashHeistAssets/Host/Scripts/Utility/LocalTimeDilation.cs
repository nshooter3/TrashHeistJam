using UnityEngine;
using System.Collections;

[DefaultExecutionOrder(10000)]
public class LocalTimeDilation : MonoBehaviour
{
    [Range(0.01f, 1f)] public float CurrentMultiplier = 1f;

    private Rigidbody rb;
    private Animator[] anims;
    private Coroutine routine;

    private Vector3 savedLinearVel;
    private Vector3 savedAngularVel;
    private bool savedKinematic;
    private bool active; 

    void Awake()
    {
        rb = GetComponentInChildren<Rigidbody>();
        anims = GetComponentsInChildren<Animator>(true);
    }

    void Update()
    {
        if (anims == null) return;
        for (int i = 0; i < anims.Length; i++)
            if (anims[i]) anims[i].speed = CurrentMultiplier;
    }

    void FixedUpdate()
    {
        if (!active || !rb) return;

        float dt = Time.fixedDeltaTime * Mathf.Max(0.0f, CurrentMultiplier);

        // linear motion
        rb.MovePosition(rb.position + savedLinearVel * dt);

        // angular motion
        if (savedAngularVel.sqrMagnitude > 1e-6f)
        {
            Vector3 axis = savedAngularVel.normalized;
            float angleDeg = savedAngularVel.magnitude * Mathf.Rad2Deg * dt;
            rb.MoveRotation(Quaternion.AngleAxis(angleDeg, axis) * rb.rotation);
        }
    }

    public void Begin(float targetMultiplier, float transitionTime, float holdSeconds)
    {
        if (routine != null) StopCoroutine(routine);
        enabled = true;
        routine = StartCoroutine(Run(targetMultiplier, transitionTime, holdSeconds));
    }

    private IEnumerator Run(float target, float trans, float hold)
    {
        if (!rb) yield break;

        // snapshot current physics so we can restore later
        savedLinearVel = rb.linearVelocity;
        savedAngularVel = rb.angularVelocity;
        savedKinematic = rb.isKinematic;

        // make kinematic so external forces/collisions dont corrupt our saved velocities
        rb.isKinematic = true;
        active = true;

        // fade in
        float start = CurrentMultiplier;
        float t = 0f;
        while (t < trans)
        {
            t += Time.unscaledDeltaTime;
            CurrentMultiplier = Mathf.Lerp(start, target, t / Mathf.Max(0.0001f, trans));
            yield return null;
        }
        CurrentMultiplier = target;

        // hold
        float h = 0f;
        while (h < hold)
        {
            h += Time.unscaledDeltaTime;
            yield return null;
        }

        // fade out
        t = 0f; start = CurrentMultiplier;
        while (t < trans)
        {
            t += Time.unscaledDeltaTime;
            CurrentMultiplier = Mathf.Lerp(start, 1f, t / Mathf.Max(0.0001f, trans));
            yield return null;
        }
        CurrentMultiplier = 1f;

        // restore original physics exactly
        active = false;
        rb.isKinematic = savedKinematic;
        rb.linearVelocity = savedLinearVel;
        rb.angularVelocity = savedAngularVel;

        // cleanup
        routine = null;
        enabled = false;

        // make sure anims are back to normal
        if (anims != null)
            foreach (var a in anims) if (a) a.speed = 1f;
    }
}
