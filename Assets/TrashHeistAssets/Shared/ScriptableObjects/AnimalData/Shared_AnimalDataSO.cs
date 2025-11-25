using System;

using Quantum;

using UnityEngine;

using Devhouse.Tools.Utilities;
using Devhouse.Tools.DataStructures;
using SomethingSpecial.TrashHeist;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Shared_AnimalDataSO", menuName = "Trash Heist/Scriptable Objects/Shared Animal Data", order = 1)]

public class Shared_AnimalDataSO : ExtantSingletonScrob<Shared_AnimalDataSO>
{
    public SerializedDictionary<AnimalClasses, Shared_AnimalData> animalDataByClass;
    
    public SerializedDictionary<AnimalClasses, Shared_AnimalArt> animalArtByClass;
    
    public bool TryGetAnimalArtFromClass(AnimalClasses animalClass, out Shared_AnimalArt art)
        => animalArtByClass.TryGetValue(animalClass, out art);
    
    public bool TryGetAnimalDataFromClass(AnimalClasses animalClass, out Shared_AnimalData data)
        => animalDataByClass.TryGetValue(animalClass, out data);
}

[Serializable]
public class Shared_AnimalData
{
    public string className;
    public string classDescription;
    public int speed;
    public int strength;
    public int defense;
}

[Serializable]
public enum EmotionType
{
    Default,
    Happy,
    Hurt,
    Evil
}