using Quantum.Collections;
using Quantum.Devhouse;
using Quantum.TrashHeist;
using UnityEngine;

namespace Quantum
{
    public unsafe partial struct LevelManagerSystemData
    {
        internal void InitializeLevelManager(Frame f)
        {
            if(f.TryFindAsset(f.RuntimeConfig.TrashHeistGameConfig.Id, out TrashHeistGameConfig config))
                dataAsset = config.levelControlData;
        }

        public bool TryGetARandomHeist(Frame f, out HeistDefinitionAsset heist)
        {
            heist = null;

            if (!f.TryFindAsset(dataAsset.Id, out LevelManagerData lmData))
                return false;

            int randomIndex = f.RNG->Next(0, lmData.allHeists.Count);

            return lmData.TryGetHeistAtIndex(randomIndex, out heist);
        }

        public bool TrySelectHeist(HeistDefinitionAsset heist)
        {
            selectedHeist = heist;
            heistMissionsCompleted = 0;
            return true;
        }

        public bool TryCompleteAndProgressCurrentMission(Frame f)
        {
            //handle if all players escaped or if they ran out of turns
            
            f.Signals.OnMissionCompleted();
            f.Events.OnMissionCompleted();

            if (!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return false;

            if (!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                return false;

            if (IsOnLastHeistMission(f))
            {
                //justCompletedLastMission = true;
                return TryCompleteCurrentHeist(f);
            }
            
            heistMissionsCompleted++;

            //this is right before going to mission results
            //penalize player who did not escape to the van by removing all stars
            tmSysData->PenalizePlayersWhoDidNotEscape(f);

            return gmSysData->TryChangeGameState(f, TrashHeistGameState.MissionResults);
        }
        
        public bool IsOnLastHeistMission(Frame f)
        {
            if (!f.TryFindAsset(selectedHeist, out HeistDefinitionAsset heist))
                return false;
                
            return heistMissionsCompleted + 1 >= heist.missions.Count;
        }

        public bool TryCompleteCurrentHeist(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return false;
            
            return gmSysData->TryChangeGameState(f, TrashHeistGameState.HeistResults);
        }
    }
}
