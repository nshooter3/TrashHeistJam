using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class PlayerCompletedMinigameCommand : AbstractDevhouseDeterministicCommand
    {
        public PlayerRef player;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref player);
        }

        public override void Execute(Frame f)
        {
            f.Signals.OnPlayerCompleteMinigame(player);
            f.Events.OnPlayerCompleteMinigame(player);
        }
    }
}