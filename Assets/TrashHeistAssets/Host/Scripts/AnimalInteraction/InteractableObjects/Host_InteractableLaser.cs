using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;
using System.Collections.Generic;
using Unity.VisualScripting.Dependencies.NCalc;
using LayerMask = UnityEngine.LayerMask;

public class Host_InteractableLaser : Host_BaseInteractableObject
{
    # region Variables

    [SerializeField] private float knockBackForce;

    #endregion Variables

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType)) return false;
        if (!interactingAnimal) return false;

        if (!interactingAnimal.TryGetComponent(out Rigidbody otherRb)) return false;
        interactingAnimal.animalCollisionHandler?.ApplyDamagingHazardEffects();

        Vector3 knockBackDirection = (interactingAnimal.transform.position - transform.position).normalized;
        otherRb.AddForce(knockBackDirection * knockBackForce, ForceMode.Impulse);

        return true;
    }
}
