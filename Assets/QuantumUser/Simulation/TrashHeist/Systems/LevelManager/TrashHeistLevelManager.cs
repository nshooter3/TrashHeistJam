using Quantum.Devhouse;
using UnityEngine;
using UnityEngine.Scripting;

namespace Quantum.TrashHeist
{
    [Preserve]
    public unsafe class TrashHeistLevelManager : SystemMainThread, ISignalOnGameStateChanged, ISignalOnHeistIntroComplete, ISignalOnMissionIntroComplete, ISignalOnMissionLoaded, ISignalOnRoundResultsSequenceComplete, ISignalOnMissionResultsSequenceComplete, ISignalOnHeistResultsSequenceComplete, ISignalCompleteMission, ISignalUpdateTotalSeatsInVanSignal
    {
        #region Core Methods
        
        public override void OnInit(Frame f)
        {
            LevelManagerSystemData* levelControlData;
            
            if (f.TryGetSingletonEntityRef<LevelManagerSystemData>(out EntityRef entityRef))
            {
                f.Global->levelManager = entityRef;
                levelControlData = f.Unsafe.GetPointer<LevelManagerSystemData>(f.Global->levelManager);
            }
            else
            {
                f.Global->levelManager = f.Create();
                levelControlData = f.Unsafe.GetOrAddSingletonPointer<LevelManagerSystemData>(f.Global->levelManager);
            }
            
            levelControlData->InitializeLevelManager(f);
        }
        
        public override void Update(Frame f)
        {
            
        }
        
        #endregion
        #region Quantum Callbacks
        
        public void OnGameStateChanged(Frame f, TrashHeistGameState newState)
        {
            if (newState == TrashHeistGameState.LevelSelect)
            {
                HandleLevelSelectState(f);
            }
        }
        
        public void OnHeistIntroComplete(Frame f, TrashHeistHeist heist)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;

            if (gmSysData->currentState.state == TrashHeistGameState.HeistIntro)
            {
                gmSysData->TryProgressToNextState(f);
            }
        }

        public void OnMissionIntroComplete(Frame f, TrashHeistMission mission)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;
            
            if (gmSysData->currentState.state == TrashHeistGameState.MissionIntro)
            {
                gmSysData->TryProgressToNextState(f);
            }
        }
        
        public void OnMissionLoaded(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;
            
            if (gmSysData->currentState.state == TrashHeistGameState.LoadMission)
            {
                gmSysData->TryProgressToNextState(f);
            }
        }
        
        public void OnRoundResultsSequenceComplete(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;
            
            if (!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                return;
            
            if (!f.Unsafe.TryGetPointerSingleton(out LevelManagerSystemData* lmSysData))
                return;

            if (!f.TryGetCurrentMission(out MissionDefinitionAsset missionDef))
                return;

            if (tmSysData->NumberOfPlayersEscaped(f) >= tmSysData->totalVanSeats)
            {
                lmSysData->TryCompleteAndProgressCurrentMission(f);
                return;
            }

            if (tmSysData->escaping)
            {
                if (tmSysData->AreAllPlayersEscaped(f) || tmSysData->turnsLeftToEscape <= 0)
                {
                    lmSysData->TryCompleteAndProgressCurrentMission(f);
                    return;
                }
            }

            if (gmSysData->currentState.state != TrashHeistGameState.RoundResults && gmSysData->currentState.state != TrashHeistGameState.ShowRoundsLeft)
                return;

            gmSysData->TryProgressToNextState(f);
        }
        
        public void OnMissionResultsSequenceComplete(Frame f)
        {
            //handle if all players escaped or if they ran out of turns
            
            if (!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;

            if (!f.Unsafe.TryGetPointerSingleton(out LevelManagerSystemData* lmSysData))
                return;

            if (gmSysData->currentState.state == TrashHeistGameState.MissionResults)
            {
                // if (lmSysData->justCompletedLastMission)
                // {
                //     lmSysData->justCompletedLastMission = false;
                //     lmSysData->TryCompleteCurrentHeist(f);
                // }
                // else
                // {
                    gmSysData->TryProgressToNextState(f); 
                //}
            }
        }
        
        public void OnHeistResultsSequenceComplete(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;
            
            if (gmSysData->currentState.state == TrashHeistGameState.HeistResults)
            {
                gmSysData->TryProgressToNextState(f);
            }
        }
        
        public void CompleteMission(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out LevelManagerSystemData* lmSysData))
                return;

            lmSysData->TryCompleteAndProgressCurrentMission(f);
        }
        
        #endregion
        #region Helpers

        private void HandleLevelSelectState(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out LevelManagerSystemData* sysData))
                return;
            
            if (!f.TryFindAsset(sysData->dataAsset.Id, out LevelManagerData lmData))
                return;

            if (!lmData.autoRandomSelectHeist)
                return;
            
            if (!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;

            if (!sysData->TryGetARandomHeist(f, out HeistDefinitionAsset randomHeist))
                return;

            if (!sysData->TrySelectHeist(randomHeist))
                return;

            gmSysData->TryProgressToNextState(f);
        }

        public void UpdateTotalSeatsInVanSignal(Frame f, int totalSeatsInVan)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                return;

            tmSysData->totalVanSeats = totalSeatsInVan;
        }

        #endregion
    }
}
