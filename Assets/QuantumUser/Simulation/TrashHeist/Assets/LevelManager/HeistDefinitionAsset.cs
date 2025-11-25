using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

using UnityEngine;

using Photon.Deterministic;

using Sirenix.OdinInspector;

namespace Quantum
{
    public class HeistDefinitionAsset : AssetObject
    {
        public TrashHeistHeist heistID;
        
        public string heistName;
        
        public string heistDescription;
        
        public List<MissionDefinitionAsset> missions;
        
        public bool TryGetHeistMissionFromHeistProgress(Frame f, out MissionDefinitionAsset missionDefinition)
        {
            missionDefinition = null;
            
            if (!f.TryGetSingleton(out LevelManagerSystemData lmSysData))
                return false;
            
            if (missions == null || missions.Count <= lmSysData.heistMissionsCompleted)
                return false;

            missionDefinition = missions[lmSysData.heistMissionsCompleted];
            
            if (missionDefinition == null)
                return false;

            return true;
        }
    }
}
