using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class HeistIntroCompleteCommand : AbstractDevhouseDeterministicCommand
    {
        public int heistIndex;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref heistIndex);
        }

        public override void Execute(Frame f)
        {
            f.Signals.OnHeistIntroComplete((TrashHeistHeist)heistIndex);
            f.Events.OnHeistIntroComplete((TrashHeistHeist)heistIndex);
        }
    }
}
