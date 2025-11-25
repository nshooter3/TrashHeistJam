using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class MissionIntroCompleteCommand : AbstractDevhouseDeterministicCommand
    {
        public int missionIndex;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref missionIndex);
        }

        public override void Execute(Frame f)
        {
            f.Signals.OnMissionIntroComplete((TrashHeistMission)missionIndex);
            f.Events.OnMissionIntroComplete((TrashHeistMission)missionIndex);
        }
    }
}
