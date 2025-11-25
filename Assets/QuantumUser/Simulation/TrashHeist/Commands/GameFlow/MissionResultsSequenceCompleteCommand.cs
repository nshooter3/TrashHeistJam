using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class MissionResultsSequenceCompleteCommand : AbstractDevhouseDeterministicCommand
    {
        public override void Serialize(BitStream stream)
        {
        }

        public override void Execute(Frame f)
        {
            f.Signals.OnMissionResultsSequenceComplete();
            f.Events.OnMissionResultsSequenceComplete();
        }
    }
}
