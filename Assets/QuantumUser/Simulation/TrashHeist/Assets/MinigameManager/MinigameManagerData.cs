using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

using UnityEngine;

using Photon.Deterministic;

using Sirenix.OdinInspector;

namespace Quantum
{
    public class MinigameManagerData : AssetObject
    {
        public bool canTriggerMinigames;
        
        public List<MinigameDefinitionAsset> minigames;

        public bool TryGetMinigameFromEnum(TrashHeistMinigame minigameType, out MinigameDefinitionAsset minigame)
        {
            minigame = null;

            foreach (MinigameDefinitionAsset mGame in minigames)
            {
                if (mGame.minigameID == minigameType)
                {
                    minigame = mGame;
                    return true;
                }
            }

            return false;
        }

        public bool TryGetMinigameAtIndex(int index, out MinigameDefinitionAsset minigame)
        {
            minigame = null;

            if (minigames.Count <= index)
                return false;
            
            minigame = minigames[index];
            return true;
        }
    }
}
