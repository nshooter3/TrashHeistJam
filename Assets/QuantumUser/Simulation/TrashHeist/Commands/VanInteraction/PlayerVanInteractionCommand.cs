using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class PlayerVanInteractionCommand : AbstractDevhouseDeterministicCommand
    {
        public PlayerRef player;
        public int interactionType;

        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref player);
            stream.Serialize(ref interactionType);
        }

        public override void Execute(Frame f)
        {
            f.Signals.OnPlayerInteracted(player, (VanInteractionType)interactionType);
            f.Events.OnPlayerInteracted(player, (VanInteractionType)interactionType);
        }
    }
}