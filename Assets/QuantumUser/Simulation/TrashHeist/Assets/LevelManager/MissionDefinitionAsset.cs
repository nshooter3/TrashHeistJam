using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

using UnityEngine;

using Photon.Deterministic;

using Sirenix.OdinInspector;

namespace Quantum
{
    public class MissionDefinitionAsset : AssetObject
    {
        public TrashHeistMission missionID;
        
        public string missionName;
        
        public string missionDescription;
        
        public TrashHeistLevel missionLevel;
        
        public int numberOfObjectivesToStartEscape;

        public int numberOfMinigames;
        
        public int numberOfTurnsToStartEscape;

        public int numberOfTurnsToEscape;

        public bool canActivateTraitor;

        public bool showRoundNumbers;
        
        [ShowIf("canActivateTraitor")]
        public int numberOfTurnsToActivateTraitor;
    }
}
