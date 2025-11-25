using UnityEngine;
using System.Collections.Generic;

public static class CloneUtility
{
    public static void SpawnPlayerClones(Host_SpawnedAnimal interactingAnimal, GameObject clonePrefab,
        int numberOfClones, List<GameObject> clonesList)
    {
        if (interactingAnimal == null || clonePrefab == null)
            return;

        if (interactingAnimal.realtimePlayback)
        {
            for (int i = 0; i < numberOfClones; i++)
            {
                GameObject clone = Object.Instantiate(
                    clonePrefab,
                    interactingAnimal.transform.position + Vector3.up,
                    Quaternion.identity
                );

                if (clone.TryGetComponent(out Host_PlayerClone cloneScript))
                {
                    cloneScript.SetPlayerRef(interactingAnimal);

                    Collider mainCollider = interactingAnimal.Collider;
                    Collider cloneCollider = cloneScript.CloneCollider;

                    if (mainCollider != null && cloneCollider != null)
                    {
                        Physics.IgnoreCollision(cloneCollider, mainCollider, true);
                    }
                }

                clonesList?.Add(clone);
            }
        }
    }
}