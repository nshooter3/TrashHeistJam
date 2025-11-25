using Photon.Deterministic;
using UnityEngine;

namespace Quantum
{
    public class LaunchPowerBoostAbility : Ability
    {
        #if QUANTUM_UNITY
        [Header("Effect To Grant On Obtain")]
        [Tooltip("Assign an Effect with attribute Multipliers[LaunchPower]")]
        [SerializeField] private ScriptableObject ownerLaunchPowerEffect;

        public override void OnGranted(IAbilityOwner owner)
        {
            base.OnGranted(owner);

            if (owner == null)
            {
                Debug.LogWarning($"[{abilityName}] OnGranted called with null owner.");
                return;
            }

            if (ownerLaunchPowerEffect == null)
            {
                Debug.LogWarning($"[{abilityName}] No effect assigned; no LaunchPower buff will be applied.");
                return;
            }

            if (!owner.TryGrantEffectToOwner(ownerLaunchPowerEffect))
            {
                Debug.LogWarning($"[{abilityName}] Owner did not accept effect {ownerLaunchPowerEffect.name}.");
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
