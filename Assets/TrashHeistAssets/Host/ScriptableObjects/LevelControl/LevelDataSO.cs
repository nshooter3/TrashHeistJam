using Devhouse.Tools.DataStructures;
using UnityEngine;

using Devhouse.Tools.Utilities;
using Quantum;

[CreateAssetMenu(fileName = "LevelDataSO", menuName = "Trash Heist/Scriptable Objects/Level/Level Data", order = 1)]
public class LevelDataSO : ScriptableObject
{
    public THLevelSO defaultLevel;

    public SerializedDictionary<TrashHeistLevel, THLevelSO> THLevelByID;
    
    public bool TryGetLevelPrefabFromEnum(TrashHeistLevel id, out THLevelSO levelSO) 
        => THLevelByID.TryGetValue(id, out levelSO);
}
