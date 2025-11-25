using UnityEngine;
using Vector3 = UnityEngine.Vector3;
using DG.Tweening;

[DisallowMultipleComponent]
public class Magnetism : MonoBehaviour
{
    [Header("Tuning")]
    [SerializeField] private float maxSpeed = 12f;           // m/s
    [SerializeField] private float accel = 60f;              // m/s^2 steering accel toward target
    [SerializeField] private float snapDistance = 0.35f;     // when to "collect"
    [SerializeField] private float heightOffset = 0.25f;     // hover a little above ground
    [SerializeField]
    private AnimationCurve distanceToSpeed =                          // 0..1 speed factor
        AnimationCurve.EaseInOut(0, 0.25f, 1, 1f);          // more pull as it gets closer

    [Header("Repel Settings")]
    public bool repelBeforeAttract;
    private bool repelling;
    public float repelDistance;
    public float repelDuration;
    private Vector3 repelTarget;

    [Header("Optional flair")]
    [SerializeField] private bool spinWhileHoming = true;
    [SerializeField] private float spinHz = 4f;

    Transform _target;
    bool _active;
    System.Action _onCollected;

    void OnDisable()
    {
        StopMagnet();
    }

    public bool IsActive => _active;

    /// Start pulling this star toward a target. Returns false if someone else already owns this pull.
    public bool StartMagnet(Transform target)
    {
        if(_active) 
            return false;

        if (repelBeforeAttract && !repelling)
        {
            repelling = true;
            repelTarget = ComputeSimpleRepelPoint(target, transform.position, repelDistance, true);
            transform.DOMove(repelTarget, repelDuration).SetEase(Ease.Linear).OnComplete(() => repelling = false);
        }

        _target = target;
        _active = true;

        return true;
    }

    public void StopMagnet()
    {
        if (!_active) return;
        _active = false;
        _target = transform;
    }

    void FixedUpdate()
    {
        if (!_active || _target == null || repelling) return;

        Vector3 targetPos = _target.position + Vector3.up * heightOffset;
        Vector3 to = targetPos - transform.position;
        float dist = to.magnitude;

        // collect & finish
        if (dist <= snapDistance)
        {
            // optional: snap to hand/socket
            transform.position = targetPos;
            _onCollected?.Invoke();
            StopMagnet();
            return;
        }
        
        TransformStep(to, dist);

        if (spinWhileHoming)
        {
            transform.Rotate(0f, spinHz * 360f * Time.fixedDeltaTime, 0f, Space.World);
        }
    }

    void TransformStep(Vector3 to, float dist)
    {
        float factor = distanceToSpeed.Evaluate(Mathf.Clamp01(dist / 5f));
        float step = Mathf.Clamp(maxSpeed * factor, 0.1f, maxSpeed) * Time.fixedDeltaTime;
        Vector3 delta = Vector3.ClampMagnitude(to, step);
        transform.position += delta;
    }

    private Vector3 ComputeSimpleRepelPoint(Transform target, Vector3 starPos, float distance, bool flattenY = true)
    {
        Vector3 t = target.position;
        Vector3 dir = starPos - t;

        if (flattenY)
        {
            dir.y = 0f;
            // fallback if they are on the same XZ
            if (dir.sqrMagnitude < 1e-6f)
            {
                Vector3 fwd = target.forward; fwd.y = 0f;
                dir = (fwd.sqrMagnitude > 1e-6f) ? -fwd : Vector3.forward;
            }
        }
        else
        {
            // fallback if positions are identical
            if (dir.sqrMagnitude < 1e-6f)
                dir = -(target.forward == Vector3.zero ? Vector3.forward : target.forward);
        }

        dir.Normalize();
        return starPos + dir * distance;
    }
}