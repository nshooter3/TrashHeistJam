using UnityEngine;

using Photon.Deterministic;

using Quantum.Devhouse;

namespace Quantum
{
    public class TurnPlaybackCompleteCommand : AbstractDevhouseDeterministicCommand
    {
        public override void Serialize(BitStream stream)
        {
        }

        public override void Execute(Frame f)
        {
            f.Signals.OnTurnPlaybackComplete();
            f.Events.OnTurnPlaybackComplete();
        }
    }
}
