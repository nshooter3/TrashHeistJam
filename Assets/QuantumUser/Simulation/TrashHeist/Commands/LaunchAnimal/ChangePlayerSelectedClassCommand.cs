using UnityEngine;

using Photon.Deterministic;
using Quantum.Devhouse;

namespace Quantum
{
    public class ChangePlayerSelectedClassCommand : AbstractDevhouseDeterministicCommand
    {
        public PlayerRef player;
        public int classIndex;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref player);
            stream.Serialize(ref classIndex);
        }

        public override void Execute(Frame f)
        {
            f.Signals.OnPlayerSelectedClassChanged(player, (AnimalClasses)classIndex);
            f.Events.OnPlayerSelectedClassChanged(player, (AnimalClasses)classIndex);
        }
    }
}