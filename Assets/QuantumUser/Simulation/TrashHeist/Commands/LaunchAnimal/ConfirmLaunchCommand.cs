using UnityEngine;

using Photon.Deterministic;

using Quantum.Devhouse;

namespace Quantum
{
    public class ConfirmLaunchCommand : AbstractDevhouseDeterministicCommand
    {
        public PlayerRef player;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref player);
        }

        public override void Execute(Frame frame)
        {
            frame.Signals.LockInPlayerTurnData(player);
        }
    }
}
