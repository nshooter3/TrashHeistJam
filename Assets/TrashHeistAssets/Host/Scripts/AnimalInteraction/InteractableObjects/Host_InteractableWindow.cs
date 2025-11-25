using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;

public class Host_InteractableWindow : Host_BaseInteractableObject
{
    [Title("Window Specific")]

    [SerializeField]
    private GameObject windowModel;

    [SerializeField]
    private GameObject windowCollider;

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableWindow)}");

        windowModel.SetActive(false);
        windowCollider.SetActive(false);

        return true;
    }
}
