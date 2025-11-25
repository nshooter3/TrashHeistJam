using Photon.Deterministic;
using UnityEngine;

namespace Quantum
{
    public class DecreaseSizeAbility : Ability
    {
        #if QUANTUM_UNITY
        [Header("Effect To Grant On Obtain")]
        [Tooltip("Assign an Effect with multipliers: Size = 0.5 (or whatever you want).")]
        [SerializeField] private ScriptableObject sizeEffect;

        public override void OnGranted(IAbilityOwner owner)
        {
            base.OnGranted(owner);

            if (sizeEffect != null)
            {
                owner.TryGrantEffectToOwner(sizeEffect);
            }
            else
            {
                Debug.LogWarning($"[{abilityName}] No effect assigned.");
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
