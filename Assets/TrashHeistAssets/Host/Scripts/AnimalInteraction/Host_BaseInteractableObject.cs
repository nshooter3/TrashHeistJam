using UnityEngine;

using Quantum;

using Sirenix.OdinInspector;
using SomethingSpecial.TrashHeist;

public class Host_BaseInteractableObject : DevhouseMonoBehaviour, IAnimalInteractable
{
    [Title("REPLACE THIS SCRIPT WITH ONE INHERITING FROM IT", titleAlignment: TitleAlignments.Centered)]
    [ShowInInspector, ShowIf(nameof(IsBaseType)), Sirenix.OdinInspector.ReadOnly]
    private bool dummyVar;

    [Title("Base Interactable")]

    [SerializeField]
    private THInteractable interactableType = THInteractable.None;

    [SerializeField]
    protected bool oneTimeInteract = false;

    [SerializeField, Sirenix.OdinInspector.ReadOnly]
    protected bool interactedWith = false;

    private bool IsBaseType => GetType() == typeof(Host_BaseInteractableObject);

    public THInteractable InteractableType => interactableType;

    public virtual bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        Log($"Base Object Try Interact | {gameObject.name} | {nameof(Host_BaseInteractableObject)}");

        if (oneTimeInteract && interactedWith)
            return false;

        if (!Host_AnimalSpawner.Instance.AnimalDataSO)
        {
            LogError($"AnimalDataSO.Instance is null, interaction will not be processed");
            return false;
        }

        if (!Host_AnimalSpawner.Instance.AnimalDataSO.CanClassInteract(interactingAnimal.AnimalClass, interactType))
        {
            LogError($"Animal is not allowed to interact with this object, interaction will not be processed");
            return false;
        }

        if (oneTimeInteract)
        {
            interactedWith = true;
        }

        return true;
    }

    public virtual bool TryLeaveTrigger(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        Log($"Base Object Try Interact Leaving Trigger | {gameObject.name} | {nameof(Host_BaseInteractableObject)}");

        if (oneTimeInteract && interactedWith)
            return false;

        if (!Host_AnimalSpawner.Instance.AnimalDataSO)
        {
            LogError($"AnimalDataSO.Instance is null, interaction will not be processed");
            return false;
        }

        if (!Host_AnimalSpawner.Instance.AnimalDataSO.CanClassInteract(interactingAnimal.AnimalClass, interactType))
        {
            LogError($"Animal is not allowed to interact with " + interactType + ", interaction will not be processed");
            return false;
        }

        if (oneTimeInteract)
        {
            interactedWith = true;
        }

        return true;
    }

    public virtual bool TryInteractEndOfTurn(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        Log($"Base Object Try Interact End Of Turn | {gameObject.name} | {nameof(Host_BaseInteractableObject)}");

        if (oneTimeInteract && interactedWith)
            return false;

        if (!Host_AnimalSpawner.Instance.AnimalDataSO)
        {
            LogError($"AnimalDataSO.Instance is null, interaction will not be processed");
            return false;
        }

        if (!Host_AnimalSpawner.Instance.AnimalDataSO.CanClassInteract(interactingAnimal.AnimalClass, interactType))
            return false;

        if (oneTimeInteract)
        {
            interactedWith = true;
        }

        return true;
    }
}
