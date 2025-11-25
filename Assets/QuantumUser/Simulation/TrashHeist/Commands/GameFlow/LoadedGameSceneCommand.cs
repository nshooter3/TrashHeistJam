using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class LoadedGameSceneCommand : AbstractReadyUpCommand
    {
        public override void OnAllPlayersReady(Frame f)
        {
            f.Signals.OnAllPlayersLoadedGameScene();
            f.Events.OnAllPlayersLoadedGameScene();
        }
    }
}
