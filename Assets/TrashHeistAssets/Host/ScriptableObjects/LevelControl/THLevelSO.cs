using NUnit.Framework;
using Quantum;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "THLevelSO", menuName = "Trash Heist/Scriptable Objects/Level/TH Level", order = 2)]
public class THLevelSO : ScriptableObject
{
    public TrashHeistLevel levelID;
    
    public GameObject levelPrefab;

    public List<ItemDefinition> items;
}
