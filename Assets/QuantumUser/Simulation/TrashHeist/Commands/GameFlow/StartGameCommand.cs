using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class StartGameCommand : AbstractDevhouseDeterministicCommand
    {
        public PlayerRef player;
        public bool forceStart;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref player);
        }

        public override void Execute(Frame f)
        {
            if (f.IsPlayerGroupLeader(player) || forceStart)
            {
                BetterLog.Log(f, $"Player {player} Starting Game");
                f.Signals.TryStartGame(player);
            }
        }
    }
}
