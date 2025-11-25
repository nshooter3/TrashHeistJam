using Quantum.Devhouse;
using Quantum.TrashHeist;
using UnityEngine;

namespace Quantum
{
    public unsafe partial struct GameManagerSystemData
    {
        internal void InitializeGameManager(Frame f)
        {
            currentState.state = TrashHeistGameState.None;
            previousState = TrashHeistGameState.None;
            
            if(f.TryFindAsset(f.RuntimeConfig.TrashHeistGameConfig.Id, out TrashHeistGameConfig config))
                dataAsset = config.gameManagerData;
            
            ChangeGameState(f, TrashHeistGameState.WaitingRoom);
        }

        internal bool TryChangeGameState(Frame f, TrashHeistGameState newState)
        {
            if (currentState.state == newState)
            {
                BetterLog.LogWarning(f,$"Cannot change game state to identical state. {newState}");
                return false;
            }

            ChangeGameState(f, newState);

            return true;
        }

        internal bool TryProgressToNextState(Frame f)
        {
            BetterLog.Log(f,$"Try Progress To Next State | next state: {currentState.nextState}");
            
            if (currentState.nextState != TrashHeistGameState.None)
                return TryChangeGameState(f, currentState.nextState);
            else
                return false;
        }

        private void ChangeGameState(Frame f, TrashHeistGameState newState)
        {
            if (!f.TryFindAsset(dataAsset.Id, out GameManagerData config))
                return;

            if (!config.TryGetStateSettings(newState, out GameManagerData.StateSettings settings))
                return;
            
            previousState = currentState.state;
            
            currentState.state = newState;
            currentState.timedState = settings.timedState;
            currentState.stateTime = FrameTimer.FromSeconds(f, settings.timedState? settings.stateTime : 0);
            currentState.nextState = settings.nextState;
            
            BetterLog.Log(f, $"Game state updated to {newState}");

            f.Events.OnGameStateChanged(currentState.state);
            f.Signals.OnGameStateChanged(currentState.state);
        }
    }
}
