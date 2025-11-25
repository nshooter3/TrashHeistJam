using UnityEngine;

using Photon.Deterministic;

using Quantum.Devhouse;

namespace Quantum
{
    public class TryChangeGameStateCommand : AbstractDevhouseDeterministicCommand
    {
        public int newStateIndex;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref newStateIndex);
        }

        public override void Execute(Frame f)
        {
            BetterLog.Log(f, "Executing TryChangeGameStateCommand");
            
            TrashHeistGameState newState = (TrashHeistGameState)newStateIndex;
            
            f.Signals.TryChangeGameState(newState);
        }
    }
}
