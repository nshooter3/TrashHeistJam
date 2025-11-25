using UnityEngine;

using Photon.Deterministic;
using Quantum.Devhouse;

namespace Quantum
{
    public class ChangePlayerAbilityCommand : AbstractDevhouseDeterministicCommand
    {
        public PlayerRef player;
        public AssetRef<Ability> abilityIndex;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref player);
            stream.Serialize(ref abilityIndex);
        }

        public override void Execute(Frame f)
        {
            if (f.TryFindAsset(abilityIndex.Id, out Ability ability)) 
                f.Signals.SetPlayerAbility(player, ability);

            Debug.Log($"the player {player} selected {ability}");

        }
    }
}
