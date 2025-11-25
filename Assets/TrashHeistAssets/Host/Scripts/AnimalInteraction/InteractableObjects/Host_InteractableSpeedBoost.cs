using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using SomethingSpecial.TrashHeist;
using UnityEngine;

public class Host_InteractableSpeedBoost : Host_BaseInteractableObject
{
    [Title("Speed Booost Specific")]

    [SerializeField]
    private float impulseForce;

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableSpeedBoost)}");

        float multiplier = Host_AnimalSpawner.Instance.AnimalDataSO.baselineSpeed;

        interactingAnimal.Rigidbody.AddForce(transform.up * impulseForce * multiplier, ForceMode.Impulse);

        return true;
    }

}
