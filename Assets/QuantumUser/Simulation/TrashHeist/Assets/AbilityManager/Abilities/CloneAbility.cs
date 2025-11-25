using Photon.Deterministic;
using UnityEngine;

namespace Quantum
{
    public class CloneAbility : Ability
    {
        #if QUANTUM_UNITY
        [Header("Effect To Grant On Obtain")]
        [Tooltip("Effect with tag: Tag.Ability.Immovable")]
        [SerializeField] private ScriptableObject ownerCloneEffect;

        public override void OnGranted(IAbilityOwner owner)
        {
            base.OnGranted(owner);

            if (owner == null) { Debug.LogWarning($"[{abilityName}] null owner."); return; }
            if (ownerCloneEffect == null)
            {
                Debug.LogWarning($"[{abilityName}] No effect assigned."); return;
            }
            if (!owner.TryGrantEffectToOwner(ownerCloneEffect))
            {
                Debug.LogWarning($"[{abilityName}] Owner did not accept effect {ownerCloneEffect.name}.");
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
