using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class CompleteObjectiveCommand : AbstractDevhouseDeterministicCommand
    {
        public PlayerRef player;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref player);
        }

        public override void Execute(Frame f)
        {
            // f.Signals.OnPlayerCompleteObjective(player);
            // f.Events.OnPlayerCompleteObjective(player);
        }
    }
}
