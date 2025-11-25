using System.Collections.Generic;
using UnityEngine;


public class Host_BombSpawner : MonoBehaviour
{
    public static Host_BombSpawner Instance { get; private set; }

    [Header("Defaults")]
    [SerializeField] 
    private Host_InteractableDamagingHazard defaultBombPrefab;

    [SerializeField] 
    private Transform defaultParent;

    [Header("Placement")]

    [SerializeField] 
    private List<Transform> spawnPoints = new List<Transform>();

    [SerializeField] 
    private bool snapToGround = true;

    [SerializeField] 
    private float groundRayLength = 3f;
    [SerializeField] 
    private LayerMask groundMask = ~0;

    [SerializeField] 
    private float spawnYOffset = 0.02f;

    [SerializeField] 
    private bool alignToGroundNormal = false;

    [SerializeField] 
    private bool inheritPrefabRotation = true;

    [SerializeField] 
    private bool autoCollectChildrenAsPoints = true;

    [SerializeField] 
    private bool includeInactiveChildren = true;


    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Debug.LogWarning($"[{nameof(Host_BombSpawner)}] Multiple instances found. Keeping first, disabling this one.");
            enabled = false;
            return;
        }
        Instance = this;
    }

    private void RefreshSpawnPointsFromChildren()
    {
        spawnPoints.Clear();
        var children = GetComponentsInChildren<Transform>(includeInactiveChildren);
        foreach (var t in children)
        {
            if (t == transform) continue; 
            spawnPoints.Add(t);
        }
    }

    private void ClearSpawnPoints()
    {
        spawnPoints.Clear();
    }

    public Host_InteractableDamagingHazard SpawnOne(
        Vector3 position,
        Quaternion? rotation = null,
        Host_InteractableDamagingHazard prefabOverride = null,
        Transform parentOverride = null)
    {
        var prefab = prefabOverride ? prefabOverride : defaultBombPrefab;
        if (!prefab)
        {
            Debug.LogWarning($"[{nameof(Host_BombSpawner)}] No bomb prefab assigned.");
            return null;
        }

        // decide base rotation
        Quaternion rot = rotation ?? (inheritPrefabRotation ? prefab.transform.rotation : Quaternion.identity);

        // ground snap
        Vector3 pos = position;
        if (snapToGround)
        {
            Vector3 rayStart = position + Vector3.up * groundRayLength;
            if (Physics.Raycast(rayStart, Vector3.down, out var hit, groundRayLength * 2f, groundMask, QueryTriggerInteraction.Ignore))
            {
                pos = hit.point + Vector3.up * spawnYOffset;
                if (alignToGroundNormal)
                    rot = Quaternion.FromToRotation(Vector3.up, hit.normal) * rot;
            }
            else
            {
                // couldnt find ground apply a small y offset anyway
                pos += Vector3.up * spawnYOffset;
            }
        }
        else
        {
            pos += Vector3.up * spawnYOffset;
        }

        var parent = parentOverride ? parentOverride : defaultParent;
        var bomb = Instantiate(prefab, pos, rot, parent);
        return bomb;
    }

    public List<Host_InteractableDamagingHazard> SpawnMany(
        IList<Vector3> positions,
        Host_InteractableDamagingHazard prefabOverride = null,
        Transform parentOverride = null,
        Quaternion? rotation = null)
    {
        var list = new List<Host_InteractableDamagingHazard>(positions?.Count ?? 0);

        if (positions == null || positions.Count == 0)
            return list;

        for (int i = 0; i < positions.Count; i++)
            list.Add(SpawnOne(positions[i], rotation, prefabOverride, parentOverride));

        return list;
    }

    public List<Host_InteractableDamagingHazard> SpawnAtTransforms(
        IList<Transform> spawnPoints,
        Host_InteractableDamagingHazard prefabOverride = null,
        Transform parentOverride = null,
        Quaternion? rotation = null)
    {
        var list = new List<Host_InteractableDamagingHazard>(spawnPoints?.Count ?? 0);

        if (spawnPoints == null || spawnPoints.Count == 0)
            return list;

        for (int i = 0; i < spawnPoints.Count; i++)
        {
            var t = spawnPoints[i];
            if (!t) 
            { 
                list.Add(null); 
                continue; 
            }
            list.Add(SpawnOne(t.position, rotation ?? t.rotation, prefabOverride, parentOverride));
        }
        return list;
    }

    public List<Host_InteractableDamagingHazard> SpawnAtConfiguredPoints(
        Host_InteractableDamagingHazard prefabOverride = null,
        Transform parentOverride = null,
        Quaternion? rotation = null)
    {
        if (spawnPoints == null || spawnPoints.Count == 0)
        {
            Debug.LogWarning($"[{nameof(Host_BombSpawner)}] No configured spawn points.");
            return new List<Host_InteractableDamagingHazard>();
        }
        return SpawnAtTransforms(spawnPoints, prefabOverride, parentOverride, rotation);
    }
}