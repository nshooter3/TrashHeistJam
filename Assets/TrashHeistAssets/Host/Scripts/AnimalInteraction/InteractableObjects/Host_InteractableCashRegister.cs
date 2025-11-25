using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;

public class Host_InteractableCashRegister : Host_BaseInteractableObject
{
    [Title("Cash Register Specific")]

    [SerializeField]
    private Rigidbody cashDrawerRB;

    [SerializeField]
    private GameObject cashVFX;

    [SerializeField]
    private float launchStrength;

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableCashRegister)}");

        LaunchDrawer();

        if (cashVFX)
        {
            var vfx = Instantiate(cashVFX, transform.position, Quaternion.identity);
            Destroy(vfx, 3f);
        }

        return true;
    }

    private void LaunchDrawer()
    {
        if (cashDrawerRB == null) return;

        cashDrawerRB.isKinematic = false;
        Vector3 worldDir = transform.TransformDirection(Vector3.right.normalized);
        cashDrawerRB.AddForce(worldDir * launchStrength, ForceMode.Impulse);
    }
}
