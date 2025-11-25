using System;
using System.Collections.Generic;
using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;
using UnityEngine.Scripting;

namespace Quantum.TrashHeist
{
    [Preserve]
    public unsafe class TrashHeistTurnManager : SystemMainThread, ISignalSetPlayerClass, ISignalLockInPlayerTurnData, ISignalOnPlayerTurnDataLockedIn, ISignalOnTurnPlaybackComplete, 
        ISignalOnGameStateChanged, ISignalOnPlayerDeregistered, ISignalOnPlayerEscaped
    {
        #region Core Methods
        
        public override void OnInit(Frame f)
        {
            TurnManagerSystemData* turnManagerData;
            
            if (f.TryGetSingletonEntityRef<TurnManagerSystemData>(out EntityRef entityRef))
            {
                f.Global->turnManager = entityRef;
                turnManagerData = f.Unsafe.GetPointer<TurnManagerSystemData>(f.Global->turnManager);
            }
            else
            {
                f.Global->turnManager = f.Create();
                turnManagerData = f.Unsafe.GetOrAddSingletonPointer<TurnManagerSystemData>(f.Global->turnManager);
            }

            turnManagerData->InitializeTurnManager(f);
        }
        
        public override void Update(Frame f)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;
            
            if(gmSysData->currentState.state == TrashHeistGameState.DecideTurn)
                AssignPlayerAimToStruct(f);
        }
        
        #endregion
        #region Quantum Callbacks
         
        public void OnGameStateChanged(Frame f, TrashHeistGameState newState)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* sysData))
                return;
            
            switch (newState)
            {
                case TrashHeistGameState.LoadMission:
                    sysData->ResetAllPlayerClasses(f);
                    sysData->ResetHeistRoundNumber();
                    sysData->SetTurnsForVan(f);
                    sysData->ResetTraitor();
                    sysData->useLastTurnBoost = false;
                    break;
                case TrashHeistGameState.DecideTurn:
                    sysData->StoreHeistRoundAndReset(f);
                    sysData->shouldDrawTrajectories = true;
                    break;
                case TrashHeistGameState.HeistPlayback:
                    sysData->shouldDrawTrajectories = false;
                    sysData->PlaybackCurrentHeistRound(f);
                    break;
                
                default:
                    break;
            }
        }
        
        public void OnTurnPlaybackComplete(Frame f)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* sysData))
                return;
            
            sysData->PlaybackNextTurn(f);
        }
        
        public void SetPlayerClass(Frame f, PlayerRef player, AnimalClasses aClass)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* sysData))
                return;

            sysData->StorePlayerClass(f, player, aClass);
            
            if(!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;

            if (gmSysData->currentState.state != TrashHeistGameState.DecideCharacter)
                return;

            if (sysData->AreAllClassesChosen(f))
            {
                f.Signals.OnAllPlayerClassesSelected();
                f.Events.OnAllPlayerClassesSelected();
                
                gmSysData->TryProgressToNextState(f);
            }
        }

        public void LockInPlayerTurnData(Frame f, PlayerRef player)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* sysData))
                return;

            sysData->StoreTurnDataForPlayer(f, player);
        }
        
        public void OnPlayerTurnDataLockedIn(Frame f, PlayerRef player)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;
            
            if(!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* sysData))
                return;
            
            if (!f.TryFindAsset(sysData->dataAsset, out TurnManagerData turnManagerData))
                return;
            
            if(turnManagerData.autoProgressStateOnAllPlayersConfirmed && sysData->AreAllTurnsSubmitted(f)
               && gmSysData->currentState.state == TrashHeistGameState.DecideTurn)
                gmSysData->TryProgressToNextState(f);
        }
        
        public void OnPlayerEscaped(Frame f, PlayerRef player)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* sysData))
                return;

            sysData->EscapePlayer(f, player);
        }

        public void OnPlayerDeregistered(Frame f, PlayerRef player)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* sysData))
                return;
            
            if(!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;
            
            //handles player disconnect when they were the last person waiting to decide a turn
            if (gmSysData->currentState.state == TrashHeistGameState.DecideTurn)
            {
                if (sysData->AreAllTurnsSubmitted(f))
                    gmSysData->TryProgressToNextState(f);
            }
            
            //handles player disconnect during class selection
            if (gmSysData->currentState.state == TrashHeistGameState.DecideCharacter)
            {
                if (sysData->AreAllClassesChosen(f))
                {
                    f.Signals.OnAllPlayerClassesSelected();
                    f.Events.OnAllPlayerClassesSelected();
                
                    gmSysData->TryProgressToNextState(f);
                }
            }
            
            //handles player disconnect after they submitted a turn and playback hasnt started yet
            if (gmSysData->currentState.state == TrashHeistGameState.HeistPlayback)
                return;
            
            if(!sysData->TryRemoveTurnDataForPlayer(f, player))
                BetterLog.Log(f, $"No turn data to remove for player {player}");
            else
                BetterLog.Log(f, $"Removed turn data for player {player}");
        }

        #endregion
        #region Helpers

        private void AssignPlayerAimToStruct(Frame f)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* sysData))
                return;
            
            ComponentFilter<PlayerLink> filtered = f.Filter<PlayerLink>();
            while (filtered.Next(out EntityRef entity, out PlayerLink pl))
            {
                if (!f.TryGetPlayerInput(pl.player, out Input* input)) return;
                
                sysData->aimByPlayer[pl.player] = input->aim;
            }
        }



        #endregion
    }
}
