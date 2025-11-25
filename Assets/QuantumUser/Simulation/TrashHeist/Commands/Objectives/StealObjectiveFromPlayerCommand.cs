using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class StealObjectiveFromPlayerCommand : AbstractDevhouseDeterministicCommand
    {
        public PlayerRef gainingPlayer;
        public PlayerRef losingPlayer;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref gainingPlayer);
            stream.Serialize(ref losingPlayer);
        }

        public override unsafe void Execute(Frame f)
        {
            f.Signals.StealObjectiveFromPlayer(gainingPlayer, losingPlayer);
        }
    }
}
