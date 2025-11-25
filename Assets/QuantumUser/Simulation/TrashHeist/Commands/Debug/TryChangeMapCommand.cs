using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;

namespace Quantum
{
    public class TryChangeMapCommand : AbstractDevhouseDeterministicCommand
    {
        public AssetRef<Map> newMap;
        
        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref newMap);
        }

        public override void Execute(Frame f)
        {
            BetterLog.Log(f, "Executing TryChangeMapCommand");
            
            f.Signals.TryChangeMap(newMap);
        }
    }
}
