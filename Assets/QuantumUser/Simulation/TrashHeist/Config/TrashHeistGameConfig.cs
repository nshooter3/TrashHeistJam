using UnityEngine;

using Sirenix.OdinInspector;

namespace Quantum.TrashHeist
{
    public class TrashHeistGameConfig : AssetObject
    {
        [Title("Data Assets")]
        
        public AssetRef<GameManagerData> gameManagerData;
        public AssetRef<TurnManagerData> turnManagerData;
        public AssetRef<LevelManagerData> levelControlData;
        public AssetRef<ObjectiveManagerData> objectiveManagerData;
        public AssetRef<MinigameManagerData> minigameManagerData;
        public AssetRef<NamingItemManagerData> namingItemManagerData;
        public AssetRef<StatTrackingManagerData> statTrackingManagerData;
        public AssetRef<AbilityManagerData> abilityManagerData;
        
        [Title("Entities")]
        
        public AssetRef<EntityPrototype> playerDataTemplate;
    }
}
