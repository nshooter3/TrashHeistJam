using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class VanOutOfSeatsCommand : AbstractDevhouseDeterministicCommand
    {
        public override void Serialize(BitStream stream)
        {
        }

        public override void Execute(Frame f)
        {
            f.Events.OnVanOutOfSeats();
        }
    }
}
