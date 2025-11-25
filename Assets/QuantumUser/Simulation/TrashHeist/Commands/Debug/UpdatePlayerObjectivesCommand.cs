using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class UpdatePlayerObjectivesCommand : AbstractDevhouseDeterministicCommand
    {
        public PlayerRef player;
        public int amountToIncrement;
        public bool totalStars;
        public bool levelStars;
        public bool isObjective;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref player);
            stream.Serialize(ref amountToIncrement);
            stream.Serialize(ref totalStars);
            stream.Serialize(ref levelStars);
            stream.Serialize(ref isObjective);

        }

        public override unsafe void Execute(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out ObjectiveManagerSystemData* omSysData))
                return;

            if(levelStars)
                omSysData->UpdatePlayerLevelObjectives(player, amountToIncrement);
            
            if(totalStars)
                omSysData->UpdatePlayerTotalObjectives(player, amountToIncrement);

            if (isObjective)
            {
                f.Signals.OnPlayerTriggerObjective(player);
                f.Events.OnPlayerTriggerObjective(player);
            }
        }
    }
}
