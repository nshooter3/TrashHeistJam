using UnityEngine;

using Devhouse.Tools.Logging;

public class Host_InteractableZone : Host_BaseInteractableObject
{
    #region Variables

    [SerializeField] 
    private MinigameTriggerBase minigameTrigger;

    #endregion
    #region Unity Methods

    

    #endregion
    #region Core Methods

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableTrash)}");

        if(minigameTrigger)
            minigameTrigger.TryTriggerMinigame(interactingAnimal);

        return true;
    }

    #endregion
    #region Helpers

    

    #endregion
}
