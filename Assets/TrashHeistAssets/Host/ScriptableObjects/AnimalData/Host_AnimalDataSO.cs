using System;
using System.Collections.Generic;

using Quantum;

using UnityEngine;

using Devhouse.Tools.DataStructures;
using Devhouse.Tools.Utilities;

public enum THInteractable
{
    None = 0,
    
    //Actual Interactables (1-99)
    Door = 1,
    Window = 2,
    Wineglass = 3,
    Wall = 4,
    Trash = 5,
    Stove = 6,
    Table = 7,
    Dolly = 8,
    Mixerglass = 9,
    Cabinet = 10,
    Plate = 11,
    Fern = 12,
    CardboardBox = 13,
    Drain = 14,
    JailButton = 15,
    WallSconce = 16,
    SpeedBoost = 17,
    Zone = 18,
    Bench = 19,
    MovingVan = 20,
    NonObjectiveStar = 21,
    DamagingHazard = 22,
    PressurePlate = 23,
    BreakableWall = 24,
    HeavyPush = 25,
    SpeedDrain = 26,
    EnvironmentalScatter = 27,
    RainbowItem = 28,
    CashRegister = 29,
    Car = 30,
    //Debug (99+)
    TestObjective = 99,
    TestEscape = 100
}

[CreateAssetMenu(fileName = "Host_AnimalDataSO", menuName = "Trash Heist/Scriptable Objects/Host Animal Data", order = 1)]
public class Host_AnimalDataSO : ScriptableObject
{
    public float baselineSpeed;

    public float baselineKnockback;

    public float playbackSpeedMultiplier;

    public float minLaunchForceToWatchPlayback;

    public float velocityToEndTurnPlayback;

    public float rainbowShotSpeedMultiplier;

    public bool matchAngleImmediatelyBeforeLaunching;
    
    public SerializedDictionary<AnimalClasses, Host_AnimalTrajectory> animalTrajectoryByClass;
    
    public SerializedDictionary<AnimalClasses, Host_AnimalArt> animalArtByClass;
    
    public SerializedDictionary<AnimalClasses, List<THInteractable>> interactablesByClass;

    public bool TryGetAnimalTrajectoryFromClass(AnimalClasses animalClass, out Host_AnimalTrajectory trajectory)
        => animalTrajectoryByClass.TryGetValue(animalClass, out trajectory);
    
    public bool TryGetAnimalArtFromClass(AnimalClasses animalClass, out Host_AnimalArt art)
        => animalArtByClass.TryGetValue(animalClass, out art);

    public bool CanClassInteract(AnimalClasses aClass, THInteractable interactable)
    {
        if(!interactablesByClass.TryGetValue(aClass, out List<THInteractable> interactables))
            return false;
        
        return interactables.Contains(interactable);
    }
}

[Serializable]
public class Host_AnimalArt
{
    public GameObject modelPrefab;
    public GameObject colliderPrefab;

    public List<Sprite> idleAnimationSprites;
}

[Serializable]
public class Host_AnimalTrajectory
{
    public float trajectoryDistance;
    public float bounceDistance;
}
