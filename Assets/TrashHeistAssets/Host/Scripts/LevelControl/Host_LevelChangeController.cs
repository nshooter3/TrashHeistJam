using System;
using System.Collections;
using System.Collections.Generic;
using Devhouse.Tools.Coroutines.TaskRoutines;
using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using Devhouse.Tools.Logging;
using Devhouse.Tools.Utilities;
using Quantum;

public class Host_LevelChangeController : DevhouseMonoBehaviour
{
    #region Variables

    [Title("Settings")]
    
    [SerializeField]
    private LevelDataSO levelDataSO;
    
    [SerializeField]
    private GameObject levelHolderParent;

    [SerializeField, FoldoutGroup("Escape"), Tooltip("Small delay so UI like 'Collect the stars' can appear before the van rolls in.")]
    private float entranceAtLoadDelay = 0.5f;

    [FoldoutGroup("Singleton")]
    public static Host_LevelChangeController Instance;
    [FoldoutGroup("Singleton")]
    public bool useDDOL;

    [Title("Preview")]
    
    [SerializeField, ReadOnly] 
    private Host_SpawnedLevel currentLoadedLevel;
    
    [SerializeField, ReadOnly]
    private THLevelSO currentLoadedLevelData;

    #endregion
    #region Unity Methods
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (useDDOL)
            DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if(QuantumHelper.CurrentGame != null)
            TrashHeistCommandDispatcher.SendLoadedGameSceneCommand(QuantumHelper.LocalHumanPlayerRef);
    }

    private void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, QuantumOnGameStateChanged);
    }

    private void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    #endregion
    #region Quantum Callbacks

    private void QuantumOnGameStateChanged(EventOnGameStateChanged callback)
    {
        Frame f = callback.Game.Frames.Verified;
        
        if (callback.newState == TrashHeistGameState.LoadMission)
        {
            if (!f.TryGetCurrentLevel(out TrashHeistLevel level))
                return;

            if (!levelDataSO)
            {
                LogError($"LevelDataSO.Instance is null, level {level} will not be loaded");
                return;
            }

            if (!levelDataSO.TryGetLevelPrefabFromEnum(level, out THLevelSO levelSO))
            {
                LogError($"Unable to retrieve level data for level {level}, level will not be loaded");
                return;
            }

            LoadLevel(levelSO);

            if (Host_LevelStoryHooks.Instance != null)
                TaskRoutine.Start(Host_LevelStoryHooks.Instance.TryPlayOnLevelIntroPreview());

            if (f.TryGetCurrentMission(out MissionDefinitionAsset missionDef) &&
                missionDef.numberOfTurnsToStartEscape == 1)
            {
                TaskRoutine.Start(PlayEntranceAfterLoad());
            }
        }
    }

    #endregion
    #region Core Methods

    public void LoadLevel(THLevelSO level)
    {
        if (currentLoadedLevel != null && !TryUnloadLevel())
        {
            LogError($"Loaded level unable to be unloaded, level {level.levelID} will not be loaded");
        }

        currentLoadedLevelData = level;

        SpawnNewLevel(level);

        TrashHeistCommandDispatcher.SendMissionLoadedCommand();

        //make a function to get available items from here and then reference it in playbackcontroller
    }

    private IEnumerator PlayEntranceAfterLoad()
    {
        // tiny delay helps avoid racing Start() on Host_SpawnedLevel (which hides stars) and lets UI appear
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, entranceAtLoadDelay));

        TryPlayEscapeSequenceEntrance();
    }

    public List<ItemDefinition> GetAvailableItemsForCurrentLevel()
    {
        if (currentLoadedLevelData != null && currentLoadedLevelData.items != null)
        {
            return currentLoadedLevelData.items;
        }

        Debug.LogWarning("No level data or items found for current level.");
        return new List<ItemDefinition>();
    }

    public List<TrashHeistNamingItem> GetAvailableItemEnumsForCurrentLevel()
    {
        List<TrashHeistNamingItem> enumList = new();

        if (currentLoadedLevelData == null || currentLoadedLevelData.items == null)
            return enumList;

        foreach (var item in currentLoadedLevelData.items)
        {
            enumList.Add(item.itemEnum);
        }

        return enumList;
    }

    public bool TryGetLevelSpawns(out List<Host_AnimalSpawnPoint> spawnPoints)
    {
        spawnPoints = new();
        
        if (!currentLoadedLevel)
            return false;

        spawnPoints = currentLoadedLevel.SpawnPoints;
        
        return true;
    }

    public bool TryPlayEscapeSequenceEntrance()
    {
        if (!currentLoadedLevel)
        {
            currentLoadedLevel = FindFirstObjectByType<Host_SpawnedLevel>();
            print("current level: " + currentLoadedLevel);
        }

        if (currentLoadedLevel == null)
            return false;

        return currentLoadedLevel.TryPlayEscapeSequenceEnter();
    }
    
    public bool TryPlayEscapeSequenceExit()
    {
        if (!currentLoadedLevel)
            return false;
        
        return currentLoadedLevel.TryPlayEscapeSequenceExit();
    }

    public bool TryRevealInterior()
    {
        if (!currentLoadedLevel)
            return false;
        
        return currentLoadedLevel.TryRevealInterior();
    }
    
    public bool TryHideInterior()
    {
        if (!currentLoadedLevel)
            return false;
        
        return currentLoadedLevel.TryHideInterior();
    }

    public IEnumerator TryFinalBeat()
    {
        if(!currentLoadedLevel)
            yield break;
            
        yield return TaskRoutine.Start(currentLoadedLevel.TryFinalBeat()).Await();
    }

    #endregion
    #region Helpers

    private bool TryUnloadLevel()
    {
        if (currentLoadedLevel)
        {
            Destroy(currentLoadedLevel.gameObject);
            currentLoadedLevel = null;

            return true;
        }

        return false;
    }

    private void SpawnNewLevel(THLevelSO level)
    {
        GameObject newLevel = Instantiate(level.levelPrefab, levelHolderParent.transform);
        currentLoadedLevel = newLevel.GetComponent<Host_SpawnedLevel>();
    }


    #endregion
}
