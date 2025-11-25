using Photon.Deterministic;
using UnityEngine.Scripting;

namespace Quantum.TrashHeist
{
    [Preserve]
    public unsafe class TrashHeistObjectiveManager : SystemMainThread, ISignalOnPlayerTriggerObjective, ISignalOnPlayerRegistered, ISignalOnPlayerDeregistered, ISignalOnGameStateChanged, 
        ISignalStealObjectiveFromPlayer
    //ISignalOnPlayerCompleteObjective, ISignalOnMissionCompleted
    {
        #region Quantum Callbacks
        
        public void OnPlayerTriggerObjective(Frame f, PlayerRef player)
        {
            TriggerObjectiveForPlayer(f, player);
        }
        
        // public void OnPlayerCompleteObjective(Frame f, PlayerRef player)
        // {
        //     CompleteObjectiveForPlayer(f, player);
        // }
        
        public void OnPlayerRegistered(Frame f, PlayerRef player)
        {
            
        }

        public void OnPlayerDeregistered(Frame f, PlayerRef player)
        {
            
        }
        
        public void OnGameStateChanged(Frame f, TrashHeistGameState newState)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out ObjectiveManagerSystemData* sysData))
                return;

            if (newState == TrashHeistGameState.LoadMission)
            {
                if (!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                    return;

                sysData->ResetLevelObjectivesByPlayer();
                tmSysData->ResetEscapeSequence();
            }
            if (newState == TrashHeistGameState.MissionResults)
            {
                // banks for escaped players only
                sysData->HandleBankingObjectives(f);  
            }
            else if (newState == TrashHeistGameState.HeistResults)
            {
                // final mission path LevelManager didn't penalize here, so do it now.
                if (f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                {
                    tmSysData->PenalizePlayersWhoDidNotEscape(f);
                }

                sysData->HandleBankingObjectives(f); // banks for escaped players only
                sysData->ResetLevelObjectivesByPlayer(); // prevent double count
            }
        }
        
        // public void OnMissionCompleted(Frame f)
        // {
        //     if (!f.Unsafe.TryGetPointerSingleton(out ObjectiveManagerSystemData* sysData))
        //         return;
        //     
        //     //sysData->HandleBankingObjectives(f);
        // }
        
        public void StealObjectiveFromPlayer(Frame f, PlayerRef gainingPlayer, PlayerRef losingPlayer)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out ObjectiveManagerSystemData* sysData))
                return;
            
            //some way to toggle if traitors happen since we changed off the original system
            
            if (!f.TryGetCurrentMission(out MissionDefinitionAsset missionDef))
                return;

            if (!missionDef.canActivateTraitor)
                return;
            
            

            if (!sysData->TryStealLevelObjective(gainingPlayer, losingPlayer))
                return;
            
            // if (!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
            //     return;
            //
            // tmSysData->TryRevealTraitor(f, gainingPlayer, losingPlayer);
            
            
            f.Signals.OnPlayerStoleObjective(gainingPlayer, losingPlayer);
            f.Events.OnPlayerStoleObjective(gainingPlayer, losingPlayer);
        }
        
        #endregion
        #region Core Methods
        
        public override void OnInit(Frame f)
        {
            ObjectiveManagerSystemData* objectiveData;
            
            if (f.TryGetSingletonEntityRef<ObjectiveManagerSystemData>(out EntityRef entityRef))
            {
                f.Global->objectiveManager = entityRef;
                objectiveData = f.Unsafe.GetPointer<ObjectiveManagerSystemData>(f.Global->objectiveManager);
            }
            else
            {
                f.Global->objectiveManager = f.Create();
                objectiveData = f.Unsafe.GetOrAddSingletonPointer<ObjectiveManagerSystemData>(f.Global->objectiveManager);
            }
            
            objectiveData->InitializeObjectiveManager(f);
        }
        
        public override void Update(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out ObjectiveManagerSystemData* sysData))
                return;
        }
        
        private void TriggerObjectiveForPlayer(Frame f, PlayerRef player)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out ObjectiveManagerSystemData* sysData))
                return;
            
            if (!f.TryFindAsset(sysData->dataAsset, out ObjectiveManagerData omData))
                return;
            
            //any logic for when any objective is triggered goes here
            
            CompleteObjectiveForPlayer(f, player);
        }

        private void CompleteObjectiveForPlayer(Frame f, PlayerRef player)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out ObjectiveManagerSystemData* sysData))
                return;

            //sysData->UpdatePlayerLevelObjectives(player, 1);
            
            f.Signals.OnPlayerCompleteObjective(player);
            f.Events.OnPlayerCompleteObjective(player);

            if (!sysData->AreAllObjectivesComplete(f))
                return;
            
            AllObjectivesComplete(f);
        }

        public void AllObjectivesComplete(Frame f)
        {
            f.Signals.OnAllObjectivesComplete();
            f.Events.OnAllObjectivesComplete();
            
            if (!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                return;

            tmSysData->turnsLeftBeforeVan = 0;
            //tmSysData->StartEscapeSequence(f);
        }
    
        #endregion
        #region Helpers
    
        #endregion
    }
}
