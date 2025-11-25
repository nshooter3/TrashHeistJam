using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public unsafe class TriggerMinigameCommand : AbstractDevhouseDeterministicCommand
    {
        public PlayerRef player;
        public int[] availableMinigames;    //list of enums of available minigames
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref player);
            stream.Serialize(ref availableMinigames);
        }

        public override void Execute(Frame f)
        {
            if (!TryGetRandomMinigameFromAvailableMinigames(f, out MinigameDefinitionAsset minigame))
                return;
            
            Debug.Log("Chosen Minigame: " + minigame.minigameID);
            
            f.Signals.TriggerMinigame(player, minigame);
        }

        public bool TryGetRandomMinigameFromAvailableMinigames(Frame f, out MinigameDefinitionAsset minigame)
        {
            minigame = null;
            
            if (!f.Unsafe.TryGetPointerSingleton(out MinigameManagerSystemData* mSysData))
                return false;
            
            if (!f.TryFindAsset(mSysData->dataAsset, out MinigameManagerData managerData))
                return false;
            
            if (availableMinigames.Length <= 0)
                return false;

            int rand = f.RNG->Next(0, availableMinigames.Length);
            
            int chosenMinigameEnumIndex = availableMinigames[rand];
            
            if (!managerData.TryGetMinigameFromEnum((TrashHeistMinigame)chosenMinigameEnumIndex, out minigame))
                return false;
            
            return true;
        }
    }
}
