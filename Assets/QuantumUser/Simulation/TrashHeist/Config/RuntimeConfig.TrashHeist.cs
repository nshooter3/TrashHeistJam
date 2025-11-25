using UnityEngine;

using Sirenix.OdinInspector;

namespace Quantum
{
    public partial class RuntimeConfig
    {
        [Title("Trash Heist")] 
        
        public AssetRef<TrashHeist.TrashHeistGameConfig> TrashHeistGameConfig;
    }
}
