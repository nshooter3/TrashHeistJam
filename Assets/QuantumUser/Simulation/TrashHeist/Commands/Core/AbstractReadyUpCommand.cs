using Photon.Deterministic;

namespace Quantum.Devhouse
{
    public abstract class AbstractReadyUpCommand : AbstractDevhouseDeterministicCommand 
    {
        public PlayerRef playerWhoIsReady;

        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref playerWhoIsReady);
        }

        public override unsafe void Execute(Frame f)
        {
            f.Global->clientsReadiedUp[playerWhoIsReady] = true;
            Log.Debug(playerWhoIsReady + " has been marked as ready");
            
            if (f.AllPlayersReadiedUp)
            {
                Log.Debug("All players are ready");
                OnAllPlayersReady(f);
                f.ClearPlayersReadyArray();
            }
        }

        public abstract void OnAllPlayersReady(Frame f);
    }
}
