using System.Collections.Generic;
using DG.Tweening;
using Quantum;

using UnityEngine;
using UnityEngine.UI;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using TMPro;

public class Host_ObjectiveController : DevhouseBasicModal
{
    #region Variables
    
    [SerializeField, FoldoutGroup("Turn Counter")] 
    private GameObject turnPanel;
    
    [SerializeField, FoldoutGroup("Turn Counter")] 
    private TextMeshProUGUI turnCounter;
    
    [SerializeField, FoldoutGroup("Turn Counter")] 
    private GameObject turnPiecesPrefab;
    
    [SerializeField, FoldoutGroup("Turn Counter")] 
    private Transform turnPiecesParent;
    
    [SerializeField, ReadOnly, FoldoutGroup("Turn Counter")] 
    private List<Host_TurnCounterPart> turnCounterParts;

    [SerializeField, FoldoutGroup("Collect Objectives")] 
    private GameObject collectPanel;
    
    [SerializeField, FoldoutGroup("Collect Objectives")] 
    private TextMeshProUGUI collectText;
    
    [SerializeField, FoldoutGroup("Collect Objectives")] 
    private TextMeshProUGUI numCollectedText;
    
    [SerializeField, FoldoutGroup("Collect Objectives")] 
    private Slider collectedSlider;
    
    [SerializeField, FoldoutGroup("Collect Objectives")]
    private float timeToTweenSlider;

    [SerializeField, FoldoutGroup("Escape Level")] 
    private GameObject escapePanel;
    
    [SerializeField, FoldoutGroup("Escape Level")] 
    private TextMeshProUGUI escapeTurnCounter;
    
    [SerializeField, FoldoutGroup("Escape Level")] 
    private GameObject escapeTurnPiecesPrefab;
    
    [SerializeField, FoldoutGroup("Escape Level")] 
    private Transform escapeTurnPiecesParent;
    
    [SerializeField, ReadOnly, FoldoutGroup("Escape Level")] 
    private List<Host_TurnCounterPart> escapeTurnCounterParts;
    
    #endregion
    
    #region Unity Methods
    
    protected override void OnEnable()
    {
        base.OnEnable();
        
        QuantumEvent.Subscribe<EventOnPlayerRegistered>(this, Quantum_OnPlayerRegistered);
        QuantumEvent.Subscribe<EventOnPlayerDeregistered>(this, Quantum_OnPlayerDeregistered);
        
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
        
        QuantumEvent.Subscribe<EventOnPlayerCompleteObjective>(this, Quantum_OnPlayerCompletedObjective);
    }

    protected override void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
        
        base.OnDisable();
    }
    
    #endregion
    
    #region Quantum Callbacks
    
    private void Quantum_OnPlayerRegistered(EventOnPlayerRegistered callback)
    {
        Frame f = callback.Game.Frames.Verified;
        
        MatchUIToQuantumScore(f);
    }
    
    private void Quantum_OnPlayerDeregistered(EventOnPlayerDeregistered callback)
    {
        Frame f = callback.Game.Frames.Verified;
        
        MatchUIToQuantumScore(f);
    }

    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        Frame f = callback.Game.Frames.Verified;
        
        switch (callback.newState)
        {
            case TrashHeistGameState.LoadMission:
                Initialize(f);
                break;
            case TrashHeistGameState.DecideTurn:
                MatchUIToQuantumScore(f);
                MatchOpenPanelToQuantum(f);
                break;
            case TrashHeistGameState.HeistPlayback:
                MatchUIToQuantumScore(f);
                break;
            default:
                break;
        }
    }
    
    private void Quantum_OnPlayerCompletedObjective(EventOnPlayerCompleteObjective callback)
    {
        Frame f = callback.Game.Frames.Verified;
        
        //MatchUIToQuantumScore(f);
    }

    #endregion

    #region Core Methods

    private void Initialize(Frame f)
    {
        if (!f.TryGetCurrentMission(out MissionDefinitionAsset missionDef))
        {
            return;
        }
        
        InitializeTurnPanel(missionDef.numberOfTurnsToStartEscape);
        
        InitializeCollectPanel(missionDef.numberOfObjectivesToStartEscape);

        InitializeEscapePanel(missionDef.numberOfTurnsToEscape);
    }

    private void InitializeTurnPanel(int numBeforeVan)
    {
        ClearTurnParts();
        
        for (int i = 0; i < numBeforeVan; i++) 
        {
            GameObject go = Instantiate(turnPiecesPrefab, turnPiecesParent);

            if (!go.TryGetComponent(out Host_TurnCounterPart part))
            {
                Destroy(go);
                return;
            }
            
            turnCounterParts.Add(part);
            
            bool isLastPart = i == numBeforeVan - 1;
            
            part.SetInitialVisuals(i % 2 == 0, isLastPart);
        }
    }

    private void InitializeCollectPanel(int numToCollect)
    {
        collectText.text = $"Collect {numToCollect} Stars!";
        collectedSlider.value = 0;
        collectedSlider.maxValue = numToCollect;
    }

    private void InitializeEscapePanel(int numToEscape)
    {
        ClearEscapeParts();
        
        for (int i = 0; i < numToEscape; i++) 
        {
            GameObject go = Instantiate(escapeTurnPiecesPrefab, escapeTurnPiecesParent);

            if (!go.TryGetComponent(out Host_TurnCounterPart part))
            {
                Destroy(go);
                return;
            }
            
            escapeTurnCounterParts.Add(part);
            
            bool isLastPart = i == numToEscape - 1;
            
            part.SetInitialVisuals(i % 2 == 0, isLastPart);
        }
    }

    private void MatchUIToQuantumScore(Frame f)
    {
        if (!f.TryGetSingleton(out ObjectiveManagerSystemData omSysData))
        {
            return;
        }
        
        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
        {
            return;
        }

        int numTurnsBeforeVan = tmSysData.turnsLeftBeforeVan;
        HandleTurnsBeforeVan(numTurnsBeforeVan);
        
        int numObj = omSysData.NumLevelObjectivesComplete(f);
        HandleObjectiveScore(numObj);
        
        if(tmSysData.escaping)
        {
            int numTurns = tmSysData.turnsLeftToEscape;

            HandleEscapeScore(numTurns);
        }
    }

    private void HandleTurnsBeforeVan(int numTurns)
    {
        turnCounter.text = $"{numTurns}";

        for (var i = 0; i < turnCounterParts.Count; i++)
        {
            if (i < numTurns)
                continue;
            
            var part = turnCounterParts[i];
            part.Unfill();
        }
    }

    private void HandleObjectiveScore(int numObj)
    {
        numCollectedText.text = $"{numObj}/{collectedSlider.maxValue}";

        collectedSlider.DOValue(numObj, timeToTweenSlider);
    }

    private void HandleEscapeScore(int numTurns)
    {
        escapeTurnCounter.text = $"{numTurns}";

        for (var i = 0; i < escapeTurnCounterParts.Count; i++)
        {
            if (i < numTurns)
                continue;
            
            var part = escapeTurnCounterParts[i];
            part.Unfill();
        }
    }

    private void MatchOpenPanelToQuantum(Frame f)
    {
        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
        {
            return;
        }
        
        turnPanel.SetActive(false);
        collectPanel.SetActive(false);
        escapePanel.SetActive(false);

        if (!tmSysData.escaping)
        {
            //collectPanel.SetActive(true);
            turnPanel.SetActive(true);
        }
        else
        {
            escapePanel.SetActive(true);
        }
    }

    #endregion

    #region Helpers

    private void ClearTurnParts()
    {
        foreach (Transform child in turnPiecesParent)
        {
            Destroy(child.gameObject);
        }
        
        turnCounterParts.Clear();
    }
    
    private void ClearEscapeParts()
    {
        foreach (Transform child in escapeTurnPiecesParent)
        {
            Destroy(child.gameObject);
        }
        
        escapeTurnCounterParts.Clear();
    }

    #endregion
}
