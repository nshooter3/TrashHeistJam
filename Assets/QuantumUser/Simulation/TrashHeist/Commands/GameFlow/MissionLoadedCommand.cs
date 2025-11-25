using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class MissionLoadedCommand : AbstractDevhouseDeterministicCommand
    {
        public override void Serialize(BitStream stream)
        {
        }

        public override void Execute(Frame f)
        {
            f.Signals.OnMissionLoaded();
            f.Events.OnMissionLoaded();
        }
    }
}
