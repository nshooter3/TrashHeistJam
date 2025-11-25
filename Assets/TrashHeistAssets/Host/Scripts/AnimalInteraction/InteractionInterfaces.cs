using Quantum;

public interface IAnimalInteractable
{
    public abstract bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType);
    public abstract bool TryInteractEndOfTurn(Host_SpawnedAnimal interactingAnimal, THInteractable interactType);
    public abstract bool TryLeaveTrigger(Host_SpawnedAnimal interactingAnimal, THInteractable interactType);
}
