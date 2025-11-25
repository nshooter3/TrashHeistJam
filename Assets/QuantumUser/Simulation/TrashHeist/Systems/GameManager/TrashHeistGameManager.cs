using Quantum.Devhouse;
using UnityEngine;
using UnityEngine.Scripting;

namespace Quantum.TrashHeist
{
    [Preserve]
    public unsafe class TrashHeistGameManager : SystemMainThread, ISignalTryStartGame, ISignalTryChangeGameState, ISignalOnGameStateChanged, ISignalTryChangeMap, ISignalOnAllPlayersLoadedGameScene
    {
        #region Core Methods
        
        public override void OnInit(Frame f)
        {
            GameManagerSystemData* gameManagerData;
            
            if (f.TryGetSingletonEntityRef<GameManagerSystemData>(out EntityRef entityRef))
            {
                f.Global->gameManager = entityRef;
                gameManagerData = f.Unsafe.GetPointer<GameManagerSystemData>(f.Global->gameManager);
            }
            else
            {
                f.Global->gameManager = f.Create();
                gameManagerData = f.Unsafe.GetOrAddSingletonPointer<GameManagerSystemData>(f.Global->gameManager);
            }

            gameManagerData->InitializeGameManager(f);
        }
        
        public override void Update(Frame f)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* sysData))
                return;

            if (!sysData->currentState.timedState)
                return;
            
            if (sysData->currentState.stateTime.HasStoppedThisFrame(f))
                OnStateTimeExpired(f, sysData->currentState.state);
        }

        public override void OnEnabled(Frame f)
        {
            
        }
        
        public override void OnDisabled(Frame f)
        {
            
        }

        public void OnStateTimeExpired(Frame f, TrashHeistGameState state)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* sysData))
                return;

            if (state == TrashHeistGameState.DecideTurn)
            {
                HandleDecideTurnEnd(f);
                return;
            }

            sysData->TryProgressToNextState(f);
        }

        #endregion
        #region Quantum Callbacks
        
        public void TryChangeGameState(Frame f, TrashHeistGameState newState)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* sysData))
                return;
            
            sysData->TryChangeGameState(f, newState);
        }
        
        public void TryChangeMap(Frame f, AssetRef<Map> map)
        {
            if(f.TryFindAsset(map, out Map mapAsset))
                f.Map = mapAsset;
        }
        
        public void OnGameStateChanged(Frame f, TrashHeistGameState newState)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* sysData))
                return;
            
            if (!f.TryFindAsset(sysData->dataAsset, out GameManagerData gameManagerData))
                return;
            
            if(gameManagerData.TryGetStateSettings(newState, out GameManagerData.StateSettings stateSettings))
                if(stateSettings.specificMap)
                    ChangeMap(f, stateSettings.map);
        }
        
        public void TryStartGame(Frame f, PlayerRef callingPlayer)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* sysData))
                return;
            
            if (sysData->currentState.state == TrashHeistGameState.WaitingRoom)
                sysData->TryProgressToNextState(f);
        }
        
        public void OnAllPlayersLoadedGameScene(Frame f)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* sysData))
                return;

            if (sysData->currentState.state == TrashHeistGameState.Heist)
                sysData->TryProgressToNextState(f);
        }
        
        #endregion
        #region Helpers
        
        private bool ChangeMap(Frame f, AssetRef<Map> mapAsset)
        {
            if (!f.TryFindAsset(mapAsset, out Map map))
                return false;

            if (f.Map == map)
            {
                BetterLog.Log(f, $"Cannot change map to identical map {map.name}");
                return false;
            }

            f.Map = map;

            return true;
        }

        private void HandleDecideTurnEnd(Frame f)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                return;

            tmSysData->StoreTurnDataForAllRemainingPlayers(f);
        }

        #endregion
    }
}
