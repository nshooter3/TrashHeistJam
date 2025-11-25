using UnityEngine;

namespace Quantum
{
    public class Ability : AssetObject
    {
        [Header("Meta")]
        public string abilityName;
        public string abilityDescription;

        // ===== Availability (read by Quantum at runtime) =====
        [Header("Availability")]
        [Tooltip("If true, once this ability is OFFERED in a heist, it won't be offered again in later levels of the same heist.")]
        public bool showOncePerHeist;      // set TRUE for Flight / Clone / Immovable

        [Tooltip("How many times this ability can be taken by the same player. 1 = non-stackable.")]
        [Min(1)] public int maxStacks = 1;        


        #if QUANTUM_UNITY

        [Header("Unity")]
        
        public Sprite abilityIcon;

        public virtual void OnGranted(IAbilityOwner owner)
        {
            OnAdded(); 
        }

        public virtual void OnAbilityRemoved(IAbilityOwner owner)
        {
            OnRemoved();
        }

        //when this ability is added to something
        public virtual void OnAdded()
        {
        }
        
        //every tick while ability is active
        public virtual void OnTick()
        {
        }
        
        //when thing this ability is on hits something
        public virtual void OnHit()
        {
        }

        // called at the start of a round/mission 
        public virtual void OnRoundStart(int roundNumber) { }


        // called at the end of a round/mission
        public virtual void OnRoundEnd(int roundNumber) 
        {
        }

        //when this ability is removed from something
        public virtual void OnRemoved()
        {
        }

        public virtual T ModifyInput<T>(T value)
        {
            return value;
        }
        
        public virtual void ExecuteOnObject(GameObject obj)
        {
        }
        
        #endif
    }
}