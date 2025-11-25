using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;
using TMPro;

using Devhouse.Tools.Logging;

public class Host_WorldUIController : DevhouseQuantumCallbacks
{
    #region Variables
    
    [Title("Settings")]
    
    [SerializeField] 
    private TextMeshPro gameStateTextField;

    [SerializeField] 
    private GameObject stateTimeGroup;
    
    [SerializeField] 
    private TextMeshPro stateTimeRemainingTextField;
    
    #endregion
    #region Unity Methods
    
    
    
    #endregion
    #region Quantum Callbacks
    
    public override void OnUpdateView(QuantumGame game)
    {
        Frame f = game.Frames.Verified;

        if (!f.TryGetSingleton(out GameManagerSystemData gmSysData) || !gameStateTextField)
            return;
        
        gameStateTextField.text = $"{gmSysData.currentState.state}";

        if (gmSysData.currentState.timedState)
        {
            stateTimeGroup.SetActive(true);
            stateTimeRemainingTextField.text = $"{gmSysData.currentState.stateTime.RemainingSeconds(f).AsFloat:n2}";
        }
        else
        {
            stateTimeGroup.SetActive(false);
        }
    }
    
    #endregion
    #region Core Methods
    
    
    
    #endregion
    #region Helpers

    
    
    #endregion
}
