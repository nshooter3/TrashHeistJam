using Photon.Deterministic;
using UnityEngine;

namespace Quantum
{
    public class ZeroDefenseAbility : Ability
    {
        #if QUANTUM_UNITY
        [Header("Effect To Grant On Obtain")]
        [Tooltip("Assign an Effect with the correct Tag")]
        [SerializeField] private ScriptableObject ownerZeroDefenseEffect;

        public override void OnGranted(IAbilityOwner owner)
        {
            base.OnGranted(owner);

            if (owner == null)
            {
                Debug.LogWarning($"[{abilityName}] OnGranted called with null owner.");
                return;
            }

            if (ownerZeroDefenseEffect == null)
            {
                Debug.LogWarning($"[{abilityName}] No effect assigned; no LaunchPower buff will be applied.");
                return;
            }

            if (!owner.TryGrantEffectToOwner(ownerZeroDefenseEffect))
            {
                Debug.LogWarning($"[{abilityName}] Owner did not accept effect {ownerZeroDefenseEffect.name}.");
            }
        }


        public override T ModifyInput<T>(T value)
        {
            Log.Debug($"{abilityName} modify input");
            return value;
        }

        public override void ExecuteOnObject(GameObject obj)
        {
            Log.Debug($"{abilityName} execute on object");
        }
        #endif
    }
}
