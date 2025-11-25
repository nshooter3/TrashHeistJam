using Photon.Deterministic;
using UnityEngine;

namespace Quantum
{
    public class FlightAbility : Ability
    {
        #if QUANTUM_UNITY
        [Header("Effect To Grant On Obtain")]
        [Tooltip("Effect with tag: Tag.Ability.Flight")]
        [SerializeField] private ScriptableObject ownerFlightEffect;

        public override void OnGranted(IAbilityOwner owner)
        {
            base.OnGranted(owner);

            if (owner == null) { Debug.LogWarning($"[{abilityName}] null owner."); return; }
            if (ownerFlightEffect == null)
            {
                Debug.LogWarning($"[{abilityName}] No effect assigned."); return;
            }
            if (!owner.TryGrantEffectToOwner(ownerFlightEffect))
            {
                Debug.LogWarning($"[{abilityName}] Owner did not accept effect {ownerFlightEffect.name}.");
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
