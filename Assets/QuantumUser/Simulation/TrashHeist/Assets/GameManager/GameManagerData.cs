using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

using UnityEngine;

using Photon.Deterministic;

using Sirenix.OdinInspector;

namespace Quantum
{
    public class GameManagerData : AssetObject
    {
        [Serializable]
        public class StateSettings
        {
            public TrashHeistGameState state;

            public bool timedState;

            [ShowIf(nameof(timedState))] 
            public FP stateTime;

            [FoldoutGroup("Systems")] 
            public bool changeSystems;
            [FoldoutGroup("Systems"), ShowIf(nameof(changeSystems))]
            public bool quantumBaseSystemsActive = true;
            [FoldoutGroup("Systems"), ShowIf(nameof(changeSystems))]
            public bool trashHeistCoreSystemsActive = true;
            [FoldoutGroup("Systems"), ShowIf(nameof(changeSystems))]
            public List<SystemsConfig.SystemEntry> systems;

            [FoldoutGroup("Map")]
            public bool specificMap = true;
            
            [FoldoutGroup("Map"), ShowIf(nameof(specificMap))]
            public AssetRef<Map> map;

            [FoldoutGroup("Flow")] 
            public TrashHeistGameState nextState;
        }
        
        public List<StateSettings> SystemsByState;

        public bool TryGetStateSettings(TrashHeistGameState state, out StateSettings stateSettings)
        {
            stateSettings = null;
            
            foreach (StateSettings settings in SystemsByState)
            {
                if (settings.state == state)
                {
                    stateSettings = settings;
                    return true;
                }
            }

            return false;
        }
    }
}
