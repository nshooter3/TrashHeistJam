using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class SendVanSeatCountCommand : AbstractDevhouseDeterministicCommand
    {
        public int totalSeatsInVan;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref totalSeatsInVan);
        }

        public override void Execute(Frame f)
        {
            f.Signals.UpdateTotalSeatsInVanSignal(totalSeatsInVan);
            f.Events.UpdateTotalSeatsInVanEvent(totalSeatsInVan);
        }
    }
}

