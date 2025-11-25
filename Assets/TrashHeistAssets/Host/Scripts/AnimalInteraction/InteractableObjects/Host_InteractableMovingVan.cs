using UnityEngine;

using Devhouse.Tools.Logging;

public class Host_InteractableMovingVan : Host_BaseInteractableObject
{
    #region Variables

    [SerializeField] 
    private StoryBeatDirector storyBeatDirector;

    #endregion
    #region Unity Methods

    

    #endregion
    #region Core Methods

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableTrash)}");

        if(storyBeatDirector)
            storyBeatDirector.TriggerStoryBeat(interactingAnimal);

        return true;
    }

    #endregion
    #region Helpers

    

    #endregion
}