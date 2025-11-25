#if QUANTUM_UNITY
using UnityEngine;

namespace Quantum
{
    /// <summary>
    /// Unity-only bridge so Ability assets can grant effects to the owning object
    /// without referencing host-side classes directly (avoids asmdef cycles).
    /// </summary>
    public interface IAbilityOwner
    {
        GameObject gameObject { get; }

        /// <summary>
        /// Attempt to grant the given effect ScriptableObject to the owner.
        /// Return true if the effect was recognized/applied.
        /// The owner implementation can cast to its concrete effect type.
        /// </summary>
        bool TryGrantEffectToOwner(ScriptableObject effect);
    }
}
#endif