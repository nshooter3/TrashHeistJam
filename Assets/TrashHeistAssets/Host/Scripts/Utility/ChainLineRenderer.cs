using System.Collections.Generic;
using UnityEngine;

public class ChainLineRenderer : MonoBehaviour
{
    [SerializeField]
    Transform[] chainPositions;

    [SerializeField]
    LineRenderer lineRenderer;

    [Header("Smoothing")]
    [Tooltip("Spline samples generated per segment between two points.")]
    [Range(2, 64)]
    [SerializeField] private int samplesPerSegment = 12;

    [Tooltip("If true, the spline loops from last point back to first.")]
    [SerializeField] private bool closedLoop = false;

    // cache to avoid GC
    private readonly List<Vector3> _splinePoints = new List<Vector3>(256);
    private Vector3[] _lastWorldPos;

    void OnEnable()
    {
        if (lineRenderer != null) lineRenderer.useWorldSpace = true;
        SnapshotPositions();
        Rebuild();
    }

    void Update()
    {
        if (IsDirty())
        {
            SnapshotPositions();
            Rebuild();
        }
    }

    private void Rebuild()
    {
        if (lineRenderer == null || chainPositions == null || chainPositions.Length < 2)
        {
            if (lineRenderer != null) lineRenderer.positionCount = 0;
            return;
        }

        _splinePoints.Clear();

        int count = chainPositions.Length;
        int last = count - 1;

        // For each segment between p1 and p2, sample Catmull-Rom using p0,p1,p2,p3
        int segmentCount = closedLoop ? count : count - 1;

        for (int seg = 0; seg < segmentCount; seg++)
        {
            Vector3 p0 = GetPoint(seg - 1);
            Vector3 p1 = GetPoint(seg);
            Vector3 p2 = GetPoint(seg + 1);
            Vector3 p3 = GetPoint(seg + 2);

            // t from 0..1 for this segment
            for (int s = 0; s < samplesPerSegment; s++)
            {
                float t = s / (float)samplesPerSegment;
                _splinePoints.Add(CatmullRom(p0, p1, p2, p3, t));
            }
        }

        // add final end point
        _splinePoints.Add(closedLoop ? chainPositions[0].position : chainPositions[last].position);

        lineRenderer.positionCount = _splinePoints.Count;
        lineRenderer.SetPositions(_splinePoints.ToArray());
    }

    private Vector3 GetPoint(int index)
    {
        int count = chainPositions.Length;

        if (closedLoop)
        {
            // wrap indices
            index = (index % count + count) % count;
            return chainPositions[index].position;
        }

        // clamp for open spline
        if (index < 0) index = 0;
        if (index >= count) index = count - 1;
        return chainPositions[index].position;
    }

    // Standard Catmull-Rom (centripetal variant would need parameterization; this is uniform)
    private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;

        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3
        );
    }

    private bool IsDirty()
    {
        if (chainPositions == null) return false;
        if (_lastWorldPos == null || _lastWorldPos.Length != chainPositions.Length) return true;

        for (int i = 0; i < chainPositions.Length; i++)
        {
            if (chainPositions[i] == null) return true;
            if (_lastWorldPos[i] != chainPositions[i].position) return true;
        }
        return false;
    }

    private void SnapshotPositions()
    {
        if (chainPositions == null)
        {
            _lastWorldPos = null;
            return;
        }

        if (_lastWorldPos == null || _lastWorldPos.Length != chainPositions.Length)
            _lastWorldPos = new Vector3[chainPositions.Length];

        for (int i = 0; i < chainPositions.Length; i++)
            _lastWorldPos[i] = chainPositions[i] ? chainPositions[i].position : Vector3.zero;
    }

#if UNITY_EDITOR
    // Optional editor preview
    void OnDrawGizmos()
    {
        if (_splinePoints.Count < 2) return;
        for (int i = 1; i < _splinePoints.Count; i++)
            Gizmos.DrawLine(_splinePoints[i - 1], _splinePoints[i]);
    }
#endif
}
