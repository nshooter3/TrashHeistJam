using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class PlayerItemNameCommand : AbstractDevhouseDeterministicCommand
    {
        public PlayerRef player;
        public string itemName;
        public int itemIndex;
        public int itemEnum;

        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref player);
            stream.Serialize(ref itemName);
            stream.Serialize(ref itemIndex);
            stream.Serialize(ref itemEnum);
        }

        public override void Execute(Frame f)
        {
            f.Signals.OnPlayerNamedItem(player, itemName, itemIndex, itemEnum);
            f.Events.OnPlayerNamedItem(player, itemName, itemIndex, itemEnum);
        }
    }
}