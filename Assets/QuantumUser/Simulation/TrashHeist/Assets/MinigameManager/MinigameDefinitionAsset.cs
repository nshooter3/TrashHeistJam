using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

using UnityEngine;

using Photon.Deterministic;

using Sirenix.OdinInspector;

namespace Quantum
{
    public class MinigameDefinitionAsset : AssetObject
    {
        public TrashHeistMinigame minigameID;
        
        public bool firstPlayerDoneFinishesMinigame;

        public bool timed;
        
        [ShowIf("timed")] 
        public FP timerStartDelay;
        
        [ShowIf("timed")] 
        public FP countdownTime;

        [ShowIf("timed")] 
        public FP minigameTime;
        
        [ShowIf("timed")] 
        public bool playThroughEntireTimer;
    }
}
