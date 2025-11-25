using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

using Quantum;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using Devhouse.Tools.DataStructures;
using Devhouse.Tools.UI.Modals;

public class Host_ModalToggler : DevhouseMonoBehaviour //StateMachineControllerComponent<HostModalStateMachine, HostModalTogglerRootState, THHostContext>
{
    #region Data Structures

    public enum HostUIState
    {
        None = 0,
        
        //Base (1-9)
        Clear = 1,
        Black = 2,
        
        //Screens (10-99)
        Cinematic = 10,
        NamingItem = 11,
        MissionIntro = 12,
        CharacterSelect = 15,
        AbilitySelect = 16,
        DecideTurn = 20,
        Traitor = 21,
        Playback = 25,
        FFA = 26,
        Results = 30,
        MissionResults = 31,
        HeistResults = 32,
        
        //Misc (100+)
        Paused = 100,
        Loading = 101,
    }

    public enum HostMiscModal
    {
        None = 0,
        
        RoomCode = 1,
        PlayerList = 2,
        PlayerTurnTimer = 3,
    }

    [Serializable]
    public class HostModalState
    {
        public List<BasicModal> modals;

        public List<HostMiscModal> miscModals;
    }

    #endregion
    #region Variables

    [Title("Settings")] 
    
    [SerializeField]
    private HostUIState startState;

    [FoldoutGroup("States"), SerializeField]
    private SerializedDictionary<HostUIState, HostModalState> settingsByUIState;

    [FoldoutGroup("States"), SerializeField]
    private SerializedDictionary<HostMiscModal, BasicModal> miscModals;
    
    [FoldoutGroup("Singleton")]
    public static Host_ModalToggler Instance;
    
    [FoldoutGroup("Singleton")]
    public bool useDDOL;
    
    [Title("Preview")]
    
    [SerializeField, ReadOnly]
    private HostUIState currentState;
    
    [SerializeField, ReadOnly]
    private HostUIState previousState;
    
    //-----EVENTS-----

    public UnityEvent<HostUIState, HostUIState> OnPreUIStateChange;
    
    public UnityEvent<HostUIState, HostUIState> OnPostUIStateChange;
    
    #endregion
    #region Unity Methods

    protected void Start()
    {
        // I dont think this state machine is going to work here, generics aren't working how we need for this application
        // base.Start();
        // StateMachine.TryChangeState<HostMT_ClearState>();
        
        if(startState != HostUIState.None)
            TryChangeState(startState);
    }

    protected void Awake()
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
    
    #endregion
    #region Core Methods
    
    [Button("Try Change State")]
    public void TryChangeState(HostUIState newState)
    {
        if (currentState == newState)
        {
            LogWarning($"Cannot change state to identical state: {newState}");
            return;
        }
        
        previousState = currentState;
        currentState = newState;
        
        OnPreUIStateChange?.Invoke(previousState, currentState);
        
        if(previousState != HostUIState.None)
            TryCloseStateModals(previousState);
        
        HandleMiscModals(previousState, currentState);
        
        if(currentState != HostUIState.None)
            TryOpenStateModals(currentState);
        
        OnPostUIStateChange?.Invoke(previousState, currentState);
    }

    public void TryOpenStateModals(HostUIState state)
    {
        if (!settingsByUIState.TryGetValue(state, out HostModalState modalState))
        {
            LogError($"Could not get state settings for state: {state}, modals will not open");
            return;
        }
        
        foreach (BasicModal modal in modalState.modals)
        {
            if(modal && !modal.IsOpen)
                modal.OpenModal(false);
        }
    }

    public void TryCloseStateModals(HostUIState state)
    {
        if (!settingsByUIState.TryGetValue(state, out HostModalState modalState))
        {
            LogError($"Could not get state settings for state: {state}, modals will not open");
            return;
        }
        
        foreach (BasicModal modal in modalState.modals)
        {
            if(modal && modal.IsOpen)
                modal.CloseModal(false);
        }
    }

    #endregion
    #region Quantum Callbacks
    #endregion
    #region Helpers

    private void HandleMiscModals(HostUIState leavingState, HostUIState enteringState)
    {
        if (!settingsByUIState.TryGetValue(leavingState, out HostModalState leavingStateSettings))
        {
            LogError($"Could not get state settings for state: {leavingState}, modals will not open");
            return;
        }
        
        if (!settingsByUIState.TryGetValue(enteringState, out HostModalState enteringStateSettings))
        {
            LogError($"Could not get state settings for state: {enteringState}, modals will not open");
            return;
        }
        
        List<HostMiscModal> modalsOn = enteringStateSettings.miscModals.Except(leavingStateSettings.miscModals).ToList();
        List<HostMiscModal> modalsOff = leavingStateSettings.miscModals.Except(enteringStateSettings.miscModals).ToList();

        foreach (HostMiscModal misc in modalsOn)
        {
            if (!miscModals.TryGetValue(misc, out BasicModal modal))
                continue;

            modal.OpenModal(false);
        }
        
        foreach (HostMiscModal misc in modalsOff)
        {
            if (!miscModals.TryGetValue(misc, out BasicModal modal))
                continue;

            modal.CloseModal(false);
        }
    }

    private void CloseAllMiscModals()
    {
        foreach (BasicModal modal in miscModals.Values)
        {
            if(modal.IsOpen)
                modal.CloseModal(false);
        }
    }
    
    #endregion
}
