using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

using UnityEngine;

using Photon.Deterministic;

using Sirenix.OdinInspector;

namespace Quantum
{
    public class LevelManagerData : AssetObject
    {
        public bool autoRandomSelectHeist;
        
        public List<HeistDefinitionAsset> allHeists;

        public bool TryGetHeistDefinitionFromEnum(TrashHeistHeist heist, out HeistDefinitionAsset heistDefinition)
        {
            heistDefinition = null;
            
            if (allHeists == null || allHeists.Count == 0)
                return false;

            foreach (var heistDef in allHeists)
            {
                if (heistDef.heistID == heist)
                {
                    heistDefinition = heistDef;
                    return true;
                }
            }
            
            return false;
        }

        public bool TryGetHeistAtIndex(int index, out HeistDefinitionAsset heistDefinition)
        {
            heistDefinition = null;
            
            if (allHeists.Count <= index)
                return false;
            
            heistDefinition = allHeists[index];
            return true;
        }
    }
}
