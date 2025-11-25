using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;
using System.Collections.Generic;

public class Host_InteractableCabinet : Host_BaseInteractableObject
{
    [SerializeField]
    private GameObject playerClonePrefab;

    [SerializeField]
    private int numberOfClones = 3;

    private List<GameObject> clonesGenerated = new List<GameObject>();

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableTrash)}");

        if (interactingAnimal == null || playerClonePrefab == null)
            return false;

        if (interactingAnimal.myClass == AnimalClasses.Wildcard)
        {
            CloneUtility.SpawnPlayerClones(interactingAnimal, playerClonePrefab, numberOfClones, clonesGenerated);
        }

        return true;
    }
}
