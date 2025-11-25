using UnityEngine;

using Quantum;

using Devhouse.Tools.Logging;

public class Host_InteractablePassthrough : MonoBehaviour, IAnimalInteractable
{
    public Host_BaseInteractableObject parentInteractable;

    public bool TryLeaveTrigger(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        return parentInteractable.TryLeaveTrigger(interactingAnimal, parentInteractable.InteractableType);
    }

    public bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactableType = THInteractable.None)
    {
        return parentInteractable.TryInteract(interactingAnimal, parentInteractable.InteractableType);
    }

    public bool TryInteractEndOfTurn(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        return parentInteractable.TryInteractEndOfTurn(interactingAnimal, parentInteractable.InteractableType);
    }
}
