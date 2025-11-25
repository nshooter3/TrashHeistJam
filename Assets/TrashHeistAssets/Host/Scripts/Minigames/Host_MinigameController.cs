using System;
using Photon.Deterministic;

using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;

using TMPro;

//handle a popup menu that has a timer and counter for number of players completed
//popup on minigame start
//close on minigame end
//on top of all other ui

public class Host_MinigameController : DevhouseQuantumCallbacks
{
    #region Variables

    [Title("Settings")] 
    
    [SerializeField] 
    private DevhouseBasicModal minigameModal;

    [SerializeField] 
    private TextMeshProUGUI remainingPlayersText;
    
    [SerializeField] 
    private TextMeshProUGUI remainingTimeText;
    
    [Title("Preview")]
    
    

    #endregion
    #region Unity Methods

    protected override void OnEnable()
    {
        base.OnEnable();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
    }

    #endregion
    #region Quantum Callbacks

    #endregion

    #region Core Methods

    #endregion

    #region Helpers

    #endregion
}
