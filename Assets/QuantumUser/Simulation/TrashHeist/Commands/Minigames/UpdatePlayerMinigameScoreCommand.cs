using Photon.Deterministic;

using Quantum.Devhouse;

using UnityEngine;

namespace Quantum
{
    public class UpdatePlayerMinigameScoreCommand : AbstractDevhouseDeterministicCommand
    {
        public PlayerRef player;
        public FP change;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref player);
            stream.Serialize(ref change);
        }

        public override void Execute(Frame f)
        {
            f.Signals.OnPlayerMinigameScoreChanged(player, change);
            f.Events.OnPlayerMinigameScoreChanged(player, change);
        }
    }
}
